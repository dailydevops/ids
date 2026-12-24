namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

internal sealed class ComparisonHookContext(SqliteConnection connection) : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite(connection);

    // As in ComparisonContext: the generated convention for NetEvolve.Ids, one converter per property for Vogen.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureNetEvolveIdsBenchmarksIds();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<Entity<int>>().ToTable("RawInt");
        _ = modelBuilder.Entity<Entity<CheckedIntId>>().ToTable("IdsInt");
        _ = modelBuilder
            .Entity<Entity<VogenCheckedIntId>>()
            .ToTable("VogenInt")
            .Property(e => e.Id)
            .HasConversion(new VogenCheckedIntId.EfCoreValueConverter());
        _ = modelBuilder.Entity<Entity<Guid>>().ToTable("RawGuid");
        _ = modelBuilder.Entity<Entity<CheckedGuidId>>().ToTable("IdsGuid");
        _ = modelBuilder
            .Entity<Entity<VogenCheckedGuidId>>()
            .ToTable("VogenGuid")
            .Property(e => e.Id)
            .HasConversion(new VogenCheckedGuidId.EfCoreValueConverter());
        _ = modelBuilder.Entity<Entity<string>>().ToTable("RawString");
        _ = modelBuilder.Entity<Entity<CheckedStringId>>().ToTable("IdsString");
        _ = modelBuilder
            .Entity<Entity<VogenCheckedStringId>>()
            .ToTable("VogenString")
            .Property(e => e.Id)
            .HasConversion(new VogenCheckedStringId.EfCoreValueConverter());
    }
}
