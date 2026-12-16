namespace NetEvolve.Ids.Tests.Unit.Generator;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>A project with <c>GenerateDocumentationFile</c> and warnings as errors must build with the generated code.</summary>
public class DocumentationModeTests
{
    [Test]
    [Arguments("System.Guid")]
    [Arguments("string")]
    [Arguments("int")]
    public async Task Generated_WithDocumentationDiagnosed_RaisesNoCS1591(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(documentationMode: DocumentationMode.Diagnose);
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [
                CSharpSyntaxTree.ParseText(
                    $"using NetEvolve.Ids;\n/// <summary>Order.</summary>\n[Id<{backing}>] public partial struct OrderId {{ }}",
                    options,
                    cancellationToken: cancellationToken
                ),
            ],
            [.. GeneratorHarness.CreateCompilation("Seed", "", cancellationToken: cancellationToken).References],
            GeneratorHarness.CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, options);

        var diagnostics = updated
            .GetDiagnostics(cancellationToken)
            .Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .Select(d => d.ToString())
            .ToArray();

        _ = await Assert.That(diagnostics).IsEmpty();
    }
}
