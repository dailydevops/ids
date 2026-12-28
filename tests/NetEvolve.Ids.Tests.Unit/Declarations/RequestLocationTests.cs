namespace NetEvolve.Ids.Tests.Unit.Declarations;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>The position of an assembly-level <c>[IdSupport…]</c> request, on which the diagnostics are reported.</summary>
public class RequestLocationTests
{
    private const string Markers = """
        namespace NetEvolve.Ids
        {
            class IdSupportDapperAttribute : System.Attribute { }
            class IdSupportDapperAttribute<T> : System.Attribute { }
        }
        """;

    // Expected lines and columns are those of the file itself: #line does not move them.
    [Test]
    [Arguments("", false, 0, 11, 0, 45)]
    [Arguments("#line 100 \"Mapped.cs\"\n", false, 1, 11, 1, 45)]
    [Arguments("", true, 0, 11, 2, 1)]
    public async Task Request_Location_IsTheUnmappedSpanOfTheAttribute(
        string directive,
        bool multiLine,
        int startLine,
        int startColumn,
        int endLine,
        int endColumn,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var foreign = $"NetEvolve.Ids.IdSupportDapper<{(multiLine ? "\n    int\n" : "int")}>";
        var source = $"{directive}[assembly: {foreign}]";
        var local = source.Replace(foreign, "NetEvolve.Ids.IdSupportDapper", StringComparison.Ordinal);

        var foreignLocation = ForeignIdFactory
            .Collect(Compile(source, cancellationToken), cancellationToken)
            .AsImmutableArray()
            .Single()
            .Location;
        var localLocation = IdDeclarationFactory
            .GetExplicitIntegrations(Compile(local, cancellationToken).Assembly, cancellationToken)
            .Single()
            .Location;

        var start = new LinePosition(startLine, startColumn);
        _ = await Assert
            .That(foreignLocation)
            .IsEqualTo(
                new SourceLocation(
                    "Requests.cs",
                    new TextSpan(source.IndexOf(foreign, StringComparison.Ordinal), foreign.Length),
                    new LinePositionSpan(start, new LinePosition(endLine, endColumn))
                )
            );
        _ = await Assert
            .That(localLocation)
            .IsEqualTo(
                new SourceLocation(
                    "Requests.cs",
                    new TextSpan(local.IndexOf("NetEvolve", StringComparison.Ordinal), 29),
                    new LinePositionSpan(start, new LinePosition(startLine, startColumn + 29))
                )
            );
    }

    [Test]
    public async Task ToSourceLocation_OfAReference_DoesNotReadTheSyntaxNode(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tree = TestSyntaxTree.ParseText("class C;", cancellationToken: cancellationToken).WithFilePath("C.cs");

        var location = IdDeclarationFactory.ToSourceLocation(
            new UnreadableReference(tree, new TextSpan(6, 1)),
            cancellationToken
        );

        _ = await Assert
            .That(location)
            .IsEqualTo(
                new SourceLocation(
                    "C.cs",
                    new TextSpan(6, 1),
                    new LinePositionSpan(new LinePosition(0, 6), new LinePosition(0, 7))
                )
            );
    }

    private sealed class UnreadableReference(SyntaxTree tree, TextSpan span) : SyntaxReference
    {
        public override SyntaxTree SyntaxTree => tree;

        public override TextSpan Span => span;

        public override SyntaxNode GetSyntax(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("The syntax node must not be read.");
    }

    private static Microsoft.CodeAnalysis.CSharp.CSharpCompilation Compile(
        string source,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return GeneratorHarness
            .CreateCompilation("Infra", Markers, cancellationToken: cancellationToken)
            .AddSyntaxTrees(
                TestSyntaxTree.ParseText(source, cancellationToken: cancellationToken).WithFilePath("Requests.cs")
            );
    }
}
