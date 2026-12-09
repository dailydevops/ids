namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares <c>ISpanParsable&lt;T&gt;.Parse</c> for the raw type and for the IDs of NetEvolve.Ids, StronglyTypedId and Vogen.
/// A string has nothing to parse and is left out. Every benchmark parses an array of texts into a reused result array.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonParseBenchmarks
#pragma warning restore CA1515
{
    private const int Count = ComparisonValues.Count;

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
    private readonly string[] _intTexts = ComparisonValues.Texts(ComparisonValues.IntValue);
    private readonly string[] _guidTexts = ComparisonValues.Texts(ComparisonValues.GuidValue);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public void IntRaw() => ComparisonWorkloads.Parse(_intTexts, _intRaw.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with NetEvolve.Ids IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public void IntIds() => ComparisonWorkloads.Parse(_intTexts, _intIds.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public void IntStronglyTyped() => ComparisonWorkloads.Parse(_intTexts, _intStronglyTyped.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public void IntVogen() => ComparisonWorkloads.Parse(_intTexts, _intVogen.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public void IntVogenNoValidation() => ComparisonWorkloads.Parse(_intTexts, _intVogenNoValidation.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public void GuidRaw() => ComparisonWorkloads.Parse(_guidTexts, _guidRaw.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with NetEvolve.Ids GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public void GuidIds() => ComparisonWorkloads.Parse(_guidTexts, _guidIds.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public void GuidStronglyTyped() => ComparisonWorkloads.Parse(_guidTexts, _guidStronglyTyped.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public void GuidVogen() => ComparisonWorkloads.Parse(_guidTexts, _guidVogen.Results);

    /// <summary>Measures Parse of a ReadOnlySpan&lt;char&gt; with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public void GuidVogenNoValidation() => ComparisonWorkloads.Parse(_guidTexts, _guidVogenNoValidation.Results);
}
