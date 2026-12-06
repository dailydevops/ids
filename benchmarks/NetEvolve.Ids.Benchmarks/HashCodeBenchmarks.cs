namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Compares HashCode for the raw type and the generated ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class HashCodeBenchmarks
#pragma warning restore CA1515
{
    private readonly int _int = 42;
    private readonly long _long = 42L;
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    /// <summary>Measures HashCode with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => _int.GetHashCode();

    /// <summary>Measures HashCode with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => new IntId(_int).GetHashCode();

    /// <summary>Measures HashCode with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public int LongRaw() => _long.GetHashCode();

    /// <summary>Measures HashCode with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public int LongId() => new LongId(_long).GetHashCode();

    /// <summary>Measures HashCode with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public int GuidRaw() => _guid.GetHashCode();

    /// <summary>Measures HashCode with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public int GuidId() => new GuidId(_guid).GetHashCode();
}
