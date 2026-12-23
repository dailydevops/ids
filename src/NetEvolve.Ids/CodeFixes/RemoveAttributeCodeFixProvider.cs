namespace NetEvolve.Ids.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Analyzers;
using NetEvolve.Ids.Declarations;

/// <summary>Removes a duplicate ID attribute (NEID0005) a redundant integration attribute (NEID0008) or a second instance of a name (NEID0016).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RemoveAttributeCodeFixProvider))]
[Shared]
internal sealed class RemoveAttributeCodeFixProvider : IdCodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(
            DeclarationDiagnostics.DuplicateAttribute.Id,
            DeclarationDiagnostics.RedundantIntegrationAttribute.Id,
            DeclarationDiagnostics.InvalidInstanceName.Id,
            HelperId
        );

    // Several attributes of one list or one declaration are removed in one pass; the batch fixer would drop some.
    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() =>
        FixAllProvider.Create(
            static async (context, document, diagnostics) =>
                await RemoveAsync(
                        document,
                        diagnostics.Where(d => RuleOf(d) == context.CodeActionEquivalenceKey && !IsReplaced(d)),
                        context.CancellationToken
                    )
                    .ConfigureAwait(false)
        );

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var rule = RuleOf(diagnostic);
        if (
            rule == DeclarationDiagnostics.DuplicateAttribute.Id
            || rule == DeclarationDiagnostics.RedundantIntegrationAttribute.Id
            // Only the hidden helper in the source marks a duplicate name; the generator diagnostic does not say why.
            || (
                diagnostic.Id == HelperId
                && rule == DeclarationDiagnostics.InvalidInstanceName.Id
                && !IsReplaced(diagnostic)
            )
        )
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    "Remove the attribute",
                    cancellationToken => RemoveAsync(context.Document, [diagnostic], cancellationToken),
                    equivalenceKey: rule
                ),
                diagnostic
            );
        }

        return Task.CompletedTask;
    }

    // IdInstanceCodeFixProvider changes these.
    private static bool IsReplaced(Diagnostic diagnostic) =>
        diagnostic.Properties.ContainsKey(DeclarationAnalyzer.ReplacementProperty);

    private static async Task<Document> RemoveAsync(
        Document document,
        IEnumerable<Diagnostic> diagnostics,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = (await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false))!;
        var attributes = diagnostics
            .Select(d =>
                root.FindNode(d.Location.SourceSpan, getInnermostNodeForTie: true)
                    .FirstAncestorOrSelf<AttributeSyntax>()
            )
            .OfType<AttributeSyntax>()
            .Distinct()
            .OrderByDescending(a => a.SpanStart)
            .ToArray();

        root = root.TrackNodes(attributes);
        foreach (var attribute in attributes)
        {
            root = Remove(root, root.GetCurrentNode(attribute)!);
        }

        return document.WithSyntaxRoot(root);
    }

    private static SyntaxNode Remove(SyntaxNode root, AttributeSyntax attribute)
    {
        var list = (AttributeListSyntax)attribute.Parent!;
        if (list.Attributes.Count > 1)
        {
            var keep = attribute.DescendantTrivia().Any(static t => IsComment(t))
                ? SyntaxRemoveOptions.KeepExteriorTrivia
                : SyntaxRemoveOptions.KeepNoTrivia;
            return root.RemoveNode(attribute, keep)!;
        }

        // The whole list goes, with its line; the comments around it stay.
        var previous = list.GetFirstToken().GetPreviousToken();
        var next = list.GetLastToken().GetNextToken(includeZeroWidth: true);
        var leading = list.GetLeadingTrivia();
        var trailing = list.GetTrailingTrivia();
        var kept = leading.ToList();
        while (kept.Count > 0 && kept[kept.Count - 1].IsKind(SyntaxKind.WhitespaceTrivia))
        {
            kept.RemoveAt(kept.Count - 1);
        }

        if (trailing.Any(static t => IsComment(t)))
        {
            kept.AddRange(leading.Skip(kept.Count));
            kept.AddRange(trailing);
        }
        else if (!previous.IsKind(SyntaxKind.None) && !previous.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia))
        {
            // The list shared its line with the code before it, so the line break stays.
            kept.AddRange(trailing.Where(static t => t.IsKind(SyntaxKind.EndOfLineTrivia)));
        }

        root = root.TrackNodes(list);
        var target = root.FindToken(next.SpanStart, findInsideTrivia: false);
        target = next.IsKind(SyntaxKind.EndOfFileToken) ? ((CompilationUnitSyntax)root).EndOfFileToken : target;
        root = root.ReplaceToken(target, target.WithLeadingTrivia(kept.Concat(target.LeadingTrivia)));
        return root.RemoveNode(
            root.GetCurrentNode(list)!,
            SyntaxRemoveOptions.KeepNoTrivia | SyntaxRemoveOptions.KeepUnbalancedDirectives
        )!;
    }

    private static bool IsComment(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia);
}
