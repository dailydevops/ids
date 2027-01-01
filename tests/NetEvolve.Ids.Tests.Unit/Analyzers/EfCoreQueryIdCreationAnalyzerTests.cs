namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NetEvolve.Ids.Analyzers;
using NetEvolve.Ids.Tests.Unit.Generator;

public class EfCoreQueryIdCreationAnalyzerTests
{
    private const string Id = "NEID0011";

    private const string Header = """
        using System.Linq;
        using Microsoft.EntityFrameworkCore;
        using NetEvolve.Ids;
        [Id<int>] partial struct OrderId { }
        class Order { public OrderId Id { get; set; } }
        class Ctx : DbContext { public DbSet<Order> Orders => Set<Order>(); }

        """;

    [Test]
    [Arguments("c.Orders.Where(o => o.Id == new OrderId(v))", "new OrderId(v)")]
    [Arguments("c.Orders.Where(o => o.Id == (OrderId)v)", "(OrderId)v")]
    [Arguments("c.Orders.Where(o => o.Id == new OrderId(v)).OrderBy(o => o.Id)", "new OrderId(v)")]
    [Arguments("c.Orders.AsNoTracking().Where(o => o.Id == new OrderId(v))", "new OrderId(v)")]
    [Arguments("c.Orders.Where(o => new[] { new OrderId(v) }.Contains(o.Id))", "new OrderId(v)")]
    [Arguments("from o in c.Orders where o.Id == new OrderId(v) select o", "new OrderId(v)")]
    [Arguments("c.Orders.Single(o => o.Id == new OrderId(v))", "new OrderId(v)")]
    public async Task IdCreatedInPredicate_ReportsInfoAtCreation(
        string query,
        string expectedLocationText,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(expectedLocationText);
        var source = Header + $"class Q {{ void F(Ctx c, int v) {{ var r = {query}; }} }}";

        var diagnostics = await AnalyzerHarness.RunAsync(
            source,
            cancellationToken,
            GeneratorHarness.EfCoreReferences()
        );

        var diagnostic = diagnostics.Single(d => d.Id == Id);
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Info);
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.LastIndexOf(expectedLocationText, StringComparison.Ordinal));
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(expectedLocationText.Length);
    }

    [Test]
    [Arguments("var id = new OrderId(v); var r = c.Orders.Where(o => o.Id == id);")]
    [Arguments("var r = c.Orders.Where(o => o.Id == OrderId.Empty);")]
    [Arguments("var r = c.Orders.AsEnumerable().Where(o => o.Id == new OrderId(v));")]
    [Arguments("var r = c.Orders.ToList().Where(o => o.Id == new OrderId(v));")]
    [Arguments("var r = new[] { new Order() }.Where(o => o.Id == new OrderId(v));")]
    [Arguments("var r = new[] { new Order() }.AsQueryable().Where(o => o.Id == new OrderId(v));")]
    [Arguments("var r = Enumerable.Empty<Order>().AsQueryable().Where(o => o.Id == new OrderId(v));")]
    [Arguments("var x = new OrderId(v);")]
    [Arguments("System.Func<Order, bool> p = o => o.Id == new OrderId(v);")]
    public async Task IdOutsideQueryExpression_ReportsNothing(string body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = Header + $"class Q {{ void F(Ctx c, int v) {{ {body} }} }}";

        var diagnostics = await AnalyzerHarness.RunAsync(
            source,
            cancellationToken,
            GeneratorHarness.EfCoreReferences()
        );

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }

    [Test]
    [Arguments("c.Orders.Where(a => c.Orders.Any(b => b.Id == new OrderId(1)))", "new OrderId(1)")]
    [Arguments("c.Orders.Select(a => c.Orders.Count(b => b.Id == (OrderId)1))", "(OrderId)1")]
    [Arguments("c.Orders.Any(a => c.Orders.Where(b => b.Id == new OrderId(1)).Any())", "new OrderId(1)")]
    [Arguments("c.Orders.Where(a => c.Orders.Any(b => c.Orders.Any(d => d.Id == new OrderId(1))))", "new OrderId(1)")]
    [Arguments("from a in c.Orders where c.Orders.Any(b => b.Id == new OrderId(1)) select a", "new OrderId(1)")]
    [Arguments(
        "c.Orders.Where(a => c.Orders.Any(b => b.Id == new OrderId(1)) && a.Id == new OrderId(2))",
        "new OrderId(1)",
        "new OrderId(2)"
    )]
    [Arguments(
        "c.Orders.Where(a => c.Orders.Any(b => b.Id == new OrderId(1) || c.Orders.Any(d => d.Id == new OrderId(2))))",
        "new OrderId(1)",
        "new OrderId(2)"
    )]
    public async Task IdCreatedInNestedQuery_ReportsEachCreationOnce(
        string query,
        string first,
        string? second = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = Header + $"class Q {{ void F(Ctx c) {{ var r = {query}; }} }}";

        var diagnostics = await AnalyzerHarness.RunAsync(
            source,
            cancellationToken,
            GeneratorHarness.EfCoreReferences()
        );

        var actual = diagnostics.Where(d => d.Id == Id).Select(d => d.Location.SourceSpan.Start).Order().ToArray();
        var expected = new[] { first, second }
            .OfType<string>()
            .Select(text => source.IndexOf(text, StringComparison.Ordinal))
            .ToArray();
        _ = await Assert.That(actual).IsEquivalentTo(expected);
    }

    [Test]
    public async Task EfCoreNotReferenced_ReportsNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string source = """
            using System.Linq;
            using NetEvolve.Ids;
            [Id<int>] partial struct OrderId { }
            class Order { public OrderId Id { get; set; } }
            class Q { void F(int v) { var r = new[] { new Order() }.AsQueryable().Where(o => o.Id == new OrderId(v)); } }
            """;

        var diagnostics = await AnalyzerHarness.RunAsync(source, cancellationToken);

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }

    [Test]
    [Arguments("c.Orders.Where(o => o.Id == new OrderId(v))", true)]
    [Arguments("c.Orders.Where(o => o.Id == (OrderId)v)", true)]
    [Arguments("c.Orders.Where(o => o.Id == (OrderId)v)", false)]
    public async Task ReferencedIdCreatedInPredicate_ReportsInfo(
        string query,
        bool runGenerator,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            Header.Replace("[Id<int>] partial struct OrderId { }", string.Empty, StringComparison.Ordinal)
            + $"class Q {{ void F(Ctx c, int v) {{ var r = {query}; }} }}";

        var diagnostics = await AnalyzerHarness.RunAsync(
            source,
            cancellationToken,
            [.. GeneratorHarness.EfCoreReferences(), AnalyzerHarness.EmitDomainReference(cancellationToken)],
            runGenerator
        );

        _ = await Assert.That(diagnostics.Count(d => d.Id == Id)).IsEqualTo(1);
    }

    [Test]
    [Arguments("c.Orders.Where(o => true)", true)]
    [Arguments("c.Orders.Single(o => true)", true)]
    [Arguments("c.Orders.AsNoTracking()", false)]
    [Arguments("new[] { new Order() }.Where(o => true)", false)]
    [Arguments("string.Concat(\"a\", \"b\")", false)]
    public async Task HasExpressionParameter_IsTrueOnlyForExpressionTreeOperators(
        string call,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "AnalyzerTests",
            Header.Replace("[Id<int>] partial struct OrderId { }", "struct OrderId { }", StringComparison.Ordinal)
                + $"class Q {{ void F(Ctx c) {{ var r = {call}; }} }}",
            GeneratorHarness.EfCoreReferences(),
            cancellationToken
        );
        var tree = compilation.SyntaxTrees.Single();
        var root = await tree.GetRootAsync(cancellationToken);
        var syntax = root.DescendantNodes().OfType<VariableDeclaratorSyntax>().Last().Initializer!.Value;
        var invocation = (IInvocationOperation)
            compilation.GetSemanticModel(tree).GetOperation(syntax, cancellationToken)!;

        var result = EfCoreQueryIdCreationAnalyzer.HasExpressionParameter(
            invocation.TargetMethod,
            compilation.GetTypeByMetadataName("System.Linq.Expressions.Expression`1")!
        );

        _ = await Assert.That(result).IsEqualTo(expected);
    }
}
