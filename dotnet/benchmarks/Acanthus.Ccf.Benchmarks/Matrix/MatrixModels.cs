using System.Text.Json.Serialization;
using MessagePack;

namespace Acanthus.Ccf.Benchmarks.Matrix;

// Records, so a round trip can be checked with value equality.

/// <summary>Repetitive strings: four low-cardinality string columns, an id, a price and a quantity.</summary>
[MessagePackObject]
public sealed record RepetitiveRow
{
    [Key(0), CcfDelta] public long Id { get; set; }
    [Key(1)] public string Category { get; set; } = "";
    [Key(2)] public string Brand { get; set; } = "";
    [Key(3)] public string Country { get; set; } = "";
    [Key(4)] public string Status { get; set; } = "";
    [Key(5), CcfDecimal(2, Unsigned = true)] public decimal Price { get; set; }
    [Key(6)] public int Quantity { get; set; }
}

/// <summary>Mostly unique strings: dictionary mode cannot help.</summary>
[MessagePackObject]
public sealed record UniqueRow
{
    [Key(0), CcfDelta] public long Id { get; set; }
    [Key(1)] public string Name { get; set; } = "";
    [Key(2)] public string Email { get; set; } = "";
    [Key(3)] public string Reference { get; set; } = "";
    [Key(4)] public string Note { get; set; } = "";
}

/// <summary>Mostly numeric: integers, a decimal, two rounded doubles, a timestamp and a flag.</summary>
[MessagePackObject]
public sealed record NumericRow
{
    [Key(0), CcfDelta] public long Id { get; set; }
    [Key(1), CcfDelta] public DateTime At { get; set; }
    [Key(2)] public int Count { get; set; }
    [Key(3)] public uint Stock { get; set; }
    [Key(4), CcfDecimal(2)] public decimal Amount { get; set; }
    [Key(5)] public double Temperature { get; set; }
    [Key(6)] public double Pressure { get; set; }
    [Key(7)] public bool Active { get; set; }
}

/// <summary>Many nulls: every column but the id is null in about 70 % of the rows.</summary>
[MessagePackObject]
public sealed record NullsRow
{
    [Key(0), CcfDelta] public long Id { get; set; }
    [Key(1)] public string? Nickname { get; set; }
    [Key(2)] public string? City { get; set; }
    [Key(3)] public int? Score { get; set; }
    [Key(4), CcfDecimal(2)] public decimal? Discount { get; set; }
    [Key(5)] public DateTime? LastSeen { get; set; }
    [Key(6)] public bool? Verified { get; set; }
    [Key(7)] public double? Rating { get; set; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(List<RepetitiveRow>))]
[JsonSerializable(typeof(List<UniqueRow>))]
[JsonSerializable(typeof(List<NumericRow>))]
[JsonSerializable(typeof(List<NullsRow>))]
public partial class MatrixJsonContext : JsonSerializerContext
{
}
