# Wider framework support: what it would take

Status: **investigation only, nothing is implemented.** The packages target `net10.0`. The findings come from trial builds of the source on 2026-12-23 (SDK 10.0.116) in a throwaway copy, not from reading documentation.

## Short answer

| Option | Effort | Recommendation |
| --- | --- | --- |
| **net8.0** for Core, Client and AspNetCore | Small: one blocking API | Easy, but .NET 8 has been [out of support since 10 November 2026](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/). Do it only if users ask for it. |
| **net8.0** for Scalar | Medium: its OpenAPI half has nothing to build on | Skip. It is a development tool. |
| **netstandard2.0** for Core and Client | Large: 38 compile errors in Core, new dependencies, a second code path to test | Wait for demand from .NET Framework or Unity users. A client for them is the only strong reason. |

## net8.0

### What blocks it

| Package | Blocker | Fix |
| --- | --- | --- |
| Core | `JsonStringEnumMemberNameAttribute` (`CcfTypeModel.cs:187`), new in System.Text.Json 9 | `#if NET9_0_OR_GREATER`; on net8.0 the attribute does not exist, so it can be left out |
| Client, AspNetCore | None. Both compile once Core does | `Microsoft.Extensions.Logging.Abstractions` should use an 8.0.x version there |
| Scalar | `Microsoft.AspNetCore.OpenApi` has no `OpenApiOptions` or transformers on net8.0 | Ship only the decode toggle for net8.0, or write a second integration, for example for Swashbuckle |

An application on net8.0 that references a newer System.Text.Json package can use that attribute. The net8.0 build would then not see it, and the enum names in CCF and JSON could differ. Either read the attribute by name or document the limit.

### What was tested

With that one line changed, 370 of the 371 `Acanthus.Ccf.Core` tests pass on runtime 8.0.34, including every golden vector in both directions. The one failure is the test for that attribute. The Client and AspNetCore tests were not run on net8.0.

### Performance

Measured with CCF (dictionary mode), the two runtimes one after the other on the same machine, mean time in µs:

| Shape | Rows | Encode net10.0 | Encode net8.0 | Decode net10.0 | Decode net8.0 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Repetitive | 1,000 | 114 | 190 | 78 | 109 |
| Repetitive | 10,000 | 1,560 | 2,046 | 817 | 1,028 |
| Unique | 1,000 | 352 | 404 | 243 | 250 |
| Unique | 10,000 | 5,384 | 5,749 | 2,641 | 2,909 |
| Numeric | 1,000 | 104 | 138 | 96 | 104 |
| Numeric | 10,000 | 1,349 | 1,760 | 1,041 | 1,079 |
| Nulls | 1,000 | 126 | 167 | 135 | 152 |
| Nulls | 10,000 | 1,978 | 2,281 | 1,844 | 1,912 |

On net8.0, encoding took 7 % to 66 % longer and decoding 3 % to 38 % longer. Users on net10.0 would see no change.

### Other work

- `<TargetFrameworks>net10.0;net8.0</TargetFrameworks>` for three packages and their tests, and .NET 8 in CI and in the release workflow.
- [`VERSIONING.md`](VERSIONING.md) lists the supported runtimes, and net8.0 was dropped in phase 5 of the plan. Both need an update.

## netstandard2.0 (Core and Client)

This would add .NET Framework 4.6.2 and later, Unity and older Mono and Xamarin applications. Only the client side is useful there, because the server package needs ASP.NET Core.

### What blocks Core

The trial build needed the `System.Text.Json` and `System.Memory` packages first. The missing types that stop the compiler early (`IsExternalInit`, `NotNullWhen`, `NullabilityInfo`) were then stubbed, and 38 errors remained.

| Missing API | Where | Fix |
| --- | --- | --- |
| `IsExternalInit`, `NotNullWhen`, `Index`/`Range` | `init` properties, signatures, one slice | Small internal copies |
| `ArgumentNullException.ThrowIfNull`, `Convert.ToHexString`, `SHA256.HashData`, `DateTime.UnixEpoch`, `double.IsFinite`, `Enum.IsDefined<T>`, `Dictionary.TryAdd`, `ConcurrentDictionary.GetOrAdd` with state | Whole package | Small helper methods |
| **`NullabilityInfoContext`** | Schema builder: decides which columns are nullable | **Hard.** Reimplement the reading of nullable annotations. A mistake changes schema ids, so it needs its own tests |
| **`Int128`** | Delta encoding, overflow check | Checked `long` arithmetic; `ulong` deltas need care |
| **`Guid` in big-endian order** | Reading and writing guids | Reorder the bytes by hand |
| **`Utf8.IsValid`, `Encoding.GetString(span)`, `GetBytes(string, span)`** | Every string read or written | Strict decoding with arrays or `unsafe` code; must still raise `InvalidUtf8` |
| **`CollectionsMarshal.AsSpan`** | Encoder, for lists | Copy to an array, or loop over the list |
| `RuntimeHelpers.GetUninitializedObject` | Decoding into types without an empty constructor | `FormatterServices.GetUninitializedObject` |
| `DateOnly`, `TimeOnly`, `Half`, `Int128`, `UInt128` | Only to name unsupported types | `#if` |

### What blocks Client

Found by reading the source, because Core has to compile first: `HttpRequestMessage.Options` and `VersionPolicy`, `Task.WaitAsync`, `ReadAsByteArrayAsync` and `ReadAsStringAsync` with a cancellation token, removal of an exact pair from `ConcurrentDictionary`, `SHA256.HashData`, `Convert.ToHexString`, and deconstruction of `KeyValuePair`. Each has a known replacement. `System.Net.Http.Json` becomes a package dependency.

### Cost

- **Dependencies.** Core has none today, by rule (`CLAUDE.md`). On netstandard2.0 it needs `System.Text.Json` and `System.Memory`, and keeping those patched becomes our job: the trial restore rejected `System.Text.Json` 10.0.13 because of two high-severity advisories, and 10.0.16 was accepted.
- **Performance.** Not measured: .NET Framework runs only on Windows, and this work was done on Linux. Slower string handling and list access are to be expected on that build. The net10.0 build would be unaffected, because it keeps its own code path.
- **Tests.** The golden vectors and the fuzz test must also run on .NET Framework, which needs a Windows CI job.
- **API.** Public members with `init` stay source-compatible for C# 9 and later. Older compilers cannot set them.

### If it is wanted

1. Start with **decoding only** on netstandard2.0. It avoids `Int128` and `CollectionsMarshal`. Whether it also avoids `NullabilityInfoContext` depends on how the client's type model is split from the schema builder.
2. Move the differences into one `Compat` file, so that the net10.0 code stays as it is.
3. Require byte-identical results on the golden vectors before the first preview.

## Decision needed

Choose one: stay on net10.0 only (recommended until users ask), add net8.0 for Core, Client and AspNetCore, or plan a netstandard2.0 client.
