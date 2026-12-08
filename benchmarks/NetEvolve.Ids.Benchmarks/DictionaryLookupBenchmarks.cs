namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares DictionaryLookup for the raw type and the generated ID.
/// Every benchmark looks up every key of the table in a fixed, shuffled order, so the JIT cannot fold the key
/// and the branch predictor cannot learn the access pattern. String keys are distinct instances of the stored
/// keys, so the lookup compares the characters and not the reference.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class DictionaryLookupBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1_000;

    private readonly Dictionary<int, int> _int = [];
    private readonly Dictionary<IntId, int> _intId = [];
    private int[] _intKeys = [];
    private IntId[] _intIdKeys = [];
    private readonly Dictionary<long, int> _long = [];
    private readonly Dictionary<LongId, int> _longId = [];
    private long[] _longKeys = [];
    private LongId[] _longIdKeys = [];
    private readonly Dictionary<Guid, int> _guid = [];
    private readonly Dictionary<GuidId, int> _guidId = [];
    private Guid[] _guidKeys = [];
    private GuidId[] _guidIdKeys = [];
    private readonly Dictionary<string, int> _string = [];
    private readonly Dictionary<StringId, int> _stringId = [];
    private string[] _stringKeys = [];
    private StringId[] _stringIdKeys = [];
    private readonly Dictionary<ByteAether.Ulid.Ulid, int> _ulid = [];
    private readonly Dictionary<UlidId, int> _ulidId = [];
    private ByteAether.Ulid.Ulid[] _ulidKeys = [];
    private UlidId[] _ulidIdKeys = [];

    /// <summary>Fills the lookup tables and the shuffled keys.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var order = Enumerable.Range(0, Count).ToArray();
        // Fisher-Yates with a fixed xorshift sequence, so every run looks up the keys in the same order.
        var state = 2_463_534_242u;
        for (var i = order.Length - 1; i > 0; i--)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            var j = (int)(state % (uint)(i + 1));
            (order[i], order[j]) = (order[j], order[i]);
        }
        for (var i = 0; i < Count; i++)
        {
            _int.Add(i, i);
            _intId.Add(new IntId(i), i);
            _long.Add(i, i);
            _longId.Add(new LongId(i), i);
            var guid = new Guid(i, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);
            _guid.Add(guid, i);
            _guidId.Add(new GuidId(guid), i);
            var text = $"order-2024-{i:D7}-eu-west-1";
            _string.Add(text, i);
            _stringId.Add(new StringId(text), i);
            var ulid = ByteAether.Ulid.Ulid.New(Bytes(i));
            _ulid.Add(ulid, i);
            _ulidId.Add(new UlidId(ulid), i);
        }

        _intKeys = [.. order];
        _intIdKeys = [.. order.Select(static v => new IntId(v))];
        _longKeys = [.. order.Select(static v => (long)v)];
        _longIdKeys = [.. _longKeys.Select(static v => new LongId(v))];
        _guidKeys = [.. order.Select(static v => new Guid(v, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]))];
        _guidIdKeys = [.. _guidKeys.Select(static v => new GuidId(v))];
        // Distinct instances, so the lookup compares the characters instead of the reference.
        _stringKeys = [.. order.Select(static v => new string($"order-2024-{v:D7}-eu-west-1".AsSpan()))];
        _stringIdKeys = [.. _stringKeys.Select(static v => new StringId(v))];
        _ulidKeys = [.. order.Select(static v => ByteAether.Ulid.Ulid.New(Bytes(v)))];
        _ulidIdKeys = [.. _ulidKeys.Select(static v => new UlidId(v))];
    }

    /// <summary>Measures DictionaryLookup with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntRaw()
    {
        var table = _int;
        var keys = _intKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntId()
    {
        var table = _intId;
        var keys = _intIdKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Long")]
    public int LongRaw()
    {
        var table = _long;
        var keys = _longKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Long")]
    public int LongId()
    {
        var table = _longId;
        var keys = _longIdKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidRaw()
    {
        var table = _guid;
        var keys = _guidKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidId()
    {
        var table = _guidId;
        var keys = _guidIdKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the raw string.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringRaw()
    {
        var table = _string;
        var keys = _stringKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the generated StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringId()
    {
        var table = _stringId;
        var keys = _stringIdKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup keyed by the raw value of a StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringIdByValue()
    {
        var table = _string;
        var keys = _stringIdKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i].Value];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the raw Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Ulid")]
    public int UlidRaw()
    {
        var table = _ulid;
        var keys = _ulidKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    /// <summary>Measures DictionaryLookup with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Ulid")]
    public int UlidId()
    {
        var table = _ulidId;
        var keys = _ulidIdKeys;
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    private static byte[] Bytes(int value)
    {
        var bytes = new byte[16];
        _ = BitConverter.TryWriteBytes(bytes.AsSpan(12), value);
        return bytes;
    }
}
