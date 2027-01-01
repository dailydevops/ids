namespace NetEvolve.Ids.Tests.Unit.CodeFixes;

using NetEvolve.Ids.Generator;

/// <summary>The fixes of NEID0015 and NEID0016 and the refactoring from a static field.</summary>
public class IdInstanceCodeFixTests
{
    private const string Using = "using NetEvolve.Ids;\n";

    [Test]
    [Arguments("int", "\"-1\"", "-1")]
    [Arguments("ulong", "\"18446744073709551615\"", "18446744073709551615")]
    public async Task NumericText_BecomesALiteral(
        string backing,
        string value,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Id(backing, $"[IdInstance(\"A\", {value})]"));

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0015", cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources.Single()).IsEqualTo(Id(backing, $"[IdInstance(\"A\", {expected})]"));
    }

    [Test]
    [Arguments("not valid", "NotValid")]
    [Arguments("1st", "_1st")]
    [Arguments("@class", "class")]
    public async Task InvalidName_GetsAValidOne(string name, string expected, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Id("int", $"[IdInstance(\"{name}\", 1)]"));

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0016", cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources.Single()).IsEqualTo(Id("int", $"[IdInstance(\"{expected}\", 1)]"));
    }

    [Test]
    public async Task DuplicateName_RemovesTheAttribute(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(
            null,
            Id("int", "[IdInstance(\"A\", 1)]\n[IdInstance(\"A\", 2)]\n[IdInstance(\"A\", 3)]")
        );

        var changed = await CodeFixHarness.FixAllAsync(solution, "NEID0016", cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources.Single()).IsEqualTo(Id("int", "[IdInstance(\"A\", 1)]"));
    }

    [Test]
    [Arguments("int", "\"A\", \"x\"", "NEID0015")]
    [Arguments("byte", "\"A\", \"256\"", "NEID0015")]
    [Arguments("string", "\"A\", 1", "NEID0015")]
    [Arguments("int", "\"Value\", 1", "NEID0016")]
    [Arguments("int", "\"!\", 1", "NEID0016")]
    [Arguments("int", "\"Is Empty\", 1", "NEID0016")]
    public async Task WithoutMechanicalFix_OffersNothing(
        string backing,
        string arguments,
        string rule,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Id(backing, $"[IdInstance({arguments})]"));
        var diagnostics = await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken);

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo([rule]);
    }

    [Test]
    [Arguments("int", "public static readonly OrderId System = new(1);", "[IdInstance(\"System\", 1)]")]
    [Arguments("long", "public static readonly OrderId A = new OrderId(-1);", "[IdInstance(\"A\", -1)]")]
    [Arguments(
        "string",
        "public static readonly OrderId @class = new(\"a\" + \"b\");",
        "[IdInstance(\"class\", \"a\" + \"b\")]"
    )]
    [Arguments(
        "int",
        "/// <summary>The system &amp; more.</summary>\n    public static readonly OrderId A = new(1);",
        "[IdInstance(\"A\", 1, Description = \"The system & more.\")]"
    )]
    [Arguments("int", "public static readonly OrderId A = new(int.MaxValue);", "[IdInstance(\"A\", int.MaxValue)]")]
    [Arguments("int", "/// <summary>Broken.\n    public static readonly OrderId A = new(1);", "[IdInstance(\"A\", 1)]")]
    [Arguments(
        "int",
        "/// <remarks>No summary.</remarks>\n    public static readonly OrderId A = new(1);",
        "[IdInstance(\"A\", 1)]"
    )]
    public async Task Refactoring_TurnsTheFieldIntoTheAttribute(
        string backing,
        string field,
        string attribute,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(
            null,
            Id(backing, null, $"    {field}\n"),
            MarkerAttributes.Source
        );

        var action = (
            await CodeFixHarness.GetRefactoringsAsync(solution, "readonly OrderId", cancellationToken)
        ).Single();
        var changed = await CodeFixHarness.ApplyAsync(action, cancellationToken);

        _ = await Assert.That(action.Title).IsEqualTo("Convert to an IdInstance attribute");
        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources[0]).IsEqualTo(Id(backing, attribute));
    }

    [Test]
    [Arguments("public static readonly OrderId A = new(System.Environment.ProcessId);")]
    [Arguments("internal static readonly OrderId A = new(1);")]
    [Arguments("public static OrderId A = new(1);")]
    [Arguments("public readonly OrderId A = new(1);")]
    [Arguments("public static readonly OrderId A = default;")]
    [Arguments("public static readonly OrderId A = new(1), B = new(2);")]
    [Arguments("public static readonly int A = new();")]
    [Arguments("public static readonly OrderId Value = new(1);")]
    public async Task Refactoring_OtherFields_OffersNothing(string field, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Id("int", null, $"    {field}\n"), MarkerAttributes.Source);

        var actions = await CodeFixHarness.GetRefactoringsAsync(solution, " = ", cancellationToken);

        _ = await Assert.That(actions.Where(a => a.Title.Contains("IdInstance", StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    // A constant of the ID itself is out of scope in an attribute of the type, so its value is written.
    [Arguments(
        "using NetEvolve.Ids;\n[Id<int>]\npublic partial struct OrderId\n{\n    private const int One = 1;\n    public static readonly OrderId A = new(One);\n}",
        "using NetEvolve.Ids;\n[Id<int>]\n[IdInstance(\"A\", 1)]\npublic partial struct OrderId\n{\n    private const int One = 1;\n}"
    )]
    // The part with the field has no attribute of its own.
    [Arguments(
        "using NetEvolve.Ids;\n[Id<int>] public partial struct OrderId { }\n// part\npublic partial struct OrderId\n{\n    public static readonly OrderId A = new(1);\n}",
        "using NetEvolve.Ids;\n[Id<int>] public partial struct OrderId { }\n// part\n[IdInstance(\"A\", 1)]\npublic partial struct OrderId\n{\n}"
    )]
    // The new attribute takes over the indentation.
    [Arguments(
        "using NetEvolve.Ids;\npublic partial class Outer\n{\n    [Id<int>]\n    public partial struct OrderId\n    {\n        public static readonly OrderId A = new(1);\n    }\n}",
        "using NetEvolve.Ids;\npublic partial class Outer\n{\n    [Id<int>]\n    [IdInstance(\"A\", 1)]\n    public partial struct OrderId\n    {\n    }\n}"
    )]
    // Without the directive only the qualified name resolves.
    [Arguments(
        "[NetEvolve.Ids.Id<int>]\npublic partial struct OrderId\n{\n    public static readonly OrderId A = new(1);\n}",
        "[NetEvolve.Ids.Id<int>]\n[global::NetEvolve.Ids.IdInstance(\"A\", 1)]\npublic partial struct OrderId\n{\n}"
    )]
    public async Task Refactoring_KeepsTheSurroundingsOfTheType(
        string source,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, source, MarkerAttributes.Source);

        var action = (
            await CodeFixHarness.GetRefactoringsAsync(solution, "readonly OrderId", cancellationToken)
        ).Single();
        var changed = await CodeFixHarness.ApplyAsync(action, cancellationToken);

        _ = await Assert
            .That((await CodeFixHarness.GetSourcesAsync(changed, cancellationToken))[0])
            .IsEqualTo(expected);
    }

    private static string Id(string backing, string? attributes, string members = "") =>
        $"{Using}[Id<{backing}>]\n{(attributes is null ? "" : attributes + "\n")}public partial struct OrderId\n{{\n{members}}}";
}
