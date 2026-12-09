namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares <c>GetHashCode</c> of the raw type and of the IDs of NetEvolve.Ids, StronglyTypedId and Vogen, over an array of 1024 values.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonHashCodeBenchmarks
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

    /// <summary>Measures GetHashCode with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntRaw() => ComparisonWorkloads.Hash(_intRaw.A);

    /// <summary>Measures GetHashCode with NetEvolve.Ids IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntIds() => ComparisonWorkloads.Hash(_intIds.A);

    /// <summary>Measures GetHashCode with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntStronglyTyped() => ComparisonWorkloads.Hash(_intStronglyTyped.A);

    /// <summary>Measures GetHashCode with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntVogen() => ComparisonWorkloads.Hash(_intVogen.A);

    /// <summary>Measures GetHashCode with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntVogenNoValidation() => ComparisonWorkloads.Hash(_intVogenNoValidation.A);

    /// <summary>Measures GetHashCode with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidRaw() => ComparisonWorkloads.Hash(_guidRaw.A);

    /// <summary>Measures GetHashCode with NetEvolve.Ids GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidIds() => ComparisonWorkloads.Hash(_guidIds.A);

    /// <summary>Measures GetHashCode with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidStronglyTyped() => ComparisonWorkloads.Hash(_guidStronglyTyped.A);

    /// <summary>Measures GetHashCode with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidVogen() => ComparisonWorkloads.Hash(_guidVogen.A);

    /// <summary>Measures GetHashCode with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidVogenNoValidation() => ComparisonWorkloads.Hash(_guidVogenNoValidation.A);

    /// <summary>Measures GetHashCode with the raw string.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringRaw() => ComparisonWorkloads.Hash(_stringRaw.A);

    /// <summary>Measures GetHashCode with NetEvolve.Ids StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringIds() => ComparisonWorkloads.Hash(_stringIds.A);

    /// <summary>Measures GetHashCode with StronglyTypedId StronglyTypedStringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringStronglyTyped() => ComparisonWorkloads.Hash(_stringStronglyTyped.A);

    /// <summary>Measures GetHashCode with Vogen VogenStringId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringVogen() => ComparisonWorkloads.Hash(_stringVogen.A);

    /// <summary>Measures GetHashCode with Vogen VogenNoValidationStringId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringVogenNoValidation() => ComparisonWorkloads.Hash(_stringVogenNoValidation.A);
}
