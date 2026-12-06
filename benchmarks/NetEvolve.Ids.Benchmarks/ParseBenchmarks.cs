namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;

[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class ParseBenchmarks
{
    private readonly string _int = "123456";
    private readonly string _long = "1234567890123";
    private readonly string _guid = "7f9619ff-8b86-d011-b42d-00c04fc964ff";

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => int.Parse(_int, CultureInfo.InvariantCulture);

    [Benchmark, BenchmarkCategory("Int")]
    public IntId IntId() => Benchmarks.IntId.Parse(_int, CultureInfo.InvariantCulture);

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public long LongRaw() => long.Parse(_long, CultureInfo.InvariantCulture);

    [Benchmark, BenchmarkCategory("Long")]
    public LongId LongId() => Benchmarks.LongId.Parse(_long, CultureInfo.InvariantCulture);

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public Guid GuidRaw() => Guid.Parse(_guid, CultureInfo.InvariantCulture);

    [Benchmark, BenchmarkCategory("Guid")]
    public GuidId GuidId() => Benchmarks.GuidId.Parse(_guid, CultureInfo.InvariantCulture);
}
