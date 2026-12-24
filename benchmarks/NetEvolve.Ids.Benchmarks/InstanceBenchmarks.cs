namespace NetEvolve.Ids.Benchmarks;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Reading a pre-set instance, a property that creates the value, next to <c>Empty</c> and to a static field that holds it.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class InstanceBenchmarks
#pragma warning restore CA1515
{
    // Compared with a field, so the value is used and the JIT cannot fold it.
    private readonly InstanceIntId _int = new(1);
    private readonly InstanceGuidId _guid = new(new System.Guid("01234567-89ab-cdef-8123-456789abcdef"));

    /// <summary>Reads <c>Empty</c> of an int ID.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("int")]
    public bool EmptyInt() => InstanceIntId.Empty == _int;

    /// <summary>Reads a pre-set instance of an int ID.</summary>
    [Benchmark, BenchmarkCategory("int")]
    public bool InstanceInt() => InstanceIntId.System == _int;

    /// <summary>Reads a static field of an int ID.</summary>
    [Benchmark, BenchmarkCategory("int")]
    public bool FieldInt() => InstanceIntId.SystemField == _int;

    /// <summary>Reads <c>Empty</c> of a Guid ID.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public bool EmptyGuid() => InstanceGuidId.Empty == _guid;

    /// <summary>Reads a pre-set instance of a Guid ID.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool InstanceGuid() => InstanceGuidId.System == _guid;

    /// <summary>Reads a static field of a Guid ID.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool FieldGuid() => InstanceGuidId.SystemField == _guid;
}
