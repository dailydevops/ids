namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Compares Equality for the raw type and the generated ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class EqualityBenchmarks
#pragma warning restore CA1515
{
    private readonly int _intA = 42;
    private readonly int _intB = 42;
    private readonly long _longA = 42L;
    private readonly long _longB = 42L;
    private readonly Guid _guidA = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");
    private readonly Guid _guidB = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    /// <summary>Measures Equality with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public bool IntRaw() => _intA == _intB;

    /// <summary>Measures Equality with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntId() => new IntId(_intA) == new IntId(_intB);

    /// <summary>Measures Equality with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public bool LongRaw() => _longA == _longB;

    /// <summary>Measures Equality with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public bool LongId() => new LongId(_longA) == new LongId(_longB);

    /// <summary>Measures Equality with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public bool GuidRaw() => _guidA == _guidB;

    /// <summary>Measures Equality with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidId() => new GuidId(_guidA) == new GuidId(_guidB);
}
