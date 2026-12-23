# Good first issues (drafts)

Five drafts to open as GitHub issues with the label `good first issue`. None needs a change to the wire format, `docs/SPEC.md` or `test-vectors/`. See [`CONTRIBUTING.md`](../CONTRIBUTING.md) for the build and test commands.

---

## 1. Name the field in string encode errors

**Labels:** good first issue, .NET

When a string cannot be encoded, the server falls back to JSON and logs the reason. The delta overflow message names the field ("Delta difference of field 'x' overflows int64"), but the two string messages do not:

- `String is not valid Unicode (unpaired surrogate).`
- `String of N bytes exceeds the string limit.`

On a type with several string columns you cannot tell which one is at fault.

**Where:** `ByteCount` and its callers in `dotnet/src/Acanthus.Ccf.Core/CcfColumnWriter.cs`.

**Done when**
- both messages contain the field name, in plain and in dictionary mode;
- unit tests in `Acanthus.Ccf.Core.Tests` cover both messages in both modes;
- no string is formatted unless an error is raised.

## 2. Count the bytes of a plain string once

**Labels:** good first issue, .NET, performance

Plain string columns store all lengths first and then all bytes. `WriteStrings` calls `Utf8Strict.GetByteCount` for each string when it writes the lengths, and `WriteStringBytes` calls it again for the same string when it writes the bytes. The unique-strings shape in `docs/BENCHMARKS.md` exercises this path (nobody has profiled it yet).

**Where:** `WriteStrings` and `WriteStringBytes` in `dotnet/src/Acanthus.Ccf.Core/CcfColumnWriter.cs`.

**Idea:** make sure the buffer has room, then use the return value of `GetBytes`, or keep the lengths from the first pass in a pooled array.

**Done when**
- each string is measured at most once;
- the conformance tests still pass byte for byte;
- the pull request shows before and after results of `--filter "*MatrixSerialize.Encode*Unique*"`.

If the numbers do not improve, that is a useful result too: post them and we close the issue.

## 3. Sample: keep schemas on disk with `ICcfSchemaCache`

**Labels:** good first issue, .NET, sample

`Acanthus.Ccf.Client` caches schemas in memory, so a short-lived process such as a command-line tool fetches them again on every run. The interface `ICcfSchemaCache` is asynchronous so that a cache can be persistent, but nothing in the repository shows how.

**Where:** a new class in `dotnet/samples/Acanthus.Ccf.SampleClient`, passed through `CcfClientOptions.SchemaCache`.

**Done when**
- schemas are stored as `<id>.json` in a folder the user chooses, using the canonical text;
- a stored file is checked against its id when it is read, and a bad file is ignored;
- a second run makes no request to `/ccf/schemas/`;
- `dotnet/samples/README.md` describes it.

## 4. Document the options of `acanthus-ccf-typegen`

**Labels:** good first issue, documentation, TypeScript

The type generator accepts `--name`, `--int64` and `--decimal` as well as `-o`, and reads a schema from standard input with `-`. Its README shows only `-o`.

**Where:** `js/packages/typegen/README.md`; the options are parsed in `js/packages/typegen/src/`.

**Done when**
- the README has a table of every option with its default;
- it explains that `--int64` and `--decimal` must match the options given to `createCcfClient`;
- one example shows generated output for `test-vectors/schema-Product.json`.

## 5. Sample: a browser page that reads CCF

**Labels:** good first issue, TypeScript, sample

The repository has a TypeScript client for browsers but no sample page that uses it. A small table of products would show it working.

**Where:** a static page served by `dotnet/samples/Acanthus.Ccf.SampleApi`, using the build output of `js/packages/client` and the endpoint `/products/large`.

**Done when**
- the page loads the products with `createCcfClient` and shows them in a table;
- it shows the response's `Content-Type` and size, and has a switch between JSON and CCF;
- it uses no framework and no new package;
- `dotnet/samples/README.md` has the commands to run it.
