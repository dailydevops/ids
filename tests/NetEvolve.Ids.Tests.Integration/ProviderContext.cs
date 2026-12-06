namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

public sealed class ProviderContext(DbContextOptions<ProviderContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        Map<ProviderStringId>(modelBuilder);
        Map<ProviderIntId>(modelBuilder);
        Map<ProviderLongId>(modelBuilder);
        Map<ProviderGuidId>(modelBuilder);
        Map<ProviderUlidId>(modelBuilder);
    }

    private static void Map<TId>(ModelBuilder modelBuilder)
    {
        var name = typeof(TId).Name;
        _ = modelBuilder.Entity<Parent<TId>>(e =>
        {
            _ = e.ToTable("Parent" + name);
            _ = e.HasKey(p => p.Id);
            _ = e.Property(p => p.Id).ValueGeneratedNever();
        });
        _ = modelBuilder.Entity<Child<TId>>(e =>
        {
            _ = e.ToTable("Child" + name);
            _ = e.HasKey(c => c.Id);
            _ = e.Property(c => c.Id).ValueGeneratedNever();
            _ = e.HasOne(c => c.Parent).WithMany().HasForeignKey(c => c.ParentId);
        });
    }
}
