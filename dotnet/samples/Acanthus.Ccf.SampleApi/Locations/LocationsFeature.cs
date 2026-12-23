using Acanthus.Ccf.AspNetCore;
using Microsoft.EntityFrameworkCore;

namespace Acanthus.Ccf.SampleApi.Locations;

/// <summary>
/// The UN/LOCODE scenario: about 116,000 rows from SQL Server returned by one call, as JSON or CCF. Off unless
/// <c>Locations:Enabled</c> is true, in which case nothing else in the sample changes.
/// </summary>
public static class LocationsFeature
{
    /// <summary>Whether the feature is on in this configuration.</summary>
    public static bool IsEnabled(IConfiguration configuration) =>
        configuration.GetValue<bool>($"{LocationsOptions.SectionName}:{nameof(LocationsOptions.Enabled)}");

    /// <summary>Registers the database context and the seeder.</summary>
    public static void AddLocations(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(LocationsOptions.ConnectionStringName)
            ?? LocationsOptions.DefaultConnectionString;
        builder.Services.Configure<LocationsOptions>(builder.Configuration.GetSection(LocationsOptions.SectionName));
        builder.Services.AddDbContext<LocationsDbContext>(o => o.UseSqlServer(connectionString, sql => sql.CommandTimeout(120)));
        builder.Services.AddHostedService<LocationSeeder>();
    }

    /// <summary>Registers the schema and maps <c>GET /locations</c>.</summary>
    public static void MapLocations(this WebApplication app)
    {
        app.Services.GetRequiredService<ISchemaRegistry>().Register<List<Location>>();

        // Every row in one response. It has more rows than the CCF default limit of 100,000, so the sample raises
        // Ccf:Limits:MaxRows in appsettings.json; with the default limit the response falls back to JSON.
        app.MapGet("/locations", async (LocationsDbContext db, CancellationToken cancellationToken) =>
                CcfResults.Ok(await db.Locations.AsNoTracking().OrderBy(l => l.Id).ToListAsync(cancellationToken)))
            .WithTags("Locations")
            .WithSummary("Every UN/LOCODE location (about 116,000 rows) from SQL Server in one call (CCF-capable).")
            .Produces<List<Location>>();
    }
}
