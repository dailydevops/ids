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

/// <summary>Declares <see cref="IFormattable"/> on the ID (NEID0017), so that the Refit generator sends it.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RefitQueryIdCodeFixProvider))]
[Shared]
internal sealed class RefitQueryIdCodeFixProvider : IdCodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(RefitQueryIdAnalyzer.QueryId.Id);

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var location = diagnostic.AdditionalLocations[0];
        var root = await location.SourceTree!.GetRootAsync(context.CancellationToken).ConfigureAwait(false);
        // The analyzer puts the additional location on the identifier of the declaration.
        var id = (TypeDeclarationSyntax)root.FindToken(location.SourceSpan.Start).Parent!;

        context.RegisterCodeFix(
            CodeAction.Create(
                "Declare IFormattable on the ID",
                cancellationToken =>
                    ReplaceAsync(context.Document.Project.Solution, [id], AddFormattable, cancellationToken),
                equivalenceKey: diagnostic.Id
            ),
            diagnostic
        );
    }

    private static TypeDeclarationSyntax AddFormattable(TypeDeclarationSyntax type)
    {
        BaseTypeSyntax formattable = SyntaxFactory.SimpleBaseType(
            SyntaxFactory.ParseTypeName("System.IFormattable").WithAdditionalAnnotations(Simplifier.Annotation)
        );
        var space = SyntaxFactory.Space;

        // The trivia behind the last token of the head moves behind the new interface.
        if (type.BaseList is not { } bases)
        {
            var name = type.Identifier;
            var colon = SyntaxFactory.Token(SyntaxKind.ColonToken).WithTrailingTrivia(space);
            return (TypeDeclarationSyntax)
                type.WithIdentifier(name.WithTrailingTrivia(space))
                    .WithBaseList(
                        SyntaxFactory.BaseList(
                            colon,
                            SyntaxFactory.SingletonSeparatedList(formattable.WithTrailingTrivia(name.TrailingTrivia))
                        )
                    );
        }

        var last = bases.Types.Last();
        var types = bases.Types.Replace(last, last.WithoutTrailingTrivia()).GetWithSeparators();
        var comma = SyntaxFactory.Token(SyntaxKind.CommaToken).WithTrailingTrivia(space);
        return (TypeDeclarationSyntax)
            type.WithBaseList(
                bases.WithTypes(
                    SyntaxFactory.SeparatedList<BaseTypeSyntax>(
                        types.Add(comma).Add(formattable.WithTrailingTrivia(last.GetTrailingTrivia()))
                    )
                )
            );
    }
}
