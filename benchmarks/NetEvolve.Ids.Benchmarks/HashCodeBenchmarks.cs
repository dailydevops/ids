namespace NetEvolve.Ids.Benchmarks;

[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class HashCodeBenchmarks
{
    private readonly int _int = 42;
    private readonly long _long = 42L;
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => _int.GetHashCode();

    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => new IntId(_int).GetHashCode();

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public int LongRaw() => _long.GetHashCode();

    [Benchmark, BenchmarkCategory("Long")]
    public int LongId() => new LongId(_long).GetHashCode();

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public int GuidRaw() => _guid.GetHashCode();

    [Benchmark, BenchmarkCategory("Guid")]
    public int GuidId() => new GuidId(_guid).GetHashCode();
}
