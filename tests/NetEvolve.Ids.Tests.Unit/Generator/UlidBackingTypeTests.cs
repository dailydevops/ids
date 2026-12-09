namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;
using Microsoft.CodeAnalysis;

public class UlidBackingTypeTests
{
    private const string Declaration = "[Id<ByteAether.Ulid.Ulid>] public partial struct OrderId;";

    [Test]
    public async Task New_CreatesDistinctUlidsInAscendingOrder(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
                $$"""
                {{Declaration}}
                public static class Probe
                {
                    public static bool Ascending()
                    {
                        var previous = OrderId.New();
                        for (var i = 0; i < 100; i++)
                        {
                            var next = OrderId.New();
                            if (next.CompareTo(previous) <= 0 || next.IsEmpty) { return false; }
                            previous = next;
                        }

                        return true;
                    }
                }
                """,
                cancellationToken
            )
            .GetType("Probe")!;

        _ = await Assert.That((bool)probe.GetMethod("Ascending")!.Invoke(null, null)!).IsTrue();
    }

    [Test]
    public async Task Id_WithUlid_ParsesFormatsAndOrders(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
                $$"""
                {{Declaration}}
                public static class Probe
                {
                    private const string Text = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
                    public static string Format() => OrderId.Parse(Text, null).ToString();
                    public static string FormatSpan() { Span<char> d = stackalloc char[26]; return OrderId.Parse(Text, null).TryFormat(d, out var n, default, null) ? new string(d[..n]) : "-"; }
                    public static string FormatUtf8() { Span<byte> d = stackalloc byte[26]; return OrderId.Parse(Text, null).TryFormat(d, out var n, default, null) ? System.Text.Encoding.UTF8.GetString(d[..n]) : "-"; }
                    public static bool ParseSpan() => OrderId.Parse(Text.AsSpan(), null).ToString() == Text;
                    public static bool ParseUtf8() => OrderId.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV"u8, null).ToString() == Text;
                    public static bool TryParse() => OrderId.TryParse(Text, null, out var id) && id.ToString() == Text && !OrderId.TryParse("not-a-ulid", null, out _);
                    public static bool Equality() => OrderId.Parse(Text, null) == OrderId.Parse(Text.ToLowerInvariant(), null) && !OrderId.Parse(Text, null).IsEmpty && OrderId.Empty.IsEmpty;
                    public static bool Ordering()
                    {
                        var older = OrderId.New();
                        System.Threading.Thread.Sleep(5);
                        var newer = OrderId.New();
                        var list = new List<OrderId> { newer, older };
                        list.Sort();
                        return list[0] == older && older < newer && newer > older;
                    }
                }
                """,
                cancellationToken
            )
            .GetType("Probe")!;

        object? Call(string name) => probe.GetMethod(name)!.Invoke(null, null);

        _ = await Assert.That(Call("Format")).IsEqualTo("01ARZ3NDEKTSV4RRFFQ69G5FAV");
        _ = await Assert.That(Call("FormatSpan")).IsEqualTo("01ARZ3NDEKTSV4RRFFQ69G5FAV");
        _ = await Assert.That(Call("FormatUtf8")).IsEqualTo("01ARZ3NDEKTSV4RRFFQ69G5FAV");
        _ = await Assert.That((bool)Call("ParseSpan")!).IsTrue();
        _ = await Assert.That((bool)Call("ParseUtf8")!).IsTrue();
        _ = await Assert.That((bool)Call("TryParse")!).IsTrue();
        _ = await Assert.That((bool)Call("Equality")!).IsTrue();
        _ = await Assert.That((bool)Call("Ordering")!).IsTrue();
    }

    [Test]
    public async Task New_DeclaredByUser_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            "[Id<ByteAether.Ulid.Ulid>] public partial struct OrderId { public static OrderId New() => default; }",
            cancellationToken
        );

        _ = await Assert.That(assembly.GetType("OrderId")!.GetMethods().Count(m => m.Name == "New")).IsEqualTo(1);
    }

    [Test]
    public async Task Id_WithUlid_ConvertsThroughTypeConverterAndJson(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
                $$"""
                [assembly: NetEvolve.Ids.IdSupportTypeConverter]
                {{Declaration}}
                public static class Probe
                {
                    private const string Text = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
                    public static string FromConverter() =>
                        System.ComponentModel.TypeDescriptor.GetConverter(typeof(OrderId)).ConvertFromInvariantString(Text)!.ToString()!;
                    public static string ToConverter() =>
                        System.ComponentModel.TypeDescriptor.GetConverter(typeof(OrderId)).ConvertToInvariantString(OrderId.Parse(Text, null))!;
                    public static string Json() => System.Text.Json.JsonSerializer.Serialize(OrderId.Parse(Text, null));
                    public static bool JsonRoundTrip() =>
                        System.Text.Json.JsonSerializer.Deserialize<OrderId>("\"" + Text + "\"") == OrderId.Parse(Text, null);
                }
                """,
                cancellationToken
            )
            .GetType("Probe")!;

        object? Call(string name) => probe.GetMethod(name)!.Invoke(null, null);

        _ = await Assert.That(Call("FromConverter")).IsEqualTo("01ARZ3NDEKTSV4RRFFQ69G5FAV");
        _ = await Assert.That(Call("ToConverter")).IsEqualTo("01ARZ3NDEKTSV4RRFFQ69G5FAV");
        _ = await Assert.That(Call("Json")).IsEqualTo("\"01ARZ3NDEKTSV4RRFFQ69G5FAV\"");
        _ = await Assert.That((bool)Call("JsonRoundTrip")!).IsTrue();
    }

    private const string CustomConverters = """
        public sealed class UpperUlidConverter : System.Text.Json.Serialization.JsonConverter<ByteAether.Ulid.Ulid>
        {
            public override ByteAether.Ulid.Ulid Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options) =>
                ByteAether.Ulid.Ulid.Parse(reader.GetString()!.Substring(1), null);
            public override void Write(System.Text.Json.Utf8JsonWriter writer, ByteAether.Ulid.Ulid value, System.Text.Json.JsonSerializerOptions options) =>
                writer.WriteStringValue("U" + value.ToString());
        }
        """;

    [Test]
    public async Task Json_UserRegisteredUlidConverter_IsStillUsed(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
                $$"""
                {{Declaration}}
                {{CustomConverters}}
                public static class Probe
                {
                    private const string Text = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
                    public static string Write()
                    {
                        var options = new System.Text.Json.JsonSerializerOptions();
                        options.Converters.Add(new UpperUlidConverter());
                        return System.Text.Json.JsonSerializer.Serialize(OrderId.Parse(Text, null), options);
                    }
                    public static bool Read()
                    {
                        var options = new System.Text.Json.JsonSerializerOptions();
                        options.Converters.Add(new UpperUlidConverter());
                        return System.Text.Json.JsonSerializer.Deserialize<OrderId>("\"U" + Text + "\"", options) == OrderId.Parse(Text, null);
                    }
                }
                """,
                cancellationToken
            )
            .GetType("Probe")!;

        _ = await Assert
            .That(probe.GetMethod("Write")!.Invoke(null, null))
            .IsEqualTo("\"U01ARZ3NDEKTSV4RRFFQ69G5FAV\"");
        _ = await Assert.That((bool)probe.GetMethod("Read")!.Invoke(null, null)!).IsTrue();
    }

    [Test]
    public async Task Json_OneConverterWithTwoOptions_UsesTheConverterOfEachOptions(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
                $$"""
                {{Declaration}}
                {{CustomConverters}}
                public static class Probe
                {
                    private const string Text = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
                    public static int Run()
                    {
                        var converter = new OrderId.SystemTextJsonConverter();
                        var plain = new System.Text.Json.JsonSerializerOptions();
                        plain.Converters.Add(converter);
                        var custom = new System.Text.Json.JsonSerializerOptions();
                        custom.Converters.Add(new UpperUlidConverter());
                        custom.Converters.Add(converter);
                        var id = OrderId.Parse(Text, null);
                        var wrong = 0;
                        System.Threading.Tasks.Parallel.For(0, 2000, i =>
                        {
                            var useCustom = i % 2 == 0;
                            var text = System.Text.Json.JsonSerializer.Serialize(id, useCustom ? custom : plain);
                            if (text != (useCustom ? "\"U" + Text + "\"" : "\"" + Text + "\"")) { System.Threading.Interlocked.Increment(ref wrong); }
                        });
                        return wrong;
                    }
                }
                """,
                cancellationToken
            )
            .GetType("Probe")!;

        _ = await Assert.That(probe.GetMethod("Run")!.Invoke(null, null)).IsEqualTo(0);
    }

    [Test]
    public async Task Json_Converter_CachesTheRawConverterPerInstance(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var converter = Load(Declaration, cancellationToken)
            .GetType("OrderId")!
            .GetNestedType("SystemTextJsonConverter")!;

        var fields = converter.GetFields(BindingFlags.Instance | BindingFlags.NonPublic);

        _ = await Assert.That(fields.Length).IsEqualTo(1);
    }

    private static Assembly Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using System;\nusing System.Collections.Generic;\nusing NetEvolve.Ids;\n" + source,
            [
                .. new[]
                {
                    typeof(ByteAether.Ulid.Ulid),
                    typeof(System.Text.Json.JsonSerializer),
                    typeof(System.Text.Encodings.Web.JavaScriptEncoder),
                    typeof(System.ComponentModel.TypeDescriptor),
                    typeof(System.ComponentModel.ITypeDescriptorContext),
                    typeof(System.Collections.ObjectModel.ObservableCollection<>),
                    typeof(System.Threading.Tasks.Parallel),
                }.Select(type => GeneratorHarness.CreateFileReference(type.Assembly.Location)),
            ],
            cancellationToken
        );
        var assembly = GeneratorHarness.Load(GeneratorHarness.Run(compilation, cancellationToken).Compilation);
        // TypeDescriptor resolves the converter from the attribute by assembly-qualified name.
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) => args.Name == assembly.FullName ? assembly : null;
        return assembly;
    }
}
