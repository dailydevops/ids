namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares <c>Equals</c> of the raw type and of the IDs of NetEvolve.Ids, StronglyTypedId and Vogen.
/// Every benchmark compares two arrays element by element, the second array holds distinct instances, so strings are compared by their characters.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonEqualityBenchmarks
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
    private readonly ComparisonData<string> _stringRaw = new(i => ComparisonValues.StringValue(i));
    private readonly ComparisonData<StringId> _stringIds = new(i => new StringId(ComparisonValues.StringValue(i)));
    private readonly ComparisonData<StronglyTypedStringId> _stringStronglyTyped = new(i => new StronglyTypedStringId(
        ComparisonValues.StringValue(i)
    ));
    private readonly ComparisonData<VogenStringId> _stringVogen = new(i =>
        VogenStringId.From(ComparisonValues.StringValue(i))
    );
    private readonly ComparisonData<VogenNoValidationStringId> _stringVogenNoValidation = new(i =>
        VogenNoValidationStringId.From(ComparisonValues.StringValue(i))
    );

    /// <summary>Measures Equals with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntRaw() => ComparisonWorkloads.Equal(_intRaw.A, _intRaw.B);

    /// <summary>Measures Equals with NetEvolve.Ids IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntIds() => ComparisonWorkloads.Equal(_intIds.A, _intIds.B);

    /// <summary>Measures Equals with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntStronglyTyped() => ComparisonWorkloads.Equal(_intStronglyTyped.A, _intStronglyTyped.B);

    /// <summary>Measures Equals with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntVogen() => ComparisonWorkloads.Equal(_intVogen.A, _intVogen.B);

    /// <summary>Measures Equals with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntVogenNoValidation() => ComparisonWorkloads.Equal(_intVogenNoValidation.A, _intVogenNoValidation.B);

    /// <summary>Measures Equals with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidRaw() => ComparisonWorkloads.Equal(_guidRaw.A, _guidRaw.B);

    /// <summary>Measures Equals with NetEvolve.Ids GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidIds() => ComparisonWorkloads.Equal(_guidIds.A, _guidIds.B);

    /// <summary>Measures Equals with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidStronglyTyped() => ComparisonWorkloads.Equal(_guidStronglyTyped.A, _guidStronglyTyped.B);

    /// <summary>Measures Equals with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidVogen() => ComparisonWorkloads.Equal(_guidVogen.A, _guidVogen.B);

    /// <summary>Measures Equals with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidVogenNoValidation() => ComparisonWorkloads.Equal(_guidVogenNoValidation.A, _guidVogenNoValidation.B);

    /// <summary>Measures Equals with the raw string.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringRaw() => ComparisonWorkloads.Equal(_stringRaw.A, _stringRaw.B);

    /// <summary>Measures Equals with NetEvolve.Ids StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringIds() => ComparisonWorkloads.Equal(_stringIds.A, _stringIds.B);

    /// <summary>Measures Equals with StronglyTypedId StronglyTypedStringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringStronglyTyped() => ComparisonWorkloads.Equal(_stringStronglyTyped.A, _stringStronglyTyped.B);

    /// <summary>Measures Equals with Vogen VogenStringId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringVogen() => ComparisonWorkloads.Equal(_stringVogen.A, _stringVogen.B);

    /// <summary>Measures Equals with Vogen VogenNoValidationStringId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringVogenNoValidation() =>
        ComparisonWorkloads.Equal(_stringVogenNoValidation.A, _stringVogenNoValidation.B);
}
