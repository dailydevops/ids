namespace NetEvolve.Ids.CodeFixes;

using System.Composition;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Declarations;

/// <summary>
/// Turns <c>public static readonly TId Name = new(constant);</c> inside an ID into an <c>[IdInstance]</c> attribute.
/// The rule of <see cref="IdCodeFixProvider"/> applies here as well: no type of the generator or an analyzer may refer
/// to this one.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(IdInstanceRefactoringProvider))]
[Shared]
internal sealed class IdInstanceRefactoringProvider : CodeRefactoringProvider
{
    /// <inheritdoc />
    public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
    {
        var cancellationToken = context.CancellationToken;
        var root = await context.Document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var field = root!.FindNode(context.Span).FirstAncestorOrSelf<FieldDeclarationSyntax>();
        if (
            field?.Parent is not StructDeclarationSyntax type
            || field.Declaration.Variables is not { Count: 1 } variables
            || !Has(field, SyntaxKind.PublicKeyword)
            || !Has(field, SyntaxKind.StaticKeyword)
            || !Has(field, SyntaxKind.ReadOnlyKeyword)
            || variables[0].Initializer?.Value
                is not BaseObjectCreationExpressionSyntax
                {
                    Initializer: null,
                    ArgumentList.Arguments: { Count: 1 } arguments
                } creation
        )
        {
            return;
        }

        var model = (await context.Document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false))!;
        var symbol = model.GetDeclaredSymbol(type, cancellationToken)!;
        var member = (IFieldSymbol)model.GetDeclaredSymbol(variables[0], cancellationToken)!;
        var expression = arguments[0].Expression;
        var constant = model.GetConstantValue(expression, cancellationToken);
        var idAttribute = symbol
            .GetAttributes()
            .Select(data => data.AttributeClass)
            .FirstOrDefault(c => c is not null && IdDeclarationFactory.IsIdAttribute(c, symbol.ContainingAssembly));
        if (
            idAttribute is null
            || !constant.HasValue
            || !SymbolEqualityComparer.Default.Equals(member.Type, symbol)
            || !SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(creation, cancellationToken).Type, symbol)
        )
        {
            return;
        }

        var attributes = IdDeclarationFactory.Scan(symbol, idAttribute.OriginalDefinition);
        var declaration = IdDeclarationFactory.Build(symbol, attributes, cancellationToken);
        if (
            IdInstance.Convert(declaration, constant.Value) is null
            || IdInstance.IsUsed(symbol, declaration, member.Name, member)
        )
        {
            return;
        }

        // An attribute of the type does not see its members without a qualifier, so those are replaced by their value.
        var value = expression
            .DescendantNodesAndSelf()
            .OfType<SimpleNameSyntax>()
            .Any(name =>
                SymbolEqualityComparer.Default.Equals(
                    model.GetSymbolInfo(name, cancellationToken).Symbol?.ContainingType,
                    symbol
                )
            )
            ? SymbolDisplay.FormatPrimitive(constant.Value!, quoteStrings: true, useHexadecimalNumbers: false)
            : expression.ToString();
        var text = $"{SymbolDisplay.FormatLiteral(member.Name, quote: true)}, {value}";
        if (Summary(member, cancellationToken) is { Length: > 0 } summary)
        {
            text += $", Description = {SymbolDisplay.FormatLiteral(summary, quote: true)}";
        }

        var attribute = model.LookupNamespacesAndTypes(type.SpanStart, name: IdInstance.AttributeName).IsEmpty
            ? "global::NetEvolve.Ids.IdInstance"
            : "IdInstance";
        context.RegisterRefactoring(
            CodeAction.Create(
                "Convert to an IdInstance attribute",
                _ =>
                    Task.FromResult(
                        context.Document.WithSyntaxRoot(root.ReplaceNode(type, Move(type, field, attribute, text)))
                    ),
                equivalenceKey: IdInstance.AttributeName
            )
        );
    }

    private static bool Has(FieldDeclarationSyntax field, SyntaxKind modifier) => field.Modifiers.Any(modifier);

    private static string? Summary(ISymbol field, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var xml = field.GetDocumentationCommentXml(cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(xml))
        {
            return null;
        }

        try
        {
            var lines = XElement.Parse(xml!).Element("summary")?.Value.Split('\n');
            return lines is null ? null : string.Join("\n", lines.Select(static line => line.Trim())).Trim();
        }
        catch (System.Xml.XmlException)
        {
            // A broken comment has no text to keep.
            return null;
        }
    }

    private static StructDeclarationSyntax Move(
        StructDeclarationSyntax type,
        FieldDeclarationSyntax field,
        string attribute,
        string arguments
    )
    {
        var list = SyntaxFactory.AttributeList(
            SyntaxFactory.SingletonSeparatedList(
                SyntaxFactory.Attribute(
                    SyntaxFactory.ParseName(attribute),
                    SyntaxFactory.ParseAttributeArgumentList($"({arguments})")
                )
            )
        );
        var result = type.RemoveNode(field, SyntaxRemoveOptions.KeepUnbalancedDirectives)!;
        if (result.AttributeLists.Count > 0)
        {
            var last = result.AttributeLists.Last();
            list = list.WithLeadingTrivia(
                    last.GetLeadingTrivia().Reverse().TakeWhile(static t => t.IsKind(SyntaxKind.WhitespaceTrivia))
                )
                .WithTrailingTrivia(last.GetTrailingTrivia());
        }
        else
        {
            list = list.WithLeadingTrivia(result.GetLeadingTrivia()).WithTrailingTrivia(SyntaxFactory.LineFeed);
            result = result.WithoutLeadingTrivia();
        }

        return result.AddAttributeLists(list);
    }
}
