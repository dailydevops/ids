namespace NetEvolve.Ids.Benchmarks;

[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class DictionaryLookupBenchmarks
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
            if (i == Probe)
            {
                _guidKey = guid;
            }
        }
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => _int[Probe];

    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => _intId[new IntId(Probe)];

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public int LongRaw() => _long[Probe];

    [Benchmark, BenchmarkCategory("Long")]
    public int LongId() => _longId[new LongId(Probe)];

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public int GuidRaw() => _guid[_guidKey];

    [Benchmark, BenchmarkCategory("Guid")]
    public int GuidId() => _guidId[new GuidId(_guidKey)];
}
