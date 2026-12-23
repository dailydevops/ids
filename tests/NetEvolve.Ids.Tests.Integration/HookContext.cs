namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

/// <summary>An identity key and columns whose IDs have a <c>NormalizeInput</c> method.</summary>
internal sealed class HookContext(DbContextOptions<HookContext> options) : DbContext(options)
{
    public DbSet<HookRow> Rows => Set<HookRow>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        _ = modelBuilder.Entity<HookRow>().Property(r => r.Id).ValueGeneratedOnAdd();
    }
}
