namespace NetEvolve.Ids.Benchmarks;

using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Reads and writes the value with System.Text.Json, each direction on its own: a read deserializes prepared bytes,
/// a write serializes into a reused buffer, so an allocation of a write is the allocation of the converter.
/// The categories ending in <c>Property</c> and <c>Key</c> use the value as a property of an object and as a
/// dictionary key, the categories ending in <c>Quoted</c> read a number from a JSON string, the categories ending in
/// <c>WriteAsString</c> write a number as a JSON string (<see cref="JsonNumberHandling.WriteAsString"/>).
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class JsonBenchmarks : IDisposable
#pragma warning restore CA1515
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly JsonSerializerOptions AsString = new()
    {
        NumberHandling = JsonNumberHandling.WriteAsString,
    };
    private readonly ArrayBufferWriter<byte> _buffer = new(256);
    private readonly byte[] _quotedInt = "\"123456\""u8.ToArray();
    private readonly byte[] _quotedLong = "\"1234567890123\""u8.ToArray();
    private readonly int _int = 123456;
    private byte[] _intBytes = [];
    private readonly long _long = 1234567890123L;
    private byte[] _longBytes = [];
    private readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");
    private byte[] _guidBytes = [];
    private readonly ByteAether.Ulid.Ulid _ulid = ByteAether.Ulid.Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);
    private byte[] _ulidBytes = [];
    private readonly string _string = "order-2024-000042-eu-west-1";
    private byte[] _stringBytes = [];
    private readonly Named<int> _intProperty = new() { Id = 1, Value = 123456 };
    private readonly Named<IntId> _intIdProperty = new() { Id = 1, Value = new IntId(123456) };
    private byte[] _intPropertyBytes = [];
    private readonly Named<long> _longProperty = new() { Id = 1, Value = 1234567890123L };
    private readonly Named<LongId> _longIdProperty = new() { Id = 1, Value = new LongId(1234567890123L) };
    private readonly Dictionary<int, int> _intDictionary = new() { [123456] = 1 };
    private readonly Dictionary<IntId, int> _intIdDictionary = new() { [new IntId(123456)] = 1 };
    private byte[] _intDictionaryBytes = [];
    private readonly Named<Guid> _guidProperty = new() { Id = 1, Value = new("7f9619ff-8b86-d011-b42d-00c04fc964ff") };
    private readonly Named<GuidId> _guidIdProperty = new()
    {
        Id = 1,
        Value = new GuidId(new("7f9619ff-8b86-d011-b42d-00c04fc964ff")),
    };
    private byte[] _guidPropertyBytes = [];
    private readonly Dictionary<Guid, int> _guidDictionary = new()
    {
        [new("7f9619ff-8b86-d011-b42d-00c04fc964ff")] = 1,
    };
    private readonly Dictionary<GuidId, int> _guidIdDictionary = new()
    {
        [new GuidId(new("7f9619ff-8b86-d011-b42d-00c04fc964ff"))] = 1,
    };
    private byte[] _guidDictionaryBytes = [];
    private readonly Named<string> _stringProperty = new() { Id = 1, Value = "order-2024-000042-eu-west-1" };
    private readonly Named<StringId> _stringIdProperty = new()
    {
        Id = 1,
        Value = new StringId("order-2024-000042-eu-west-1"),
    };
    private byte[] _stringPropertyBytes = [];
    private readonly Dictionary<string, int> _stringDictionary = new() { ["order-2024-000042-eu-west-1"] = 1 };
    private readonly Dictionary<StringId, int> _stringIdDictionary = new()
    {
        [new StringId("order-2024-000042-eu-west-1")] = 1,
    };
    private byte[] _stringDictionaryBytes = [];
    private Utf8JsonWriter? _writer;

    /// <summary>Prepares the bytes to read and the writer to write into.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _intBytes = JsonSerializer.SerializeToUtf8Bytes(_int);
        _longBytes = JsonSerializer.SerializeToUtf8Bytes(_long);
        _guidBytes = JsonSerializer.SerializeToUtf8Bytes(_guid);
        _ulidBytes = JsonSerializer.SerializeToUtf8Bytes(_ulid);
        _stringBytes = JsonSerializer.SerializeToUtf8Bytes(_string);
        _intPropertyBytes = JsonSerializer.SerializeToUtf8Bytes(_intProperty);
        _intDictionaryBytes = JsonSerializer.SerializeToUtf8Bytes(_intDictionary);
        _guidPropertyBytes = JsonSerializer.SerializeToUtf8Bytes(_guidProperty);
        _guidDictionaryBytes = JsonSerializer.SerializeToUtf8Bytes(_guidDictionary);
        _stringPropertyBytes = JsonSerializer.SerializeToUtf8Bytes(_stringProperty);
        _stringDictionaryBytes = JsonSerializer.SerializeToUtf8Bytes(_stringDictionary);
        _writer = new Utf8JsonWriter(_buffer);
    }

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

    /// <summary>Measures reading the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public int IntRaw() => JsonSerializer.Deserialize<int>(_intBytes);

    /// <summary>Measures reading the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public int IntId() => JsonSerializer.Deserialize<IntId>(_intBytes).Value;

    /// <summary>Measures writing the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntWrite")]
    public int IntRawWrite() => Write(_int);

    /// <summary>Measures writing the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("IntWrite")]
    public int IntIdWrite() => Write(new IntId(_int));

    /// <summary>Measures reading the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Long")]
    public long LongRaw() => JsonSerializer.Deserialize<long>(_longBytes);

    /// <summary>Measures reading the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("Long")]
    public long LongId() => JsonSerializer.Deserialize<LongId>(_longBytes).Value;

    /// <summary>Measures writing the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("LongWrite")]
    public int LongRawWrite() => Write(_long);

    /// <summary>Measures writing the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("LongWrite")]
    public int LongIdWrite() => Write(new LongId(_long));

    /// <summary>Measures reading the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public Guid GuidRaw() => JsonSerializer.Deserialize<Guid>(_guidBytes);

    /// <summary>Measures reading the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public Guid GuidId() => JsonSerializer.Deserialize<GuidId>(_guidBytes).Value;

    /// <summary>Measures writing the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidWrite")]
    public int GuidRawWrite() => Write(_guid);

    /// <summary>Measures writing the generated GuidId.</summary>
    [Benchmark, BenchmarkCategory("GuidWrite")]
    public int GuidIdWrite() => Write(new GuidId(_guid));

    /// <summary>Measures reading the raw ByteAether.Ulid.Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Ulid")]
    public ByteAether.Ulid.Ulid UlidRaw() => JsonSerializer.Deserialize<ByteAether.Ulid.Ulid>(_ulidBytes);

    /// <summary>Measures reading the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("Ulid")]
    public ByteAether.Ulid.Ulid UlidId() => JsonSerializer.Deserialize<UlidId>(_ulidBytes).Value;

    /// <summary>Measures writing the raw ByteAether.Ulid.Ulid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("UlidWrite")]
    public int UlidRawWrite() => Write(_ulid);

    /// <summary>Measures writing the generated UlidId.</summary>
    [Benchmark, BenchmarkCategory("UlidWrite")]
    public int UlidIdWrite() => Write(new UlidId(_ulid));

    /// <summary>Measures reading the raw string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public string? StringRaw() => JsonSerializer.Deserialize<string>(_stringBytes);

    /// <summary>Measures reading the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public string? StringId() => JsonSerializer.Deserialize<StringId>(_stringBytes).Value;

    /// <summary>Measures writing the raw string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringWrite")]
    public int StringRawWrite() => Write(_string);

    /// <summary>Measures writing the generated StringId.</summary>
    [Benchmark, BenchmarkCategory("StringWrite")]
    public int StringIdWrite() => Write(new StringId(_string));

    /// <summary>Measures reading a number in a JSON string into the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntQuoted")]
    public int IntRawQuoted() => JsonSerializer.Deserialize<int>(_quotedInt, Web);

    /// <summary>Measures reading a number in a JSON string into the generated IntId.</summary>
    [Benchmark, BenchmarkCategory("IntQuoted")]
    public int IntIdQuoted() => JsonSerializer.Deserialize<IntId>(_quotedInt, Web).Value;

    /// <summary>Measures reading a number in a JSON string into the raw long.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("LongQuoted")]
    public long LongRawQuoted() => JsonSerializer.Deserialize<long>(_quotedLong, Web);

    /// <summary>Measures reading a number in a JSON string into the generated LongId.</summary>
    [Benchmark, BenchmarkCategory("LongQuoted")]
    public long LongIdQuoted() => JsonSerializer.Deserialize<LongId>(_quotedLong, Web).Value;

    /// <summary>Measures reading the raw int as a property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntProperty")]
    public int IntPropertyRaw() => JsonSerializer.Deserialize<Named<int>>(_intPropertyBytes)!.Id;

    /// <summary>Measures reading the generated IntId as a property.</summary>
    [Benchmark, BenchmarkCategory("IntProperty")]
    public int IntPropertyId() => JsonSerializer.Deserialize<Named<IntId>>(_intPropertyBytes)!.Id;

    /// <summary>Measures writing the raw int as a property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntPropertyWrite")]
    public int IntPropertyRawWrite() => Write(_intProperty);

    /// <summary>Measures writing the generated IntId as a property.</summary>
    [Benchmark, BenchmarkCategory("IntPropertyWrite")]
    public int IntPropertyIdWrite() => Write(_intIdProperty);

    /// <summary>Measures reading the raw int as a dictionary key.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntKey")]
    public int IntKeyRaw() => JsonSerializer.Deserialize<Dictionary<int, int>>(_intDictionaryBytes)!.Count;

    /// <summary>Measures reading the generated IntId as a dictionary key.</summary>
    [Benchmark, BenchmarkCategory("IntKey")]
    public int IntKeyId() => JsonSerializer.Deserialize<Dictionary<IntId, int>>(_intDictionaryBytes)!.Count;

    /// <summary>Measures writing the raw int as a dictionary key.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntKeyWrite")]
    public int IntKeyRawWrite() => Write(_intDictionary);

    /// <summary>Measures writing the generated IntId as a dictionary key.</summary>
    [Benchmark, BenchmarkCategory("IntKeyWrite")]
    public int IntKeyIdWrite() => Write(_intIdDictionary);

    /// <summary>Measures reading the raw Guid as a property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidProperty")]
    public int GuidPropertyRaw() => JsonSerializer.Deserialize<Named<Guid>>(_guidPropertyBytes)!.Id;

    /// <summary>Measures reading the generated GuidId as a property.</summary>
    [Benchmark, BenchmarkCategory("GuidProperty")]
    public int GuidPropertyId() => JsonSerializer.Deserialize<Named<GuidId>>(_guidPropertyBytes)!.Id;

    /// <summary>Measures writing the raw Guid as a property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidPropertyWrite")]
    public int GuidPropertyRawWrite() => Write(_guidProperty);

    /// <summary>Measures writing the generated GuidId as a property.</summary>
    [Benchmark, BenchmarkCategory("GuidPropertyWrite")]
    public int GuidPropertyIdWrite() => Write(_guidIdProperty);

    /// <summary>Measures reading the raw Guid as a dictionary key.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidKey")]
    public int GuidKeyRaw() => JsonSerializer.Deserialize<Dictionary<Guid, int>>(_guidDictionaryBytes)!.Count;

    /// <summary>Measures reading the generated GuidId as a dictionary key.</summary>
    [Benchmark, BenchmarkCategory("GuidKey")]
    public int GuidKeyId() => JsonSerializer.Deserialize<Dictionary<GuidId, int>>(_guidDictionaryBytes)!.Count;

    /// <summary>Measures writing the raw Guid as a dictionary key.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("GuidKeyWrite")]
    public int GuidKeyRawWrite() => Write(_guidDictionary);

    /// <summary>Measures writing the generated GuidId as a dictionary key.</summary>
    [Benchmark, BenchmarkCategory("GuidKeyWrite")]
    public int GuidKeyIdWrite() => Write(_guidIdDictionary);

    /// <summary>Measures reading the raw string as a property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringProperty")]
    public int StringPropertyRaw() => JsonSerializer.Deserialize<Named<string>>(_stringPropertyBytes)!.Id;

    /// <summary>Measures reading the generated StringId as a property.</summary>
    [Benchmark, BenchmarkCategory("StringProperty")]
    public int StringPropertyId() => JsonSerializer.Deserialize<Named<StringId>>(_stringPropertyBytes)!.Id;

    /// <summary>Measures writing the raw string as a property.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringPropertyWrite")]
    public int StringPropertyRawWrite() => Write(_stringProperty);

    /// <summary>Measures writing the generated StringId as a property.</summary>
    [Benchmark, BenchmarkCategory("StringPropertyWrite")]
    public int StringPropertyIdWrite() => Write(_stringIdProperty);

    /// <summary>Measures reading the raw string as a dictionary key.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringKey")]
    public int StringKeyRaw() => JsonSerializer.Deserialize<Dictionary<string, int>>(_stringDictionaryBytes)!.Count;

    /// <summary>Measures reading the generated StringId as a dictionary key.</summary>
    [Benchmark, BenchmarkCategory("StringKey")]
    public int StringKeyId() => JsonSerializer.Deserialize<Dictionary<StringId, int>>(_stringDictionaryBytes)!.Count;

    /// <summary>Measures writing the raw string as a dictionary key.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("StringKeyWrite")]
    public int StringKeyRawWrite() => Write(_stringDictionary);

    /// <summary>Measures writing the generated StringId as a dictionary key.</summary>
    [Benchmark, BenchmarkCategory("StringKeyWrite")]
    public int StringKeyIdWrite() => Write(_stringIdDictionary);

    /// <summary>Measures writing the raw int as a JSON string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntWriteAsString")]
    public int IntRawWriteAsString() => Write(_int, AsString);

    /// <summary>Measures writing the generated IntId as a JSON string.</summary>
    [Benchmark, BenchmarkCategory("IntWriteAsString")]
    public int IntIdWriteAsString() => Write(new IntId(_int), AsString);

    /// <summary>Measures writing the raw long as a JSON string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("LongWriteAsString")]
    public int LongRawWriteAsString() => Write(_long, AsString);

    /// <summary>Measures writing the generated LongId as a JSON string.</summary>
    [Benchmark, BenchmarkCategory("LongWriteAsString")]
    public int LongIdWriteAsString() => Write(new LongId(_long), AsString);

    /// <summary>Measures writing the raw int as a property in a JSON string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("IntPropertyWriteAsString")]
    public int IntPropertyRawWriteAsString() => Write(_intProperty, AsString);

    /// <summary>Measures writing the generated IntId as a property in a JSON string.</summary>
    [Benchmark, BenchmarkCategory("IntPropertyWriteAsString")]
    public int IntPropertyIdWriteAsString() => Write(_intIdProperty, AsString);

    /// <summary>Measures writing the raw long as a property in a JSON string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("LongPropertyWriteAsString")]
    public int LongPropertyRawWriteAsString() => Write(_longProperty, AsString);

    /// <summary>Measures writing the generated LongId as a property in a JSON string.</summary>
    [Benchmark, BenchmarkCategory("LongPropertyWriteAsString")]
    public int LongPropertyIdWriteAsString() => Write(_longIdProperty, AsString);

    private int Write<T>(T value, JsonSerializerOptions? options = null)
    {
        _buffer.ResetWrittenCount();
        _writer!.Reset(_buffer);
        JsonSerializer.Serialize(_writer, value, options);
        _writer.Flush();
        return _buffer.WrittenCount;
    }
}
