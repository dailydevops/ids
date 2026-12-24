namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;
using System.Text.Json;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Compares IDs that normalize and validate their value: the raw value with the rules of <see cref="CheckRules"/> written by
/// hand, NetEvolve.Ids and Vogen with the same rules. Every row takes the same valid, already normalized input and returns the
/// value: creation, <c>TryCreate</c> (Vogen: <c>TryFrom</c>), parsing and reading with System.Text.Json.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonHookBenchmarks
#pragma warning restore CA1515
{
    // Fields, not constants, so the JIT cannot fold the values.
    private readonly int _int = 123456;
    private readonly Guid _guid = new("0f8fad5b-d9cb-469f-a165-70867728950e");
    private readonly string _string = "order-2024-000042-eu-west-1";
    private readonly string _intText = "123456";
    private readonly string _guidText = "0f8fad5b-d9cb-469f-a165-70867728950e";
    private readonly byte[] _intJson = "123456"u8.ToArray();
    private readonly byte[] _guidJson = "\"0f8fad5b-d9cb-469f-a165-70867728950e\""u8.ToArray();
    private readonly byte[] _stringJson = "\"order-2024-000042-eu-west-1\""u8.ToArray();

    /// <summary>Creates: the raw value of type <see cref="int"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntCreate")]
    public int IntRawCreate() => CheckRules.Create(_int);

    /// <summary>Creates: the NetEvolve.Ids ID of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntCreate")]
    public int IntIdsCreate() => new CheckedIntId(_int).Value;

    /// <summary>Creates: the Vogen value object of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntCreate")]
    public int IntVogenCreate() => VogenCheckedIntId.From(_int).Value;

    /// <summary>Creates without an exception: the raw value of type <see cref="int"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntTryCreate")]
    public int IntRawTryCreate() => CheckRules.TryCreate(_int, out var value) ? value : 0;

    /// <summary>Creates without an exception: the NetEvolve.Ids ID of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntTryCreate")]
    public int IntIdsTryCreate() => CheckedIntId.TryCreate(_int, out var id, out _) ? id.Value : 0;

    /// <summary>Creates without an exception: the Vogen value object of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntTryCreate")]
    public int IntVogenTryCreate() => VogenCheckedIntId.TryFrom(_int, out var id) ? id.Value : 0;

    /// <summary>Parses: the raw value of type <see cref="int"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntParse")]
    public int IntRawParse() => CheckRules.Create(int.Parse(_intText, CultureInfo.InvariantCulture));

    /// <summary>Parses: the NetEvolve.Ids ID of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntParse")]
    public int IntIdsParse() => CheckedIntId.Parse(_intText, CultureInfo.InvariantCulture).Value;

    /// <summary>Parses: the Vogen value object of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntParse")]
    public int IntVogenParse() => VogenCheckedIntId.Parse(_intText, CultureInfo.InvariantCulture).Value;

    /// <summary>Reads from JSON: the raw value of type <see cref="int"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntJson")]
    public int IntRawJson() => CheckRules.Create(JsonSerializer.Deserialize<int>(_intJson));

    /// <summary>Reads from JSON: the NetEvolve.Ids ID of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntJson")]
    public int IntIdsJson() => JsonSerializer.Deserialize<CheckedIntId>(_intJson).Value;

    /// <summary>Reads from JSON: the Vogen value object of type <see cref="int"/>.</summary>
    [Benchmark, BenchmarkCategory("IntJson")]
    public int IntVogenJson() => JsonSerializer.Deserialize<VogenCheckedIntId>(_intJson).Value;

    /// <summary>Creates: the raw value of type <see cref="Guid"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidCreate")]
    public Guid GuidRawCreate() => CheckRules.Create(_guid);

    /// <summary>Creates: the NetEvolve.Ids ID of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidCreate")]
    public Guid GuidIdsCreate() => new CheckedGuidId(_guid).Value;

    /// <summary>Creates: the Vogen value object of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidCreate")]
    public Guid GuidVogenCreate() => VogenCheckedGuidId.From(_guid).Value;

    /// <summary>Creates without an exception: the raw value of type <see cref="Guid"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidTryCreate")]
    public Guid GuidRawTryCreate() => CheckRules.TryCreate(_guid, out var value) ? value : Guid.Empty;

    /// <summary>Creates without an exception: the NetEvolve.Ids ID of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidTryCreate")]
    public Guid GuidIdsTryCreate() => CheckedGuidId.TryCreate(_guid, out var id, out _) ? id.Value : Guid.Empty;

    /// <summary>Creates without an exception: the Vogen value object of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidTryCreate")]
    public Guid GuidVogenTryCreate() => VogenCheckedGuidId.TryFrom(_guid, out var id) ? id.Value : Guid.Empty;

    /// <summary>Parses: the raw value of type <see cref="Guid"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidParse")]
    public Guid GuidRawParse() => CheckRules.Create(Guid.Parse(_guidText, CultureInfo.InvariantCulture));

    /// <summary>Parses: the NetEvolve.Ids ID of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidParse")]
    public Guid GuidIdsParse() => CheckedGuidId.Parse(_guidText, CultureInfo.InvariantCulture).Value;

    /// <summary>Parses: the Vogen value object of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidParse")]
    public Guid GuidVogenParse() => VogenCheckedGuidId.Parse(_guidText, CultureInfo.InvariantCulture).Value;

    /// <summary>Reads from JSON: the raw value of type <see cref="Guid"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidJson")]
    public Guid GuidRawJson() => CheckRules.Create(JsonSerializer.Deserialize<Guid>(_guidJson));

    /// <summary>Reads from JSON: the NetEvolve.Ids ID of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidJson")]
    public Guid GuidIdsJson() => JsonSerializer.Deserialize<CheckedGuidId>(_guidJson).Value;

    /// <summary>Reads from JSON: the Vogen value object of type <see cref="Guid"/>.</summary>
    [Benchmark, BenchmarkCategory("GuidJson")]
    public Guid GuidVogenJson() => JsonSerializer.Deserialize<VogenCheckedGuidId>(_guidJson).Value;

    /// <summary>Creates: the raw value of type <see cref="string"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringCreate")]
    public string StringRawCreate() => CheckRules.Create(_string);

    /// <summary>Creates: the NetEvolve.Ids ID of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringCreate")]
    public string StringIdsCreate() => new CheckedStringId(_string).Value;

    /// <summary>Creates: the Vogen value object of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringCreate")]
    public string StringVogenCreate() => VogenCheckedStringId.From(_string).Value;

    /// <summary>Creates without an exception: the raw value of type <see cref="string"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringTryCreate")]
    public string StringRawTryCreate() => CheckRules.TryCreate(_string, out var value) ? value : string.Empty;

    /// <summary>Creates without an exception: the NetEvolve.Ids ID of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringTryCreate")]
    public string StringIdsTryCreate() =>
        CheckedStringId.TryCreate(_string, out var id, out _) ? id.Value : string.Empty;

    /// <summary>Creates without an exception: the Vogen value object of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringTryCreate")]
    public string StringVogenTryCreate() => VogenCheckedStringId.TryFrom(_string, out var id) ? id.Value : string.Empty;

    /// <summary>Parses: the raw value of type <see cref="string"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringParse")]
    public string StringRawParse() => CheckRules.Create(_string);

    /// <summary>Parses: the NetEvolve.Ids ID of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringParse")]
    public string StringIdsParse() => CheckedStringId.Parse(_string, CultureInfo.InvariantCulture).Value;

    /// <summary>Parses: the Vogen value object of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringParse")]
    public string StringVogenParse() => VogenCheckedStringId.Parse(_string, CultureInfo.InvariantCulture).Value;

    /// <summary>Reads from JSON: the raw value of type <see cref="string"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringJson")]
    public string StringRawJson() => CheckRules.Create(JsonSerializer.Deserialize<string>(_stringJson)!);

    /// <summary>Reads from JSON: the NetEvolve.Ids ID of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringJson")]
    public string StringIdsJson() => JsonSerializer.Deserialize<CheckedStringId>(_stringJson).Value;

    /// <summary>Reads from JSON: the Vogen value object of type <see cref="string"/>.</summary>
    [Benchmark, BenchmarkCategory("StringJson")]
    public string StringVogenJson() => JsonSerializer.Deserialize<VogenCheckedStringId>(_stringJson).Value;
}
