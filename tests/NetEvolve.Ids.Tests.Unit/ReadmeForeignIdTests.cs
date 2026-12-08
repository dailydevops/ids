namespace NetEvolve.Ids.Tests.Unit;

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Compiles the two-project sample of the package README: the block <c>csharp project=domain</c> is the referenced project, and
/// every block <c>csharp project=requesting</c> is compiled against it. The other samples compile as one project, see <see cref="ReadmeTests"/>.
/// </summary>
public partial class ReadmeForeignIdTests
{
    [Test]
    public async Task Readme_ReferencedProjectBlocks_CompileAsTwoProjects(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = await File.ReadAllTextAsync(
            Path.Combine(BenchmarkDocumentationTests.FindRepositoryRoot(), "src", "NetEvolve.Ids", "README.md"),
            cancellationToken
        );
        var blocks = ProjectBlock().Matches(text).ToList();
        var domain = blocks.Single(b => b.Groups["project"].Value == "domain").Groups["code"].Value;
        var requesting = blocks.Where(b => b.Groups["project"].Value == "requesting").ToList();
        var reference = MetadataReference.CreateFromImage(
            GeneratorHarness.EmitDomain("Domain", domain, cancellationToken: cancellationToken)
        );

        var diagnostics = requesting
            .SelectMany(block => Compile(block.Groups["code"].Value, reference, cancellationToken))
            .ToList();

        _ = await Assert.That(diagnostics).IsEmpty();
        _ = await Assert.That(requesting.Count).IsGreaterThanOrEqualTo(2);
    }

    private static IEnumerable<string> Compile(
        string source,
        MetadataReference domain,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = CSharpCompilation.Create(
            "MyShop",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)],
            [
                .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                    .Split(Path.PathSeparator)
                    .Select(path => GeneratorHarness.CreateFileReference(path)),
                domain,
            ],
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                generalDiagnosticOption: ReportDiagnostic.Error
            )
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return updated
            .GetDiagnostics(cancellationToken)
            .Concat(driver.GetRunResult().Diagnostics)
            .Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .Select(d => d.ToString());
    }

    [GeneratedRegex(
        @"^```csharp project=(?<project>\w+)\r?\n(?<code>.*?)^```",
        RegexOptions.Multiline | RegexOptions.Singleline
    )]
    private static partial Regex ProjectBlock();
}
