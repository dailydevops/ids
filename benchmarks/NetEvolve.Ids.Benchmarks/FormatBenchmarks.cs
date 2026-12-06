namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;

[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class FormatBenchmarks
{
    private readonly int _int = 123456;
    private readonly long _long = 1234567890123L;
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public string IntRaw() => _int.ToString(null, CultureInfo.InvariantCulture);

    [Benchmark, BenchmarkCategory("Int")]
    public string IntId() => new IntId(_int).ToString(null, CultureInfo.InvariantCulture);

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public string LongRaw() => _long.ToString(null, CultureInfo.InvariantCulture);

    [Benchmark, BenchmarkCategory("Long")]
    public string LongId() => new LongId(_long).ToString(null, CultureInfo.InvariantCulture);

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public string GuidRaw() => _guid.ToString(null, CultureInfo.InvariantCulture);

    [Benchmark, BenchmarkCategory("Guid")]
    public string GuidId() => new GuidId(_guid).ToString(null, CultureInfo.InvariantCulture);
}
