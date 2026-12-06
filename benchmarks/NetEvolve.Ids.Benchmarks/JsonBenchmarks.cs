namespace NetEvolve.Ids.Benchmarks;

using System.Text.Json;

/// <summary>Serializes and deserializes the value, which is the full System.Text.Json round trip.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
internal sealed class JsonBenchmarks
{
    private readonly int _int = 123456;
    private readonly long _long = 1234567890123L;
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => JsonSerializer.Deserialize<int>(JsonSerializer.SerializeToUtf8Bytes(_int));

    [Benchmark, BenchmarkCategory("Int")]
    public IntId IntId() => JsonSerializer.Deserialize<IntId>(JsonSerializer.SerializeToUtf8Bytes(new IntId(_int)));

    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public long LongRaw() => JsonSerializer.Deserialize<long>(JsonSerializer.SerializeToUtf8Bytes(_long));

    [Benchmark, BenchmarkCategory("Long")]
    public LongId LongId() =>
        JsonSerializer.Deserialize<LongId>(JsonSerializer.SerializeToUtf8Bytes(new LongId(_long)));

    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public Guid GuidRaw() => JsonSerializer.Deserialize<Guid>(JsonSerializer.SerializeToUtf8Bytes(_guid));

    [Benchmark, BenchmarkCategory("Guid")]
    public GuidId GuidId() =>
        JsonSerializer.Deserialize<GuidId>(JsonSerializer.SerializeToUtf8Bytes(new GuidId(_guid)));
}
