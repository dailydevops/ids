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

/// <summary>
/// Corrects <see langword="static"/>, the parameter type and the return type of a hook method (NEID0013); the body stays,
/// except that a <see langword="bool"/> <c>Validate</c> returns <see langword="null"/> or a message instead.
/// A method with another number of parameters or with type parameters has no mechanical fix.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(HookSignatureCodeFixProvider))]
[Shared]
internal sealed class HookSignatureCodeFixProvider : IdCodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(DeclarationDiagnostics.WrongHookSignature.Id);

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var cancellationToken = context.CancellationToken;
        var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var diagnostic = context.Diagnostics[0];
        if (
            root!.FindToken(diagnostic.Location.SourceSpan.Start).Parent
                is not MethodDeclarationSyntax { TypeParameterList: null, ParameterList.Parameters.Count: 1 } method
            || method.Modifiers.Any(SyntaxKind.PartialKeyword)
        )
        {
            return;
        }

        var name = method.Identifier.ValueText;
        var parameterType = SyntaxFactory.ParseTypeName(
            diagnostic.Properties[DeclarationAnalyzer.ParameterTypeProperty]!
        );
        var returns = diagnostic.Properties[DeclarationAnalyzer.ReturnTypeProperty]!;
        if (name == Hooks.Validate)
        {
            var model = await context.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            // string? in a file without nullable annotations would be a warning of its own.
            returns = model!.GetNullableContext(method.SpanStart).AnnotationsEnabled() ? returns : "string";
        }

        var returnType = SyntaxFactory.ParseTypeName(returns);

        context.RegisterCodeFix(
            CodeAction.Create(
                $"Correct the signature of {name}",
                _ =>
                    Task.FromResult(
                        context.Document.WithSyntaxRoot(
                            root.ReplaceNode(method, Correct(Messages(method, name), returnType, parameterType))
                        )
                    ),
                equivalenceKey: diagnostic.Id
            ),
            diagnostic
        );
    }

    // A bool Validate: every `return x;` and `=> x` of the method itself becomes `x ? null : "..."`.
    private static MethodDeclarationSyntax Messages(MethodDeclarationSyntax method, string name)
    {
        if (
            name != Hooks.Validate
            || method.ReturnType is not PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.BoolKeyword }
        )
        {
            return method;
        }

        if (method.ExpressionBody is { } body)
        {
            return method.WithExpressionBody(body.WithExpression(Message(body.Expression)));
        }

        // Lambdas and local functions have their own returns.
        var returns = method
            .DescendantNodes(static node =>
                node is not (LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
            )
            .OfType<ReturnStatementSyntax>()
            .Where(static statement => statement.Expression is not null);
        return method.ReplaceNodes(returns, static (_, statement) =>
            statement.WithExpression(Message(statement.Expression!))
        );
    }

    private static ExpressionSyntax Message(ExpressionSyntax expression)
    {
        if (expression is ThrowExpressionSyntax)
        {
            return expression;
        }

        var condition = expression.WithoutTrivia();
        // These bind weaker than ?: and would swallow it.
        if (condition is ConditionalExpressionSyntax or AssignmentExpressionSyntax or LambdaExpressionSyntax)
        {
            condition = SyntaxFactory.ParenthesizedExpression(condition);
        }

        return SyntaxFactory
            .ParseExpression($"{condition} ? null : \"The value is not valid.\"")
            .WithTriviaFrom(expression);
    }

    private static MethodDeclarationSyntax Correct(
        MethodDeclarationSyntax method,
        TypeSyntax returnType,
        TypeSyntax parameterType
    )
    {
        var parameter = method.ParameterList.Parameters[0];
        method = method.ReplaceNode(
            parameter,
            parameter.WithModifiers(default).WithType(parameterType.WithTrailingTrivia(SyntaxFactory.Space))
        );
        method = method.WithReturnType(returnType.WithTriviaFrom(method.ReturnType));

        // A static method cannot be readonly.
        var index = method.Modifiers.IndexOf(SyntaxKind.ReadOnlyKeyword);
        if (index >= 0)
        {
            var leading = method.Modifiers[index].LeadingTrivia;
            method = method.WithModifiers(method.Modifiers.RemoveAt(index));
            if (index == 0)
            {
                method =
                    method.Modifiers.Count > 0
                        ? method.ReplaceToken(method.Modifiers[0], method.Modifiers[0].WithLeadingTrivia(leading))
                        : method.WithReturnType(method.ReturnType.WithLeadingTrivia(leading));
            }
        }

        if (method.Modifiers.Any(SyntaxKind.StaticKeyword))
        {
            return method;
        }

        var keyword = SyntaxFactory.Token(SyntaxKind.StaticKeyword).WithTrailingTrivia(SyntaxFactory.Space);
        if (method.Modifiers.Count == 0)
        {
            keyword = keyword.WithLeadingTrivia(method.ReturnType.GetLeadingTrivia());
            method = method.WithReturnType(method.ReturnType.WithLeadingTrivia());
        }

        return method.WithModifiers(method.Modifiers.Add(keyword));
    }
}
