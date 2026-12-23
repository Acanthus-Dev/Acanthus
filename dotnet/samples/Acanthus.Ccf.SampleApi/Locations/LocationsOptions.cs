namespace Acanthus.Ccf.SampleApi.Locations;

/// <summary>
/// Configuration section <c>Locations</c>. The feature is off by default so the sample (and every test and CI job that
/// starts it) runs without SQL Server; turn it on with <c>--Locations:Enabled=true</c>.
/// </summary>
public sealed class LocationsOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Locations";

    /// <summary>The name under <c>ConnectionStrings</c>.</summary>
    public const string ConnectionStringName = "Locations";

    /// <summary>Local default instance with Windows authentication; used when no connection string is configured.</summary>
    public const string DefaultConnectionString =
        "Server=localhost;Database=AcanthusSample;Integrated Security=True;TrustServerCertificate=True";

    /// <summary>Maps <c>GET /locations</c>, migrates the database and seeds it on first start.</summary>
    public bool Enabled { get; set; }

    /// <summary>Where the UN/LOCODE CSV files are downloaded from (pinned to one commit, so every seed gets the same data).</summary>
    public string SourceBaseUrl { get; set; } =
        "https://raw.githubusercontent.com/datasets/un-locode/0fb7229b64476966c67cb4b90f000d554154591c/data";
}
