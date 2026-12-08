namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

internal sealed class SharedMappingContext(DbContextOptions<SharedMappingContext> options) : DbContext(options)
{
    public DbSet<SharedMappingRow> Rows => Set<SharedMappingRow>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }
}
