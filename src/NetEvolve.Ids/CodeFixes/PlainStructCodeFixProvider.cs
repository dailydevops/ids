namespace NetEvolve.Ids.CodeFixes;

using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Declarations;

/// <summary>
/// Changes a <see langword="class"/>, <see langword="record"/> or <see langword="record"/> <see langword="struct"/> ID to a <see langword="struct"/> (NEID0002), where that
/// is a mechanical change: no base list, no primary constructor, no member a struct cannot have.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PlainStructCodeFixProvider))]
[Shared]
internal sealed class PlainStructCodeFixProvider : IdCodeFixProvider
{
    // LanguageVersion.CSharp12 by its value: the older Roslyn builds have no such member.
    private const LanguageVersion CSharp12 = (LanguageVersion)1200;

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(DeclarationDiagnostics.NotPlainStruct.Id, HelperId);

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var rule = RuleOf(diagnostic);
        if (
            rule != DeclarationDiagnostics.NotPlainStruct.Id
            || await GetTypeAsync(context.Document, diagnostic, context.CancellationToken).ConfigureAwait(false)
                is not { } type
        )
        {
            return;
        }

        var parts = GetParts(type.Symbol, context.CancellationToken).ToArray();
        if (!parts.All(CanBecomeStruct))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                "Change to struct",
                cancellationToken =>
                    ReplaceAsync(context.Document.Project.Solution, parts, ToStruct, cancellationToken),
                equivalenceKey: rule
            ),
            diagnostic
        );
    }

    private static bool CanBecomeStruct(TypeDeclarationSyntax type) =>
        type is ClassDeclarationSyntax or RecordDeclarationSyntax
        && type.BaseList is null
        && !HasParameterList(type)
        && !type.Modifiers.Any(SyntaxKind.StaticKeyword)
        && !type.Modifiers.Any(SyntaxKind.AbstractKeyword)
        && !type.Members.Any(static member =>
            member is DestructorDeclarationSyntax
            || member.Modifiers.Any(SyntaxKind.ProtectedKeyword)
            || member.Modifiers.Any(SyntaxKind.VirtualKeyword)
            || member.Modifiers.Any(SyntaxKind.AbstractKeyword)
        );

    private static bool HasParameterList(TypeDeclarationSyntax type) =>
#if ROSLYN4_4
        // Roslyn 4.4 knows a parameter list on records only.
        type is RecordDeclarationSyntax { ParameterList: not null };
#else
        type.ParameterList is not null;
#endif

    private static TypeDeclarationSyntax ToStruct(TypeDeclarationSyntax type)
    {
        var keyword = type.Keyword;
        var trailing = keyword.TrailingTrivia;
        if (type is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.None))
        {
            // Comments between `record` and `struct` or `class` stay.
            var between = trailing.AddRange(record.ClassOrStructKeyword.LeadingTrivia);
            var rest = record.ClassOrStructKeyword.TrailingTrivia;
            trailing = between.Any(static t => IsComment(t)) ? between.AddRange(rest) : rest;
        }

        // `sealed` is what every struct is, and the compiler rejects it.
        var modifiers = type.Modifiers;
        var leading = keyword.LeadingTrivia;
        var index = modifiers.IndexOf(SyntaxKind.SealedKeyword);
        if (index >= 0)
        {
            var moved = modifiers[index].LeadingTrivia;
            modifiers = modifiers.RemoveAt(index);
            if (index < modifiers.Count)
            {
                modifiers = modifiers.Replace(
                    modifiers[index],
                    modifiers[index].WithLeadingTrivia(moved.AddRange(modifiers[index].LeadingTrivia))
                );
            }
            else
            {
                leading = moved.AddRange(leading);
            }
        }

        var openBrace = type.OpenBraceToken;
        var closeBrace = type.CloseBraceToken;
        var semicolon = type.SemicolonToken;
        var identifier = type.Identifier;
        // `struct X;` is C# 12.
        if (
            openBrace.IsKind(SyntaxKind.None)
            && ((CSharpParseOptions)type.SyntaxTree.Options).LanguageVersion < CSharp12
        )
        {
            identifier = identifier.WithTrailingTrivia(SyntaxFactory.Space);
            // Explicit trivia: elastic trivia would let the formatter of older versions break the line.
            openBrace = SyntaxFactory.Token(
                default,
                SyntaxKind.OpenBraceToken,
                SyntaxFactory.TriviaList(SyntaxFactory.Space)
            );
            closeBrace = SyntaxFactory.Token(default, SyntaxKind.CloseBraceToken, semicolon.TrailingTrivia);
            semicolon = default;
        }

        return SyntaxFactory.StructDeclaration(
            type.AttributeLists,
            modifiers,
            SyntaxFactory.Token(leading, SyntaxKind.StructKeyword, trailing),
            identifier,
            type.TypeParameterList,
            baseList: null,
            type.ConstraintClauses,
            openBrace,
            type.Members,
            closeBrace,
            semicolon
        );
    }

    private static bool IsComment(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia);
}
