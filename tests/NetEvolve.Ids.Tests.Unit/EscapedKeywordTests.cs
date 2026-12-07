namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

public class EscapedKeywordTests
{
    [Test]
    [Arguments("namespace @class.@event { [Id<int>] partial struct OrderId; }")]
    [Arguments("namespace Shop { [Id<int>] partial struct @event; }")]
    [Arguments("namespace Shop { public partial class @class { [Id<int>] public partial struct @event; } }")]
    public async Task Generator_EscapedKeywords_GeneratesCompilingCodeWithCleanHintNames(
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "EscapedKeywords",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var result = driver.GetRunResult();

        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert.That(result.GeneratedTrees).IsNotEmpty();
        _ = await Assert
            .That(
                result
                    .Results.SelectMany(r => r.GeneratedSources)
                    .Any(s => s.HintName.Contains('@', StringComparison.Ordinal))
            )
            .IsFalse();
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    [Test]
    public async Task Generator_ForeignIdWithEscapedKeywords_GeneratesCompilingCodeWithCleanHintNames(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            "using NetEvolve.Ids;\nnamespace @class { [Id<int>] public partial struct @event; }",
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<@class.@event>]",
            [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var result = driver.GetRunResult();

        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert
            .That(result.Results.SelectMany(r => r.GeneratedSources).Select(s => s.HintName))
            .Contains("class.event.Foreign.EfCore.g.cs");
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }
}
