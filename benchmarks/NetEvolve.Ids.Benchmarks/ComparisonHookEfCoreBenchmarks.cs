namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Queries one row by key on an in-memory SQLite database, like <see cref="ComparisonEfCoreBenchmarks"/>, for IDs that
/// normalize and validate their value. The raw row is a plain query: it does not check the value it reads.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonHookEfCoreBenchmarks : IDisposable
#pragma warning restore CA1515
{
    private const int Rows = 100;
    private const int Probe = 50;

    private SqliteConnection? _connection;
    private ComparisonHookContext? _context;
    private readonly int _intRawKey = Probe;
    private readonly CheckedIntId _intIdsKey = new(Probe);
    private readonly VogenCheckedIntId _intVogenKey = VogenCheckedIntId.From(Probe);
    private readonly Guid _guidRawKey = ComparisonValues.GuidValue(Probe);
    private readonly CheckedGuidId _guidIdsKey = new(ComparisonValues.GuidValue(Probe));
    private readonly VogenCheckedGuidId _guidVogenKey = VogenCheckedGuidId.From(ComparisonValues.GuidValue(Probe));
    private readonly string _stringRawKey = ComparisonValues.StringValue(Probe);
    private readonly CheckedStringId _stringIdsKey = new(ComparisonValues.StringValue(Probe));
    private readonly VogenCheckedStringId _stringVogenKey = VogenCheckedStringId.From(
        ComparisonValues.StringValue(Probe)
    );

    /// <summary>Creates the database and seeds it.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _context = new ComparisonHookContext(_connection);
        _ = _context.Database.EnsureCreated();
        for (var i = 1; i <= Rows; i++)
        {
            _ = _context.Add(new Entity<int> { Id = i });
            _ = _context.Add(new Entity<CheckedIntId> { Id = new(i) });
            _ = _context.Add(new Entity<VogenCheckedIntId> { Id = VogenCheckedIntId.From(i) });
            _ = _context.Add(new Entity<Guid> { Id = ComparisonValues.GuidValue(i) });
            _ = _context.Add(new Entity<CheckedGuidId> { Id = new(ComparisonValues.GuidValue(i)) });
            _ = _context.Add(
                new Entity<VogenCheckedGuidId> { Id = VogenCheckedGuidId.From(ComparisonValues.GuidValue(i)) }
            );
            _ = _context.Add(new Entity<string> { Id = ComparisonValues.StringValue(i) });
            _ = _context.Add(new Entity<CheckedStringId> { Id = new(ComparisonValues.StringValue(i)) });
            _ = _context.Add(
                new Entity<VogenCheckedStringId> { Id = VogenCheckedStringId.From(ComparisonValues.StringValue(i)) }
            );
        }

        _ = _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    /// <summary>Releases the database after the last iteration.</summary>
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

    /// <summary>Queries by key: the raw value of type <see cref="int"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public bool IntRaw() => _context!.Set<Entity<int>>().AsNoTracking().Single(e => e.Id == _intRawKey) is not null;

    /// <summary>Queries by key: the NetEvolve.Ids ID of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntIds() =>
        _context!.Set<Entity<CheckedIntId>>().AsNoTracking().Single(e => e.Id == _intIdsKey) is not null;

    /// <summary>Queries by key: the Vogen value object of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntVogen() =>
        _context!.Set<Entity<VogenCheckedIntId>>().AsNoTracking().Single(e => e.Id == _intVogenKey) is not null;

    /// <summary>Queries by key: the raw value of type <see cref="Guid"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public bool GuidRaw() => _context!.Set<Entity<Guid>>().AsNoTracking().Single(e => e.Id == _guidRawKey) is not null;

    /// <summary>Queries by key: the NetEvolve.Ids ID of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidIds() =>
        _context!.Set<Entity<CheckedGuidId>>().AsNoTracking().Single(e => e.Id == _guidIdsKey) is not null;

    /// <summary>Queries by key: the Vogen value object of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidVogen() =>
        _context!.Set<Entity<VogenCheckedGuidId>>().AsNoTracking().Single(e => e.Id == _guidVogenKey) is not null;

    /// <summary>Queries by key: the raw value of type <see cref="string"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public bool StringRaw() =>
        _context!.Set<Entity<string>>().AsNoTracking().Single(e => e.Id == _stringRawKey) is not null;

    /// <summary>Queries by key: the NetEvolve.Ids ID of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringIds() =>
        _context!.Set<Entity<CheckedStringId>>().AsNoTracking().Single(e => e.Id == _stringIdsKey) is not null;

    /// <summary>Queries by key: the Vogen value object of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringVogen() =>
        _context!.Set<Entity<VogenCheckedStringId>>().AsNoTracking().Single(e => e.Id == _stringVogenKey) is not null;
}
