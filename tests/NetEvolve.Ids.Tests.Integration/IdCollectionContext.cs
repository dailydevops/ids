namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

internal sealed class IdCollectionContext(DbContextOptions<IdCollectionContext> options) : DbContext(options)
{
    public DbSet<IdCollectionBasket> Baskets => Set<IdCollectionBasket>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }
}
