namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;
using System.Text.Json;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// The paths of an ID with a <c>NormalizeInput</c> method next to the same ID without one, whose generated code is the
/// same as before the hooks: creation, parsing, System.Text.Json and the read of the Entity Framework Core converter.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class HookBenchmarks
#pragma warning restore CA1515
{
    // Fields, not constants, so the JIT cannot fold the values.
    private readonly int _int = 123456;
    private readonly string _intText = "123456";
    private readonly string _string = "order-2024-000042-eu-west-1";
    private readonly byte[] _intJson = "123456"u8.ToArray();
    private readonly byte[] _stringJson = "\"order-2024-000042-eu-west-1\""u8.ToArray();

    private readonly Func<int, IntId> _readInt = new IntId.EfCoreValueConverter().ConvertFromProviderTyped;
    private readonly Func<int, HookedIntId> _readHookedInt =
        new HookedIntId.EfCoreValueConverter().ConvertFromProviderTyped;
    private readonly Func<string, StringId> _readString = new StringId.EfCoreValueConverter().ConvertFromProviderTyped;
    private readonly Func<string, HookedStringId> _readHookedString =
        new HookedStringId.EfCoreValueConverter().ConvertFromProviderTyped;

    /// <summary>Creates an int ID without a hook.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Create int")]
    public int CreateInt() => new IntId(_int).Value;

    /// <summary>Creates an int ID with a hook.</summary>
    [Benchmark, BenchmarkCategory("Create int")]
    public int CreateHookedInt() => new HookedIntId(_int).Value;

    /// <summary>Creates a string ID without a hook.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Create string")]
    public string CreateString() => new StringId(_string).Value;

    /// <summary>Creates a string ID with a hook.</summary>
    [Benchmark, BenchmarkCategory("Create string")]
    public string CreateHookedString() => new HookedStringId(_string).Value;

    /// <summary>Parses an int ID without a hook.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Parse int")]
    public int ParseInt() => IntId.Parse(_intText, CultureInfo.InvariantCulture).Value;

    /// <summary>Parses an int ID with a hook.</summary>
    [Benchmark, BenchmarkCategory("Parse int")]
    public int ParseHookedInt() => HookedIntId.Parse(_intText, CultureInfo.InvariantCulture).Value;

    /// <summary>Deserializes an int ID without a hook.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Json int")]
    public int JsonInt() => JsonSerializer.Deserialize<IntId>(_intJson).Value;

    /// <summary>Deserializes an int ID with a hook.</summary>
    [Benchmark, BenchmarkCategory("Json int")]
    public int JsonHookedInt() => JsonSerializer.Deserialize<HookedIntId>(_intJson).Value;

    /// <summary>Deserializes a string ID without a hook.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Json string")]
    public string JsonString() => JsonSerializer.Deserialize<StringId>(_stringJson).Value;

    /// <summary>Deserializes a string ID with a hook.</summary>
    [Benchmark, BenchmarkCategory("Json string")]
    public string JsonHookedString() => JsonSerializer.Deserialize<HookedStringId>(_stringJson).Value;

    /// <summary>Reads an int ID without a hook from a database value.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("EF Core int")]
    public int EfCoreInt() => _readInt(_int).Value;

    /// <summary>Reads an int ID with a hook from a database value.</summary>
    [Benchmark, BenchmarkCategory("EF Core int")]
    public int EfCoreHookedInt() => _readHookedInt(_int).Value;

    /// <summary>Reads a string ID without a hook from a database value.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("EF Core string")]
    public string EfCoreString() => _readString(_string).Value;

    /// <summary>Reads a string ID with a hook from a database value.</summary>
    [Benchmark, BenchmarkCategory("EF Core string")]
    public string EfCoreHookedString() => _readHookedString(_string).Value;
}
