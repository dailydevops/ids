namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;

public class SystemTextJsonConverterTests
{
    private const string HintSuffix = ".SystemTextJson.g.cs";

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<int>] public partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<System.Guid>] internal partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<long>] internal partial struct OrderId; } }",
            cancellationToken
        );

    [Test]
    public async Task Converter_JsonNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withJson: false, cancellationToken);

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Converter_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withJson: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Converter_InvalidDeclaration_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withJson: true, cancellationToken);

        _ = await Assert.That(sources.Where(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    [Arguments("int", "42")]
    [Arguments("long", "42L")]
    [Arguments("System.Guid", "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")")]
    public async Task Json_IsByteIdenticalToTheRawValue(
        string backing,
        string value,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, value, cancellationToken);

        var pairs = (string[][])probe.GetMethod("Compare")!.Invoke(null, null)!;

        _ = await Assert.That(pairs.Length).IsGreaterThan(0);
        foreach (var pair in pairs)
        {
            _ = await Assert.That(pair[0]).IsEqualTo(pair[1]);
        }

        // Guard against a vacuous comparison: the ID is the bare value, not an object.
        _ = await Assert.That(pairs[0][0]).DoesNotStartWith("{");
    }

    [Test]
    [Arguments("int", "42")]
    [Arguments("long", "42L")]
    [Arguments("System.Guid", "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")")]
    public async Task Json_RoundTrips(string backing, string value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, value, cancellationToken);

        var result = (bool)probe.GetMethod("RoundTrip")!.Invoke(null, null)!;

        _ = await Assert.That(result).IsTrue();
    }

    [Test]
    [Arguments("int", "42", 0L)]
    [Arguments("long", "42L", 0L)]
    [Arguments("System.Guid", "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")", 0L)]
    // A string key read into an ID allocates 32 bytes more per key than a raw string key, which the README documents.
    [Arguments("string", "\"abc\"", 32L)]
    public async Task Json_AllocatesNoMoreThanTheRawValue(
        string backing,
        string value,
        long extraPerKey,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, value, cancellationToken);

        var bytes = (long[])probe.GetMethod("Allocations")!.Invoke(null, null)!;

        // [id write, raw write, id read, raw read, id read of a quoted value, raw read of a quoted value]
        _ = await Assert.That(bytes[0]).IsLessThanOrEqualTo(bytes[1]);
        _ = await Assert.That(bytes[2]).IsLessThanOrEqualTo(bytes[3] + extraPerKey);
        _ = await Assert.That(bytes[4]).IsLessThanOrEqualTo(bytes[5]);
    }

    [Test]
    [Arguments("byte")]
    [Arguments("sbyte")]
    [Arguments("short")]
    [Arguments("ushort")]
    [Arguments("int")]
    [Arguments("uint")]
    [Arguments("long")]
    [Arguments("ulong")]
    public async Task Json_NumberInAString_ReadsLikeTheRawValue(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using System;
            using System.Buffers;
            using System.Linq;
            using System.Collections.Generic;
            using System.Text.Json;
            using System.Text.Json.Serialization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                public static class Probe
                {
                    private static readonly JsonSerializerOptions Strings = new() { NumberHandling = JsonNumberHandling.AllowReadingFromString };

                    // The outcome of the raw value and of the ID for the same input, [raw, id].
                    public static string[][] Outcomes() =>
                    [
                        ..new[]
                        {
                            "\"7\"", "\"x\"", "\" 7\"", "\"7 \"", "\"+7\"", "\"-7\"", "\"7.0\"", "\"\"", "7",
                            "\"\\u0037\"", "\"1\\u0030\"", "\"\\u00207\"", "\"7\\u0020\"", "\"\\u002b7\"", "\"\\u0078\"",
                            "\"99999999999999999999\"", "\"-99999999999999999999\"", "\"\u0667\"", "\"0x7\"", "\"1,0\"", "\"7\\n\"",
                        }.SelectMany(json => new[]
                        {
                            new[] { Run<{{backing}}>(json, Strings), Run<OrderId>(json, Strings) },
                            new[] { Run<{{backing}}>(json, null), Run<OrderId>(json, null) },
                        }),
                        new[] { Run<List<{{backing}}>>("[\"7\",\"8\"]", Strings), Run<List<OrderId>>("[\"7\",\"8\"]", Strings) },
                        // A value that spans several segments (HasValueSequence) takes the slow path, at every split point.
                        ..new[] { "\"12\"", "\"1\\u0032\"", "\" 12\"", "\"x2\"" }.SelectMany(json =>
                            Enumerable.Range(1, json.Length - 1).SelectMany(at => new[]
                            {
                                new[] { RunSplit<{{backing}}>(json, at, Strings), RunSplit<OrderId>(json, at, Strings) },
                                new[] { RunSplit<{{backing}}>(json, at, Strings), RunConverterSplit(json, at, Strings) },
                            })),
                    ];

                    private sealed class Segment : ReadOnlySequenceSegment<byte>
                    {
                        public Segment(ReadOnlyMemory<byte> memory) => Memory = memory;
                        public Segment Append(ReadOnlyMemory<byte> memory)
                        {
                            var next = new Segment(memory) { RunningIndex = RunningIndex + Memory.Length };
                            Next = next;
                            return next;
                        }
                    }

                    private static Utf8JsonReader Split(string json, int at)
                    {
                        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
                        var first = new Segment(bytes.AsMemory(0, at));
                        var last = first.Append(bytes.AsMemory(at));
                        return new Utf8JsonReader(new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length));
                    }

                    // Calls the converter itself, because the serializer hands a converter a contiguous copy of a split value.
                    private static string RunConverterSplit(string json, int at, JsonSerializerOptions options)
                    {
                        try
                        {
                            var reader = Split(json, at);
                            _ = reader.Read();
                            return Render(new OrderId.SystemTextJsonConverter().Read(ref reader, typeof(OrderId), options));
                        }
                        // The serializer reports a failed parse as a JsonException; the converter alone lets it through.
                        catch (Exception exception) when (exception is FormatException or OverflowException or InvalidOperationException) { return nameof(JsonException); }
                        catch (Exception exception) { return exception.GetType().Name; }
                    }

                    private static string RunSplit<T>(string json, int at, JsonSerializerOptions options)
                    {
                        try
                        {
                            var reader = Split(json, at);
                            return Render(JsonSerializer.Deserialize<T>(ref reader, options));
                        }
                        catch (Exception exception) { return exception.GetType().Name; }
                    }

                    private static string Run<T>(string json, JsonSerializerOptions? options)
                    {
                        try { return Render(JsonSerializer.Deserialize<T>(json, options)); }
                        catch (Exception exception) { return exception.GetType().Name; }
                    }

                    private static string Render(object? value) =>
                        value switch
                        {
                            null => "null",
                            OrderId id => id.Value.ToString(),
                            System.Collections.IEnumerable items => string.Join(",", items.Cast<object>().Select(Render)),
                            _ => value.ToString()!,
                        };
                }
            }
            """,
            cancellationToken
        );

        var pairs = (string[][])
            assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Outcomes")!.Invoke(null, null)!;

        foreach (var pair in pairs)
        {
            _ = await Assert.That(pair[1]).IsEqualTo(pair[0]);
        }

        // Guard against a vacuous comparison: the string "7" does read as a number with the option on.
        _ = await Assert.That(pairs[0][0]).IsEqualTo("7");
    }

    [Test]
    [Arguments("int", "42")]
    [Arguments("System.Guid", "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")")]
    [Arguments("string", "\"abc\"")]
    public async Task Json_NullIntoNonNullableId_ThrowsJsonException(
        string backing,
        string value,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, value, cancellationToken);

        var exceptions = (string[])probe.GetMethod("NullExceptions")!.Invoke(null, null)!;

        // [top level, property, collection element]
        _ = await Assert.That(string.Join(",", exceptions)).IsEqualTo("JsonException,JsonException,JsonException");

        // A nullable ID keeps mapping null to null.
        _ = await Assert.That((bool)probe.GetMethod("RoundTrip")!.Invoke(null, null)!).IsTrue();
    }

    [Test]
    public async Task Converter_UserDeclaredNestedType_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System;
            using System.Text.Json;
            using System.Text.Json.Serialization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>]
                public partial struct OrderId
                {
                    public sealed class SystemTextJsonConverter : JsonConverter<OrderId>
                    {
                        public override OrderId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
                            new OrderId(reader.GetInt32() - 1000);

                        public override void Write(Utf8JsonWriter writer, OrderId value, JsonSerializerOptions options) =>
                            writer.WriteNumberValue(value.Value + 1000);
                    }
                }
                public static class Probe
                {
                    public static string Run() =>
                        JsonSerializer.Serialize(new OrderId(5)) + "|" + JsonSerializer.Deserialize<OrderId>("1007").Value;
                }
            }
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("1005|7");
    }

    [Test]
    public async Task Converter_UserAppliedAttribute_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System;
            using System.Text.Json;
            using System.Text.Json.Serialization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>]
                public partial struct OrderId;

                [JsonConverterAttribute(typeof(CustomConverter))]
                public partial struct OrderId;

                public sealed class CustomConverter : JsonConverter<OrderId>
                {
                    public override OrderId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
                        new OrderId(reader.GetInt32() - 1000);

                    public override void Write(Utf8JsonWriter writer, OrderId value, JsonSerializerOptions options) =>
                        writer.WriteNumberValue(value.Value + 1000);
                }
                public static class Probe
                {
                    public static string Run() =>
                        JsonSerializer.Serialize(new OrderId(5)) + "|" + JsonSerializer.Deserialize<OrderId>("1007").Value;
                }
            }
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("1005|7");
    }

    private static Type LoadProbe(string backing, string value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using System;
            using System.Buffers;
            using System.Collections.Generic;
            using System.Text;
            using System.Text.Json;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                public sealed class Holder { public OrderId Id { get; set; } public OrderId? Parent { get; set; } }
                public sealed class RawHolder { public {{backing}} Id { get; set; } = default!; public {{backing}}? Parent { get; set; } }
                public static class Probe
                {
                    private static string J<T>(T value) => JsonSerializer.Serialize(value);

                    public static string[][] Compare()
                    {
                        var raw = {{value}};
                        var id = new OrderId(raw);
                        return
                        [
                            [J(id), J(raw)],
                            [J((OrderId?)id), J(({{backing}}?)raw)],
                            [J((OrderId?)null), J(({{backing}}?)null)],
                            [J(new[] { id, id }), J(new[] { raw, raw })],
                            [J(new List<OrderId?> { id, null }), J(new List<{{backing}}?> { raw, null })],
                            [J(new Dictionary<OrderId, int> { [id] = 1 }), J(new Dictionary<{{backing}}, int> { [raw] = 1 })],
                            [J(new Holder { Id = id, Parent = id }), J(new RawHolder { Id = raw, Parent = raw })],
                            [J(new Holder { Id = id }), J(new RawHolder { Id = raw })],
                        ];
                    }

                    public static string[] NullExceptions() =>
                    [
                        Catch(() => JsonSerializer.Deserialize<OrderId>("null")),
                        Catch(() => JsonSerializer.Deserialize<Holder>("{\"Id\":null}")),
                        Catch(() => JsonSerializer.Deserialize<List<OrderId>>("[null]")),
                    ];

                    private static string Catch(Action action)
                    {
                        try { action(); return "none"; }
                        catch (Exception exception) { return exception.GetType().Name; }
                    }

                    public static bool RoundTrip()
                    {
                        var raw = {{value}};
                        var id = new OrderId(raw);
                        var dictionary = JsonSerializer.Deserialize<Dictionary<OrderId, int>>(J(new Dictionary<OrderId, int> { [id] = 7 }))!;
                        var holder = JsonSerializer.Deserialize<Holder>(J(new Holder { Id = id, Parent = null }))!;
                        return JsonSerializer.Deserialize<OrderId>(J(id)) == id
                            && JsonSerializer.Deserialize<OrderId?>("null") is null
                            && dictionary[id] == 7
                            && holder.Id == id
                            && holder.Parent is null;
                    }

                    public static long[] Allocations()
                    {
                        var raw = {{value}};
                        var id = new OrderId(raw);
                        var json = Encoding.UTF8.GetBytes(J(new Dictionary<{{backing}}, {{backing}}> { [raw] = raw }));
                        var buffer = new ArrayBufferWriter<byte>(256);
                        using var writer = new Utf8JsonWriter(buffer);
                        var idMap = new Dictionary<OrderId, OrderId> { [id] = id };
                        var rawMap = new Dictionary<{{backing}}, {{backing}}> { [raw] = raw };
                        var quoted = Encoding.UTF8.GetBytes("\"" + raw + "\"");
                        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                        return
                        [
                            Measure(() => { buffer.Clear(); writer.Reset(buffer); JsonSerializer.Serialize(writer, idMap); }),
                            Measure(() => { buffer.Clear(); writer.Reset(buffer); JsonSerializer.Serialize(writer, rawMap); }),
                            Measure(() => JsonSerializer.Deserialize<Dictionary<OrderId, OrderId>>(json)),
                            Measure(() => JsonSerializer.Deserialize<Dictionary<{{backing}}, {{backing}}>>(json)),
                            Measure(() => JsonSerializer.Deserialize<OrderId>(quoted, web)),
                            Measure(() => JsonSerializer.Deserialize<{{backing}}>(quoted, web)),
                        ];
                    }

                    // Generic serializer code over a user-defined struct boxes while it is unoptimized, and the test project
                    // disables tiered compilation so that every method is fully optimized when first jitted. Without that,
                    // tier-up is starved while other tests jit new code and the measurement depends on timing.
                    // One warm-up round absorbs one-time caches and initialization. The runtime can still allocate a few
                    // bytes on the thread unrelated to the action, so the cheapest of five rounds is taken and reported
                    // per operation: a one-off allocation disappears, a real per-operation allocation does not.
                    private static long Measure(Action action)
                    {
                        for (var i = 0; i < 100; i++) { action(); }
                        var min = long.MaxValue;
                        for (var round = 0; round < 5; round++)
                        {
                            var before = GC.GetAllocatedBytesForCurrentThread();
                            for (var i = 0; i < 100; i++) { action(); }
                            min = Math.Min(min, GC.GetAllocatedBytesForCurrentThread() - before);
                        }
                        return min / 100;
                    }
                }
            }
            """,
            cancellationToken
        );
        return assembly.GetType("Shop.Probe", throwOnError: true)!;
    }

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(declaration, withJson: true, cancellationToken);

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withJson,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            withJson ? JsonReferences() : [],
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return
        [
            .. driver
                .GetRunResult()
                .Results.Single()
                .GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName),
        ];
    }

    private static Assembly Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            JsonReferences(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated);
    }

    private static IEnumerable<MetadataReference> JsonReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
                Path.GetFileName(path)
                    is "System.Text.Json.dll"
                        or "System.Collections.dll"
                        or "System.Memory.dll"
                        or "System.Linq.dll"
                        or "System.Runtime.InteropServices.dll"
                        or "System.Text.Encodings.Web.dll"
            )
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
