namespace NetEvolve.Ids.Benchmarks;

using System.Buffers;
using System.Text.Json;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Reads and writes the value with System.Text.Json for the raw type and for the IDs of NetEvolve.Ids, StronglyTypedId and Vogen, each direction on its own:
/// a read deserializes prepared bytes, a write serializes into a reused buffer. Every ID uses the converter its library attaches.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonJsonBenchmarks : IDisposable
#pragma warning restore CA1515
{
    private readonly ArrayBufferWriter<byte> _buffer = new(256);
    private Utf8JsonWriter? _writer;
    private readonly byte[] _intBytes = JsonSerializer.SerializeToUtf8Bytes(ComparisonValues.IntValue(42));
    private int _intRawSink;
    private readonly int _intRaw = ComparisonValues.IntValue(42);
    private IntId _intIdsSink;
    private readonly IntId _intIds = new IntId(ComparisonValues.IntValue(42));
    private StronglyTypedIntId _intStronglyTypedSink;
    private readonly StronglyTypedIntId _intStronglyTyped = new StronglyTypedIntId(ComparisonValues.IntValue(42));
    private VogenIntId _intVogenSink;
    private readonly VogenIntId _intVogen = VogenIntId.From(ComparisonValues.IntValue(42));
    private VogenNoValidationIntId _intVogenNoValidationSink;
    private readonly VogenNoValidationIntId _intVogenNoValidation = VogenNoValidationIntId.From(
        ComparisonValues.IntValue(42)
    );
    private readonly byte[] _guidBytes = JsonSerializer.SerializeToUtf8Bytes(ComparisonValues.GuidValue(42));
    private Guid _guidRawSink;
    private readonly Guid _guidRaw = ComparisonValues.GuidValue(42);
    private GuidId _guidIdsSink;
    private readonly GuidId _guidIds = new GuidId(ComparisonValues.GuidValue(42));
    private StronglyTypedGuidId _guidStronglyTypedSink;
    private readonly StronglyTypedGuidId _guidStronglyTyped = new StronglyTypedGuidId(ComparisonValues.GuidValue(42));
    private VogenGuidId _guidVogenSink;
    private readonly VogenGuidId _guidVogen = VogenGuidId.From(ComparisonValues.GuidValue(42));
    private VogenNoValidationGuidId _guidVogenNoValidationSink;
    private readonly VogenNoValidationGuidId _guidVogenNoValidation = VogenNoValidationGuidId.From(
        ComparisonValues.GuidValue(42)
    );
    private readonly byte[] _stringBytes = JsonSerializer.SerializeToUtf8Bytes(ComparisonValues.StringValue(42));
    private string? _stringRawSink;
    private readonly string _stringRaw = ComparisonValues.StringValue(42);
    private StringId _stringIdsSink;
    private readonly StringId _stringIds = new StringId(ComparisonValues.StringValue(42));
    private StronglyTypedStringId _stringStronglyTypedSink;
    private readonly StronglyTypedStringId _stringStronglyTyped = new StronglyTypedStringId(
        ComparisonValues.StringValue(42)
    );
    private VogenStringId _stringVogenSink;
    private readonly VogenStringId _stringVogen = VogenStringId.From(ComparisonValues.StringValue(42));
    private VogenNoValidationStringId _stringVogenNoValidationSink;
    private readonly VogenNoValidationStringId _stringVogenNoValidation = VogenNoValidationStringId.From(
        ComparisonValues.StringValue(42)
    );

    /// <summary>Creates the writer.</summary>
    [GlobalSetup]
    public void Setup() => _writer = new Utf8JsonWriter(_buffer);

    /// <summary>Releases the writer after the last iteration.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <summary>Releases the writer.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the writer.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _writer?.Dispose();
        }
    }

    /// <summary>Measures reading the raw int from JSON.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public void IntRaw() => ComparisonWorkloads.Read(_intBytes, ref _intRawSink);

    /// <summary>Measures reading NetEvolve.Ids IntId from JSON.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public void IntIds() => ComparisonWorkloads.Read(_intBytes, ref _intIdsSink);

    /// <summary>Measures reading StronglyTypedId StronglyTypedIntId from JSON.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public void IntStronglyTyped() => ComparisonWorkloads.Read(_intBytes, ref _intStronglyTypedSink);

    /// <summary>Measures reading Vogen VogenIntId with its default configuration from JSON.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public void IntVogen() => ComparisonWorkloads.Read(_intBytes, ref _intVogenSink);

    /// <summary>Measures reading Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION from JSON.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public void IntVogenNoValidation() => ComparisonWorkloads.Read(_intBytes, ref _intVogenNoValidationSink);

    /// <summary>Measures writing the raw int as JSON.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntWrite")]
    public int IntRawWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _intRaw);

    /// <summary>Measures writing NetEvolve.Ids IntId as JSON.</summary>
    [Benchmark, BenchmarkCategory("IntWrite")]
    public int IntIdsWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _intIds);

    /// <summary>Measures writing StronglyTypedId StronglyTypedIntId as JSON.</summary>
    [Benchmark, BenchmarkCategory("IntWrite")]
    public int IntStronglyTypedWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _intStronglyTyped);

    /// <summary>Measures writing Vogen VogenIntId with its default configuration as JSON.</summary>
    [Benchmark, BenchmarkCategory("IntWrite")]
    public int IntVogenWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _intVogen);

    /// <summary>Measures writing Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION as JSON.</summary>
    [Benchmark, BenchmarkCategory("IntWrite")]
    public int IntVogenNoValidationWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _intVogenNoValidation);

    /// <summary>Measures reading the raw Guid from JSON.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public void GuidRaw() => ComparisonWorkloads.Read(_guidBytes, ref _guidRawSink);

    /// <summary>Measures reading NetEvolve.Ids GuidId from JSON.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public void GuidIds() => ComparisonWorkloads.Read(_guidBytes, ref _guidIdsSink);

    /// <summary>Measures reading StronglyTypedId StronglyTypedGuidId from JSON.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public void GuidStronglyTyped() => ComparisonWorkloads.Read(_guidBytes, ref _guidStronglyTypedSink);

    /// <summary>Measures reading Vogen VogenGuidId with its default configuration from JSON.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public void GuidVogen() => ComparisonWorkloads.Read(_guidBytes, ref _guidVogenSink);

    /// <summary>Measures reading Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION from JSON.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public void GuidVogenNoValidation() => ComparisonWorkloads.Read(_guidBytes, ref _guidVogenNoValidationSink);

    /// <summary>Measures writing the raw Guid as JSON.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidWrite")]
    public int GuidRawWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _guidRaw);

    /// <summary>Measures writing NetEvolve.Ids GuidId as JSON.</summary>
    [Benchmark, BenchmarkCategory("GuidWrite")]
    public int GuidIdsWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _guidIds);

    /// <summary>Measures writing StronglyTypedId StronglyTypedGuidId as JSON.</summary>
    [Benchmark, BenchmarkCategory("GuidWrite")]
    public int GuidStronglyTypedWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _guidStronglyTyped);

    /// <summary>Measures writing Vogen VogenGuidId with its default configuration as JSON.</summary>
    [Benchmark, BenchmarkCategory("GuidWrite")]
    public int GuidVogenWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _guidVogen);

    /// <summary>Measures writing Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION as JSON.</summary>
    [Benchmark, BenchmarkCategory("GuidWrite")]
    public int GuidVogenNoValidationWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _guidVogenNoValidation);

    /// <summary>Measures reading the raw string from JSON.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public void StringRaw() => ComparisonWorkloads.Read(_stringBytes, ref _stringRawSink);

    /// <summary>Measures reading NetEvolve.Ids StringId from JSON.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public void StringIds() => ComparisonWorkloads.Read(_stringBytes, ref _stringIdsSink);

    /// <summary>Measures reading StronglyTypedId StronglyTypedStringId from JSON.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public void StringStronglyTyped() => ComparisonWorkloads.Read(_stringBytes, ref _stringStronglyTypedSink);

    /// <summary>Measures reading Vogen VogenStringId with its default configuration from JSON.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public void StringVogen() => ComparisonWorkloads.Read(_stringBytes, ref _stringVogenSink);

    /// <summary>Measures reading Vogen VogenNoValidationStringId compiled with VOGEN_NO_VALIDATION from JSON.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public void StringVogenNoValidation() => ComparisonWorkloads.Read(_stringBytes, ref _stringVogenNoValidationSink);

    /// <summary>Measures writing the raw string as JSON.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringWrite")]
    public int StringRawWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _stringRaw);

    /// <summary>Measures writing NetEvolve.Ids StringId as JSON.</summary>
    [Benchmark, BenchmarkCategory("StringWrite")]
    public int StringIdsWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _stringIds);

    /// <summary>Measures writing StronglyTypedId StronglyTypedStringId as JSON.</summary>
    [Benchmark, BenchmarkCategory("StringWrite")]
    public int StringStronglyTypedWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _stringStronglyTyped);

    /// <summary>Measures writing Vogen VogenStringId with its default configuration as JSON.</summary>
    [Benchmark, BenchmarkCategory("StringWrite")]
    public int StringVogenWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _stringVogen);

    /// <summary>Measures writing Vogen VogenNoValidationStringId compiled with VOGEN_NO_VALIDATION as JSON.</summary>
    [Benchmark, BenchmarkCategory("StringWrite")]
    public int StringVogenNoValidationWrite() => ComparisonWorkloads.Write(_writer!, _buffer, _stringVogenNoValidation);
}
