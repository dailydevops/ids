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

    private readonly string _string = "order-2024-000042-eu-west-1";
    private readonly ByteAether.Ulid.Ulid _ulid = ByteAether.Ulid.Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);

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

    /// <summary>Measures HashCode with the raw String.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
#pragma warning disable CA1307 // The generated StringId calls the plain GetHashCode(); the baseline must do the same
    public int StringRaw() => _string.GetHashCode();
#pragma warning restore CA1307

    /// <summary>Measures HashCode with the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public int StringId() => new StringId(_string).GetHashCode();

    /// <summary>Measures HashCode with the raw Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public int UlidRaw() => _ulid.GetHashCode();

    /// <summary>Measures HashCode with the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public int UlidId() => new UlidId(_ulid).GetHashCode();
}
