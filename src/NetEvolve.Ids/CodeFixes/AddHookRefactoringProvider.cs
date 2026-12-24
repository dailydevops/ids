namespace NetEvolve.Ids.CodeFixes;

using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using NetEvolve.Ids.Declarations;

/// <summary>
/// Offers "Add NormalizeInput method" and "Add Validate method" on an ID declaration. The rule of <see cref="IdCodeFixProvider"/> applies here as
/// well: no type of the generator or an analyzer may refer to this one.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(AddHookRefactoringProvider))]
[Shared]
internal sealed class AddHookRefactoringProvider : CodeRefactoringProvider
{
    /// <inheritdoc />
    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var cancellationToken = context.CancellationToken;
        var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var node = root!.FindNode(context.Span);
        // The declaration itself or one of its attributes, not a member of it.
        var type =
            node as StructDeclarationSyntax
            ?? node.FirstAncestorOrSelf<AttributeListSyntax>()?.Parent as StructDeclarationSyntax;
        if (type is null)
        {
            return;
        }

        var model = await context.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var symbol = model!.GetDeclaredSymbol(type, cancellationToken)!;
        var attribute = symbol
            .GetAttributes()
            .Select(data => data.AttributeClass)
            .FirstOrDefault(c => c is not null && IdDeclarationFactory.IsIdAttribute(c, symbol.ContainingAssembly));
        if (attribute is null)
        {
            return;
        }

        var backing = attribute.TypeArguments[0].ToMinimalDisplayString(model!, type.SpanStart);
        // string? in a file without nullable annotations would be a warning of its own.
        var error = model!.GetNullableContext(type.SpanStart).AnnotationsEnabled() ? "string?" : "string";
        foreach (var (name, returns) in Hooks.All)
        {
            if (!symbol.GetMembers(name).IsEmpty)
            {
                continue;
            }

            var method = returns is null
                ? $"private static {backing} {name}({backing} value) => value;"
                : $"private static {error} {name}({backing} value) => null;";
            context.RegisterRefactoring(
                CodeAction.Create(
                    $"Add {name} method",
                    _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(type, Add(type, method)))),
                    equivalenceKey: name
                )
            );
        }
    }

    private static StructDeclarationSyntax Add(StructDeclarationSyntax type, string source)
    {
        var method = SyntaxFactory.ParseMemberDeclaration(source)!.WithAdditionalAnnotations(Formatter.Annotation);
        // `struct X;` gets braces.
        if (type.OpenBraceToken.IsKind(SyntaxKind.None))
        {
            type = type.WithIdentifier(type.Identifier.WithTrailingTrivia(SyntaxFactory.ElasticLineFeed))
                .WithOpenBraceToken(SyntaxFactory.Token(SyntaxKind.OpenBraceToken))
                .WithCloseBraceToken(
                    SyntaxFactory.Token(default, SyntaxKind.CloseBraceToken, type.SemicolonToken.TrailingTrivia)
                )
                .WithSemicolonToken(default)
                .WithAdditionalAnnotations(Formatter.Annotation);
        }

        if (type.Members.Count > 0)
        {
            method = method.WithLeadingTrivia(SyntaxFactory.ElasticLineFeed);
        }

        return type.AddMembers(method);
    }
}
