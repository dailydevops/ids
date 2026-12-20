namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;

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
        var updated = RunWithDocumentation(backing, cancellationToken);

        var diagnostics = updated
            .GetDiagnostics(cancellationToken)
            .Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .Select(d => d.ToString())
            .ToArray();

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    /// <summary>
    /// Every consumer compiles its own copy of the marker attributes, so in a documentation file they would carry the same
    /// member IDs in every assembly. The XML comment generator of Microsoft.AspNetCore.OpenApi merges the documentation
    /// files of all project references and fails on the duplicate IDs at run time (dotnet/aspnetcore#67192).
    /// </summary>
    [Test]
    public async Task MarkerAttributes_WithDocumentationDiagnosed_StayOutOfTheDocumentationFile(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var updated = RunWithDocumentation("int", cancellationToken);
        using var documentation = new MemoryStream();
        _ = updated.Emit(Stream.Null, xmlDocumentationStream: documentation, cancellationToken: cancellationToken);
        documentation.Position = 0;

        var leaked = XDocument
            .Load(documentation)
            .Descendants("member")
            .Select(member => (string)member.Attribute("name")!)
            .Where(name =>
                DocumentationCommentId
                    .GetFirstSymbolForDeclarationId(name, updated)
                    ?.Locations.Any(location =>
                        location.SourceTree?.FilePath.EndsWith(MarkerAttributes.HintName, StringComparison.Ordinal)
                        == true
                    ) == true
            )
            .ToArray();

        _ = await Assert.That(leaked).IsEmpty();
    }

    private static Compilation RunWithDocumentation(string backing, CancellationToken cancellationToken)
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
        return GeneratorHarness.Run(compilation, cancellationToken, options).Compilation;
    }
}
