namespace NetEvolve.Ids.Tests.Unit;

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
    public async Task New_UlidTypeFromAnotherAssembly_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // A look-alike declared in the consumer's own assembly is not the ByteAether type.
        var source = """
            using System;
            using NetEvolve.Ids;
            namespace ByteAether.Ulid
            {
                public readonly record struct Ulid : IComparable<Ulid>, ISpanParsable<Ulid>, ISpanFormattable
                {
                    public int CompareTo(Ulid other) => 0;
                    public static Ulid Parse(string s, IFormatProvider? provider) => default;
                    public static Ulid Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => default;
                    public static bool TryParse(string? s, IFormatProvider? provider, out Ulid result) { result = default; return true; }
                    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Ulid result) { result = default; return true; }
                    public string ToString(string? format, IFormatProvider? provider) => "";
                    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) { charsWritten = 0; return true; }
                }
            }
            [Id<ByteAether.Ulid.Ulid>] public partial struct OrderId;
            """;
        var compilation = GeneratorHarness.CreateCompilation("Consumer", source, [], cancellationToken);
        var result = GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();
        var generated = string.Join('\n', result.GeneratedTrees.Select(t => t.ToString()));

        _ = await Assert.That(result.Diagnostics.Any(d => d.Id == "NEID0010")).IsFalse();
        _ = await Assert.That(generated).Contains("struct OrderId");
        _ = await Assert.That(generated).DoesNotContain("New()");
    }

    private static Assembly Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using System;\nusing System.Collections.Generic;\nusing NetEvolve.Ids;\n" + source,
            [MetadataReference.CreateFromFile(typeof(ByteAether.Ulid.Ulid).Assembly.Location)],
            cancellationToken
        );
        return GeneratorHarness.Load(GeneratorHarness.Run(compilation, cancellationToken).Compilation);
    }
}
