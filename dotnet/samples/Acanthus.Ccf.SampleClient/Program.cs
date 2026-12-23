using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Acanthus.Ccf.Client;

// Usage: dotnet run --project samples/Acanthus.Ccf.SampleClient [base URL]     (start samples/Acanthus.Ccf.SampleApi first)
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
const string Path = "/products/large";

using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
try
{
    // 1. A client that knows nothing about CCF: no Accept header, so it gets JSON as always.
    var (jsonType, json) = await FetchAsync(accept: null);

    // 2. The same URL, asking for CCF.
    var (ccfType, ccf) = await FetchAsync("application/vnd.ccf; features=d");

    // 3. The typed client: asks for CCF, fetches the schema once, decodes into List<Product>.
    var products = await http.GetFromCcfAsync<List<Product>>(Path) ?? [];
    var fromJson = JsonSerializer.Deserialize<List<Product>>(json, JsonSerializerOptions.Web)!;

    Console.WriteLine($"GET {baseUrl}{Path} ({products.Count:N0} products)");
    Console.WriteLine();
    Console.WriteLine($"  {"Request",-34}{"Content-Type",-36}{"Bytes",12}{"gzip",12}");
    Console.WriteLine($"  {"no Accept header",-34}{jsonType,-36}{json.Length,12:N0}{Gzip(json),12:N0}");
    Console.WriteLine($"  {"Accept: application/vnd.ccf",-34}{ccfType,-36}{ccf.Length,12:N0}{Gzip(ccf),12:N0}");
    Console.WriteLine();
    Console.WriteLine($"  CCF is {(double)ccf.Length / json.Length:P0} of the JSON size, and {(double)Gzip(ccf) / Gzip(json):P0} when both are gzipped.");
    Console.WriteLine($"  Same data in both: {(products.SequenceEqual(fromJson) ? "yes" : "NO")}");
    return products.SequenceEqual(fromJson) ? 0 : 1;
}
catch (HttpRequestException e)
{
    Console.Error.WriteLine($"Cannot get {baseUrl}{Path}: {e.Message}");
    Console.Error.WriteLine("Start the API first: dotnet run --project samples/Acanthus.Ccf.SampleApi");
    return 2;
}

async Task<(MediaTypeHeaderValue? Type, byte[] Body)> FetchAsync(string? accept)
{
    using var request = new HttpRequestMessage(HttpMethod.Get, Path);
    if (accept is not null)
    {
        request.Headers.TryAddWithoutValidation("Accept", accept);
    }

    using var response = await http.SendAsync(request);
    response.EnsureSuccessStatusCode();
    return (response.Content.Headers.ContentType, await response.Content.ReadAsByteArrayAsync());
}

// The sample API does not compress responses; this shows what gzip would do to each body.
static int Gzip(byte[] body)
{
    using var ms = new MemoryStream();
    using (var gzip = new GZipStream(ms, CompressionLevel.Optimal, leaveOpen: true))
    {
        gzip.Write(body);
    }

    return (int)ms.Length;
}

/// <summary>The API writes the status as a string, so the client reads it as one.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ProductStatus>))]
internal enum ProductStatus { active, discontinued }

/// <summary>The client's own model: an ordinary class or record, no CCF attributes needed.</summary>
internal sealed record Product
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public ProductStatus Status { get; set; }
    public uint Stock { get; set; }
}
