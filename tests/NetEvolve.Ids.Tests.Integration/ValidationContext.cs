namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

/// <summary>An identity key and columns whose IDs have a <c>Validate</c> method.</summary>
internal sealed class ValidationContext(DbContextOptions<ValidationContext> options) : DbContext(options)
{
    public DbSet<ValidationRow> ValidatedRows => Set<ValidationRow>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        _ = configurationBuilder.ConfigureNetEvolveIdsTestsIntegrationIds();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        _ = modelBuilder.Entity<ValidationRow>().Property(r => r.Id).ValueGeneratedOnAdd();
    }
}
