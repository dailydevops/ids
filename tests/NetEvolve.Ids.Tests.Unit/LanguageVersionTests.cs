namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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
    public async Task Generated_WithCSharp10_FailsOnStaticAbstractInterfaceMembers(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = Compile(backing, LanguageVersion.CSharp10, cancellationToken);

        _ = await Assert.That(diagnostics.Any(d => d.Id == "CS8706")).IsTrue();
    }

    private static Diagnostic[] Compile(string backing, LanguageVersion language, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(language);
        var probe = GeneratorHarness.CreateCompilation("Consumer", "", MessagePackReferences.Ulid(), cancellationToken);
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [
                CSharpSyntaxTree.ParseText(
                    $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct OrderId {{ }}",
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
