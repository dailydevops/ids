namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary><c>[IdInstance]</c> declares a pre-set value, generated as a static property that creates it.</summary>
public class IdInstanceTests
{
    private const string Ulid = "ByteAether.Ulid.Ulid";

    [Test]
    [Arguments("string", "\"a\\\"b\\\\c\\nd\"", "a\"b\\c\nd")]
    [Arguments("string", "\"\"", "")]
    [Arguments("byte", "0", "0")]
    [Arguments("byte", "255", "255")]
    [Arguments("sbyte", "-128", "-128")]
    [Arguments("sbyte", "127", "127")]
    [Arguments("short", "-32768", "-32768")]
    [Arguments("short", "32767", "32767")]
    [Arguments("ushort", "65535", "65535")]
    [Arguments("int", "int.MinValue", "-2147483648")]
    [Arguments("int", "2147483647", "2147483647")]
    [Arguments("uint", "4294967295", "4294967295")]
    [Arguments("long", "long.MinValue", "-9223372036854775808")]
    [Arguments("long", "9223372036854775807", "9223372036854775807")]
    [Arguments("long", "(byte)1", "1")]
    [Arguments("long", "(sbyte)-1", "-1")]
    [Arguments("long", "(short)-1", "-1")]
    [Arguments("long", "(ushort)1", "1")]
    [Arguments("long", "1u", "1")]
    [Arguments("ulong", "18446744073709551615", "18446744073709551615")]
    [Arguments("ulong", "9223372036854775808", "9223372036854775808")]
    [Arguments("System.Guid", "\"00000000-0000-0000-0000-000000000000\"", "00000000-0000-0000-0000-000000000000")]
    [Arguments("System.Guid", "\"FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF\"", "ffffffff-ffff-ffff-ffff-ffffffffffff")]
    [Arguments("System.Guid", "\"{01234567-89AB-CDEF-8123-456789ABCDEF}\"", "01234567-89ab-cdef-8123-456789abcdef")]
    [Arguments("System.Guid", "\"0123456789abcdef8123456789abcdef\"", "01234567-89ab-cdef-8123-456789abcdef")]
    public async Task Instance_HasTheDeclaredValue(
        string backing,
        string value,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var actual = Read(backing, value, cancellationToken);

        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    // Sixteen different bytes, so a wrong byte order shows. The bytes are data the compiler keeps in the assembly, both in
    // the property and in the comparison of a rejected value; the constructor with eleven numbers is not folded by the JIT.
    [Test]
    [Arguments("00112233-4455-6677-8899-aabbccddeeff")]
    [Arguments("fedcba98-7654-3210-0f1e-2d3c4b5a6978")]
    public async Task GuidInstance_IsTheValueOfGuidParse_FromConstantBytes(
        string text,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;
            [Id<System.Guid>]
            [IdInstance("Instance", "{{text}}")]
            public partial struct OrderId
            {
                private static string? Validate(System.Guid value) => "Nope.";
            }
            public static class Probe
            {
                public static string Run() => OrderId.Instance.ToString();

                public static bool Accepts() => OrderId.TryCreate(System.Guid.Parse("{{text}}"), out _, out _);
            }
            """;
        var (updated, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("GuidBytes", source, UlidReference(), cancellationToken),
            cancellationToken
        );
        var probe = GeneratorHarness.Load(updated).GetType("Probe")!;

        var generated = driver
            .GetRunResult()
            .GeneratedTrees.Single(t => t.FilePath.EndsWith("OrderId.Id.g.cs", StringComparison.Ordinal))
            .ToString();

        _ = await Assert
            .That((string)probe.GetMethod("Run")!.Invoke(null, null)!)
            .IsEqualTo(Guid.Parse(text).ToString());
        _ = await Assert.That((bool)probe.GetMethod("Accepts")!.Invoke(null, null)!).IsTrue();
        // Once in the property, once in the comparison.
        _ = await Assert
            .That(generated.Split("new global::System.Guid((global::System.ReadOnlySpan<byte>)new byte[] {").Length)
            .IsEqualTo(3);
    }

    // The exact text, so the way it is built can change without changing a character of the output. The bytes are in the
    // order of Guid.ToByteArray and of the Ulid, two lower case digits each, including a leading zero.
    [Test]
    [Arguments(
        "System.Guid",
        "fedcba98-7654-3210-0f1e-2d3c4b5a6978",
        "new global::System.Guid",
        "0x98, 0xba, 0xdc, 0xfe, 0x54, 0x76, 0x10, 0x32, 0x0f, 0x1e, 0x2d, 0x3c, 0x4b, 0x5a, 0x69, 0x78"
    )]
    [Arguments(
        Ulid,
        "01ARZ3NDEKTSV4RRFFQ69G5FAV",
        "global::ByteAether.Ulid.Ulid.New",
        "0x01, 0x56, 0x3e, 0x3a, 0xb5, 0xd3, 0xd6, 0x76, 0x4c, 0x61, 0xef, 0xb9, 0x93, 0x02, 0xbd, 0x5b"
    )]
    public async Task ByteInstance_HasTheExactExpression(
        string backing,
        string text,
        string create,
        string bytes,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            [IdInstance("Instance", "{{text}}")]
            public partial struct OrderId { }
            """;
        var (_, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("ByteExpression", source, UlidReference(), cancellationToken),
            cancellationToken
        );

        var generated = driver
            .GetRunResult()
            .GeneratedTrees.Single(t => t.FilePath.EndsWith("OrderId.Id.g.cs", StringComparison.Ordinal))
            .ToString();

        _ = await Assert
            .That(generated)
            .Contains($"{create}((global::System.ReadOnlySpan<byte>)new byte[] {{ {bytes} }})");
    }

    // The generator parses the text itself; the library is the reference.
    [Test]
    [Arguments("00000000000000000000000000")]
    [Arguments("7ZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    [Arguments("01ARZ3NDEKTSV4RRFFQ69G5FAV")]
    [Arguments("01bx5zzkbkactav9wevgemmvry")]
    [Arguments("0123456789ABCDEFGHJKMNPQRS")]
    [Arguments("0TVWXYZ0123456789ABCDEFGHJ")]
    public async Task UlidInstance_IsTheValueOfTheLibrary(string text, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var actual = Read(Ulid, $"\"{text}\"", cancellationToken);

        _ = await Assert
            .That(actual)
            .IsEqualTo(ByteAether.Ulid.Ulid.Parse(text, CultureInfo.InvariantCulture).ToString());
    }

    [Test]
    public async Task Instances_KeywordNamesNestedIdAndConstants_Work(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using NetEvolve.Ids;
            namespace Shop
            {
                public partial class Outer
                {
                    [Id<int>]
                    [IdInstance("class", 1)]
                    [IdInstance("New", 2)]
                    [IdInstance(value: OrderId.System, name: "record")]
                    public partial struct OrderId
                    {
                        public const int System = 3;
                    }
                }
            }
            public static class Probe
            {
                public static int[] Run() => new[]
                {
                    Shop.Outer.OrderId.@class.Value,
                    Shop.Outer.OrderId.New.Value,
                    Shop.Outer.OrderId.record.Value,
                };
            }
            """,
            cancellationToken
        );

        var values = (int[])assembly.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)!;

        _ = await Assert.That(values).IsEquivalentTo([1, 2, 3]);
    }

    [Test]
    public async Task Instance_SkipsNormalizeInput(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System;
            using NetEvolve.Ids;
            [Id<string>]
            [IdInstance("None", "raw")]
            public partial struct Code
            {
                private static string NormalizeInput(string input) => throw new InvalidOperationException("called");
            }
            public static class Probe
            {
                public static string Run() => Code.None.Value;
            }
            """,
            cancellationToken
        );

        var value = (string)assembly.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)!;

        _ = await Assert.That(value).IsEqualTo("raw");
    }

    [Test]
    [Arguments("int", "-1")]
    [Arguments("long", "1")]
    [Arguments("System.Guid", "\"01234567-89ab-cdef-8123-456789abcdef\"")]
    [Arguments(Ulid, "\"01ARZ3NDEKTSV4RRFFQ69G5FAV\"")]
    [Arguments("string", "\"system\"")]
    public async Task ReadingAnInstance_AllocatesNothingAndKeepsTheSize(
        string backing,
        string value,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using System;
            using System.Runtime.CompilerServices;
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            [IdInstance("System", {{value}})]
            public partial struct OrderId { }
            [Id<{{backing}}>]
            public partial struct PlainId { }
            public static class Probe
            {
                public static int[] Sizes() => new[] { Unsafe.SizeOf<OrderId>(), Unsafe.SizeOf<PlainId>() };

                public static long Allocations()
                {
                    var id = OrderId.System;
                    var equal = OrderId.System == id;
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    for (var i = 0; i < 100; i++) { equal &= OrderId.System == id; }
                    var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                    return equal ? allocated : -1;
                }
            }
            """,
            cancellationToken
        );
        var probe = assembly.GetType("Probe")!;

        var sizes = (int[])probe.GetMethod("Sizes")!.Invoke(null, null)!;
        var allocated = (long)probe.GetMethod("Allocations")!.Invoke(null, null)!;

        _ = await Assert.That(sizes[0]).IsEqualTo(sizes[1]);
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    [Test]
    public async Task Instance_HasNoFieldAndNoTypeInitializer(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            "using NetEvolve.Ids;\n[Id<System.Guid>]\n[IdInstance(\"A\", \"01234567-89ab-cdef-8123-456789abcdef\")]\npublic partial struct OrderId { }",
            cancellationToken
        );

        var type = assembly.GetType("OrderId")!;

        _ = await Assert.That(type.TypeInitializer).IsNull();
        _ = await Assert
            .That(type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .IsEmpty();
        _ = await Assert.That(type.GetProperty("A", BindingFlags.Static | BindingFlags.Public)).IsNotNull();
    }

    [Test]
    [Arguments("A & <b> \"c\"", "A & <b> \"c\"")]
    [Arguments("first\nsecond\r\nthird\u2028fourth\u0085fifth", "first\nsecond\nthird\nfourth\nfifth")]
    [Arguments("</summary>\u0001\uD800x", "</summary>x")]
    [Arguments("\U0001F600\uFFFF\uDE00 \tx\ry", "\U0001F600 \tx\ny")]
    public async Task Description_BecomesTheDocumentation(
        string description,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(documentationMode: DocumentationMode.Diagnose);
        var literal = SymbolDisplay.FormatLiteral(description, quote: true);
        var source = $$"""
            using NetEvolve.Ids;
            /// <summary>x</summary>
            [Id<int>]
            [IdInstance("A", 1, Description = {{literal}})]
            public partial struct OrderId { }
            """;
        var compilation = GeneratorHarness.CreateCompilation("Docs", source, cancellationToken: cancellationToken);
        compilation = compilation
            .RemoveAllSyntaxTrees()
            .AddSyntaxTrees(TestSyntaxTree.ParseText(source, options, cancellationToken));

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken, options);

        var generated = driver
            .GetRunResult()
            .GeneratedTrees.Single(t => t.FilePath.EndsWith("OrderId.Id.g.cs", StringComparison.Ordinal));
        var tree = CSharpSyntaxTree.ParseText(generated.ToString(), options, cancellationToken: cancellationToken);
        _ = await Assert.That(tree.GetDiagnostics(cancellationToken)).IsEmpty();
        var xml = updated
            .GetTypeByMetadataName("OrderId")!
            .GetMembers("A")
            .Single()
            .GetDocumentationCommentXml(cancellationToken: cancellationToken)!;
        var summary = XElement.Parse(xml).Element("summary")!.Value.ReplaceLineEndings("\n");
        _ = await Assert.That(string.Join("\n", summary.Trim().Split('\n').Select(l => l.Trim()))).IsEqualTo(expected);
    }

    [Test]
    public async Task Instances_CompileWithCSharp11(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(LanguageVersion.CSharp11);
        var source = $$"""
            using NetEvolve.Ids;
            [Id<System.Guid>]
            [IdInstance("A", "01234567-89ab-cdef-8123-456789abcdef")]
            public partial struct A { }
            [Id<{{Ulid}}>]
            [IdInstance("B", "01ARZ3NDEKTSV4RRFFQ69G5FAV")]
            public partial struct B { }
            [Id<string>]
            [IdInstance("C", "c")]
            public partial struct C
            {
                private static string NormalizeInput(string value) => value;
            }
            """;
        var compilation = GeneratorHarness
            .CreateCompilation("CSharp11", source, UlidReference(), cancellationToken)
            .RemoveAllSyntaxTrees()
            .AddSyntaxTrees(TestSyntaxTree.ParseText(source, options, cancellationToken));

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, options);

        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    // A value is valid if Validate accepts it or it equals a pre-set instance.
    [Test]
    [Arguments("int", "-1", "-1", "0", "value > 0")]
    [Arguments("byte", "0", "0", "1", "value > 1")]
    [Arguments("long", "long.MinValue", "-9223372036854775808", "0", "value > 0")]
    [Arguments("ulong", "0", "0", "1", "value > 1")]
    [Arguments("string", "\"none\"", "none", "ab", "value.Length == 3")]
    [Arguments(
        "System.Guid",
        "\"00000000-0000-0000-0000-000000000000\"",
        "00000000-0000-0000-0000-000000000000",
        "ffffffff-ffff-ffff-ffff-ffffffffffff",
        "value.ToString()[0] == '1'"
    )]
    [Arguments(
        Ulid,
        "\"00000000000000000000000000\"",
        "00000000000000000000000000",
        "01ARZ3NDEKTSV4RRFFQ69G5FAV",
        "value.ToString()[0] == '7'"
    )]
    public async Task CheckedEntryPoints_AcceptAPresetValue(
        string backing,
        string value,
        string preset,
        string invalid,
        string rule,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using System;
            using System.Text;
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            [IdInstance("Other", {{value}})]
            [IdInstance("Alias", {{value}})]
            public partial struct OrderId
            {
                private static string? Validate({{backing}} value) => {{rule}} ? null : "Nope.";
            }
            public static class Probe
            {
                public static string[] Run(string text)
                {
                    var raw = OrderId.Other.Value;
                    var bytes = Encoding.UTF8.GetBytes(text);
                    var parsed = OrderId.TryParse(text, null, out var a);
                    var parsedChars = OrderId.TryParse(text.AsSpan(), null, out var b);
                    var parsedBytes = OrderId.TryParse(bytes, null, out var c);
                    var created = OrderId.TryCreate(raw, out var d, out var error);
                    if (!(parsed && parsedChars && parsedBytes && created && error == null))
                    {
                        return new[] { "rejected: " + error };
                    }

                    return new[]
                    {
                        new OrderId(raw).ToString(),
                        ((OrderId)raw).ToString(),
                        OrderId.Parse(text, null).ToString(),
                        OrderId.Parse(text.AsSpan(), null).ToString(),
                        OrderId.Parse(bytes, null).ToString(),
                        a.ToString(),
                        b.ToString(),
                        c.ToString(),
                        d.ToString(),
                    };
                }

                public static bool RejectsOthers(string text) => !OrderId.TryParse(text, null, out _);
            }
            """,
            cancellationToken
        );
        var probe = assembly.GetType("Probe")!;

        var values = (string[])probe.GetMethod("Run")!.Invoke(null, [preset])!;
        var rejected = (bool)probe.GetMethod("RejectsOthers")!.Invoke(null, [invalid])!;

        _ = await Assert.That(values).IsEquivalentTo(Enumerable.Repeat(preset, 9));
        _ = await Assert.That(rejected).IsTrue();
    }

    [Test]
    public async Task PresetValue_IsComparedAfterNormalizeInput(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using NetEvolve.Ids;
            [Id<string>]
            [IdInstance("None", "NONE")]
            public partial struct Code
            {
                private static string NormalizeInput(string value) => value.Trim().ToUpperInvariant();
                private static string? Validate(string value) => value.Length == 3 ? null : "Nope.";
            }
            public static class Probe
            {
                public static string[] Run()
                {
                    var created = Code.TryCreate(" none ", out var id, out _);
                    return new[] { new Code(" none ").Value, created ? id.Value : "rejected" };
                }
            }
            """,
            cancellationToken
        );

        var values = (string[])assembly.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)!;

        _ = await Assert.That(values).IsEquivalentTo(["NONE", "NONE"]);
    }

    // The instance holds the value as declared, input is compared in its normalized form: a value that is not declared in
    // normalized form is not accepted back once it is read.
    [Test]
    public async Task PresetValue_ThatIsNotNormalized_IsNotReadBack(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using NetEvolve.Ids;
            [Id<string>]
            [IdInstance("None", "none")]
            public partial struct Code
            {
                private static string NormalizeInput(string value) => value.ToUpperInvariant();
                private static string? Validate(string value) => value.Length == 3 ? null : "Nope.";
            }
            public static class Probe
            {
                public static string[] Run() => new[]
                {
                    Code.None.Value,
                    Code.TryCreate(Code.None.Value, out _, out var error) ? "accepted" : error!,
                };
            }
            """,
            cancellationToken
        );

        var values = (string[])assembly.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)!;

        _ = await Assert.That(values).IsEquivalentTo(["none", "Nope."]);
    }

    private static string Read(string backing, string value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            [IdInstance("Instance", {{value}})]
            public partial struct OrderId { }
            public static class Probe
            {
                public static string Run() => OrderId.Instance.ToString();
            }
            """,
            cancellationToken
        );

        return (string)assembly.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)!;
    }

    private static Assembly Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            UlidReference(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated);
    }

    private static MetadataReference[] UlidReference() =>
        [GeneratorHarness.CreateFileReference(typeof(ByteAether.Ulid.Ulid).Assembly.Location)];
}
