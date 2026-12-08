namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>Compares DictionaryLookup for the raw type and the generated ID.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class DictionaryLookupBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1_000;
    private const int Probe = 500;

    private readonly Dictionary<int, int> _int = [];
    private readonly Dictionary<IntId, int> _intId = [];
    private readonly Dictionary<long, int> _long = [];
    private readonly Dictionary<LongId, int> _longId = [];
    private readonly Dictionary<Guid, int> _guid = [];
    private readonly Dictionary<GuidId, int> _guidId = [];
    private readonly Guid _guidKey;

    // 28 characters per key, so the string rows measure the hash and the comparison of a realistic key.
    private readonly Dictionary<string, int> _string = [];
    private readonly Dictionary<StringId, int> _stringId = [];
    private readonly string _stringKey = "";
    private readonly Dictionary<ByteAether.Ulid.Ulid, int> _ulid = [];
    private readonly Dictionary<UlidId, int> _ulidId = [];
    private readonly ByteAether.Ulid.Ulid _ulidKey;

    /// <summary>Fills the lookup tables.</summary>
    public DictionaryLookupBenchmarks()
    {
        for (var i = 0; i < Count; i++)
        {
            var guid = new Guid(i, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);
            _int.Add(i, i);
            _intId.Add(new IntId(i), i);
            _long.Add(i, i);
            _longId.Add(new LongId(i), i);
            _guid.Add(guid, i);
            _guidId.Add(new GuidId(guid), i);
            var text = $"order-2024-{i:D7}-eu-west-1";
            var ulid = ByteAether.Ulid.Ulid.New(Bytes(i));
            _string.Add(text, i);
            _stringId.Add(new StringId(text), i);
            _ulid.Add(ulid, i);
            _ulidId.Add(new UlidId(ulid), i);
            if (i == Probe)
            {
                _guidKey = guid;
                // A distinct instance, so the lookup compares the characters instead of the reference.
                _stringKey = new string(text.AsSpan());
                _ulidKey = ulid;
            }
        }
    }

    /// <summary>Measures DictionaryLookup with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => _int[Probe];

    /// <summary>Measures DictionaryLookup with the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => _intId[new IntId(Probe)];

    /// <summary>Measures DictionaryLookup with the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public int LongRaw() => _long[Probe];

    /// <summary>Measures DictionaryLookup with the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public int LongId() => _longId[new LongId(Probe)];

    /// <summary>Measures DictionaryLookup with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public int GuidRaw() => _guid[_guidKey];

    /// <summary>Measures DictionaryLookup with the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public int GuidId() => _guidId[new GuidId(_guidKey)];

    /// <summary>Measures DictionaryLookup with the raw string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public int StringRaw() => _string[_stringKey];

    /// <summary>Measures DictionaryLookup with the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public int StringId() => _stringId[new StringId(_stringKey)];

    /// <summary>Measures DictionaryLookup keyed by the raw value of a StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public int StringIdByValue() => _string[new StringId(_stringKey).Value];

    /// <summary>Measures DictionaryLookup with the raw Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public int UlidRaw() => _ulid[_ulidKey];

    /// <summary>Measures DictionaryLookup with the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public int UlidId() => _ulidId[new UlidId(_ulidKey)];

    private static byte[] Bytes(int value)
    {
        var bytes = new byte[16];
        _ = BitConverter.TryWriteBytes(bytes.AsSpan(12), value);
        return bytes;
    }
}
