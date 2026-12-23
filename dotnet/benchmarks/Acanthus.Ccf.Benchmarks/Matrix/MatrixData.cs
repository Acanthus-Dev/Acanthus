namespace Acanthus.Ccf.Benchmarks.Matrix;

/// <summary>Deterministic data for the format matrix (fixed seed, <see cref="MatrixCase.Seed"/>).</summary>
public static class MatrixData
{
    private static readonly string[] Words =
    {
        "alpha", "bravo", "cedar", "delta", "ember", "fjord", "grove", "harbor", "iris", "jade", "kelp", "lumen", "maple",
        "nova", "onyx", "pearl", "quartz", "raven", "sable", "tundra", "umber", "vivid", "willow", "xenon", "yarrow", "zephyr",
    };

    private static readonly string[] Categories = { "Electronics", "Home & Kitchen", "Garden", "Office Supplies", "Toys", "Sports", "Automotive", "Books" };
    private static readonly string[] Countries = { "India", "Norway", "Peru", "Germany", "Japan", "Canada", "Portugal", "Vietnam", "Ghana", "Australia" };
    private static readonly string[] Statuses = { "active", "backordered", "discontinued" };
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static List<RepetitiveRow> Repetitive(int rows)
    {
        var rnd = new Random(MatrixCase.Seed);
        var brands = Enumerable.Range(0, 40).Select(i => char.ToUpperInvariant(Words[i % 26][0]) + Words[i % 26][1..] + (i < 26 ? " Ltd" : " GmbH")).ToArray();
        return Build(rows, i => new RepetitiveRow
        {
            Id = 1000 + i,
            Category = Categories[rnd.Next(Categories.Length)],
            Brand = brands[rnd.Next(brands.Length)],
            Country = Countries[rnd.Next(Countries.Length)],
            Status = Statuses[rnd.Next(100) switch { < 85 => 0, < 95 => 1, _ => 2 }],
            Price = rnd.Next(99, 200_000) / 100m,
            Quantity = rnd.Next(0, 500),
        });
    }

    public static List<UniqueRow> Unique(int rows)
    {
        var rnd = new Random(MatrixCase.Seed);
        string Word() => Words[rnd.Next(Words.Length)];
        return Build(rows, i =>
        {
            var first = Word();
            var last = Word();
            var tag = rnd.Next(0x1000000).ToString("x6");
            return new UniqueRow
            {
                Id = 1000 + i,
                Name = $"{first} {last} {tag}",
                Email = $"{first}.{last}.{tag}@example.com",
                Reference = rnd.NextInt64().ToString("x16"),
                Note = string.Join(' ', Enumerable.Range(0, rnd.Next(4, 14)).Select(_ => Word())),
            };
        });
    }

    public static List<NumericRow> Numeric(int rows)
    {
        var rnd = new Random(MatrixCase.Seed);
        var at = Start;
        return Build(rows, i =>
        {
            at = at.AddMilliseconds(rnd.Next(1, 60_000));
            return new NumericRow
            {
                Id = 1000 + i,
                At = at,
                Count = rnd.Next(-1000, 1000),
                Stock = (uint)rnd.Next(0, 5000),
                Amount = rnd.Next(-1_000_000, 1_000_000) / 100m,
                Temperature = Math.Round(rnd.NextDouble() * 60 - 20, 2),
                Pressure = Math.Round(950 + rnd.NextDouble() * 100, 3),
                Active = rnd.Next(100) < 80,
            };
        });
    }

    public static List<NullsRow> Nulls(int rows)
    {
        var rnd = new Random(MatrixCase.Seed);
        bool Has() => rnd.Next(100) < 30;
        return Build(rows, i => new NullsRow
        {
            Id = 1000 + i,
            Nickname = Has() ? Words[rnd.Next(Words.Length)] + rnd.Next(1000) : null,
            City = Has() ? Countries[rnd.Next(Countries.Length)] : null,
            Score = Has() ? rnd.Next(0, 1000) : null,
            Discount = Has() ? rnd.Next(0, 5000) / 100m : null,
            LastSeen = Has() ? Start.AddMilliseconds(rnd.NextInt64(0, 20_000_000_000)) : null,
            Verified = Has() ? rnd.Next(2) == 0 : null,
            Rating = Has() ? Math.Round(rnd.NextDouble() * 5, 1) : null,
        });
    }

    private static List<T> Build<T>(int rows, Func<int, T> make)
    {
        var list = new List<T>(rows);
        for (var i = 0; i < rows; i++)
        {
            list.Add(make(i));
        }

        return list;
    }
}
