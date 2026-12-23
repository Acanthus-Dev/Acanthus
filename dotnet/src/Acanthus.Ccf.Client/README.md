# Acanthus.Ccf.Client

Large JSON lists repeat every property name in every row. Acanthus sends the same list as columns, with each name left out, to the clients that ask for it. Every other client keeps getting JSON.

The format is called **CCF**, the *Corinthian Columnar Format*: a compact binary layout that stores all the values of one property together, like a column in a spreadsheet.

> **Preview.** The public API may still change in `0.x`. The wire format (version 1) will not.

This package is the **.NET client**: an `HttpClient` helper that asks for CCF, decodes it into your types and falls back to JSON whenever the server does not offer it or something goes wrong.

```bash
dotnet add package Acanthus.Ccf.Client --prerelease
```

```csharp
using Acanthus.Ccf.Client;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };
var products = await http.GetFromCcfAsync<List<Product>>("/products");
Console.WriteLine($"{products?.Count} products");

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}
```

To set options, create a client and keep it:

```csharp
var client = new CcfClient(http, new CcfClientOptions { SchemaPathPrefix = "/ccf/schemas" });
var list = await client.GetAsync<List<Product>>("/products");
```

Register a `CcfClient` once and reuse it: the schema cache and the single-flight schema fetch live inside it. `ILogger<CcfClient>` is optional (resolved from DI when you construct the client through the container, `NullLogger` otherwise).

## Behaviour you should know

- **`null` for `204 No Content` or an empty body.** `GetFromJsonAsync` throws on these; this client returns `null` (`default`) for both, whether the server answered in CCF or JSON.
- **When the request is repeated as JSON.** Only a CCF failure triggers the retry: a malformed payload (`CcfFormatException`), or a schema that cannot be fetched or does not verify (`CcfSchemaFetchException`). A warning is logged and the same request is sent once with `Accept: application/json`. If the retry fails, its error surfaces.
- **When it is _not_ repeated.** The retry happens only for requests that are safe to repeat: `GET` and `HEAD`, or any request `CcfClientOptions.IsIdempotent` approves, and never for a streamed body. For everything else the error surfaces unchanged. These also surface unchanged and are never retried:
  - HTTP error statuses (`4xx`, `5xx`): the server's answer is not a CCF problem;
  - usage errors, such as a target type that cannot receive the schema's fields.
- **Schemas are verified.** The schema text must hash to the id in the payload and be in canonical form; it is fetched from the same origin (a cross-origin redirect is refused) and kept in `ICcfSchemaCache` (in memory by default; the interface is async so you can persist it).

## Options

`CcfClientOptions`: `Features`, `SchemaPathPrefix` (default `/ccf/schemas`), `SchemaCache`, `JsonSerializerOptions` (JSON path and the naming policy used to match properties), `Limits`, `IsIdempotent`.

[Guide](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/GUIDE.md) · [Benchmarks, including where CCF loses](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/BENCHMARKS.md) · [Source](https://github.com/Acanthus-Dev/Acanthus)
