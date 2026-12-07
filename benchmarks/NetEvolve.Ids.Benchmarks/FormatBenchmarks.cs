namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Compares Format for the raw type and the generated ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class FormatBenchmarks
#pragma warning restore CA1515
{
    private readonly int _int = 123456;
    private readonly long _long = 1234567890123L;
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    private readonly string _string = "order-2024-000042-eu-west-1";
    private readonly ByteAether.Ulid.Ulid _ulid = ByteAether.Ulid.Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);

    /// <summary>Measures Format with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public string IntRaw() => _int.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public string IntId() => new IntId(_int).ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public string LongRaw() => _long.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public string LongId() => new LongId(_long).ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public string GuidRaw() => _guid.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public string GuidId() => new GuidId(_guid).ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the raw String.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public string StringRaw() => _string.ToString(CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public string StringId() => new StringId(_string).ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the raw Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public string UlidRaw() => _ulid.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures Format with the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public string UlidId() => new UlidId(_ulid).ToString(null, CultureInfo.InvariantCulture);
}
