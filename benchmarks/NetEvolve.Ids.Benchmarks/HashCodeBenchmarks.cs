namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares HashCode for the raw type and the generated ID.
/// Every benchmark hashes the elements of an array, so the JIT cannot fold the hash to a constant.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class HashCodeBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1024;

    private int[] _ints = [];
    private IntId[] _intIds = [];
    private long[] _longs = [];
    private LongId[] _longIds = [];
    private Guid[] _guids = [];
    private GuidId[] _guidIds = [];
    private string[] _strings = [];
    private StringId[] _stringIds = [];
    private ByteAether.Ulid.Ulid[] _ulids = [];
    private UlidId[] _ulidIds = [];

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
        _longIds = [.. _longs.Select(static v => new LongId(v))];
        _guidIds = [.. _guids.Select(static v => new GuidId(v))];
        _stringIds = [.. _strings.Select(static v => new StringId(v))];
        _ulidIds = [.. _ulids.Select(static v => new UlidId(v))];
    }

    /// <summary>Measures HashCode with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntRaw()
    {
        var values = _ints;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntId()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Long")]
    public int LongRaw()
    {
        var values = _longs;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Long")]
    public int LongId()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidRaw()
    {
        var values = _guids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidId()
    {
        var values = _guidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the raw string.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringRaw()
    {
        var values = _strings;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
#pragma warning disable CA1307 // The generated StringId calls the plain GetHashCode(); the baseline must do the same
            result += values[i].GetHashCode();
#pragma warning restore CA1307
        }
        return result;
    }

    /// <summary>Measures HashCode with the generated StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringId()
    {
        var values = _stringIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the raw Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Ulid")]
    public int UlidRaw()
    {
        var values = _ulids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashCode with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Ulid")]
    public int UlidId()
    {
        var values = _ulidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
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
