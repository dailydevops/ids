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
    public DbSet<Entity<string>> RawStrings => Set<Entity<string>>();
    public DbSet<Entity<StringId>> StringIds => Set<Entity<StringId>>();
    public DbSet<Entity<ByteAether.Ulid.Ulid>> RawUlids => Set<Entity<ByteAether.Ulid.Ulid>>();
    public DbSet<Entity<UlidId>> UlidIds => Set<Entity<UlidId>>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite(connection);

    // The generated convention registers the converter of every ID of this assembly.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureNetEvolveIdsBenchmarksIds();

    // A raw Ulid has no provider mapping: it gets the same 16 bytes the generated converter of UlidId writes.
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        _ = modelBuilder
            .Entity<Entity<ByteAether.Ulid.Ulid>>()
            .Property(e => e.Id)
            .HasConversion(id => id.ToByteArray(), bytes => ByteAether.Ulid.Ulid.New(bytes));
}
