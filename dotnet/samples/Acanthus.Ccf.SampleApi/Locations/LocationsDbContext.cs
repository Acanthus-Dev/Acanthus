using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Acanthus.Ccf.SampleApi.Locations;

/// <summary>The SQL Server database behind <c>GET /locations</c>.</summary>
public sealed class LocationsDbContext : DbContext
{
    /// <summary>Creates the context.</summary>
    public LocationsDbContext(DbContextOptions<LocationsDbContext> options)
        : base(options)
    {
    }

    /// <summary>The <c>location</c> table.</summary>
    public DbSet<Location> Locations => Set<Location>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<Location>();
        e.ToTable("location");
        e.HasKey(l => l.Id);
        e.Property(l => l.Id).UseIdentityColumn();
        e.Property(l => l.Locode).HasMaxLength(5).IsUnicode(false).IsFixedLength();
        e.Property(l => l.CountryCode).HasMaxLength(2).IsUnicode(false).IsFixedLength();
        e.Property(l => l.CountryName).HasMaxLength(64);
        e.Property(l => l.Name).HasMaxLength(100);
        e.Property(l => l.NameAscii).HasMaxLength(100);
        e.Property(l => l.SubdivisionCode).HasMaxLength(3).IsUnicode(false);
        e.Property(l => l.SubdivisionName).HasMaxLength(100);
        e.Property(l => l.SubdivisionType).HasMaxLength(64);
        e.Property(l => l.Status).HasMaxLength(2).IsUnicode(false);
        e.Property(l => l.FunctionCode).HasMaxLength(8).IsUnicode(false).IsFixedLength();
        e.Property(l => l.Iata).HasMaxLength(3).IsUnicode(false);
        e.Property(l => l.Latitude).HasPrecision(8, 5);
        e.Property(l => l.Longitude).HasPrecision(8, 5);
        e.Property(l => l.Remarks).HasMaxLength(100);
        // SQL Server returns DateTimeKind.Unspecified; the values are UTC, so JSON writes them with a Z.
        e.Property(l => l.LastUpdated).HasColumnType("date").HasConversion(new ValueConverter<DateTime?, DateTime?>(
            v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v));
        e.HasIndex(l => l.Locode);
        e.HasIndex(l => l.CountryCode);

        foreach (var p in e.Metadata.GetProperties())
        {
            p.SetColumnName(SnakeCase(p.Name));
        }
    }

    /// <summary><c>CountryCode</c> becomes <c>country_code</c>.</summary>
    internal static string SnakeCase(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0)
            {
                sb.Append('_');
            }

            sb.Append(char.ToLowerInvariant(name[i]));
        }

        return sb.ToString();
    }
}

/// <summary>Lets <c>dotnet ef</c> build the context without starting the app (the feature is off by default).</summary>
internal sealed class LocationsDbContextFactory : IDesignTimeDbContextFactory<LocationsDbContext>
{
    public LocationsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LocationsDbContext>().UseSqlServer(LocationsOptions.DefaultConnectionString).Options);
}
