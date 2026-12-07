namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// Maps the IDs of the domain project, which has no reference to Entity Framework Core. The convention comes from the request
/// <c>[assembly: IdSupportEntityFramework&lt;T&gt;]</c> in this project.
/// </summary>
internal sealed class ForeignIdContext(DbContextOptions<ForeignIdContext> options) : DbContext(options)
{
    public DbSet<ForeignIdRow> Rows => Set<ForeignIdRow>();

    public DbSet<ForeignRawRow> RawRows => Set<ForeignRawRow>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        _ = modelBuilder.Entity<ForeignIdRow>().Property(r => r.Id).ValueGeneratedNever();
        _ = modelBuilder.Entity<ForeignRawRow>().Property(r => r.Id).ValueGeneratedNever();
    }
}
