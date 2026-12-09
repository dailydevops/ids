namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares <c>TryFormat</c> into a <c>Span&lt;char&gt;</c> and a <c>Span&lt;byte&gt;</c> for the raw type and for the IDs of NetEvolve.Ids, StronglyTypedId and Vogen.
/// A string has nothing to format and is left out. Every benchmark formats the elements of an array into a reused buffer.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonSpanFormatBenchmarks
#pragma warning restore CA1515
{
    private const int Count = ComparisonValues.Count;

    private readonly char[] _chars = new char[64];
    private readonly byte[] _bytes = new byte[64];

    private readonly ComparisonData<int> _intRaw = new(i => ComparisonValues.IntValue(i));
    private readonly ComparisonData<IntId> _intIds = new(i => new IntId(ComparisonValues.IntValue(i)));
    private readonly ComparisonData<StronglyTypedIntId> _intStronglyTyped = new(i => new StronglyTypedIntId(
        ComparisonValues.IntValue(i)
    ));
    private readonly ComparisonData<VogenIntId> _intVogen = new(i => VogenIntId.From(ComparisonValues.IntValue(i)));
    private readonly ComparisonData<VogenNoValidationIntId> _intVogenNoValidation = new(i =>
        VogenNoValidationIntId.From(ComparisonValues.IntValue(i))
    );
    private readonly ComparisonData<Guid> _guidRaw = new(i => ComparisonValues.GuidValue(i));
    private readonly ComparisonData<GuidId> _guidIds = new(i => new GuidId(ComparisonValues.GuidValue(i)));
    private readonly ComparisonData<StronglyTypedGuidId> _guidStronglyTyped = new(i => new StronglyTypedGuidId(
        ComparisonValues.GuidValue(i)
    ));
    private readonly ComparisonData<VogenGuidId> _guidVogen = new(i => VogenGuidId.From(ComparisonValues.GuidValue(i)));
    private readonly ComparisonData<VogenNoValidationGuidId> _guidVogenNoValidation = new(i =>
        VogenNoValidationGuidId.From(ComparisonValues.GuidValue(i))
    );

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntRawChars() => ComparisonWorkloads.FormatChars(_intRaw.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with NetEvolve.Ids IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntIdsChars() => ComparisonWorkloads.FormatChars(_intIds.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntStronglyTypedChars() => ComparisonWorkloads.FormatChars(_intStronglyTyped.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntVogenChars() => ComparisonWorkloads.FormatChars(_intVogen.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntChars")]
    public int IntVogenNoValidationChars() => ComparisonWorkloads.FormatChars(_intVogenNoValidation.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntRawBytes() => ComparisonWorkloads.FormatBytes(_intRaw.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with NetEvolve.Ids IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntIdsBytes() => ComparisonWorkloads.FormatBytes(_intIds.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntStronglyTypedBytes() => ComparisonWorkloads.FormatBytes(_intStronglyTyped.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntVogenBytes() => ComparisonWorkloads.FormatBytes(_intVogen.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("IntBytes")]
    public int IntVogenNoValidationBytes() => ComparisonWorkloads.FormatBytes(_intVogenNoValidation.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidRawChars() => ComparisonWorkloads.FormatChars(_guidRaw.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with NetEvolve.Ids GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidIdsChars() => ComparisonWorkloads.FormatChars(_guidIds.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidStronglyTypedChars() => ComparisonWorkloads.FormatChars(_guidStronglyTyped.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidVogenChars() => ComparisonWorkloads.FormatChars(_guidVogen.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;char&gt; with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidChars")]
    public int GuidVogenNoValidationChars() => ComparisonWorkloads.FormatChars(_guidVogenNoValidation.A, _chars);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidRawBytes() => ComparisonWorkloads.FormatBytes(_guidRaw.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with NetEvolve.Ids GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidIdsBytes() => ComparisonWorkloads.FormatBytes(_guidIds.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidStronglyTypedBytes() => ComparisonWorkloads.FormatBytes(_guidStronglyTyped.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidVogenBytes() => ComparisonWorkloads.FormatBytes(_guidVogen.A, _bytes);

    /// <summary>Measures TryFormat into a Span&lt;byte&gt; (UTF-8) with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("GuidBytes")]
    public int GuidVogenNoValidationBytes() => ComparisonWorkloads.FormatBytes(_guidVogenNoValidation.A, _bytes);
}
