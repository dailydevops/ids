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

/// <summary>Replaces the argument of an <c>[IdInstance]</c> with a numeric text (NEID0015) or an invalid name (NEID0016).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(IdInstanceCodeFixProvider))]
[Shared]
internal sealed class IdInstanceCodeFixProvider : IdCodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(
            DeclarationDiagnostics.InvalidInstanceValue.Id,
            DeclarationDiagnostics.InvalidInstanceName.Id,
            HelperId
        );

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        if (
            diagnostic.Properties.TryGetValue(DeclarationAnalyzer.ReplacementProperty, out var replacement)
            && replacement is not null
        )
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    $"Change to {replacement}",
                    async cancellationToken =>
                    {
                        var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
                        var node = (ExpressionSyntax)
                            root!.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
                        return context.Document.WithSyntaxRoot(
                            root.ReplaceNode(node, SyntaxFactory.ParseExpression(replacement).WithTriviaFrom(node))
                        );
                    },
                    equivalenceKey: RuleOf(diagnostic)
                ),
                diagnostic
            );
        }

        return Task.CompletedTask;
    }
}
