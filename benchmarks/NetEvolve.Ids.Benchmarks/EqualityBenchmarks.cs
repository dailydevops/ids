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

    // A distinct instance, so that string.Equals compares the characters instead of returning on reference equality.
    private readonly string _stringA = "order-2024-000042-eu-west-1";
    private readonly string _stringB = new("order-2024-000042-eu-west-1".AsSpan());
    private readonly ByteAether.Ulid.Ulid _ulidA = ByteAether.Ulid.Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);
    private readonly ByteAether.Ulid.Ulid _ulidB = ByteAether.Ulid.Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);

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

    /// <summary>Measures Equality with the raw String.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public bool StringRaw() => _stringA == _stringB;

    /// <summary>Measures Equality with the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringId() => new StringId(_stringA) == new StringId(_stringB);

    /// <summary>Measures Equality with the raw Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public bool UlidRaw() => _ulidA == _ulidB;

    /// <summary>Measures Equality with the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public bool UlidId() => new UlidId(_ulidA) == new UlidId(_ulidB);
}
