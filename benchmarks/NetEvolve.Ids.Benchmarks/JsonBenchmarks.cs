namespace NetEvolve.Ids.Benchmarks;

using System.Text.Json;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Serializes and deserializes the value, which is the full System.Text.Json round trip.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class JsonBenchmarks
#pragma warning restore CA1515
{
    private readonly int _int = 123456;
    private readonly long _long = 1234567890123L;
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");
    private readonly string _string = "order-2024-000042-eu-west-1";
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private readonly byte[] _quotedInt = "\"123456\""u8.ToArray();
    private readonly byte[] _quotedLong = "\"1234567890123\""u8.ToArray();
    private readonly ByteAether.Ulid.Ulid _ulid = ByteAether.Ulid.Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);

    /// <summary>Measures Json with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => JsonSerializer.Deserialize<int>(JsonSerializer.SerializeToUtf8Bytes(_int));

    /// <summary>Measures Json with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => JsonSerializer.Deserialize<IntId>(JsonSerializer.SerializeToUtf8Bytes(new IntId(_int))).Value;

    /// <summary>Measures Json with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public long LongRaw() => JsonSerializer.Deserialize<long>(JsonSerializer.SerializeToUtf8Bytes(_long));

    /// <summary>Measures Json with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public long LongId() =>
        JsonSerializer.Deserialize<LongId>(JsonSerializer.SerializeToUtf8Bytes(new LongId(_long))).Value;

    /// <summary>Measures Json with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public Guid GuidRaw() => JsonSerializer.Deserialize<Guid>(JsonSerializer.SerializeToUtf8Bytes(_guid));

    /// <summary>Measures Json with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public Guid GuidId() =>
        JsonSerializer.Deserialize<GuidId>(JsonSerializer.SerializeToUtf8Bytes(new GuidId(_guid))).Value;

    /// <summary>Measures Json with the raw Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public ByteAether.Ulid.Ulid UlidRaw() =>
        JsonSerializer.Deserialize<ByteAether.Ulid.Ulid>(JsonSerializer.SerializeToUtf8Bytes(_ulid));

    /// <summary>Measures Json with the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public ByteAether.Ulid.Ulid UlidId() =>
        JsonSerializer.Deserialize<UlidId>(JsonSerializer.SerializeToUtf8Bytes(new UlidId(_ulid))).Value;

    /// <summary>Measures Json with the raw string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public string? StringRaw() => JsonSerializer.Deserialize<string>(JsonSerializer.SerializeToUtf8Bytes(_string));

    /// <summary>Measures Json with the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public string? StringId() =>
        JsonSerializer.Deserialize<StringId>(JsonSerializer.SerializeToUtf8Bytes(new StringId(_string))).Value;

    /// <summary>Measures reading a number in a JSON string into the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("IntQuoted")]
    public int IntIdQuoted() => JsonSerializer.Deserialize<IntId>(_quotedInt, Web).Value;

    /// <summary>Measures reading a number in a JSON string into the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("LongQuoted")]
    public long LongIdQuoted() => JsonSerializer.Deserialize<LongId>(_quotedLong, Web).Value;
}
