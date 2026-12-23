namespace Acanthus.Ccf.SampleApi.Locations;

/// <summary>
/// One UN/LOCODE entry (table <c>location</c>): a port, airport, rail or road terminal, or another place used in trade and
/// transport. The same class is the EF Core entity and the response type, so the CCF schema follows the table.
/// </summary>
public sealed class Location
{
    /// <summary>Identity key. Rows are inserted in code order, so ids are consecutive and delta-code to one byte.</summary>
    [CcfDelta]
    public long Id { get; set; }

    /// <summary>The five-character UN/LOCODE, country code then location code (<c>SGSIN</c>). Not unique in the source.</summary>
    public string Locode { get; set; } = "";

    /// <summary>ISO 3166-1 alpha-2 country code.</summary>
    public string CountryCode { get; set; } = "";

    /// <summary>Country name as UN/LOCODE spells it.</summary>
    public string CountryName { get; set; } = "";

    /// <summary>Place name, with diacritics.</summary>
    public string Name { get; set; } = "";

    /// <summary>Place name without diacritics.</summary>
    public string NameAscii { get; set; } = "";

    /// <summary>ISO 3166-2 subdivision code (without the country prefix), when given.</summary>
    public string? SubdivisionCode { get; set; }

    /// <summary>Subdivision name, when the code is known.</summary>
    public string? SubdivisionName { get; set; }

    /// <summary>Subdivision type (<c>Province</c>, <c>State</c>, ...), when the code is known.</summary>
    public string? SubdivisionType { get; set; }

    /// <summary>UN/LOCODE status code (<c>AA</c>, <c>AI</c>, <c>RL</c>, ...), when given.</summary>
    public string? Status { get; set; }

    /// <summary>The raw eight-character function classifier (<c>1-3-----</c>).</summary>
    public string FunctionCode { get; set; } = "";

    /// <summary>Function 1: port (sea, river or lake).</summary>
    public bool IsPort { get; set; }

    /// <summary>Function 2: rail terminal.</summary>
    public bool IsRailTerminal { get; set; }

    /// <summary>Function 3: road terminal.</summary>
    public bool IsRoadTerminal { get; set; }

    /// <summary>Function 4: airport.</summary>
    public bool IsAirport { get; set; }

    /// <summary>Function 5: postal exchange office.</summary>
    public bool IsPostalExchange { get; set; }

    /// <summary>Function 6: multimodal functions (inland clearance depots and the like).</summary>
    public bool IsMultimodal { get; set; }

    /// <summary>Function 7: fixed transport (pipelines, power lines).</summary>
    public bool IsFixedTransport { get; set; }

    /// <summary>Function B: border crossing.</summary>
    public bool IsBorderCrossing { get; set; }

    /// <summary>IATA code, when it differs from the location code.</summary>
    public string? Iata { get; set; }

    /// <summary>Latitude in decimal degrees (north positive), from degrees and minutes, rounded to 5 decimals.</summary>
    [CcfDecimal(5)]
    public decimal? Latitude { get; set; }

    /// <summary>Longitude in decimal degrees (east positive), from degrees and minutes, rounded to 5 decimals.</summary>
    [CcfDecimal(5)]
    public decimal? Longitude { get; set; }

    /// <summary>Free-text remarks.</summary>
    public string? Remarks { get; set; }

    /// <summary>First day (UTC) of the month the entry was last updated or reviewed.</summary>
    public DateTime? LastUpdated { get; set; }
}
