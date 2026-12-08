namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares TryFormat into a Span&lt;char&gt; and a Span&lt;byte&gt; for the raw type and the generated ID.
/// Every benchmark formats the elements of an array into a reused buffer, so the JIT cannot fold the operands to constants.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class SpanFormatBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1024;

    private readonly char[] _chars = new char[64];
    private readonly byte[] _bytes = new byte[64];

    private int[] _ints = [];
    private long[] _longs = [];
    private Guid[] _guids = [];
    private ByteAether.Ulid.Ulid[] _ulids = [];
    private IntId[] _intIds = [];
    private LongId[] _longIds = [];
    private GuidId[] _guidIds = [];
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
        _guids =
        [
            .. Enumerable
                .Range(0, Count)
                .Select(static i => new Guid(i, (short)(i >> 3), (short)(i >> 5), 1, 2, 3, 4, 5, 6, 7, (byte)i)),
        ];
        _ulids = [.. _guids.Select(static g => ByteAether.Ulid.Ulid.New(g.ToByteArray()))];
        _intIds = [.. _ints.Select(static v => new IntId(v))];
        _longIds = [.. _longs.Select(static v => new LongId(v))];
        _guidIds = [.. _guids.Select(static v => new GuidId(v))];
        _ulidIds = [.. _ulids.Select(static v => new UlidId(v))];
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntRawChars()
    {
        var values = _ints;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntIdChars()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntRawBytes()
    {
        var values = _ints;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntIdBytes()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("LongChars")]
    public int LongRawChars()
    {
        var values = _longs;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("LongChars")]
    public int LongIdChars()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("LongBytes")]
    public int LongRawBytes()
    {
        var values = _longs;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("LongBytes")]
    public int LongIdBytes()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidRawChars()
    {
        var values = _guids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidIdChars()
    {
        var values = _guidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidRawBytes()
    {
        var values = _guids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidIdBytes()
    {
        var values = _guidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the raw ByteAether.Ulid.Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("UlidChars")]
    public int UlidRawChars()
    {
        var values = _ulids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;char&gt;) with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("UlidChars")]
    public int UlidIdChars()
    {
        var values = _ulidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_chars, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the raw ByteAether.Ulid.Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("UlidBytes")]
    public int UlidRawBytes()
    {
        var values = _ulids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }

    /// <summary>Measures TryFormat(Span&lt;byte&gt;) with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("UlidBytes")]
    public int UlidIdBytes()
    {
        var values = _ulidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(_bytes, out var written, default, null);
            result += written;
        }
        return result;
    }
}
