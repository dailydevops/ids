namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares Equality for the raw type and the generated ID.
/// Every benchmark compares two arrays element by element, so the JIT cannot fold the operands to constants.
/// The second array holds distinct instances, so strings are compared by their characters and not by reference.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class EqualityBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1024;

    private int[] _ints = [];
    private int[] _intsB = [];
    private IntId[] _intIds = [];
    private IntId[] _intIdsB = [];
    private long[] _longs = [];
    private long[] _longsB = [];
    private LongId[] _longIds = [];
    private LongId[] _longIdsB = [];
    private Guid[] _guids = [];
    private Guid[] _guidsB = [];
    private GuidId[] _guidIds = [];
    private GuidId[] _guidIdsB = [];
    private string[] _strings = [];
    private string[] _stringsB = [];
    private StringId[] _stringIds = [];
    private StringId[] _stringIdsB = [];
    private ByteAether.Ulid.Ulid[] _ulids = [];
    private ByteAether.Ulid.Ulid[] _ulidsB = [];
    private UlidId[] _ulidIds = [];
    private UlidId[] _ulidIdsB = [];

    /// <summary>Creates synthetic, reproducible values.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _ints = [.. Enumerable.Range(0, Count).Select(static i => unchecked((i * 1_103_515_245) + 12_345))];
        _longs =
        [
            .. Enumerable
                .Range(0, Count)
                .Select(static i => unchecked((i * 6_364_136_223_846_793_005L) + 1_442_695_040_888_963_407L)),
        ];
        _guids = [.. Enumerable.Range(0, Count).Select(static i => new Guid(i, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]))];
        _strings = [.. Enumerable.Range(0, Count).Select(static i => $"order-2024-{i:D7}-eu-west-1")];
        _ulids = [.. Enumerable.Range(0, Count).Select(static i => ByteAether.Ulid.Ulid.New(Bytes(i)))];
        _intIds = [.. _ints.Select(static v => new IntId(v))];
        _intsB = [.. _ints];
        _intIdsB = [.. _intsB.Select(static v => new IntId(v))];
        _longIds = [.. _longs.Select(static v => new LongId(v))];
        _longsB = [.. _longs];
        _longIdsB = [.. _longsB.Select(static v => new LongId(v))];
        _guidIds = [.. _guids.Select(static v => new GuidId(v))];
        _guidsB = [.. _guids];
        _guidIdsB = [.. _guidsB.Select(static v => new GuidId(v))];
        _stringIds = [.. _strings.Select(static v => new StringId(v))];
        _stringsB = [.. _strings.Select(static v => new string(v.AsSpan()))];
        _stringIdsB = [.. _stringsB.Select(static v => new StringId(v))];
        _ulidIds = [.. _ulids.Select(static v => new UlidId(v))];
        _ulidsB = [.. _ulids];
        _ulidIdsB = [.. _ulidsB.Select(static v => new UlidId(v))];
    }

    /// <summary>Measures Equality with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntRaw()
    {
        var a = _ints;
        var b = _intsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntId()
    {
        var a = _intIds;
        var b = _intIdsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Long")]
    public int LongRaw()
    {
        var a = _longs;
        var b = _longsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Long")]
    public int LongId()
    {
        var a = _longIds;
        var b = _longIdsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidRaw()
    {
        var a = _guids;
        var b = _guidsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidId()
    {
        var a = _guidIds;
        var b = _guidIdsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the raw string.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringRaw()
    {
        var a = _strings;
        var b = _stringsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the generated StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringId()
    {
        var a = _stringIds;
        var b = _stringIdsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the raw Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Ulid")]
    public int UlidRaw()
    {
        var a = _ulids;
        var b = _ulidsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures Equality with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Ulid")]
    public int UlidId()
    {
        var a = _ulidIds;
        var b = _ulidIdsB;
        var result = 0;
        for (var i = 0; i < a.Length; i++)
        {
            result += a[i] == b[i] ? 1 : 0;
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
