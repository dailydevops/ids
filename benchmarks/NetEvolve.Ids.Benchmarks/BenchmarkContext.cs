namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

internal sealed class BenchmarkContext(SqliteConnection connection) : DbContext
{
    public DbSet<Entity<int>> RawInts => Set<Entity<int>>();
    public DbSet<Entity<IntId>> IntIds => Set<Entity<IntId>>();
    public DbSet<Entity<long>> RawLongs => Set<Entity<long>>();
    public DbSet<Entity<LongId>> LongIds => Set<Entity<LongId>>();
    public DbSet<Entity<Guid>> RawGuids => Set<Entity<Guid>>();
    public DbSet<Entity<GuidId>> GuidIds => Set<Entity<GuidId>>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite(connection);

    // The generated convention registers the converter of every ID of this assembly.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureNetEvolveIdsBenchmarksIds();
}
