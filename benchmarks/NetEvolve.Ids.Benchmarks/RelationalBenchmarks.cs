namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares the relational operators for the raw type and the generated ID.
/// Every benchmark compares the neighbours of an array, so the JIT cannot fold the operands to constants.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class RelationalBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1024;

    private int[] _ints = [];
    private long[] _longs = [];
    private IntId[] _intIds = [];
    private LongId[] _longIds = [];

    /// <summary>Creates synthetic, reproducible, unordered values.</summary>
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
        _intIds = [.. _ints.Select(static v => new IntId(v))];
        _longIds = [.. _longs.Select(static v => new LongId(v))];
    }

    /// <summary>Measures LessThan with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("IntLessThan")]
    public int IntRawLessThan()
    {
        var values = _ints;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] < values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThan with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("IntLessThan")]
    public int IntIdLessThan()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] < values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThanOrEqual with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("IntLessThanOrEqual")]
    public int IntRawLessThanOrEqual()
    {
        var values = _ints;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] <= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThanOrEqual with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("IntLessThanOrEqual")]
    public int IntIdLessThanOrEqual()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] <= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThan with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("IntGreaterThan")]
    public int IntRawGreaterThan()
    {
        var values = _ints;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] > values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThan with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("IntGreaterThan")]
    public int IntIdGreaterThan()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] > values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThanOrEqual with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("IntGreaterThanOrEqual")]
    public int IntRawGreaterThanOrEqual()
    {
        var values = _ints;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] >= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThanOrEqual with the generated IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("IntGreaterThanOrEqual")]
    public int IntIdGreaterThanOrEqual()
    {
        var values = _intIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] >= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThan with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("LongLessThan")]
    public int LongRawLessThan()
    {
        var values = _longs;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] < values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThan with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("LongLessThan")]
    public int LongIdLessThan()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] < values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThanOrEqual with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("LongLessThanOrEqual")]
    public int LongRawLessThanOrEqual()
    {
        var values = _longs;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] <= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures LessThanOrEqual with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("LongLessThanOrEqual")]
    public int LongIdLessThanOrEqual()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] <= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThan with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("LongGreaterThan")]
    public int LongRawGreaterThan()
    {
        var values = _longs;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] > values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThan with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("LongGreaterThan")]
    public int LongIdGreaterThan()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] > values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThanOrEqual with the raw long.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count - 1), BenchmarkCategory("LongGreaterThanOrEqual")]
    public int LongRawGreaterThanOrEqual()
    {
        var values = _longs;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] >= values[i] ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures GreaterThanOrEqual with the generated LongId.</summary>
    [Benchmark(OperationsPerInvoke = Count - 1), BenchmarkCategory("LongGreaterThanOrEqual")]
    public int LongIdGreaterThanOrEqual()
    {
        var values = _longIds;
        var result = 0;
        for (var i = 1; i < values.Length; i++)
        {
            result += values[i - 1] >= values[i] ? 1 : 0;
        }
        return result;
    }
}
