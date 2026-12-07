namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Runs <c>ChangeTracker.DetectChanges()</c> over 1000 tracked entities that have one property of the type under test.
/// Each side has its own context, so each tracks only its own entities.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class EfCoreChangeDetectionBenchmarks : IDisposable
#pragma warning restore CA1515
{
    private const int Rows = 1000;

    private readonly ChangeDetectionContext<string> _rawString = new();
    private readonly ChangeDetectionContext<StringId> _stringId = new();
    private readonly ChangeDetectionContext<int> _rawInt = new();
    private readonly ChangeDetectionContext<IntId> _intId = new();

    /// <summary>Creates the databases and tracks the entities.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _rawString.SeedAndTrack(Rows, i => "name" + i);
        _stringId.SeedAndTrack(Rows, i => new StringId("name" + i));
        _rawInt.SeedAndTrack(Rows, i => i);
        _intId.SeedAndTrack(Rows, i => new IntId(i));
    }

    /// <summary>Releases the databases.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the databases.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _rawString.Dispose();
            _stringId.Dispose();
            _rawInt.Dispose();
            _intId.Dispose();
        }
    }

    /// <summary>Measures DetectChanges with a raw string property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public void StringRaw() => _rawString.ChangeTracker.DetectChanges();

    /// <summary>Measures DetectChanges with a StringId property.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public void StringId() => _stringId.ChangeTracker.DetectChanges();

    /// <summary>Measures DetectChanges with a raw int property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public void IntRaw() => _rawInt.ChangeTracker.DetectChanges();

    /// <summary>Measures DetectChanges with an IntId property.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public void IntId() => _intId.ChangeTracker.DetectChanges();
}
