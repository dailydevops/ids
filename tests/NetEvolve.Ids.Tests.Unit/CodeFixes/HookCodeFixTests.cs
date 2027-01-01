namespace NetEvolve.Ids.Tests.Unit.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using NetEvolve.Ids.Generator;

/// <summary>The fix of NEID0013 and the refactorings "Add NormalizeInput method" and "Add Validate method".</summary>
public class HookCodeFixTests
{
    private const string Using = "using NetEvolve.Ids;\n";

    [Test]
    [Arguments("int NormalizeInput(int value) => value;", "static int NormalizeInput(int value) => value;")]
    [Arguments(
        "private int NormalizeInput(int value) => value;",
        "private static int NormalizeInput(int value) => value;"
    )]
    [Arguments("readonly int NormalizeInput(int value) => value;", "static int NormalizeInput(int value) => value;")]
    [Arguments(
        "readonly private int NormalizeInput(int value) => value;",
        "private static int NormalizeInput(int value) => value;"
    )]
    [Arguments("static long NormalizeInput(int value) => value;", "static int NormalizeInput(int value) => value;")]
    [Arguments("static int NormalizeInput(long value) => 0;", "static int NormalizeInput(int value) => 0;")]
    [Arguments("static int NormalizeInput(ref int value) => value;", "static int NormalizeInput(int value) => value;")]
    [Arguments(
        "// keep\n    void NormalizeInput(string value) { }",
        "// keep\n    static int NormalizeInput(int value) { }"
    )]
    public async Task WrongSignature_IsCorrected(string member, string expected, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Wrap(member));

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0013", cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources.Single()).IsEqualTo(Wrap(expected));
    }

    [Test]
    [Arguments(
        "bool Validate(int value) => value > 0;",
        "static string? Validate(int value) => value > 0 ? null : \"The value is not valid.\";"
    )]
    [Arguments(
        "private static bool Validate(int value)\n    {\n        if (value > 0)\n        {\n            return true;\n        }\n\n        return value == -1;\n    }",
        "private static string? Validate(int value)\n    {\n        if (value > 0)\n        {\n            return true ? null : \"The value is not valid.\";\n        }\n\n        return value == -1 ? null : \"The value is not valid.\";\n    }"
    )]
    [Arguments(
        "static bool Validate(int value) => value > 1 ? true : value == 0;",
        "static string? Validate(int value) => (value > 1 ? true : value == 0) ? null : \"The value is not valid.\";"
    )]
    [Arguments(
        "static bool Validate(int value)\n    {\n        bool Positive() { return value > 0; }\n        return Positive() || value == -1;\n    }",
        "static string? Validate(int value)\n    {\n        bool Positive() { return value > 0; }\n        return Positive() || value == -1 ? null : \"The value is not valid.\";\n    }"
    )]
    [Arguments("static int Validate(int value) => value;", "static string? Validate(int value) => value;")]
    [Arguments("static bool Validate(int value) => throw null!;", "static string? Validate(int value) => throw null!;")]
    [Arguments("string? Validate(int value) => null;", "static string? Validate(int value) => null;")]
    public async Task WrongValidateSignature_IsCorrected(
        string member,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, "#nullable enable\n" + Wrap(member));

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0013", cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources.Single()).IsEqualTo("#nullable enable\n" + Wrap(expected));
    }

    // string? in a file without nullable annotations would be a warning of its own.
    [Test]
    public async Task WrongValidateSignature_WithoutNullableContext_ReturnsString(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(
            null,
            "#nullable disable\n" + Wrap("static int Validate(int value) => 0;")
        );

        var changed = await CodeFixHarness.FixAsync(solution, "NEID0013", cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert
            .That(sources.Single())
            .IsEqualTo("#nullable disable\n" + Wrap("static string Validate(int value) => 0;"));
    }

    [Test]
    [Arguments("static int NormalizeInput() => 0;")]
    [Arguments("static int NormalizeInput<T>(int value) => value;")]
    public async Task SignatureWithoutMechanicalFix_OffersNothing(string member, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Wrap(member));
        var diagnostic = (await CodeFixHarness.GetDiagnosticsAsync(solution, cancellationToken)).Single(d =>
            d.Id == "NEID0013"
        );

        var actions = await CodeFixHarness.GetActionsAsync(solution, diagnostic, cancellationToken);

        _ = await Assert.That(actions).IsEmpty();
    }

    [Test]
    [Arguments(
        "[Id<int>]\npublic partial struct OrderId\n{\n}",
        "[Id<int>]\npublic partial struct OrderId\n{\n    private static int NormalizeInput(int value) => value;\n}"
    )]
    [Arguments(
        "[Id<System.Guid>]\npartial struct OrderId\n{\n    public int A => 1;\n}",
        "[Id<System.Guid>]\npartial struct OrderId\n{\n    public int A => 1;\n\n    private static System.Guid NormalizeInput(System.Guid value) => value;\n}"
    )]
    public async Task Refactoring_AddsNormalizeInput(
        string source,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Using + source, MarkerAttributes.Source);

        var action = (await CodeFixHarness.GetRefactoringsAsync(solution, "OrderId", cancellationToken)).Single(a =>
            a.Title == "Add NormalizeInput method"
        );
        var changed = await CodeFixHarness.ApplyAsync(action, cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert.That(sources[0]).IsEqualTo(Using + expected);
    }

    // `struct X;` gets braces; the result compiles and the method is found.
    [Test]
    [SkipOnRoslyn44("a struct without a body is C# 12")]
    public async Task Refactoring_SemicolonBody_GetsBraces(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(
            null,
            Using + "[Id<string>]\npartial struct OrderId;",
            MarkerAttributes.Source
        );

        var action = (await CodeFixHarness.GetRefactoringsAsync(solution, "OrderId", cancellationToken)).Single(a =>
            a.Title == "Add NormalizeInput method"
        );
        var changed = await CodeFixHarness.ApplyAsync(action, cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert
            .That(sources[0])
            .IsEqualTo(
                Using
                    + "[Id<string>]\npartial struct OrderId\n{\n    private static string NormalizeInput(string value) => value;\n}"
            );
        _ = await Assert
            .That(
                await CodeFixHarness.GetDiagnosticsAsync(
                    CodeFixHarness.CreateSolution(null, sources[0]),
                    cancellationToken
                )
            )
            .DoesNotContain(d => d.Severity >= DiagnosticSeverity.Warning);
    }

    [Test]
    [Arguments(
        "[Id<int>] partial struct OrderId { static int NormalizeInput(int value) => value; static string? Validate(int value) => null; }"
    )]
    [Arguments("[Id<int>] partial struct OrderId { int NormalizeInput; int Validate; }")]
    [Arguments("partial struct OrderId { }")]
    [Arguments("[Id<int>] partial class OrderId { }")]
    public async Task Refactoring_HookExistsOrNoId_OffersNothing(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, Using + source, MarkerAttributes.Source);

        var actions = await CodeFixHarness.GetRefactoringsAsync(solution, "OrderId", cancellationToken);

        _ = await Assert.That(actions).IsEmpty();
    }

    [Test]
    [Arguments("#nullable enable\n", "[Id<int>]\npartial struct OrderId\n{\n}", "string?")]
    [Arguments("#nullable disable\n", "[Id<int>]\npartial struct OrderId\n{\n}", "string")]
    public async Task Refactoring_AddsValidate(
        string nullable,
        string source,
        string returns,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var solution = CodeFixHarness.CreateSolution(null, nullable + Using + source, MarkerAttributes.Source);

        var action = (await CodeFixHarness.GetRefactoringsAsync(solution, "OrderId", cancellationToken)).Single(a =>
            a.Title == "Add Validate method"
        );
        var changed = await CodeFixHarness.ApplyAsync(action, cancellationToken);

        var sources = await CodeFixHarness.GetSourcesAsync(changed, cancellationToken);
        _ = await Assert
            .That(sources[0])
            .IsEqualTo(
                $"{nullable}{Using}[Id<int>]\npartial struct OrderId\n{{\n    private static {returns} Validate(int value) => null;\n}}"
            );
    }

    private static string Wrap(string member) => $"{Using}[Id<int>]\npartial struct OrderId\n{{\n    {member}\n}}";
}
