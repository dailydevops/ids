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
    private readonly string _stringKey = StringKey(Probe);
    private readonly ByteAether.Ulid.Ulid _ulidKey = ToUlid(Probe);
    private readonly StringId _stringIdKey = new(StringKey(Probe));
    private readonly UlidId _ulidIdKey = new(ToUlid(Probe));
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
            _ = _context.RawStrings.Add(new Entity<string> { Id = StringKey(i) });
            _ = _context.StringIds.Add(new Entity<StringId> { Id = new StringId(StringKey(i)) });
            _ = _context.RawUlids.Add(new Entity<ByteAether.Ulid.Ulid> { Id = ToUlid(i) });
            _ = _context.UlidIds.Add(new Entity<UlidId> { Id = new UlidId(ToUlid(i)) });
        }

        _ = _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    /// <summary>Releases the database after the last iteration, so the connection is not held until the process ends.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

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

    /// <summary>Measures EfCore with the raw string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public bool StringRaw() => _context!.RawStrings.AsNoTracking().Single(e => e.Id == _stringKey) is not null;

    /// <summary>Measures EfCore with the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringId() => _context!.StringIds.AsNoTracking().Single(e => e.Id == _stringIdKey) is not null;

    /// <summary>Measures EfCore with the raw Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public bool UlidRaw() => _context!.RawUlids.AsNoTracking().Single(e => e.Id == _ulidKey) is not null;

    /// <summary>Measures EfCore with the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public bool UlidId() => _context!.UlidIds.AsNoTracking().Single(e => e.Id == _ulidIdKey) is not null;

    private static string StringKey(int value) => $"order-2024-{value:D7}-eu-west-1";

    private static ByteAether.Ulid.Ulid ToUlid(int value)
    {
        var bytes = new byte[16];
        _ = BitConverter.TryWriteBytes(bytes.AsSpan(12), value);
        return ByteAether.Ulid.Ulid.New(bytes);
    }

    private static Guid ToGuid(int value) => new(value, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);
}
