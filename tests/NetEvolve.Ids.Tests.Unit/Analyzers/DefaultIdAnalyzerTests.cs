namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using Microsoft.CodeAnalysis;

public class DefaultIdAnalyzerTests
{
    private const string Id = "NEID0006";
    private const string Header = "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId { }\n";

    [Test]
    [Arguments("class C { OrderId F() => default(OrderId); }", "default(OrderId)")]
    [Arguments("class C { OrderId F() => default; }", "default")]
    [Arguments("class C { void F() { OrderId id = default; } }", "default")]
    [Arguments("class C { void F(OrderId id = default) { } }", "default")]
    [Arguments("class C { void G(OrderId id) { } void F() => G(default); }", "default")]
    [Arguments("class C { OrderId F() => new OrderId(); }", "new OrderId()")]
    [Arguments("class C { void F() { OrderId id = new(); } }", "new()")]
    [Arguments("class C { void F() { var id = new OrderId { }; } }", "new OrderId { }")]
    [Arguments(
        "namespace N { class C { global::OrderId F() => default(global::OrderId); } }",
        "default(global::OrderId)"
    )]
    public async Task IdWithoutValue_ReportsWarningAtExpression(
        string code,
        string expectedLocationText,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(expectedLocationText);
        var source = Header + code;

        var diagnostics = await AnalyzerHarness.RunAsync(source, cancellationToken);

        var diagnostic = diagnostics.Single(d => d.Id == Id);
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Warning);
        var start = source.LastIndexOf(expectedLocationText, StringComparison.Ordinal);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Start).IsEqualTo(start);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(expectedLocationText.Length);
    }

    [Test]
    [Arguments("class C { OrderId F() => OrderId.Empty; }")]
    [Arguments("class C { OrderId F() => new OrderId(5); }")]
    [Arguments("class C { OrderId F() => (OrderId)5; }")]
    [Arguments("class C { int F() => default; }")]
    [Arguments("class C { int F() => default(int); }")]
    [Arguments("class C { object F() => new object(); }")]
    [Arguments("struct Plain { } class C { Plain F() => default; Plain G() => new Plain(); }")]
    [Arguments("partial struct OrderId { static OrderId F() => default; }")]
    [Arguments("partial struct OrderId { static OrderId F() => default(OrderId); }")]
    [Arguments("partial struct OrderId { static OrderId F() => new OrderId(); }")]
    [Arguments("partial struct OrderId { static OrderId F() => new(); }")]
    [Arguments("partial struct OrderId { class Nested { OrderId F() => default; } }")]
    [Arguments("partial struct OrderId { OrderId F() { OrderId Local() => default; return Local(); } }")]
    [Arguments("class C { bool F(OrderId id) => id == default; }")]
    [Arguments("class C { bool F(OrderId id) => default == id; }")]
    [Arguments("class C { bool F(OrderId id) => id != default; }")]
    [Arguments("class C { bool F(OrderId id) => default != id; }")]
    [Arguments("class C { bool F(OrderId id) => id == default(OrderId); }")]
    [Arguments("class C { bool F(OrderId id) => default(OrderId) != id; }")]
    [Arguments("class C { bool F(OrderId id) => id is default; }")]
    [Arguments("class C { bool F(OrderId id) => id is not default; }")]
    public async Task IdAllowed_ReportsNothing(string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(Header + code, cancellationToken);

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }

    [Test]
    [Arguments("class C { OrderId F() => default(OrderId); }", "default(OrderId)")]
    [Arguments("class C { OrderId F() => new OrderId(); }", "new OrderId()")]
    public async Task StringId_WithoutValue_ReportsWarning(
        string code,
        string expectedLocationText,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(expectedLocationText);
        var source = "using NetEvolve.Ids;\n[Id<string>] partial struct OrderId { }\n" + code;

        var diagnostics = await AnalyzerHarness.RunAsync(source, cancellationToken);

        var diagnostic = diagnostics.Single(d => d.Id == Id);
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.LastIndexOf(expectedLocationText, StringComparison.Ordinal));
    }

    [Test]
    [Arguments("class C { bool F(OrderId id) => id == default; }")]
    [Arguments("class C { OrderId F() => OrderId.Empty; }")]
    public async Task StringId_Allowed_ReportsNothing(string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(
            "using NetEvolve.Ids;\n[Id<string>] partial struct OrderId { }\n" + code,
            cancellationToken
        );

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }

    [Test]
    public async Task ComparisonInSameStatement_NonComparisonDefaultStillReports(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string code = "class C { OrderId F(OrderId id, bool b) => id == default && b ? default : id; }";
        var source = Header + code;

        var diagnostics = await AnalyzerHarness.RunAsync(source, cancellationToken);

        var diagnostic = diagnostics.Single(d => d.Id == Id);
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.LastIndexOf("default", StringComparison.Ordinal));
    }

    [Test]
    [Arguments("class C { OrderId F() => default(OrderId); }", true)]
    [Arguments("class C { OrderId F() => default; }", true)]
    [Arguments("class C { OrderId F() => new OrderId(); }", true)]
    [Arguments("class C { OrderId F() => default(OrderId); }", false)]
    public async Task ReferencedIdWithoutValue_ReportsWarning(
        string code,
        bool runGenerator,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(
            code,
            cancellationToken,
            [AnalyzerHarness.EmitDomainReference(cancellationToken)],
            runGenerator
        );

        _ = await Assert.That(diagnostics.Count(d => d.Id == Id)).IsEqualTo(1);
    }

    [Test]
    [Arguments("class C { OrderId F() => OrderId.Empty; }")]
    [Arguments("class C { bool F(OrderId id) => id == default; }")]
    [Arguments("class C { Plain F() => default; Plain G() => new Plain(); }")]
    public async Task ReferencedTypeAllowed_ReportsNothing(string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await AnalyzerHarness.RunAsync(
            code,
            cancellationToken,
            [AnalyzerHarness.EmitDomainReference(cancellationToken)]
        );

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }
}
