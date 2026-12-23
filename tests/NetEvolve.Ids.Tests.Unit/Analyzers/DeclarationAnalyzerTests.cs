namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>Which of the generator and the analyzer reports what about a declaration.</summary>
public class DeclarationAnalyzerTests
{
    private const string Using = "using NetEvolve.Ids;\n";

    [Test]
    public async Task RedundantIntegration_OfTypeAndAssembly_IsReportedByTheAnalyzerOnly(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, analyzer) = await Run(
            [
                Using
                    + "[assembly: IdSupportEntityFramework]\n[Id<int>] [IdSupportEntityFramework] partial struct OrderId { }",
            ],
            cancellationToken,
            GeneratorHarness.EfCoreReferences()
        );

        _ = await Assert.That(generator).IsEmpty();
        _ = await Assert.That(analyzer.Select(d => d.Id)).IsEquivalentTo(["NEID0008", "NEID0008"]);
    }

    [Test]
    public async Task RedundantIntegration_DisabledByPragma_IsSuppressed(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, analyzer) = await Run(
            [
                Using
                    + "#pragma warning disable NEID0008\n[Id<int>] [IdSupportEntityFramework] partial struct OrderId { }",
            ],
            cancellationToken,
            GeneratorHarness.EfCoreReferences()
        );

        _ = await Assert.That(analyzer.Where(d => !d.IsSuppressed)).IsEmpty();
    }

    private static async Task<(ImmutableArray<Diagnostic> Generator, ImmutableArray<Diagnostic> Analyzer)> Run(
        string[] sources,
        CancellationToken cancellationToken,
        IEnumerable<MetadataReference>? references = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness
            .CreateCompilation("AnalyzerTests", sources[0], references, cancellationToken)
            .AddSyntaxTrees(
                sources.Skip(1).Select(s => TestSyntaxTree.ParseText(s, cancellationToken: cancellationToken))
            );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        return (driver.GetRunResult().Diagnostics, await AnalyzerHarness.AnalyzeAsync(updated, cancellationToken));
    }
}
