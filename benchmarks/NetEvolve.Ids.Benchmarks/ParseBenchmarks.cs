namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Compares Parse for the raw type and the generated ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ParseBenchmarks
#pragma warning restore CA1515
{
    private readonly string _int = "123456";
    private readonly string _long = "1234567890123";
    private readonly string _guid = "7f9619ff-8b86-d011-b42d-00c04fc964ff";

    /// <summary>Measures Parse with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => int.Parse(_int, CultureInfo.InvariantCulture);

    /// <summary>Measures Parse with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => Benchmarks.IntId.Parse(_int, CultureInfo.InvariantCulture).Value;

    /// <summary>Measures Parse with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public long LongRaw() => long.Parse(_long, CultureInfo.InvariantCulture);

    /// <summary>Measures Parse with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public long LongId() => Benchmarks.LongId.Parse(_long, CultureInfo.InvariantCulture).Value;

    /// <summary>Measures Parse with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public Guid GuidRaw() => Guid.Parse(_guid, CultureInfo.InvariantCulture);

    /// <summary>Measures Parse with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public Guid GuidId() => Benchmarks.GuidId.Parse(_guid, CultureInfo.InvariantCulture).Value;
}
