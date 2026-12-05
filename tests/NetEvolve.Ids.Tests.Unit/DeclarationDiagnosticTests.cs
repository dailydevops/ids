namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

public class DeclarationDiagnosticTests
{
    [Test]
    [Arguments("NEID0001", "[Id<int>] struct OrderId;", "OrderId")]
    [Arguments("NEID0002", "[Id<int>] partial class OrderId;", "OrderId")]
    [Arguments("NEID0002", "[Id<int>] partial record struct OrderId;", "OrderId")]
    [Arguments("NEID0002", "[Id<int>] ref partial struct OrderId;", "OrderId")]
    [Arguments("NEID0003", "[Id<int>] partial struct OrderId<T>;", "OrderId")]
    [Arguments("NEID0003", "partial class Outer<T> { [Id<int>] partial struct OrderId; }", "OrderId")]
    [Arguments("NEID0004", "class Outer { [Id<int>] partial struct OrderId; }", "OrderId")]
    [Arguments("NEID0004", "partial class Outer { struct Middle { [Id<int>] partial struct OrderId; } }", "OrderId")]
    [Arguments("NEID0005", "[Id<int>] [Id<long>] partial struct OrderId;", "Id<long>")]
    public async Task Declaration_Invalid_ReportsErrorAtLocationAndGeneratesNoSource(
        string id,
        string declaration,
        string expectedLocationText,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = "using NetEvolve.Ids;\n" + declaration;
        var (_, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("DiagnosticTests", source, cancellationToken: cancellationToken),
            cancellationToken
        );
        var result = driver.GetRunResult();

        var diagnostic = result.Diagnostics.Single(d => d.Id == id);
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert.That(diagnostic.Location.SourceTree).IsNotNull();
        _ = await Assert
            .That(
                diagnostic
                    .Location.SourceTree!.ToString()
                    .Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
            )
            .IsEqualTo(expectedLocationText);
        _ = await Assert
            .That(result.GeneratedTrees.Any(tree => tree.FilePath.EndsWith(".Id.g.cs", StringComparison.Ordinal)))
            .IsFalse();
    }

    [Test]
    public async Task Declaration_Valid_ReportsNoDiagnostic(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (_, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(
                "DiagnosticTests",
                "using NetEvolve.Ids;\npartial class Outer { [Id<int>] partial struct OrderId; }",
                cancellationToken: cancellationToken
            ),
            cancellationToken
        );
        var result = driver.GetRunResult();

        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert
            .That(result.GeneratedTrees.Any(tree => tree.FilePath.EndsWith(".Id.g.cs", StringComparison.Ordinal)))
            .IsTrue();
    }
}
