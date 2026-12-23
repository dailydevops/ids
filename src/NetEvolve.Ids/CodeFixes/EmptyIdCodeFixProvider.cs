namespace NetEvolve.Ids.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;
using NetEvolve.Ids.Analyzers;

/// <summary>Replaces an ID created without a value (NEID0006) with <c>TId.Empty</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(EmptyIdCodeFixProvider))]
[Shared]
internal sealed class EmptyIdCodeFixProvider : IdCodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(DefaultIdAnalyzer.DefaultId.Id);

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var cancellationToken = context.CancellationToken;
        var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (
            root!.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
                is not ExpressionSyntax expression
            // Neither a statement nor a default parameter value can be `TId.Empty`, and an initializer would be lost.
            || expression.Parent is ExpressionStatementSyntax
            || expression.Parent is EqualsValueClauseSyntax { Parent: ParameterSyntax }
            || expression is BaseObjectCreationExpressionSyntax { Initializer: not null }
        )
        {
            return;
        }

        var model = await context.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (model!.GetTypeInfo(expression, cancellationToken).Type is not { } type)
        {
            return;
        }

        // Fully qualified, the simplifier shortens it as far as the place allows.
        var empty = SyntaxFactory
            .ParseExpression($"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.Empty")
            .WithTriviaFrom(expression)
            .WithAdditionalAnnotations(Simplifier.Annotation);
        context.RegisterCodeFix(
            CodeAction.Create(
                "Use Empty",
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(expression, empty))),
                equivalenceKey: DefaultIdAnalyzer.DefaultId.Id
            ),
            diagnostic
        );
    }
}
