namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Queries one row by key on an in-memory SQLite database, once keyed by the raw value and once by the ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class EfCoreBenchmarks : IDisposable
#pragma warning restore CA1515
{
    private const int Rows = 100;
    private const int Probe = 50;

    // Fields, not constants: both sides must send the key as a parameter, never as a SQL literal.
    private readonly int _intKey = Probe;
    private readonly long _longKey = Probe;

    private readonly Guid _guidKey = ToGuid(Probe);

    // The IDs are built once, like the raw keys: `new IntId(...)` inside the predicate makes EF Core evaluate
    // a constructor call per query, which is a cost of the query shape and not of the ID.
    private readonly IntId _intIdKey = new(Probe);
    private readonly LongId _longIdKey = new(Probe);
    private readonly GuidId _guidIdKey = new(ToGuid(Probe));
    private SqliteConnection? _connection;
    private BenchmarkContext? _context;

    /// <summary>Creates the database and seeds it.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _context = new BenchmarkContext(_connection);
        _ = _context.Database.EnsureCreated();
        // From 1: a default key counts as unset and would be generated.
        for (var i = 1; i <= Rows; i++)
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

    /// <summary>Releases the database.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the database.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _context?.Dispose();
            _connection?.Dispose();
        }
    }

    /// <summary>Measures EfCore with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public bool IntRaw() => _context!.RawInts.AsNoTracking().Single(e => e.Id == _intKey) is not null;

    /// <summary>Measures EfCore with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntId() => _context!.IntIds.AsNoTracking().Single(e => e.Id == _intIdKey) is not null;

    /// <summary>Measures EfCore with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public bool LongRaw() => _context!.RawLongs.AsNoTracking().Single(e => e.Id == _longKey) is not null;

    /// <summary>Measures EfCore with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public bool LongId() => _context!.LongIds.AsNoTracking().Single(e => e.Id == _longIdKey) is not null;

    /// <summary>Measures EfCore with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public bool GuidRaw() => _context!.RawGuids.AsNoTracking().Single(e => e.Id == _guidKey) is not null;

    /// <summary>Measures EfCore with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidId() => _context!.GuidIds.AsNoTracking().Single(e => e.Id == _guidIdKey) is not null;

    private static Guid ToGuid(int value) => new(value, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);
}
