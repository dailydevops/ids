namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;

/// <summary>A static <c>NormalizeInput</c> method of the ID runs where a value enters.</summary>
public class NormalizeInputTests
{
    [Test]
    [Arguments("int", "value == 1 ? 2 : value", "1", "1", "2")]
    [Arguments("byte", "value == 1 ? (byte)2 : value", "1", "1", "2")]
    [Arguments("ulong", "value == 1 ? 2UL : value", "1", "1", "2")]
    [Arguments(
        "System.Guid",
        "value == new System.Guid(\"11111111-1111-1111-1111-111111111111\") ? new System.Guid(\"22222222-2222-2222-2222-222222222222\") : value",
        "new System.Guid(\"11111111-1111-1111-1111-111111111111\")",
        "11111111-1111-1111-1111-111111111111",
        "22222222-2222-2222-2222-222222222222"
    )]
    [Arguments("string", "value.Trim().ToUpperInvariant()", "\" abc \"", " abc ", "ABC")]
    public async Task CheckedEntryPoints_CallNormalizeInput(
        string backing,
        string body,
        string raw,
        string text,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            $$"""
            using System;
            using System.Text;
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            public partial struct OrderId
            {
                private static {{backing}} NormalizeInput({{backing}} value) => {{body}};
            }
            public static class Probe
            {
                public static string[] Run(string text)
                {
                    var bytes = Encoding.UTF8.GetBytes(text);
                    var parsed = OrderId.TryParse(text, null, out var a);
                    var parsedChars = OrderId.TryParse(text.AsSpan(), null, out var b);
                    var parsedBytes = OrderId.TryParse(bytes, null, out var c);
                    var created = OrderId.TryCreate({{raw}}, out var d, out var error);
                    if (!(parsed && parsedChars && parsedBytes && created && error == null))
                    {
                        return new string[0];
                    }

                    return new[]
                    {
                        new OrderId({{raw}}).ToString(),
                        ((OrderId)({{raw}})).ToString(),
                        OrderId.Parse(text, null).ToString(),
                        OrderId.Parse(text.AsSpan(), null).ToString(),
                        OrderId.Parse(bytes, null).ToString(),
                        a.ToString(),
                        b.ToString(),
                        c.ToString(),
                        d.ToString(),
                    };
                }
            }
            """,
            cancellationToken
        );

        var values = (string[])probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, [text])!;

        _ = await Assert.That(values).IsEquivalentTo(Enumerable.Repeat(expected, 9));
    }

    [Test]
    public async Task StringId_Null_IsRejectedBeforeNormalizeInput(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            """
            using System;
            using NetEvolve.Ids;
            [Id<string>]
            public partial struct Code
            {
                private static string NormalizeInput(string input) => throw new InvalidOperationException("called");
            }
            public static class Probe
            {
                public static string Constructor()
                {
                    try { _ = new Code(null!); return "created"; }
                    catch (ArgumentNullException) { return "null"; }
                }

                public static string TryCreate() =>
                    Code.TryCreate(null, out var id, out var error) ? "created" : id.IsEmpty + " " + error;
            }
            """,
            cancellationToken
        );
        var type = probe.GetType("Probe")!;

        _ = await Assert.That(type.GetMethod("Constructor")!.Invoke(null, null)).IsEqualTo("null");
        _ = await Assert
            .That(type.GetMethod("TryCreate")!.Invoke(null, null))
            .IsEqualTo("True The value must not be null.");
    }

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<int>] public partial struct OrderId { private static int NormalizeInput(int value) => value; } }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_String(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<string>] internal partial struct Code { static string NormalizeInput(string value) => value; } }",
            cancellationToken
        );

    [Test]
    [Arguments("static int NormalizeInput() => 2;")]
    [Arguments("int NormalizeInput(int value) => 2;")]
    [Arguments("static long NormalizeInput(int value) => 2;")]
    [Arguments("static int NormalizeInput(long value) => 2;")]
    [Arguments("static int NormalizeInput(ref int value) => 2;")]
    [Arguments("static int NormalizeInput<T>(int value) => 2;")]
    [Arguments("static int NormalizeInput(int value, int other) => 2;")]
    public async Task WrongSignature_IsIgnored(string member, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            $$"""
            using NetEvolve.Ids;
            [Id<int>] public partial struct OrderId { {{member}} }
            public static class Probe { public static int Run() => new OrderId(1).Value; }
            """,
            cancellationToken,
            warningsAsErrors: false
        );

        _ = await Assert.That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)).IsEqualTo(1);
        _ = await Assert.That(probe.GetType("OrderId")!.GetMethod("TryCreate")).IsNull();
    }

    [Test]
    [Arguments("public OrderId(int value) => _value = value;", 1)]
    [Arguments("public OrderId(int value, System.ValueTuple other) => _value = 7;", 2)]
    [Arguments(
        "public static bool TryCreate(int value, out OrderId id, out string? error) { id = default; error = null; return false; }",
        2
    )]
    public async Task UserDeclaredMember_Wins(string member, int expected, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            $$"""
            using NetEvolve.Ids;
            [Id<int>]
            public partial struct OrderId
            {
                private static int NormalizeInput(int value) => value == 1 ? 2 : value;
                {{member}}
            }
            public static class Probe { public static int Run() => new OrderId(1).Value; }
            """,
            cancellationToken
        );

        _ = await Assert.That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)).IsEqualTo(expected);
    }

    [Test]
    [SkipOnRoslyn44("a primary constructor on a struct is C# 12")]
    public async Task PrimaryConstructor_StillCompiles(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var assembly = Load(
            "using NetEvolve.Ids;\n[Id<int>] public partial struct OrderId(int seed) { public int Seed => seed; static int NormalizeInput(int value) => value; }",
            cancellationToken,
            warningsAsErrors: false
        );

        _ = await Assert.That(assembly.GetType("OrderId")!.GetMethod("TryCreate")).IsNull();
    }

    [Test]
    public async Task KeywordNamesAndNesting_Compile(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var assembly = Load(
            """
            using NetEvolve.Ids;
            namespace @event
            {
                public partial class Outer
                {
                    [Id<int>]
                    internal partial struct @class
                    {
                        private static int NormalizeInput(int @value) => @value;
                    }
                }
            }
            """,
            cancellationToken
        );

        _ = await Assert.That(assembly.GetType("event.Outer+class")).IsNotNull();
    }

    [Test]
    [Arguments("int", "1")]
    [Arguments("System.Guid", "new System.Guid(\"11111111-1111-1111-1111-111111111111\")")]
    public async Task Creating_AllocatesNothingAndKeepsTheSize(
        string backing,
        string raw,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            $$"""
            using System;
            using System.Runtime.CompilerServices;
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            public partial struct OrderId
            {
                private static {{backing}} NormalizeInput({{backing}} value) => value;
            }
            public static class Probe
            {
                public static int[] Sizes() => new[] { Unsafe.SizeOf<OrderId>(), Unsafe.SizeOf<{{backing}}>() };

                public static long[] Allocations()
                {
                    var raw = {{raw}};
                    var text = new OrderId(raw).ToString();
                    var id = default(OrderId);
                    var flag = false;
                    return new[]
                    {
                        Measure(() => { id = new OrderId(raw); }),
                        Measure(() => { id = (OrderId)raw; }),
                        Measure(() => { flag = OrderId.TryCreate(raw, out id, out _); }),
                        Measure(() => { id = OrderId.Parse(text.AsSpan(), null); }),
                        Measure(() => { flag = OrderId.TryParse(text.AsSpan(), null, out id); }),
                    };
                }

                private static long Measure(Action action)
                {
                    for (var i = 0; i < 100; i++) { action(); }
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    for (var i = 0; i < 100; i++) { action(); }
                    return GC.GetAllocatedBytesForCurrentThread() - before;
                }
            }
            """,
            cancellationToken
        );
        var type = probe.GetType("Probe")!;

        var sizes = (int[])type.GetMethod("Sizes")!.Invoke(null, null)!;
        var bytes = (long[])type.GetMethod("Allocations")!.Invoke(null, null)!;

        _ = await Assert.That(sizes[0]).IsEqualTo(sizes[1]);
        _ = await Assert.That(bytes).IsEquivalentTo(Enumerable.Repeat(0L, 5));
    }

    private static Assembly Load(string source, CancellationToken cancellationToken, bool warningsAsErrors = true)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            cancellationToken: cancellationToken
        );
        if (!warningsAsErrors)
        {
            compilation = compilation.WithOptions(
                compilation.Options.WithGeneralDiagnosticOption(ReportDiagnostic.Default)
            );
        }

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated);
    }

    private static async Task Snapshot(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            cancellationToken: cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var generated = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName != MarkerAttributes.HintName);

        _ = await Verify(generated.SourceText.ToString(), "cs");
    }
}
