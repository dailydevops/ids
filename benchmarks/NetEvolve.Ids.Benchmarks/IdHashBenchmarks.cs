namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares GetHashCode and HashSet lookups for the raw Guid and Ulid and the generated IDs.
/// Every benchmark iterates over an array of synthetic values, so the JIT cannot fold the hash to a constant.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class IdHashBenchmarks
#pragma warning restore CA1515
{
    private const int Count = 1024;

    private Guid[] _guids = [];
    private GuidId[] _guidIds = [];
    private ByteAether.Ulid.Ulid[] _ulids = [];
    private UlidId[] _ulidIds = [];
    private HashSet<Guid> _guidSet = [];
    private HashSet<GuidId> _guidIdSet = [];
    private HashSet<ByteAether.Ulid.Ulid> _ulidSet = [];
    private HashSet<UlidId> _ulidIdSet = [];

    /// <summary>Creates synthetic, reproducible values.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var bytes = Enumerable
            .Range(0, Count)
            .Select(static i =>
            {
                var b = new byte[16];
                for (var k = 0; k < b.Length; k++)
                {
                    b[k] = unchecked((byte)((((i + 1) * 2_654_435_761L) >> k) + (k * 31)));
                }
                return b;
            })
            .ToArray();
        _guids = [.. bytes.Select(static b => new Guid(b))];
        _guidIds = [.. _guids.Select(static v => new GuidId(v))];
        _ulids = [.. bytes.Select(static b => ByteAether.Ulid.Ulid.New(b))];
        _ulidIds = [.. _ulids.Select(static v => new UlidId(v))];
        _guidSet = [.. _guids];
        _guidIdSet = [.. _guidIds];
        _ulidSet = [.. _ulids];
        _ulidIdSet = [.. _ulidIds];
    }

    /// <summary>Measures GetHashCode with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("GuidHash")]
    public int GuidRawHash()
    {
        var values = _guids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures GetHashCode with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidHash")]
    public int GuidIdHash()
    {
        var values = _guidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures GetHashCode with the raw Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("UlidHash")]
    public int UlidRawHash()
    {
        var values = _ulids;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures GetHashCode with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("UlidHash")]
    public int UlidIdHash()
    {
        var values = _ulidIds;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    /// <summary>Measures HashSet lookups with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("GuidSet")]
    public int GuidRawContains()
    {
        var values = _guids;
        var set = _guidSet;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += set.Contains(values[i]) ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures HashSet lookups with the generated GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidSet")]
    public int GuidIdContains()
    {
        var values = _guidIds;
        var set = _guidIdSet;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += set.Contains(values[i]) ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures HashSet lookups with the raw Ulid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("UlidSet")]
    public int UlidRawContains()
    {
        var values = _ulids;
        var set = _ulidSet;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += set.Contains(values[i]) ? 1 : 0;
        }
        return result;
    }

    /// <summary>Measures HashSet lookups with the generated UlidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("UlidSet")]
    public int UlidIdContains()
    {
        var values = _ulidIds;
        var set = _ulidIdSet;
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += set.Contains(values[i]) ? 1 : 0;
        }
        return result;
    }
}
