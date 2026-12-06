namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>Queries one row by key on an in-memory SQLite database, once keyed by the raw value and once by the ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class EfCoreBenchmarks : IDisposable
{
    private const int Rows = 100;
    private const int Probe = 50;

    // Fields, not constants: both sides must send the key as a parameter, never as a SQL literal.
    private readonly int _intKey = Probe;
    private readonly long _longKey = Probe;

    private readonly Guid _guidKey = ToGuid(Probe);
    private SqliteConnection? _connection;
    private BenchmarkContext? _context;

    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _context = new BenchmarkContext(_connection);
        _ = _context.Database.EnsureCreated();
        for (var i = 0; i < Rows; i++)
        {
            _ = _context.RawInts.Add(new Entity<int> { Id = i });
            _ = _context.IntIds.Add(new Entity<IntId> { Id = new IntId(i) });
            _ = _context.RawLongs.Add(new Entity<long> { Id = i });
            _ = _context.LongIds.Add(new Entity<LongId> { Id = new LongId(i) });
            _ = _context.RawGuids.Add(new Entity<Guid> { Id = ToGuid(i) });
            _ = _context.GuidIds.Add(new Entity<GuidId> { Id = new GuidId(ToGuid(i)) });
        }

        _ = _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        _context?.Dispose();
        _connection?.Dispose();
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public Entity<int> IntRaw() => _context!.RawInts.AsNoTracking().Single(e => e.Id == _intKey);

    [Benchmark, BenchmarkCategory("Int")]
    public Entity<IntId> IntId() => _context!.IntIds.AsNoTracking().Single(e => e.Id == new IntId(_intKey));

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public Entity<long> LongRaw() => _context!.RawLongs.AsNoTracking().Single(e => e.Id == _longKey);

    [Benchmark, BenchmarkCategory("Long")]
    public Entity<LongId> LongId() => _context!.LongIds.AsNoTracking().Single(e => e.Id == new LongId(_longKey));

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public Entity<Guid> GuidRaw() => _context!.RawGuids.AsNoTracking().Single(e => e.Id == _guidKey);

    [Benchmark, BenchmarkCategory("Guid")]
    public Entity<GuidId> GuidId() => _context!.GuidIds.AsNoTracking().Single(e => e.Id == new GuidId(_guidKey));

    private static Guid ToGuid(int value) => new(value, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);
}
