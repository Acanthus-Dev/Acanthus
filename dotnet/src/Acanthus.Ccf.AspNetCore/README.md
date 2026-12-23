# Acanthus.Ccf.AspNetCore

Large JSON lists repeat every property name in every row. Acanthus sends the same list as columns, with each name left out, to the clients that ask for it. Every other client keeps getting JSON.

The format is called **CCF**, the *Corinthian Columnar Format*: a compact binary layout that stores all the values of one property together, like a column in a spreadsheet.

> **Preview.** The public API may still change in `0.x`. The wire format (version 1) will not.

This package is the **server** part, for ASP.NET Core on .NET 10.

```bash
dotnet add package Acanthus.Ccf.AspNetCore --prerelease
```

```csharp
using Acanthus.Ccf.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCcf();

var app = builder.Build();
app.MapCcfSchemas();                                     // clients fetch the column names here, once
app.MapGet("/products", () => CcfResults.Ok(GetProducts()));
app.Run();

static List<Product> GetProducts() => [new(1, "Steel Monitor", 361.48m), new(2, "Deluxe Monitor", 715.82m)];

public record Product(int Id, string Name, decimal Price);
```

- **Minimal APIs** opt in per endpoint with `CcfResults.Ok(value)`.
- **Controllers** need no change: `AddControllers()` plus `AddCcf()` makes CCF available to clients that send `Accept: application/vnd.ccf; features=d`.
- **JSON fallback is automatic** for clients that do not ask, for types CCF does not support, and for data it cannot encode.

.NET callers use [`Acanthus.Ccf.Client`](https://www.nuget.org/packages/Acanthus.Ccf.Client). Browser and Node callers need the JavaScript decoder from the repository.

[Guide](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/GUIDE.md) · [Benchmarks, including where CCF loses](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/BENCHMARKS.md) · [Metrics](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/OBSERVABILITY.md) · [Source](https://github.com/Acanthus-Dev/Acanthus)
