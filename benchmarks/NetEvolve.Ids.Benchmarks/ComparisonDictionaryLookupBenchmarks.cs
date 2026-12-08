namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares a dictionary lookup by key for the raw type and for the IDs of NetEvolve.Ids, StronglyTypedId and Vogen.
/// Every benchmark looks up all 1024 keys of the table in a fixed shuffled order; the keys are distinct instances of the stored keys.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonDictionaryLookupBenchmarks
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

    /// <summary>Measures a dictionary lookup with the raw int.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntRaw() => ComparisonWorkloads.Lookup(_intRaw.Table, _intRaw.Shuffled);

    /// <summary>Measures a dictionary lookup with NetEvolve.Ids IntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntIds() => ComparisonWorkloads.Lookup(_intIds.Table, _intIds.Shuffled);

    /// <summary>Measures a dictionary lookup with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntStronglyTyped() => ComparisonWorkloads.Lookup(_intStronglyTyped.Table, _intStronglyTyped.Shuffled);

    /// <summary>Measures a dictionary lookup with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntVogen() => ComparisonWorkloads.Lookup(_intVogen.Table, _intVogen.Shuffled);

    /// <summary>Measures a dictionary lookup with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Int")]
    public int IntVogenNoValidation() =>
        ComparisonWorkloads.Lookup(_intVogenNoValidation.Table, _intVogenNoValidation.Shuffled);

    /// <summary>Measures a dictionary lookup with the raw Guid.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidRaw() => ComparisonWorkloads.Lookup(_guidRaw.Table, _guidRaw.Shuffled);

    /// <summary>Measures a dictionary lookup with NetEvolve.Ids GuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidIds() => ComparisonWorkloads.Lookup(_guidIds.Table, _guidIds.Shuffled);

    /// <summary>Measures a dictionary lookup with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidStronglyTyped() => ComparisonWorkloads.Lookup(_guidStronglyTyped.Table, _guidStronglyTyped.Shuffled);

    /// <summary>Measures a dictionary lookup with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidVogen() => ComparisonWorkloads.Lookup(_guidVogen.Table, _guidVogen.Shuffled);

    /// <summary>Measures a dictionary lookup with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("Guid")]
    public int GuidVogenNoValidation() =>
        ComparisonWorkloads.Lookup(_guidVogenNoValidation.Table, _guidVogenNoValidation.Shuffled);

    /// <summary>Measures a dictionary lookup with the raw string.</summary>
    [Benchmark(Baseline = true, OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringRaw() => ComparisonWorkloads.Lookup(_stringRaw.Table, _stringRaw.Shuffled);

    /// <summary>Measures a dictionary lookup with NetEvolve.Ids StringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringIds() => ComparisonWorkloads.Lookup(_stringIds.Table, _stringIds.Shuffled);

    /// <summary>Measures a dictionary lookup with StronglyTypedId StronglyTypedStringId.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringStronglyTyped() =>
        ComparisonWorkloads.Lookup(_stringStronglyTyped.Table, _stringStronglyTyped.Shuffled);

    /// <summary>Measures a dictionary lookup with Vogen VogenStringId with its default configuration.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringVogen() => ComparisonWorkloads.Lookup(_stringVogen.Table, _stringVogen.Shuffled);

    /// <summary>Measures a dictionary lookup with Vogen VogenNoValidationStringId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark(OperationsPerInvoke = Count), BenchmarkCategory("String")]
    public int StringVogenNoValidation() =>
        ComparisonWorkloads.Lookup(_stringVogenNoValidation.Table, _stringVogenNoValidation.Shuffled);
}
