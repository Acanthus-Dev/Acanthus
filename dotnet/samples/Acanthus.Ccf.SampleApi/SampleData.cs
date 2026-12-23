using System.Text.Json;
using System.Text.Json.Serialization;

namespace Acanthus.Ccf.SampleApi;

/// <summary>Loads the sample data (the golden-vector expected files, copied next to the binaries).</summary>
public sealed class SampleData
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Creates the data set.</summary>
    public SampleData()
    {
        Products = Load<List<Product>>("products.json");
        Orders = Load<List<Order>>("orders.json");
        AllTypes = Load<List<AllTypes>>("all-types.json");
    }

    /// <summary>The 500 sample products.</summary>
    public IReadOnlyList<Product> Products { get; }

    /// <summary>Three sample orders.</summary>
    public IReadOnlyList<Order> Orders { get; }

    /// <summary>Six rows of every scalar type.</summary>
    public IReadOnlyList<AllTypes> AllTypes { get; }

    /// <summary>Most rows <see cref="LargeProducts"/> is asked for; a client's default row limit is also 100,000.</summary>
    public const int MaxLargeRows = 100_000;

    /// <summary>Generated products, the same for every call (fixed seed).</summary>
    public static List<Product> LargeProducts(int count)
    {
        string[] adjectives = { "Steel", "Deluxe", "Compact", "Silent", "Rapid", "Eco", "Smart", "Classic", "Ultra", "Pocket" };
        string[] nouns = { "Monitor", "Keyboard", "Mouse", "Dock", "Router", "Camera", "Speaker", "Charger", "Cable", "Lamp" };
        var random = new Random(42);
        var products = new List<Product>(count);
        for (var i = 0; i < count; i++)
        {
            products.Add(new Product
            {
                Id = 1001 + i,
                Name = adjectives[random.Next(adjectives.Length)] + " " + nouns[random.Next(nouns.Length)],
                Price = random.Next(199, 100_000) / 100m,
                Status = random.Next(100) < 90 ? ProductStatus.active : ProductStatus.discontinued,
                Stock = (uint)random.Next(0, 1000),
            });
        }

        return products;
    }

    private static T Load<T>(string file) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", file)), Json)!;
}
