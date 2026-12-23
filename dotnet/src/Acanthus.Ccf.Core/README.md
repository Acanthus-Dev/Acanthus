# Acanthus.Ccf.Core

Large JSON lists repeat every property name in every row. Acanthus sends the same list as columns, with each name left out, to the clients that ask for it. Every other client keeps getting JSON.

The format is called **CCF**, the *Corinthian Columnar Format*: a compact binary layout that stores all the values of one property together, like a column in a spreadsheet.

> **Preview.** The public API may still change in `0.x`. The wire format (version 1) will not.

This package is the **encoder, decoder and schema model**. It depends only on the .NET base class library. Most applications want [`Acanthus.Ccf.AspNetCore`](https://www.nuget.org/packages/Acanthus.Ccf.AspNetCore) (server) or [`Acanthus.Ccf.Client`](https://www.nuget.org/packages/Acanthus.Ccf.Client) (client) instead; use this one to encode or decode CCF yourself.

```bash
dotnet add package Acanthus.Ccf.Core --prerelease
```

```csharp
using System.Buffers;
using Acanthus.Ccf;

List<Product> products = [new() { Id = 1, Name = "Steel Monitor", Price = 361.48m }];

if (!CcfSchemaBuilder.TryBuild(typeof(List<Product>), null, out var schema, out var reason))
{
    throw new InvalidOperationException(reason);    // for example a property type CCF does not support
}

var buffer = new ArrayBufferWriter<byte>();
new CcfEncoder().Encode(products, schema, CcfFeatures.Dictionary, buffer);

List<Product> back = CcfDecoder.Decode<List<Product>>(buffer.WrittenSpan, schema);
Console.WriteLine($"{buffer.WrittenCount} bytes, {back[0].Name}");

public class Product
{
    [CcfDelta] public long Id { get; set; }              // stored as differences: small for growing ids
    public string Name { get; set; } = "";
    [CcfDecimal(2)] public decimal Price { get; set; }   // two digits after the decimal point
}
```

- A decode failure is always a `CcfFormatException` with a `CcfErrorCode`. An encode failure is a `CcfEncodeException`.
- `CcfLimits` bounds rows, payload size and string length.

[Wire format specification](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/SPEC.md) · [Benchmarks, including where CCF loses](https://github.com/Acanthus-Dev/Acanthus/blob/main/docs/BENCHMARKS.md) · [Source](https://github.com/Acanthus-Dev/Acanthus)
