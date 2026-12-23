using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Options;

namespace Acanthus.Ccf.SampleApi.Locations;

/// <summary>
/// Applies the EF Core migrations and, when the <c>location</c> table is empty, downloads UN/LOCODE and bulk-inserts it.
/// Runs as a hosted service, which starts before Kestrel, so the first request already sees the data.
/// </summary>
internal sealed class LocationSeeder : IHostedService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly LocationsOptions _options;
    private readonly ILogger<LocationSeeder> _logger;

    public LocationSeeder(IServiceScopeFactory scopes, IOptions<LocationsOptions> options, ILogger<LocationSeeder> logger)
    {
        _scopes = scopes;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LocationsDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        var existing = await db.Locations.LongCountAsync(cancellationToken);
        if (existing > 0)
        {
            _logger.LogInformation("Table location already holds {Rows} rows; not seeding.", existing);
            return;
        }

        var clock = Stopwatch.StartNew();
        _logger.LogInformation("Downloading UN/LOCODE from {Url}", _options.SourceBaseUrl);
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        var rows = await UnLocodeSource.LoadAsync(http, _options.SourceBaseUrl, cancellationToken);
        _logger.LogInformation("Parsed {Rows} rows in {Ms} ms; inserting", rows.Count, clock.ElapsedMilliseconds);

        await BulkInsertAsync(db, rows, cancellationToken);
        _logger.LogInformation("Seeded {Rows} rows into table location in {Ms} ms", rows.Count, clock.ElapsedMilliseconds);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// SqlBulkCopy in a single transaction: far faster than EF change tracking for 100k+ rows. Column names come from the
    /// EF model, so the copy always matches the migration.
    /// </summary>
    private static async Task BulkInsertAsync(LocationsDbContext db, List<Location> rows, CancellationToken cancellationToken)
    {
        var entity = db.Model.FindEntityType(typeof(Location))!;
        var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        var properties = entity.GetProperties().Where(p => p.ValueGenerated == Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never).ToList();

        using var data = new DataTable();
        foreach (var p in properties)
        {
            data.Columns.Add(p.GetColumnName(table)!, Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType);
        }

        var values = new object?[properties.Count];
        foreach (var row in rows)
        {
            for (var i = 0; i < properties.Count; i++)
            {
                values[i] = properties[i].PropertyInfo!.GetValue(row) ?? DBNull.Value;
            }

            data.Rows.Add(values);
        }

        var connection = (SqlConnection)db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        using (var copy = new SqlBulkCopy(connection, SqlBulkCopyOptions.TableLock, transaction))
        {
            copy.DestinationTableName = entity.GetSchema() is { } schema ? $"[{schema}].[{table.Name}]" : $"[{table.Name}]";
            copy.BatchSize = 10_000;
            copy.BulkCopyTimeout = 600;
            foreach (DataColumn c in data.Columns)
            {
                copy.ColumnMappings.Add(c.ColumnName, c.ColumnName);
            }

            await copy.WriteToServerAsync(data, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
