# Acanthus

[![CI](https://github.com/Acanthus-Dev/Acanthus/actions/workflows/ci.yml/badge.svg)](https://github.com/Acanthus-Dev/Acanthus/actions/workflows/ci.yml) [![NuGet](https://img.shields.io/nuget/vpre/Acanthus.AspNetCore.svg)](https://www.nuget.org/packages/Acanthus.AspNetCore) [![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE) ![.NET 10](https://img.shields.io/badge/.NET-10-512bd4) ![status: 0.1 preview](https://img.shields.io/badge/status-0.1%20preview-orange)

**Large JSON lists repeat every property name in every row.** A list of 1,000 products sends `"category"`, `"brand"` and `"price"` 1,000 times each, and often the same few values too.

**Acanthus sends the same list as columns, with each name left out, to the clients that ask for it; every other client keeps getting JSON.**

The format is called **CCF**, the *Corinthian Columnar Format*. It is a compact binary layout that stores all the values of one property together, like a column in a spreadsheet. The client fetches the property names and types (the *schema*) once and caches them.

## Benchmarks

Response size in bytes for 1,000 rows. "+ Brotli" means HTTP compression at the same level for every format.

| Data | JSON | CCF | JSON + Brotli | CCF + Brotli | MessagePack + Brotli | Protobuf + Brotli |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repetitive strings | 123,807 | **10,444** | 16,283 | **6,499** | 15,120 | 14,696 |
| Mostly unique strings | 173,822 | **120,851** | 45,896 | **37,405** | 43,710 | 46,019 |
| Mostly numeric | 139,816 | **26,931** | 28,730 | **16,264** | 29,386 | 26,941 |
| Many nulls | 124,069 | **10,193** | 14,051 | **5,784** | 10,893 | 10,318 |

Time in microseconds for the same 1,000 rows in .NET, with Brotli included:

| Server: encode + compress | JSON | CCF | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: |
| Repetitive strings | 893 | **227** | 703 | 630 |
| Mostly unique strings | 2,048 | **1,510** | 1,779 | 1,940 |
| Mostly numeric | 1,820 | **526** | 875 | 999 |
| Many nulls | 978 | **294** | 423 | 390 |

| Client: decompress + decode | JSON | CCF | MessagePack | Protobuf |
| --- | ---: | ---: | ---: | ---: |
| Repetitive strings | 623 | **113** | 228 | 264 |
| Mostly unique strings | 779 | 523 | **457** | 554 |
| Mostly numeric | 779 | **188** | 302 | 269 |
| Many nulls | 563 | 165 | 151 | **140** |

CCF sizes leave out the schema (207 to 438 bytes here), which a client fetches once. **CCF also loses in places:**

- **Worst case:** encoding 10,000 rows of mostly unique text takes 4.8 ms, against 1.3 ms for JSON and 0.5 ms for MessagePack (before compression).
- Uncompressed, that same text is 2.9 times the size of JSON + Brotli. Turn on compression for CCF too.
- MessagePack and Protobuf always encode faster than CCF; it wins on the server only once compression is counted.
- For a single row, the first request is larger than JSON, because the client also fetches the schema.
- In a browser, `JSON.parse` is usually faster than decoding CCF. There the gain is fewer bytes.

[Full results, method, hardware and the command to repeat them](docs/BENCHMARKS.md).

## Install

The packages are previews, so `--prerelease` is needed. They target .NET 10.

```bash
dotnet add package Acanthus.AspNetCore --prerelease   # server
dotnet add package Acanthus.Client --prerelease       # .NET client
dotnet add package Acanthus.Scalar --prerelease       # optional: read CCF in the Scalar API reference
```

## Server

```csharp
using Acanthus.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCcf();

var app = builder.Build();
app.MapCcfSchemas();                                      // GET /ccf/schemas/{id}: clients fetch each schema once
app.MapGet("/products", () => CcfResults.Ok(GetProducts()));
app.Run();

static List<Product> GetProducts() =>
    Enumerable.Range(1, 1000).Select(i => new Product(i, i % 2 == 0 ? "Steel Monitor" : "Deluxe Monitor", 361.48m)).ToList();

public record Product(int Id, string Name, decimal Price);
```

Using controllers? Call `AddControllers()` and `AddCcf()`; your actions need no change.

## .NET client

```csharp
using Acanthus.Client;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };
var products = await http.GetFromCcfAsync<List<Product>>("/products");
Console.WriteLine($"{products?.Count} products");

public record Product(int Id, string Name, decimal Price);
```

## Browser and Node client

Browsers cannot read CCF by themselves: a page needs a JavaScript decoder. This repository has one, `@acanthus/client` (TypeScript, no runtime dependencies), but **it is not on npm yet**. Until then, build it from source:

```bash
cd js && npm install && npm run build && npm pack --workspace packages/client   # creates acanthus-client-0.1.0-preview.2.tgz
npm install /path/to/acanthus-client-0.1.0-preview.2.tgz                        # in your own project
```

```ts
import { createCcfClient } from "@acanthus/client";

interface Product { id: number; name: string; price: number }

const ccf = createCcfClient({ baseUrl: "http://localhost:5000" });
const products = await ccf.get<Product[]>("/products");
```

A page that does not use the decoder keeps working, because it gets JSON.

## Try the sample

```bash
cd dotnet
dotnet run --project samples/Acanthus.SampleApi       # terminal 1: the API; Scalar UI at http://localhost:5000/scalar/v1
dotnet run --project samples/Acanthus.SampleClient    # terminal 2: prints JSON and CCF sizes for the same endpoint
```

## How the JSON fallback works

- **The client does not ask.** Without `Accept: application/vnd.ccf`, the response is the JSON your API sends today.
- **The type is not supported, or the data cannot be encoded.** The server sends JSON. An encoding failure is logged and counted.
- **The client cannot read a CCF response.** The .NET and TypeScript clients repeat a `GET` once as JSON.

CCF responses carry `Vary: Accept`, so caches that respect it keep the two versions apart.

## When to use it, and when not

**Use it for** lists and tables of about ten rows or more, especially with numbers, dates, flags, nulls or repeated text; dashboards and data grids; calls between services you control.

**Do not use it for**
- **single objects and very short lists:** the saving is a few bytes, and the first request also fetches the schema;
- **long, mostly unique text without HTTP compression:** uncompressed CCF is 2.6 times the size of JSON + Brotli there at 1,000 rows;
- **public APIs** whose callers will not add a client library;
- **types it does not support yet:** `DateOnly`, `TimeOnly`, `TimeSpan`, `byte[]`, dictionaries, polymorphic types, `object`, `JsonElement` and custom converters. These stay JSON;
- **responses above 100,000 rows** unless you raise the limit on both sides, and streaming: a response is built in memory before it is sent.

## Compared with the alternatives

| | CCF | JSON + Brotli | MessagePack | Protobuf |
| --- | --- | --- | --- | --- |
| Layout | columns | rows of text | rows, binary | rows, binary |
| Property names in each response | no; schema fetched once | yes, compressed | no with integer keys, yes with string keys | no; field numbers |
| Changes to your C# types | none | none | `[Key]` attributes, or string keys | `.proto` file and generated classes |
| JSON fallback on the same endpoint | built in | it is JSON | your own setup | your own setup |
| Browsers | needs a JavaScript decoder | built in | needs a JavaScript decoder | needs a JavaScript decoder |
| Human-readable | no | yes, after decompression | no | no |
| Maturity | preview | standard | mature, many languages | mature, many languages |

**JSON + Brotli is the option to beat.** It needs no client library, so start there if you do not compress responses yet. CCF can be compressed too: see [enabling compression](docs/GUIDE.md#6-http-infrastructure). Choose MessagePack or Protobuf if you need many languages, small messages or RPC.

## Status

**Preview (0.1).** The public API may still change before 1.0. The wire format is version 1 and [frozen](docs/VERSIONING.md). The .NET and TypeScript decoders pass the same [golden test vectors](test-vectors/README.md), and both are fuzz-tested.

| Package | What it is |
| --- | --- |
| [`Acanthus.AspNetCore`](dotnet/src/Acanthus.AspNetCore/README.md) | Server: negotiation, schema endpoint, JSON fallback, metrics |
| [`Acanthus.Client`](dotnet/src/Acanthus.Client/README.md) | .NET client for `HttpClient` |
| [`Acanthus.Scalar`](dotnet/src/Acanthus.Scalar/README.md) | Development tool: read CCF as JSON in Scalar |
| [`Acanthus.Core`](dotnet/src/Acanthus.Core/README.md) | Encoder, decoder and schema model |
| [`@acanthus/client`](js/packages/client/README.md), [`@acanthus/typegen`](js/packages/typegen/README.md) | TypeScript client and type generator (not on npm yet) |

## Documentation

[Guide](docs/GUIDE.md) · [Benchmarks](docs/BENCHMARKS.md) · [Samples](dotnet/samples/README.md) · [Wire format specification](docs/SPEC.md) · [Architecture](docs/ARCHITECTURE.md) · [Metrics](docs/OBSERVABILITY.md) · [Versioning](docs/VERSIONING.md) · [Framework support](docs/FRAMEWORK-SUPPORT.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md)

## License

[MIT](LICENSE)
