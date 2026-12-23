namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;

/// <summary>A static <c>Validate</c> method of the ID rejects values where they enter.</summary>
public class ValidateTests
{
    [Test]
    [Arguments("int", "value > 0", "1", "1", "0", "0")]
    [Arguments("ulong", "value > 0", "1UL", "1", "0UL", "0")]
    [Arguments(
        "System.Guid",
        "value != System.Guid.Empty",
        "System.Guid.AllBitsSet",
        "ffffffff-ffff-ffff-ffff-ffffffffffff",
        "System.Guid.Empty",
        "00000000-0000-0000-0000-000000000000"
    )]
    [Arguments("string", "value.Length == 3", "\"abc\"", "abc", "\"ab\"", "ab")]
    public async Task CheckedEntryPoints_Validate(
        string backing,
        string rule,
        string valid,
        string validText,
        string invalid,
        string invalidText,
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
                private static string? Validate({{backing}} value) => {{rule}} ? null : "Nope.";
            }
            public static class Probe
            {
                public static string[] Valid() =>
                    Run({{valid}}, "{{validText}}");

                public static string[] Invalid() =>
                    Run({{invalid}}, "{{invalidText}}");

                private static string[] Run({{backing}} raw, string text)
                {
                    var bytes = Encoding.UTF8.GetBytes(text);
                    return new[]
                    {
                        Try(() => new OrderId(raw).ToString()),
                        Try(() => ((OrderId)raw).ToString()),
                        Try(() => OrderId.Parse(text, null).ToString()),
                        Try(() => OrderId.Parse(text.AsSpan(), null).ToString()),
                        Try(() => OrderId.Parse(bytes, null).ToString()),
                        Try(() => OrderId.TryParse(text, null, out var id) + " " + id.IsEmpty),
                        Try(() => OrderId.TryParse(text.AsSpan(), null, out var id) + " " + id.IsEmpty),
                        Try(() => OrderId.TryParse(bytes, null, out var id) + " " + id.IsEmpty),
                        Try(() => OrderId.TryCreate(raw, out var id, out var error) + " " + id.IsEmpty + " " + error),
                    };
                }

                private static string Try(Func<string> action)
                {
                    try { return action(); }
                    catch (ArgumentException e) { return "Argument " + e.Message.StartsWith("Nope."); }
                    catch (FormatException e) { return "Format " + e.Message; }
                }
            }
            """,
            cancellationToken
        );
        var type = probe.GetType("Probe")!;

        var accepted = (string[])type.GetMethod("Valid")!.Invoke(null, null)!;
        var rejected = (string[])type.GetMethod("Invalid")!.Invoke(null, null)!;

        _ = await Assert
            .That(accepted)
            .IsEquivalentTo([.. Enumerable.Repeat(validText, 5), .. Enumerable.Repeat("True False", 3), "True False "]);
        _ = await Assert
            .That(rejected)
            .IsEquivalentTo([
                "Argument True",
                "Argument True",
                "Format Nope.",
                "Format Nope.",
                "Format Nope.",
                "False True",
                "False True",
                "False True",
                "False True Nope.",
            ]);
    }

    [Test]
    public async Task Validate_SeesTheNormalizedValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            """
            using NetEvolve.Ids;
            [Id<string>]
            public partial struct Code
            {
                private static string NormalizeInput(string value) => value.Trim();
                private static string? Validate(string value) => value.Length == 3 ? null : "Three.";
            }
            public static class Probe
            {
                public static string Run() =>
                    new Code(" abc ").Value + Code.Parse(" abc ", null) + Code.TryParse(" ab ", null, out _)
                    + Code.TryCreate(" abc ", out var id, out _) + id;
            }
            """,
            cancellationToken
        );

        _ = await Assert
            .That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null))
            .IsEqualTo("abcabcFalseTrueabc");
    }

    [Test]
    public async Task StringId_Null_IsRejectedBeforeValidate(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            """
            using System;
            using NetEvolve.Ids;
            [Id<string>]
            public partial struct Code
            {
                private static string? Validate(string value) => throw new InvalidOperationException("called");
            }
            public static class Probe
            {
                public static string Run()
                {
                    var created = Code.TryCreate(null, out _, out var error);
                    var parsed = Code.TryParse((string?)null, null, out _);
                    return created + " " + error + " " + parsed + " " + Null(() => new Code(null!)) + Null(() => Code.Parse((string)null!, null));
                }

                private static bool Null(Func<Code> create)
                {
                    try { _ = create(); return false; }
                    catch (ArgumentNullException) { return true; }
                }
            }
            """,
            cancellationToken
        );

        _ = await Assert
            .That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null))
            .IsEqualTo("False The value must not be null. False TrueTrue");
    }

    // The names a user is likely to give the message or a helper of their own rule.
    [Test]
    [Arguments("private const string ValidationError = \"no\";")]
    [Arguments("private static string ValidationError(int value) => \"mine\";")]
    [Arguments("private const string ThrowInvalidValue = \"no\";")]
    [Arguments("private static int FromParsed(int value) => value;")]
    [Arguments("private const string ThrowInvalidText = \"no\";")]
    public async Task UserMember_WithAnObviousName_DoesNotCollide(string member, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            $$"""
            using NetEvolve.Ids;
            [Id<int>]
            public partial struct OrderId
            {
                {{member}}
                private static string? Validate(int value) => value > 0 ? null : "no";
            }
            public static class Probe { public static bool Run() => OrderId.TryParse("1", null, out _); }
            """,
            cancellationToken,
            warningsAsErrors: false
        );

        _ = await Assert.That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)).IsEqualTo(true);
    }

    [Test]
    [Arguments("static bool Validate(int value) => false;")]
    [Arguments("string? Validate(int value) => \"no\";")]
    [Arguments("static string? Validate(long value) => \"no\";")]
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

    // NEID0014: the constructor of the user replaces the generated one, so the hook runs nowhere.
    [Test]
    public async Task UserDeclaredConstructor_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            """
            using NetEvolve.Ids;
            [Id<int>]
            public partial struct OrderId
            {
                public OrderId(int value) => _value = value;
                private static string? Validate(int value) => "no";
            }
            public static class Probe
            {
                public static string Run() =>
                    OrderId.Parse("1", null).Value + " " + OrderId.TryParse("2", null, out var id) + id
                    + OrderId.TryCreate(3, out id, out _) + id;
            }
            """,
            cancellationToken
        );

        _ = await Assert.That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)).IsEqualTo("1 True2True3");
    }

    [Test]
    [Arguments("int", "1", "\"0\"")]
    [Arguments("string", "\"a\"", "\"\"")]
    public async Task TryParseAndTryCreate_ThrowNothingInternally(
        string backing,
        string valid,
        string invalidText,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
            $$"""
            using System;
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            public partial struct OrderId
            {
                private static string? Validate({{backing}} value) => value == {{valid}} ? null : "Nope.";
            }
            public static class Probe
            {
                public static int Run()
                {
                    var thread = Environment.CurrentManagedThreadId;
                    var thrown = 0;
                    EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> count =
                        (_, _) => thrown += Environment.CurrentManagedThreadId == thread ? 1 : 0;
                    AppDomain.CurrentDomain.FirstChanceException += count;
                    try
                    {
                        _ = OrderId.TryParse({{invalidText}}, null, out _);
                        _ = OrderId.TryParse({{invalidText}}.AsSpan(), null, out _);
                        _ = OrderId.TryCreate(default!, out _, out _);
                    }
                    finally
                    {
                        AppDomain.CurrentDomain.FirstChanceException -= count;
                    }

                    return thrown;
                }
            }
            """,
            cancellationToken
        );

        _ = await Assert.That(probe.GetType("Probe")!.GetMethod("Run")!.Invoke(null, null)).IsEqualTo(0);
    }

    [Test]
    [Arguments("int", "1")]
    [Arguments("System.Guid", "new System.Guid(\"11111111-1111-1111-1111-111111111111\")")]
    public async Task ValidValue_AllocatesNothingAndKeepsTheSize(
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
                private static string? Validate({{backing}} value) => value == default ? "Nope." : null;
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

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<int>] public partial struct OrderId { private static string? Validate(int value) => null; } }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_String(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<string>] internal partial struct Code { static string NormalizeInput(string value) => value; static string? Validate(string value) => null; } }",
            cancellationToken
        );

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
            "#nullable enable\nusing NetEvolve.Ids;\n" + source,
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
