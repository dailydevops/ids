namespace NetEvolve.Ids.Declarations;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Integration;

/// <summary>Turns a discovered <c>[Id&lt;T&gt;]</c> declaration into its symbol-free model.</summary>
internal static class IdDeclarationFactory
{
    /// <summary>What one pass over the attributes of a type finds.</summary>
    internal readonly record struct TypeAttributes(
        AttributeData First,
        List<SyntaxReference>? Duplicates,
        List<(Integrations Integration, SyntaxReference Reference)>? ExplicitIntegrations,
        bool HasJsonConverter,
        bool HasTypeConverter,
        bool HasMessagePackFormatter,
        bool HasOrleansSerializer,
        bool HasNewtonsoftJsonConverter,
        bool HasGeneratedCode,
        bool HasExcludeFromCodeCoverage,
        bool HasDebuggerDisplay,
        bool HasDebuggerStepThrough,
        bool HasDebuggerNonUserCode,
        List<AttributeData>? Instances
    );

    /// <summary>
    /// Creates the model, or <see langword="null"/> when the attribute is not the first <c>[Id&lt;T&gt;]</c> of the type.
    /// Every attributed part is discovered separately, but a type must be generated only once.
    /// </summary>
    internal static IdDeclaration? Create(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var attribute = context.Attributes[0];
        var attributes = Scan(symbol, attribute.AttributeClass!.OriginalDefinition);
        var first = attributes.First;

        if (
            first.ApplicationSyntaxReference?.SyntaxTree != attribute.ApplicationSyntaxReference?.SyntaxTree
            || first.ApplicationSyntaxReference?.Span != attribute.ApplicationSyntaxReference?.Span
        )
        {
            return null;
        }

        var declaration = Build(symbol, attributes, cancellationToken);
        var duplicates = attributes.Duplicates;
        var explicitIntegrations = attributes.ExplicitIntegrations;

        var invalid = !DeclarationRules.IsValid(declaration);
        if (!invalid && explicitIntegrations is null)
        {
            return declaration;
        }

        // An invalid ID reports at its identifier, type argument and duplicates; an otherwise valid one only needs the
        // location of its IdSupport attributes for their follow-up diagnostics.
        var identifierLocation = SourceLocation.None;
        var backingTypeLocation = SourceLocation.None;
        var duplicateLocations = declaration.DuplicateAttributeLocations;
        if (invalid)
        {
            var identifier = ((TypeDeclarationSyntax)context.TargetNode).Identifier.GetLocation();
            var lineSpan = identifier.GetLineSpan();
            identifierLocation = new SourceLocation(lineSpan.Path, identifier.SourceSpan, lineSpan.Span);
            backingTypeLocation = GetBackingTypeLocation(attribute, identifierLocation, cancellationToken);
            duplicateLocations = new EquatableArray<SourceLocation>(
                duplicates is null
                    ? ImmutableArray<SourceLocation>.Empty
                    : duplicates
                        .Select(reference => ToSourceLocation(reference.GetSyntax(cancellationToken)))
                        .ToImmutableArray()
            );
        }

        return declaration with
        {
            Location = identifierLocation,
            BackingTypeLocation = backingTypeLocation,
            DuplicateAttributeLocations = duplicateLocations,
            ExplicitIntegrations = new EquatableArray<ExplicitIntegration>(
                explicitIntegrations is null
                    ? ImmutableArray<ExplicitIntegration>.Empty
                    : explicitIntegrations
                        .Select(i => new ExplicitIntegration(
                            i.Integration,
                            ToSourceLocation(i.Reference.GetSyntax(cancellationToken))
                        ))
                        .ToImmutableArray()
            ),
        };
    }

    /// <summary>
    /// Reads the attributes of the type in one pass: the Id attributes (first and duplicates), the user-applied converters
    /// and the IdSupport requests. Attributes are recognized by name and namespace of their already resolved class, so
    /// aliases and the short attribute name are covered and no further type lookup is needed.
    /// </summary>
    internal static TypeAttributes Scan(INamedTypeSymbol symbol, INamedTypeSymbol idAttributeClass)
    {
        AttributeData? first = null;
        List<SyntaxReference>? duplicates = null;
        List<(Integrations Integration, SyntaxReference Reference)>? explicitIntegrations = null;
        var hasJsonConverter = false;
        var hasTypeConverter = false;
        var hasMessagePackFormatter = false;
        var hasOrleansSerializer = false;
        var hasNewtonsoftJsonConverter = false;
        var hasGeneratedCode = false;
        var hasExcludeFromCodeCoverage = false;
        var hasDebuggerDisplay = false;
        var hasDebuggerStepThrough = false;
        var hasDebuggerNonUserCode = false;
        List<AttributeData>? instances = null;
        foreach (var candidate in symbol.GetAttributes())
        {
            var candidateClass = candidate.AttributeClass;
            if (candidateClass is null)
            {
                continue;
            }

            if (SymbolEqualityComparer.Default.Equals(candidateClass.OriginalDefinition, idAttributeClass))
            {
                if (first is null)
                {
                    first = candidate;
                }
                else
                {
                    (duplicates ??= []).Add(candidate.ApplicationSyntaxReference!);
                }
            }
            else if (IsNamed(candidateClass, "NetEvolve.Ids", IdInstance.AttributeName))
            {
                (instances ??= []).Add(candidate);
            }
            else if (IsNamed(candidateClass, "System.Text.Json.Serialization", "JsonConverterAttribute"))
            {
                hasJsonConverter = true;
            }
            else if (IsNamed(candidateClass, "System.ComponentModel", "TypeConverterAttribute"))
            {
                hasTypeConverter = true;
            }
            else if (IsNamed(candidateClass, "MessagePack", "MessagePackFormatterAttribute"))
            {
                hasMessagePackFormatter = true;
            }
            else if (IsNamed(candidateClass, "Orleans", "GenerateSerializerAttribute"))
            {
                hasOrleansSerializer = true;
            }
            else if (IsNamed(candidateClass, "Newtonsoft.Json", "JsonConverterAttribute"))
            {
                hasNewtonsoftJsonConverter = true;
            }
            else if (IsNamed(candidateClass, "System.CodeDom.Compiler", "GeneratedCodeAttribute"))
            {
                hasGeneratedCode = true;
            }
            else if (IsNamed(candidateClass, "System.Diagnostics.CodeAnalysis", "ExcludeFromCodeCoverageAttribute"))
            {
                hasExcludeFromCodeCoverage = true;
            }
            else if (IsNamed(candidateClass, "System.Diagnostics", "DebuggerDisplayAttribute"))
            {
                hasDebuggerDisplay = true;
            }
            else if (IsNamed(candidateClass, "System.Diagnostics", "DebuggerStepThroughAttribute"))
            {
                hasDebuggerStepThrough = true;
            }
            else if (IsNamed(candidateClass, "System.Diagnostics", "DebuggerNonUserCodeAttribute"))
            {
                hasDebuggerNonUserCode = true;
            }
            else if (
                TryGetIntegration(candidateClass, 0, out var integration)
                && candidate.ApplicationSyntaxReference is { } reference
            )
            {
                (explicitIntegrations ??= []).Add((integration, reference));
            }
        }

        return new TypeAttributes(
            first!,
            duplicates,
            explicitIntegrations,
            hasJsonConverter,
            hasTypeConverter,
            hasMessagePackFormatter,
            hasOrleansSerializer,
            hasNewtonsoftJsonConverter,
            hasGeneratedCode,
            hasExcludeFromCodeCoverage,
            hasDebuggerDisplay,
            hasDebuggerStepThrough,
            hasDebuggerNonUserCode,
            instances
        );
    }

    /// <summary>The model of the type without any source location.</summary>
    internal static IdDeclaration Build(
        INamedTypeSymbol symbol,
        TypeAttributes attributes,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ImmutableArray<ContainingType>.Builder? containingTypes = null;
        for (var parent = symbol.ContainingType; parent is not null; parent = parent.ContainingType)
        {
            (containingTypes ??= ImmutableArray.CreateBuilder<ContainingType>()).Add(
                CreateContainingType(parent, cancellationToken)
            );
        }

        containingTypes?.Reverse();

        var backingType = attributes.First.AttributeClass!.TypeArguments[0];
        var backingTypeName = backingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var isUlid = IsUlid(backingType);
        var (isPartial, declaresMembers) = Inspect(symbol, cancellationToken);

        var (hasNormalizeInput, hasValidate) = GetHooks(symbol, backingType, declaresMembers, cancellationToken);

        // The model carries no location, so an edit that only moves the ID leaves it equal. Create adds the locations,
        // and only for what the diagnostics of the declaration need.
        var declaration = new IdDeclaration(
            symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString(),
            containingTypes is null ? default : new EquatableArray<ContainingType>(containingTypes.ToImmutable()),
            Escape(symbol.Name),
            symbol.DeclaredAccessibility,
            GetKeyword(symbol),
            isPartial,
            symbol.IsRefLikeType,
            symbol.TypeParameters.Length,
            backingTypeName,
            isUlid || IsBuiltIn(backingType, backingTypeName),
            isUlid,
            SourceLocation.None,
            declaresMembers ? new EquatableArray<string>(GetDeclaredMembers(symbol)) : default,
            attributes.HasJsonConverter,
            attributes.HasTypeConverter,
            SourceLocation.None,
            new EquatableArray<SourceLocation>(
                attributes.Duplicates is null
                    ? ImmutableArray<SourceLocation>.Empty
                    : attributes.Duplicates.Select(static _ => SourceLocation.None).ToImmutableArray()
            ),
            new EquatableArray<ExplicitIntegration>(
                attributes.ExplicitIntegrations is null
                    ? ImmutableArray<ExplicitIntegration>.Empty
                    : attributes
                        .ExplicitIntegrations.Select(static i => new ExplicitIntegration(
                            i.Integration,
                            SourceLocation.None
                        ))
                        .ToImmutableArray()
            ),
            attributes.HasMessagePackFormatter,
            attributes.HasOrleansSerializer,
            attributes.HasNewtonsoftJsonConverter,
            HasGeneratedCodeAttribute: attributes.HasGeneratedCode,
            HasExcludeFromCodeCoverageAttribute: attributes.HasExcludeFromCodeCoverage,
            HasNormalizeInput: hasNormalizeInput,
            HasValidate: hasValidate,
            HasDebuggerDisplayAttribute: attributes.HasDebuggerDisplay,
            HasDebuggerStepThroughAttribute: attributes.HasDebuggerStepThrough,
            HasDebuggerNonUserCodeAttribute: attributes.HasDebuggerNonUserCode
        );

        return attributes.Instances is null || !declaration.BackingIsSupported || backingType.TypeKind == TypeKind.Error
            ? declaration
            : declaration with
            {
                Instances = IdInstance.Create(symbol, declaration, attributes.Instances, cancellationToken),
            };
    }

    // The stored names are emitted as code, so a name that is a keyword keeps its escape; GeneratedSource.GetHintName removes it.
    internal static string Escape(string name) =>
        SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : $"@{name}";

    internal static SourceLocation ToSourceLocation(SyntaxReference reference, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var span = reference.Span;
        var lineSpan = reference.SyntaxTree.GetLineSpan(span, cancellationToken);
        return new SourceLocation(lineSpan.Path, span, lineSpan.Span);
    }

    internal static SourceLocation ToSourceLocation(SyntaxNode node)
    {
        var location = node.GetLocation();
        var lineSpan = location.GetLineSpan();
        return new SourceLocation(lineSpan.Path, location.SourceSpan, lineSpan.Span);
    }

    // The cheap name check comes first; the namespace is only rendered for a class with the expected name.
    internal static bool IsNamed(INamedTypeSymbol type, string @namespace, string name) =>
        type.Name == name && type.ContainingNamespace?.ToDisplayString() == @namespace;

    // Every project gets its own internal IdAttribute<T>, so an ID of a referenced assembly carries another symbol than
    // the current compilation. The attribute is matched by name and has to come from the assembly of the ID type.
    internal static bool IsIdAttribute(INamedTypeSymbol attributeClass, IAssemblySymbol assembly) =>
        attributeClass.Arity == 1
        && IsNamed(attributeClass, "NetEvolve.Ids", "IdAttribute")
        && SymbolEqualityComparer.Default.Equals(attributeClass.ContainingAssembly, assembly);

    // The non-generic attributes request an integration for every ID of the assembly or for the type they sit on. The generic ones
    // (arity 1) name one ID of a referenced assembly, see ForeignIdFactory.
    internal static bool TryGetIntegration(INamedTypeSymbol type, int arity, out Integrations integration)
    {
        if (type.Arity != arity)
        {
            integration = Integrations.None;
            return false;
        }

        integration = type.Name switch
        {
            "IdSupportEntityFrameworkAttribute" => Integrations.EntityFramework,
            "IdSupportSystemTextJsonAttribute" => Integrations.SystemTextJson,
            "IdSupportTypeConverterAttribute" => Integrations.TypeConverter,
            "IdSupportOpenApiAttribute" => Integrations.OpenApi,
            "IdSupportNSwagAttribute" => Integrations.NSwag,
            "IdSupportSwashbuckleAttribute" => Integrations.Swashbuckle,
            "IdSupportDapperAttribute" => Integrations.Dapper,
            "IdSupportMessagePackAttribute" => Integrations.MessagePack,
            "IdSupportOrleansAttribute" => Integrations.Orleans,
            "IdSupportNewtonsoftJsonAttribute" => Integrations.NewtonsoftJson,
            "IdSupportSerilogAttribute" => Integrations.Serilog,
            _ => Integrations.None,
        };
        return integration != Integrations.None && type.ContainingNamespace?.ToDisplayString() == "NetEvolve.Ids";
    }

    internal static bool IsUlid(ITypeSymbol type) =>
        type is { ContainingAssembly.Name: "ByteAether.Ulid" } && type.ToDisplayString() == "ByteAether.Ulid.Ulid";

    // An unresolved type is left to the compiler, which reports it.
    internal static bool IsBuiltIn(ITypeSymbol type, string fullyQualifiedName) =>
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
        || fullyQualifiedName == "global::System.Guid";

    // The type argument of the attribute, falling back to the declaration when the attribute has no readable syntax.
    private static SourceLocation GetBackingTypeLocation(
        AttributeData attribute,
        SourceLocation fallback,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The generic name is the rightmost part of the attribute name, so the name is read directly instead of
        // searching every descendant of the attribute.
        if (
            attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is AttributeSyntax syntax
            && GetRightmostName(syntax.Name) is GenericNameSyntax { TypeArgumentList.Arguments.Count: > 0 } generic
        )
        {
            return ToSourceLocation(generic.TypeArgumentList.Arguments[0]);
        }

        return fallback;
    }

    private static SimpleNameSyntax GetRightmostName(NameSyntax name) =>
        name switch
        {
            QualifiedNameSyntax qualified => qualified.Right,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name,
            _ => (SimpleNameSyntax)name,
        };

    // Only the assembly-level requests; the declarations are collected in the single pass of Create.
    internal static ImmutableArray<ExplicitIntegration> GetExplicitIntegrations(
        ISymbol symbol,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = ImmutableArray.CreateBuilder<ExplicitIntegration>();
        foreach (var attribute in symbol.GetAttributes())
        {
            if (
                attribute.AttributeClass is { } attributeClass
                && TryGetIntegration(attributeClass, 0, out var integration)
                && attribute.ApplicationSyntaxReference is { } reference
            )
            {
                result.Add(new ExplicitIntegration(integration, ToSourceLocation(reference, cancellationToken)));
            }
        }

        return result.ToImmutable();
    }

    private static ContainingType CreateContainingType(INamedTypeSymbol symbol, CancellationToken cancellationToken) =>
        new(
            Escape(symbol.Name),
            GetKeyword(symbol),
            symbol.DeclaredAccessibility,
            IsPartial(symbol, cancellationToken),
            symbol.TypeParameters.Length
        );

    internal static string GetKeyword(INamedTypeSymbol symbol) =>
        (symbol.TypeKind, symbol.IsRecord) switch
        {
            (TypeKind.Struct, true) => "record struct",
            (TypeKind.Struct, false) => "struct",
            (TypeKind.Class, true) => "record",
            (TypeKind.Class, false) => "class",
            (TypeKind.Interface, _) => "interface",
            _ => "type",
        };

    private static bool IsPartial(INamedTypeSymbol symbol, CancellationToken cancellationToken) =>
        Inspect(symbol, cancellationToken).IsPartial;

    // One walk over the declaring syntax. The symbol only needs to be asked for its members when a part declares
    // any, which is rare for an ID; a type without members (or with a parameter list, for a record) has none to key.
    private static (bool IsPartial, bool DeclaresMembers) Inspect(
        INamedTypeSymbol symbol,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var isPartial = false;
        var declaresMembers = false;
        foreach (var reference in symbol.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax declaration)
            {
                // Not a type declaration the walk understands: keep the symbol as the source of truth.
                declaresMembers = true;
                continue;
            }

#if ROSLYN4_4
            // Roslyn 4.4 has no parameter list on a struct (C# 12 primary constructors), only records have one.
            declaresMembers |=
                declaration.Members.Count > 0 || declaration is RecordDeclarationSyntax { ParameterList: not null };
#else
            declaresMembers |= declaration.Members.Count > 0 || declaration.ParameterList is not null;
#endif
            foreach (var modifier in declaration.Modifiers)
            {
                if (modifier.IsKind(SyntaxKind.PartialKeyword))
                {
                    isPartial = true;
                    break;
                }
            }
        }

        return (isPartial, declaresMembers);
    }

    /// <summary>Which hooks the generated code calls: none for an ID with a primary constructor.</summary>
    internal static (bool NormalizeInput, bool Validate) GetHooks(
        INamedTypeSymbol symbol,
        ITypeSymbol backingType,
        bool declaresMembers,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizeInput = declaresMembers && Hooks.Has(symbol, backingType, Hooks.NormalizeInput);
        var validate = declaresMembers && Hooks.Has(symbol, backingType, Hooks.Validate);
        return (normalizeInput || validate) && !HasPrimaryConstructor(symbol, cancellationToken)
            ? (normalizeInput, validate)
            : (false, false);
    }

    // A primary constructor is the constructor of the user, and every other one has to call it: no private constructor,
    // so database reads keep using the public one.
    private static bool HasPrimaryConstructor(INamedTypeSymbol symbol, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return symbol.InstanceConstructors.Any(constructor =>
            constructor.DeclaringSyntaxReferences.Any(reference =>
                reference.GetSyntax(cancellationToken) is TypeDeclarationSyntax
            )
        );
    }

    // Accessors and compiler-generated members are skipped. Methods (including constructors and operators) are keyed
    // by name and parameter types, everything else (fields, properties, events, nested types) by name, because a
    // name can only be declared once across those kinds. The declaring type itself is written as "@self".
    private static ImmutableArray<string> GetDeclaredMembers(INamedTypeSymbol symbol)
    {
        var members = symbol.GetMembers();
        var result = ImmutableArray.CreateBuilder<string>(members.Length);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var text = new System.Text.StringBuilder();
        foreach (var member in members)
        {
            if (member.IsImplicitlyDeclared || member is IMethodSymbol { AssociatedSymbol: not null })
            {
                continue;
            }

            var key = member is IMethodSymbol method
                ? GetMethodKey(symbol, method, text)
                : string.Concat("N:", member.Name);
            if (seen.Add(key))
            {
                result.Add(key);
            }
        }

        return result.ToImmutable();
    }

    // The builder is shared by all methods of one type and cleared here.
    private static string GetMethodKey(INamedTypeSymbol self, IMethodSymbol method, System.Text.StringBuilder text)
    {
        _ = text.Clear().Append("M:");

        // The name of an explicit implementation depends on how the interface was written, so build it from the symbol.
        if (method.ExplicitInterfaceImplementations is { Length: > 0 } implementations)
        {
            _ = text.Append(implementations[0].ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .Append('.')
                .Append(implementations[0].Name);
        }
        else
        {
            _ = text.Append(method.Name);
        }

        if (method.Arity != 0)
        {
            _ = text.Append('`').Append(method.Arity);
        }

        _ = text.Append('(');
        var parameters = method.Parameters;
        for (var i = 0; i < parameters.Length; i++)
        {
            if (i > 0)
            {
                _ = text.Append(',');
            }

            _ = text.Append(GetRefPrefix(parameters[i].RefKind)).Append(GetTypeKey(self, parameters[i].Type));
        }

        _ = text.Append(')');
        if (method.MethodKind == MethodKind.Conversion)
        {
            _ = text.Append(':').Append(GetTypeKey(self, method.ReturnType));
        }

        return text.ToString();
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
            // The keyword of a special type is a constant, so nothing is rendered for it.
            : type.SpecialType switch
            {
                SpecialType.System_Object => "object",
                SpecialType.System_Boolean => "bool",
                SpecialType.System_Char => "char",
                SpecialType.System_Byte => "byte",
                SpecialType.System_SByte => "sbyte",
                SpecialType.System_Int16 => "short",
                SpecialType.System_UInt16 => "ushort",
                SpecialType.System_Int32 => "int",
                SpecialType.System_UInt32 => "uint",
                SpecialType.System_Int64 => "long",
                SpecialType.System_UInt64 => "ulong",
                SpecialType.System_Single => "float",
                SpecialType.System_Double => "double",
                SpecialType.System_Decimal => "decimal",
                SpecialType.System_String => "string",
                _ => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            };
}
