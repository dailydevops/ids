namespace NetEvolve.Ids.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Declarations;

/// <summary>Adds <see langword="partial"/> to the ID (NEID0001) or to the types that contain it (NEID0004).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PartialCodeFixProvider))]
[Shared]
internal sealed class PartialCodeFixProvider : IdCodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(
            DeclarationDiagnostics.NotPartial.Id,
            DeclarationDiagnostics.ContainingTypeNotPartial.Id,
            HelperId
        );

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var rule = RuleOf(diagnostic);
        var containing = rule == DeclarationDiagnostics.ContainingTypeNotPartial.Id;
        if (
            (!containing && rule != DeclarationDiagnostics.NotPartial.Id)
            || await GetTypeAsync(context.Document, diagnostic, context.CancellationToken).ConfigureAwait(false)
                is not { } type
        )
        {
            return;
        }

        var title = containing ? "Make the containing types partial" : "Make the ID partial";
        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken =>
                    ReplaceAsync(
                        context.Document.Project.Solution,
                        GetTargets(type.Symbol, containing, cancellationToken),
                        AddPartial,
                        cancellationToken
                    ),
                equivalenceKey: rule
            ),
            diagnostic
        );
    }

    private static IEnumerable<TypeDeclarationSyntax> GetTargets(
        INamedTypeSymbol id,
        bool containing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var symbols = new List<INamedTypeSymbol>();
        if (containing)
        {
            for (var parent = id.ContainingType; parent is not null; parent = parent.ContainingType)
            {
                symbols.Add(parent);
            }
        }
        else
        {
            symbols.Add(id);
        }

        return symbols
            .SelectMany(symbol => GetParts(symbol, cancellationToken))
            .Where(static part => !part.Modifiers.Any(SyntaxKind.PartialKeyword));
    }

    // partial is the last modifier; without one, the comments in front of the keyword move in front of it.
    private static TypeDeclarationSyntax AddPartial(TypeDeclarationSyntax type)
    {
        var partial = SyntaxFactory.Token(SyntaxKind.PartialKeyword).WithTrailingTrivia(SyntaxFactory.Space);
        if (type.Modifiers.Count == 0)
        {
            partial = partial.WithLeadingTrivia(type.Keyword.LeadingTrivia);
            type = type.WithKeyword(type.Keyword.WithLeadingTrivia());
        }

        return (TypeDeclarationSyntax)type.WithModifiers(type.Modifiers.Add(partial));
    }
}
