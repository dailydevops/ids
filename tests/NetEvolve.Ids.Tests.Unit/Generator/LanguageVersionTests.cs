namespace NetEvolve.Ids.Tests.Unit.Generator;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>Backs the language version stated in the README requirements: the generated types need C# 11 or later.</summary>
public class LanguageVersionTests
{
    // One ID per backing type family: integer, string, Guid and Ulid.
    [Test]
    [Arguments("int")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task Generated_WithCSharp11_Compiles(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = Compile(backing, LanguageVersion.CSharp11, cancellationToken);

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    [Arguments("int")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task GeneratedWithHooks_WithCSharp11_Compiles(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = Compile(
            backing,
            LanguageVersion.CSharp11,
            cancellationToken,
            $"partial struct OrderId {{ static {backing} NormalizeInput({backing} value) => value; static string Validate({backing} value) => \"no\"; }}"
        );

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    [Arguments("int")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task Generated_WithCSharp10_FailsOnStaticAbstractInterfaceMembers(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = Compile(backing, LanguageVersion.CSharp10, cancellationToken);

        _ = await Assert.That(diagnostics.Any(d => d.Id == "CS8706")).IsTrue();
    }

    [Test]
    [SkipOnRoslyn44("C# 12 does not exist")]
    public async Task Declaration_WithSemicolonBody_NeedsCSharp12(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cs11 = Compile("int", LanguageVersion.CSharp11, cancellationToken, "partial struct OrderId;");
        var cs12 = Compile("int", TestSyntaxTree.CSharp12, cancellationToken, "partial struct OrderId;");

        _ = await Assert.That(cs11.Any(d => d.Id == "CS9058")).IsTrue();
        _ = await Assert.That(cs12).IsEmpty();
    }

    private static Diagnostic[] Compile(
        string backing,
        LanguageVersion language,
        CancellationToken cancellationToken,
        string declaration = "partial struct OrderId { }"
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(language);
        var probe = GeneratorHarness.CreateCompilation("Consumer", "", MessagePackReferences.Ulid(), cancellationToken);
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [
                TestSyntaxTree.ParseText(
                    $"using NetEvolve.Ids;\n[Id<{backing}>] public {declaration}",
                    options,
                    cancellationToken: cancellationToken
                ),
            ],
            probe.References,
            GeneratorHarness.CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, options);

        return [.. updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error)];
    }
}
