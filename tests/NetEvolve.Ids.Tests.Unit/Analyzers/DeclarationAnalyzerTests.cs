namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>Which of the generator and the analyzer reports what about a declaration.</summary>
public class DeclarationAnalyzerTests
{
    private const string Using = "using NetEvolve.Ids;\n";

    // The rules stay generator diagnostics: the compiler drops all analyzer diagnostics of a command line build with a
    // declaration error, which an invalid ID easily causes. The analyzer only adds a hidden diagnostic for the fix.
    [Test]
    [Arguments("NEID0001", "[Id<int>] struct OrderId { }")]
    [Arguments("NEID0002", "[Id<int>] partial class OrderId { }")]
    [Arguments("NEID0002", "[Id<int>] partial record struct OrderId { }")]
    [Arguments("NEID0004", "class Outer { [Id<int>] internal partial struct OrderId { } }")]
    [Arguments("NEID0005", "[Id<int>] [Id<long>] partial struct OrderId { }")]
    public async Task FixableRule_AddsOneHiddenDiagnosticAtTheSameLocation(
        string id,
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, analyzer) = await Run([Using + declaration], cancellationToken);

        _ = await Assert.That(generator.Select(d => d.Id)).IsEquivalentTo([id]);
        var helper = analyzer.Single();
        _ = await Assert.That(helper.Id).IsEqualTo("NEIDFIX");
        _ = await Assert.That(helper.Severity).IsEqualTo(DiagnosticSeverity.Hidden);
        _ = await Assert.That(helper.Descriptor.CustomTags).Contains(WellKnownDiagnosticTags.NotConfigurable);
        _ = await Assert.That(helper.Properties["Rule"]).IsEqualTo(id);
        _ = await Assert.That(helper.Location.IsInSource).IsTrue();
        _ = await Assert.That(helper.Location.SourceSpan).IsEqualTo(generator[0].Location.SourceSpan);
    }

    [Test]
    [Arguments("[Id<int>] partial struct OrderId<T> { }")]
    [Arguments("partial class Outer { [Id<int>] private partial struct OrderId { } }")]
    [Arguments("[Id<decimal>] partial struct OrderId { }")]
    [Arguments("[Id<int>] partial struct OrderId { }")]
    public async Task RuleWithoutFix_OrValidId_AddsNothing(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, analyzer) = await Run([Using + declaration], cancellationToken);

        _ = await Assert.That(analyzer).IsEmpty();
    }

    [Test]
    public async Task FixableRule_TypeSplitOverFiles_IsAddedOnce(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, analyzer) = await Run(
            ["partial class OrderId { }", Using + "class Other { }\n[Id<int>] partial class OrderId { }"],
            cancellationToken
        );

        _ = await Assert.That(analyzer.Select(d => d.Id)).IsEquivalentTo(["NEIDFIX"]);
        _ = await Assert
            .That(analyzer[0].Location.GetLineSpan().StartLinePosition.Line)
            .IsEqualTo(generator.Single().Location.GetLineSpan().StartLinePosition.Line);
    }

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

    // The compiler rejects the attribute there, and the generator does not read such a type either.
    [Test]
    [Arguments("[Id<int>] public enum OrderId { }")]
    [Arguments("[Id<int>] public delegate void OrderId();")]
    public async Task IdAttributeOnATypeWithoutMembers_ReportsNothing(
        string source,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync($"using NetEvolve.Ids;\n{source}", cancellationToken);

        _ = await Assert.That(diagnostics.Where(d => d.Id.StartsWith("NEID", StringComparison.Ordinal))).IsEmpty();
    }
}
