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

        var backingType = attribute.AttributeClass!.TypeArguments[0];
        var backingProblem = CheckBackingType(backingType);

        return new IdDeclaration(
            symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString(),
            new EquatableArray<ContainingType>(containingTypes.ToImmutable()),
            symbol.Name,
            symbol.DeclaredAccessibility,
            GetKeyword(symbol),
            IsPartial(symbol, cancellationToken),
            symbol.IsRefLikeType,
            symbol.TypeParameters.Length,
            backingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            backingProblem.IsReferenceType,
            new EquatableArray<string>(backingProblem.MissingInterfaces),
            backingProblem.SupportsUtf8,
            backingType is { ContainingAssembly.Name: "ByteAether.Ulid" }
                && backingType.ToDisplayString() == "ByteAether.Ulid.Ulid",
            GetBackingTypeLocation(
                attribute,
                new SourceLocation(lineSpan.Path, identifier.SourceSpan, lineSpan.Span),
                cancellationToken
            ),
            new EquatableArray<string>(GetDeclaredMembers(symbol)),
            HasAttribute(
                symbol,
                context.SemanticModel.Compilation,
                "System.Text.Json.Serialization.JsonConverterAttribute"
            ),
            HasAttribute(symbol, context.SemanticModel.Compilation, "System.ComponentModel.TypeConverterAttribute"),
            new SourceLocation(lineSpan.Path, identifier.SourceSpan, lineSpan.Span),
            new EquatableArray<SourceLocation>(GetDuplicateAttributeLocations(symbol, attribute, cancellationToken)),
            new EquatableArray<ExplicitIntegration>(GetExplicitIntegrations(symbol, cancellationToken))
        );
    }

    private readonly record struct BackingCheck(
        bool IsReferenceType,
        ImmutableArray<string> MissingInterfaces,
        bool SupportsUtf8
    );

    // Integer types, Guid and string are built in and never checked. Any other type must be a value type that
    // implements the interfaces the generated members rely on.
    private static BackingCheck CheckBackingType(ITypeSymbol type)
    {
        if (
            type.TypeKind == TypeKind.Error
            || type.SpecialType
                is SpecialType.System_Byte
                    or SpecialType.System_SByte
                    or SpecialType.System_Int16
                    or SpecialType.System_UInt16
                    or SpecialType.System_Int32
                    or SpecialType.System_UInt32
                    or SpecialType.System_Int64
                    or SpecialType.System_UInt64
                    or SpecialType.System_String
            || type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) == "global::System.Guid"
        )
        {
            return new BackingCheck(false, [], true);
        }

        if (!type.IsValueType)
        {
            return new BackingCheck(true, [], false);
        }

        var name = type.ToDisplayString();
        var interfaces = type.AllInterfaces;
        bool Implements(string definition, bool generic) =>
            interfaces.Any(candidate =>
                candidate.OriginalDefinition.ToDisplayString() == definition
                && (!generic || SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[0], type))
            );

        var missing = ImmutableArray.CreateBuilder<string>();
        if (!Implements("System.IEquatable<T>", true))
        {
            missing.Add($"IEquatable<{name}>");
        }

        if (!Implements("System.IComparable<T>", true))
        {
            missing.Add($"IComparable<{name}>");
        }

        if (!Implements("System.ISpanParsable<TSelf>", true))
        {
            missing.Add($"ISpanParsable<{name}>");
        }

        if (!Implements("System.ISpanFormattable", false))
        {
            missing.Add("ISpanFormattable");
        }

        var utf8 =
            Implements("System.IUtf8SpanParsable<TSelf>", true) && Implements("System.IUtf8SpanFormattable", false);
        return new BackingCheck(false, missing.ToImmutable(), utf8);
    }

    // The type argument of the attribute, falling back to the declaration when the attribute has no readable syntax.
    private static SourceLocation GetBackingTypeLocation(
        AttributeData attribute,
        SourceLocation fallback,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (
            attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is AttributeSyntax syntax
            && syntax.DescendantNodes().OfType<TypeArgumentListSyntax>().FirstOrDefault()
                is { Arguments.Count: > 0 } list
        )
        {
            var location = list.Arguments[0].GetLocation();
            var lineSpan = location.GetLineSpan();
            return new SourceLocation(lineSpan.Path, location.SourceSpan, lineSpan.Span);
        }

        return fallback;
    }

    // Recognized by symbol, so aliases and the short attribute name are covered; every partial part is included.
    private static bool HasAttribute(INamedTypeSymbol symbol, Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName) is { } type
        && symbol
            .GetAttributes()
            .Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, type));

    private static readonly (string AttributeName, Integrations Integration)[] _supportAttributes =
    [
        ("NetEvolve.Ids.IdSupportEntityFrameworkAttribute", Integrations.EntityFramework),
        ("NetEvolve.Ids.IdSupportSystemTextJsonAttribute", Integrations.SystemTextJson),
        ("NetEvolve.Ids.IdSupportTypeConverterAttribute", Integrations.TypeConverter),
        ("NetEvolve.Ids.IdSupportOpenApiAttribute", Integrations.OpenApi),
    ];

    internal static ImmutableArray<ExplicitIntegration> GetExplicitIntegrations(
        ISymbol symbol,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = ImmutableArray.CreateBuilder<ExplicitIntegration>();
        foreach (var attribute in symbol.GetAttributes())
        {
            var name = attribute.AttributeClass?.ToDisplayString();
            foreach (var (attributeName, integration) in _supportAttributes)
            {
                if (name == attributeName && attribute.ApplicationSyntaxReference is { } reference)
                {
                    var location = reference.GetSyntax(cancellationToken).GetLocation();
                    var lineSpan = location.GetLineSpan();
                    result.Add(
                        new ExplicitIntegration(
                            integration,
                            new SourceLocation(lineSpan.Path, location.SourceSpan, lineSpan.Span)
                        )
                    );
                }
            }
        }

        return result.ToImmutable();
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

    // Accessors and compiler-generated members are skipped. Methods (including constructors and operators) are keyed
    // by name and parameter types, everything else (fields, properties, events, nested types) by name, because a
    // name can only be declared once across those kinds. The declaring type itself is written as "@self".
    private static ImmutableArray<string> GetDeclaredMembers(INamedTypeSymbol symbol) =>
        [
            .. symbol
                .GetMembers()
                .Where(static member =>
                    !member.IsImplicitlyDeclared && member is not IMethodSymbol { AssociatedSymbol: not null }
                )
                .Select(member => member is IMethodSymbol method ? GetMethodKey(symbol, method) : "N:" + member.Name)
                .Distinct(),
        ];

    private static string GetMethodKey(INamedTypeSymbol self, IMethodSymbol method)
    {
        var arity = method.Arity == 0 ? string.Empty : "`" + method.Arity;
        var parameters = string.Join(
            ",",
            method.Parameters.Select(parameter => GetRefPrefix(parameter.RefKind) + GetTypeKey(self, parameter.Type))
        );
        var returns =
            method.MethodKind == MethodKind.Conversion ? ":" + GetTypeKey(self, method.ReturnType) : string.Empty;

        // The name of an explicit implementation depends on how the interface was written, so build it from the symbol.
        var name = method.ExplicitInterfaceImplementations.FirstOrDefault() is { } implemented
            ? implemented.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                + "."
                + implemented.Name
            : method.Name;
        return $"M:{name}{arity}({parameters}){returns}";
    }

    private static string GetRefPrefix(RefKind kind) =>
        kind switch
        {
            RefKind.None => string.Empty,
            RefKind.Out => "out ",
            RefKind.In => "in ",
            _ => "ref ",
        };

    private static string GetTypeKey(INamedTypeSymbol self, ITypeSymbol type) =>
        SymbolEqualityComparer.Default.Equals(type, self)
            ? "@self"
            : type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
