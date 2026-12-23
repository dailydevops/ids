namespace NetEvolve.Ids.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Analyzers;

/// <summary>
/// Base of the code fixes. They live in the generator assembly, but no type of the generator or an analyzer may refer to
/// one of them or to a Workspaces type: the command line compiler does not supply that assembly.
/// </summary>
internal abstract class IdCodeFixProvider : CodeFixProvider
{
    /// <summary>The ID of the hidden diagnostic that marks a declaration a fix exists for.</summary>
    protected static string HelperId => DeclarationAnalyzer.CodeFixAvailable.Id;

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <summary>The rule a diagnostic stands for: its own ID, or the one the hidden diagnostic names.</summary>
    protected static string RuleOf(Diagnostic diagnostic) =>
        diagnostic.Properties.TryGetValue(DeclarationAnalyzer.RuleProperty, out var rule) && rule is not null
            ? rule
            : diagnostic.Id;

    /// <summary>The type whose identifier the diagnostic is on.</summary>
    protected static async Task<(TypeDeclarationSyntax Node, INamedTypeSymbol Symbol)?> GetTypeAsync(
        Document document,
        Diagnostic diagnostic,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        return
            root!.FindToken(diagnostic.Location.SourceSpan.Start).Parent is TypeDeclarationSyntax node
            && model!.GetDeclaredSymbol(node, cancellationToken) is { } symbol
            ? (node, symbol)
            : null;
    }

    /// <summary>Every part of a type, in whichever document it is.</summary>
    protected static IEnumerable<TypeDeclarationSyntax> GetParts(
        INamedTypeSymbol symbol,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return symbol
            .DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(cancellationToken))
            .OfType<TypeDeclarationSyntax>();
    }

    /// <summary>Replaces the types in all of their documents. Nested types are rewritten together.</summary>
    protected static async Task<Solution> ReplaceAsync(
        Solution solution,
        IEnumerable<TypeDeclarationSyntax> types,
        Func<TypeDeclarationSyntax, TypeDeclarationSyntax> change,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var group in types.GroupBy(type => type.SyntaxTree))
        {
            // Another generator's output has no document; it is left as it is.
            if (solution.GetDocument(group.Key) is { } document)
            {
                var root = await group.Key.GetRootAsync(cancellationToken).ConfigureAwait(false);
                solution = solution.WithDocumentSyntaxRoot(
                    document.Id,
                    root.ReplaceNodes(group, (_, current) => change(current))
                );
            }
        }

        return solution;
    }
}
