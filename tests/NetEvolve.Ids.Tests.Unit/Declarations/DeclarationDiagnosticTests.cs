namespace NetEvolve.Ids.Tests.Unit.Declarations;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Tests.Unit.Generator;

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
    [Arguments("NEID0007", "partial class Outer { [Id<int>] private partial struct OrderId; }", "OrderId")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] partial struct OrderId; }", "OrderId")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] protected partial struct OrderId; }", "OrderId")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] private protected partial struct OrderId; }", "OrderId")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] protected internal partial struct OrderId; }", "OrderId")]
    [Arguments(
        "NEID0007",
        "public partial class Outer { private partial class Middle { [Id<int>] public partial struct OrderId; } }",
        "OrderId"
    )]
    [Arguments(
        "NEID0007",
        "public partial class Outer { protected partial class Middle { [Id<int>] public partial struct OrderId; } }",
        "OrderId"
    )]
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
        ArgumentNullException.ThrowIfNull(expectedLocationText);
        var start = source.IndexOf(expectedLocationText, StringComparison.Ordinal);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Start).IsEqualTo(start);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(expectedLocationText.Length);
        _ = await Assert
            .That(result.GeneratedTrees.Any(tree => tree.FilePath.EndsWith(".Id.g.cs", StringComparison.Ordinal)))
            .IsFalse();
    }

    [Test]
    [Arguments("[Id<decimal>] partial struct OrderId;")]
    [Arguments("[NetEvolve.Ids.Id<decimal>] partial struct OrderId;")]
    [Arguments("[global::NetEvolve.Ids.Id<decimal>] partial struct OrderId;")]
    [Arguments("[Id<decimal>(), Obsolete] partial struct OrderId;")]
    public async Task Declaration_UnsupportedBackingType_ReportsAtTypeArgument(
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = "using System;\nusing NetEvolve.Ids;\n" + declaration;
        var (_, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("DiagnosticTests", source, cancellationToken: cancellationToken),
            cancellationToken
        );

        var diagnostic = driver
            .GetRunResult()
            .Diagnostics.Single(d => d.Id == DeclarationDiagnostics.UnsupportedBackingType.Id);

        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.IndexOf("decimal", StringComparison.Ordinal));
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo("decimal".Length);
    }

    [Test]
    [Arguments("protected")]
    [Arguments("private protected")]
    [Arguments("protected internal")]
    public async Task Declaration_ProtectedStyle_ReportsOnlyNeid0007(
        string modifiers,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $"using NetEvolve.Ids;\npartial class Outer {{ [Id<int>] {modifiers} partial struct OrderId; }}";
        var (output, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("DiagnosticTests", source, cancellationToken: cancellationToken),
            cancellationToken
        );

        _ = await Assert.That(driver.GetRunResult().Diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0007"]);
        _ = await Assert
            .That(output.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    [Test]
    [Arguments("partial class Outer { [Id<int>] internal partial struct OrderId; }")]
    [Arguments("public partial class Outer { [Id<int>] public partial struct OrderId; }")]
    [Arguments("[Id<int>] public partial struct OrderId;")]
    [Arguments("[Id<int>] partial struct OrderId;")]
    [Arguments("internal partial class Outer { [Id<int>] public partial struct OrderId; }")]
    [Arguments(
        "public partial class Outer { internal partial class Middle { [Id<int>] internal partial struct OrderId; } }"
    )]
    public async Task Declaration_Valid_ReportsNoDiagnostic(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (_, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(
                "DiagnosticTests",
                "using NetEvolve.Ids;\n" + declaration,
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
