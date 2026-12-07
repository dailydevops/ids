namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>An in-memory SQLite context that tracks <c>rows</c> entities of <see cref="Named{TValue}"/> after <see cref="SeedAndTrack"/>.</summary>
internal sealed class ChangeDetectionContext<TValue> : DbContext
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public ChangeDetectionContext() => _connection.Open();

    public DbSet<Named<TValue>> Items => Set<Named<TValue>>();

    public void SeedAndTrack(int rows, Func<int, TValue> value)
    {
        _ = Database.EnsureCreated();
        for (var i = 1; i <= rows; i++)
        {
            _ = Items.Add(new Named<TValue> { Id = i, Value = value(i) });
        }

        _ = SaveChanges();
    }

    public override void Dispose()
    {
        base.Dispose();
        _connection.Dispose();
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite(_connection);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureNetEvolveIdsBenchmarksIds();
}
