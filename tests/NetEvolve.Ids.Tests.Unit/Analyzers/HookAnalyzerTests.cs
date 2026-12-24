namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using Microsoft.CodeAnalysis;

/// <summary>NEID0013 (wrong hook signature) and NEID0014 (hook bypassed by a user constructor).</summary>
public class HookAnalyzerTests
{
    private const string Using = "using NetEvolve.Ids;\n";

    [Test]
    [Arguments("[Id<int>] partial struct OrderId { int NormalizeInput(int value) => value; }")]
    [Arguments("[Id<int>] partial struct OrderId { static long NormalizeInput(int value) => value; }")]
    [Arguments("[Id<int>] partial struct OrderId { static int NormalizeInput(long value) => 0; }")]
    [Arguments("[Id<int>] partial struct OrderId { static int NormalizeInput(ref int value) => value; }")]
    [Arguments("[Id<int>] partial struct OrderId { static int NormalizeInput() => 0; }")]
    [Arguments("[Id<int>] partial struct OrderId { static void NormalizeInput(int value) { } }")]
    [Arguments(
        "#nullable enable\n[Id<string>] partial struct OrderId { static string? NormalizeInput(string value) => value; }"
    )]
    public async Task WrongSignature_ReportsNEID0013(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(Using + declaration, cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0013");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Warning);
        var source = await diagnostic.Location.SourceTree!.GetTextAsync(cancellationToken);
        var text = source.ToString(diagnostic.Location.SourceSpan);
        _ = await Assert.That(text).IsEqualTo("NormalizeInput");
    }

    [Test]
    [Arguments("[Id<int>] partial struct OrderId { string? Validate(int value) => null; }", "int")]
    [Arguments("[Id<int>] partial struct OrderId { static bool Validate(int value) => true; }", "int")]
    [Arguments("[Id<int>] partial struct OrderId { static string Validate(long value) => \"\"; }", "int")]
    [Arguments("[Id<string>] partial struct OrderId { static string Validate() => \"\"; }", "string")]
    public async Task WrongValidateSignature_ReportsNEID0013(
        string declaration,
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(Using + declaration, cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0013");
        _ = await Assert
            .That(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .IsEqualTo(
                $"The method 'Validate' is ignored, its signature must be 'static string? Validate({backing} value)'"
            );
    }

    [Test]
    public async Task OwnConstructor_WithValidate_ReportsNEID0014(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(
            Using
                + "[Id<int>] partial struct OrderId { public OrderId(int value) => _value = value; static string Validate(int value) => \"\"; }",
            cancellationToken
        );

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0014");
        _ = await Assert
            .That(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .Contains("'Validate'");
    }

    [Test]
    [Arguments("[Id<int>] partial struct OrderId { static int NormalizeInput(int value) => value; }")]
    [Arguments("[Id<int>] partial struct OrderId { public static int NormalizeInput(int value) => value; }")]
    // An overload next to the hook is a helper of the user.
    [Arguments(
        "[Id<int>] partial struct OrderId { static int NormalizeInput(int value) => value; static int NormalizeInput(long value) => 0; }"
    )]
    [Arguments(
        "#nullable enable\n[Id<string>] partial struct OrderId { static string NormalizeInput(string? value) => value!; }"
    )]
    [Arguments("#nullable enable\n[Id<int>] partial struct OrderId { static string? Validate(int value) => null; }")]
    [Arguments(
        "#nullable enable\n[Id<string>] partial struct OrderId { static string Validate(string? value) => \"\"; }"
    )]
    [Arguments("partial struct OrderId { int NormalizeInput(int value) => value; }")]
    public async Task ValidHookOrOtherMember_ReportsNothing(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(Using + declaration, cancellationToken);

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task OwnConstructor_WithHook_ReportsNEID0014(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(
            Using
                + "[Id<int>] partial struct OrderId { public OrderId(int value) => _value = value; static int NormalizeInput(int value) => value; }",
            cancellationToken
        );

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0014");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Warning);
    }

    [Test]
    [Arguments("[Id<int>] partial struct OrderId { public OrderId(int value) => _value = value; }")]
    [Arguments(
        "[Id<int>] partial struct OrderId { public OrderId(string value) : this(1) { } static int NormalizeInput(int value) => value; }"
    )]
    public async Task ConstructorWithoutHook_OrOtherParameter_ReportsNothing(
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(Using + declaration, cancellationToken);

        _ = await Assert.That(diagnostics).IsEmpty();
    }
}
