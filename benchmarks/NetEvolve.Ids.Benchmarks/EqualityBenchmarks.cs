namespace NetEvolve.Ids.Benchmarks;

[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class EqualityBenchmarks
{
    private readonly int _intA = 42;
    private readonly int _intB = 42;
    private readonly long _longA = 42L;
    private readonly long _longB = 42L;
    private readonly Guid _guidA = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");
    private readonly Guid _guidB = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public bool IntRaw() => _intA == _intB;

    [Benchmark, BenchmarkCategory("Int")]
    public bool IntId() => new IntId(_intA) == new IntId(_intB);

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public bool LongRaw() => _longA == _longB;

    [Benchmark, BenchmarkCategory("Long")]
    public bool LongId() => new LongId(_longA) == new LongId(_longB);

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public bool GuidRaw() => _guidA == _guidB;

    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidId() => new GuidId(_guidA) == new GuidId(_guidB);
}
