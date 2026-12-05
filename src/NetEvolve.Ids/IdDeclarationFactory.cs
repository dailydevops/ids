namespace NetEvolve.Ids;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>Turns a discovered <c>[Id&lt;T&gt;]</c> declaration into its symbol-free model.</summary>
internal static class IdDeclarationFactory
{
    /// <summary>
    /// Creates the model, or <see langword="null"/> when the attribute is not the first <c>[Id&lt;T&gt;]</c> of the type.
    /// Every attributed part is discovered separately, but a type must be generated only once.
    /// </summary>
    internal static IdDeclaration? Create(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var attribute = context.Attributes[0];
        var first = symbol
            .GetAttributes()
            .First(candidate =>
                SymbolEqualityComparer.Default.Equals(
                    candidate.AttributeClass?.OriginalDefinition,
                    attribute.AttributeClass!.OriginalDefinition
                )
            );
        if (
            first.ApplicationSyntaxReference?.SyntaxTree != attribute.ApplicationSyntaxReference?.SyntaxTree
            || first.ApplicationSyntaxReference?.Span != attribute.ApplicationSyntaxReference?.Span
        )
        {
            return null;
        }

        var identifier = ((TypeDeclarationSyntax)context.TargetNode).Identifier.GetLocation();
        var lineSpan = identifier.GetLineSpan();

        var containingTypes = ImmutableArray.CreateBuilder<ContainingType>();
        for (var parent = symbol.ContainingType; parent is not null; parent = parent.ContainingType)
        {
            containingTypes.Add(CreateContainingType(parent, cancellationToken));
        }

        containingTypes.Reverse();

        return new IdDeclaration(
            symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString(),
            new EquatableArray<ContainingType>(containingTypes.ToImmutable()),
            symbol.Name,
            symbol.DeclaredAccessibility,
            GetKeyword(symbol),
            IsPartial(symbol, cancellationToken),
            symbol.IsRefLikeType,
            symbol.TypeParameters.Length,
            context
                .Attributes[0]
                .AttributeClass!.TypeArguments[0]
                .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            new EquatableArray<string>(GetDeclaredMembers(symbol)),
            new SourceLocation(lineSpan.Path, identifier.SourceSpan, lineSpan.Span),
            new EquatableArray<SourceLocation>(GetDuplicateAttributeLocations(symbol, attribute, cancellationToken))
        );
    }

    private static ImmutableArray<SourceLocation> GetDuplicateAttributeLocations(
        INamedTypeSymbol symbol,
        AttributeData attribute,
        CancellationToken cancellationToken
    ) =>
        [
            .. symbol
                .GetAttributes()
                .Where(candidate =>
                    SymbolEqualityComparer.Default.Equals(
                        candidate.AttributeClass?.OriginalDefinition,
                        attribute.AttributeClass!.OriginalDefinition
                    )
                )
                .Skip(1)
                .Select(duplicate =>
                {
                    var location = duplicate.ApplicationSyntaxReference!.GetSyntax(cancellationToken).GetLocation();
                    var lineSpan = location.GetLineSpan();
                    return new SourceLocation(lineSpan.Path, location.SourceSpan, lineSpan.Span);
                }),
        ];

    private static ContainingType CreateContainingType(INamedTypeSymbol symbol, CancellationToken cancellationToken) =>
        new(
            symbol.Name,
            GetKeyword(symbol),
            symbol.DeclaredAccessibility,
            IsPartial(symbol, cancellationToken),
            symbol.TypeParameters.Length
        );

    private static string GetKeyword(INamedTypeSymbol symbol) =>
        (symbol.TypeKind, symbol.IsRecord) switch
        {
            (TypeKind.Struct, true) => "record struct",
            (TypeKind.Struct, false) => "struct",
            (TypeKind.Class, true) => "record",
            (TypeKind.Class, false) => "class",
            (TypeKind.Interface, _) => "interface",
            _ => "type",
        };

    private static bool IsPartial(INamedTypeSymbol symbol, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var reference in symbol.DeclaringSyntaxReferences)
        {
            if (
                reference.GetSyntax(cancellationToken) is TypeDeclarationSyntax declaration
                && declaration.Modifiers.Any(static modifier =>
                    modifier.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.PartialKeyword)
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    // Names only: accessors and compiler-generated members are skipped, overloads collapse into one entry.
    private static ImmutableArray<string> GetDeclaredMembers(INamedTypeSymbol symbol) =>
        [
            .. symbol
                .GetMembers()
                .Where(static member =>
                    !member.IsImplicitlyDeclared && member is not IMethodSymbol { AssociatedSymbol: not null }
                )
                .Select(static member => member.Name)
                .Distinct(),
        ];
}
