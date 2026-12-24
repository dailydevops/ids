namespace NetEvolve.Ids.Foreign;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Integration;

/// <summary>
/// Turns the assembly-level <c>[IdSupport…&lt;T&gt;]</c> requests into the same symbol-free model a local ID has, so the
/// builders need no second implementation for an ID declared in a referenced assembly.
/// </summary>
/// <remarks>
/// A type counts as generated ID when it is a plain, non-generic struct of a referenced assembly that carries the
/// <c>NetEvolve.Ids.IdAttribute&lt;T&gt;</c> of its own assembly (the attribute is internal in every project and persists
/// in the metadata) and has the public shape the generated code relies on: the constructor and the <c>Value</c> of the
/// backing type and the explicit conversions to and from it. An ID with a hook additionally has the private nested type
/// <c>__Unchecked</c>.
/// </remarks>
internal static class ForeignIdFactory
{
    // The nested types the declaring assembly generates for an integration. When all of them are accessible, the requesting
    // assembly uses them instead of emitting a second set.
    private static readonly (Integrations Integration, string[] NestedTypes)[] _nestedTypes =
    [
        (Integrations.EntityFramework, ["EfCoreValueConverter"]),
        (Integrations.SystemTextJson, ["SystemTextJsonConverter"]),
        (Integrations.Dapper, ["DapperTypeHandler"]),
        (Integrations.MessagePack, ["MessagePackFormatter"]),
        (Integrations.Orleans, ["OrleansCodec", "OrleansCopier"]),
    ];

    /// <summary>Reads the generic <c>IdSupport…</c> attributes of the assembly.</summary>
    internal static EquatableArray<ForeignRequest> Collect(Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var requests = ImmutableArray.CreateBuilder<ForeignRequest>();
        // Several requests usually name the same ID, so its model is built once per run.
        var models = new Dictionary<ISymbol, IdDeclaration?>(SymbolEqualityComparer.Default);
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (
                attribute.AttributeClass is not { } attributeClass
                || !IdDeclarationFactory.TryGetIntegration(attributeClass, 1, out var integration)
                || attribute.ApplicationSyntaxReference is not { } reference
                // An unresolved type argument is reported by the compiler.
                || attributeClass.TypeArguments[0].TypeKind == TypeKind.Error
            )
            {
                continue;
            }

            var type = attributeClass.TypeArguments[0];
            IdDeclaration? declaration = null;
            if (type is INamedTypeSymbol named && !models.TryGetValue(named, out declaration))
            {
                declaration = Create(compilation, named);
                models.Add(named, declaration);
            }

            requests.Add(
                new ForeignRequest(
                    integration,
                    type.ToDisplayString(),
                    declaration,
                    IdDeclarationFactory.ToSourceLocation(reference.GetSyntax(cancellationToken))
                )
            );
        }

        return new EquatableArray<ForeignRequest>(requests.ToImmutable());
    }

    /// <summary>Copy of the requests without their positions, so an edit that only moves them leaves it equal.</summary>
    internal static EquatableArray<ForeignRequest> WithoutLocations(EquatableArray<ForeignRequest> requests) =>
        new(
            requests
                .AsImmutableArray()
                .Select(static request => request with { Location = SourceLocation.None })
                .ToImmutableArray()
        );

    /// <summary>Groups the requests per ID and drops everything that depends on the position in the source.</summary>
    internal static EquatableArray<ForeignModel> ToModels(EquatableArray<ForeignRequest> requests)
    {
        // Insertion order is kept; the dictionary only finds the position of an ID already seen.
        var models = new List<ForeignModel>();
        var positions = new Dictionary<IdDeclaration, int>();
        foreach (var request in requests.AsImmutableArray())
        {
            if (request.Declaration is null)
            {
                continue;
            }

            if (positions.TryGetValue(request.Declaration, out var index))
            {
                models[index] = models[index] with { Requested = models[index].Requested | request.Integration };
            }
            else
            {
                positions.Add(request.Declaration, models.Count);
                models.Add(new ForeignModel(request.Declaration, request.Integration));
            }
        }

        return new EquatableArray<ForeignModel>(models.ToImmutableArray());
    }

    /// <summary>Resolves the requested integrations against the libraries the requesting assembly references.</summary>
    internal static ImmutableArray<ResolvedDeclaration> Resolve(
        EquatableArray<ForeignModel> models,
        IntegrationSettings settings
    ) =>
        models
            .AsImmutableArray()
            .Select(model => new ResolvedDeclaration(
                model.Declaration,
                model.Requested & settings.Detected,
                DeclarationRules.IsValid(model.Declaration),
                settings.MessagePackShape
            ))
            .ToImmutableArray();

    /// <summary>The model of the ID, or <see langword="null"/> when the type is no generated ID of a referenced assembly.</summary>
    internal static IdDeclaration? Create(Compilation compilation, INamedTypeSymbol type)
    {
        var assembly = type.ContainingAssembly;
        if (
            type is not { TypeKind: TypeKind.Struct, Arity: 0, IsRefLikeType: false, IsRecord: false }
            || assembly is null
            || SymbolEqualityComparer.Default.Equals(assembly, compilation.Assembly)
            || !IsAccessible(compilation, type)
        )
        {
            return null;
        }

        var containingTypes = ImmutableArray.CreateBuilder<ContainingType>();
        for (var parent = type.ContainingType; parent is not null; parent = parent.ContainingType)
        {
            if (parent.Arity > 0)
            {
                return null;
            }

            // The partial modifier is of no concern here: the declaring assembly is compiled.
            containingTypes.Add(
                new ContainingType(
                    parent.Name,
                    IdDeclarationFactory.GetKeyword(parent),
                    parent.DeclaredAccessibility,
                    true,
                    0
                )
            );
        }

        containingTypes.Reverse();

        ITypeSymbol? backing = null;
        var hasJsonConverter = false;
        var hasMessagePackFormatter = false;
        var hasOrleansSerializer = false;
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is not { } attributeClass)
            {
                continue;
            }

            if (backing is null && IdDeclarationFactory.IsIdAttribute(attributeClass, assembly))
            {
                backing = attributeClass.TypeArguments[0];
            }
            else if (
                IdDeclarationFactory.IsNamed(attributeClass, "System.Text.Json.Serialization", "JsonConverterAttribute")
            )
            {
                // The generated attribute names the nested converter; any other converter is the one of the user.
                hasJsonConverter = !NamesNestedType(attribute, type, "SystemTextJsonConverter");
            }
            else if (IdDeclarationFactory.IsNamed(attributeClass, "MessagePack", "MessagePackFormatterAttribute"))
            {
                hasMessagePackFormatter = !NamesNestedType(attribute, type, "MessagePackFormatter");
            }
            else if (IdDeclarationFactory.IsNamed(attributeClass, "Orleans", "GenerateSerializerAttribute"))
            {
                hasOrleansSerializer = true;
            }
        }

        if (backing is null || backing.TypeKind == TypeKind.Error)
        {
            return null;
        }

        var backingName = backing.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var isUlid = IdDeclarationFactory.IsUlid(backing);
        if (!(isUlid || IdDeclarationFactory.IsBuiltIn(backing, backingName)) || !HasShape(type, backing))
        {
            return null;
        }

        var reused = Integrations.None;
        foreach (var (integration, nestedTypes) in _nestedTypes)
        {
            if (nestedTypes.All(name => HasAccessibleNestedType(compilation, type, name)))
            {
                reused |= integration;
            }
        }

        return new IdDeclaration(
            type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            new EquatableArray<ContainingType>(containingTypes.ToImmutable()),
            IdDeclarationFactory.Escape(type.Name),
            type.DeclaredAccessibility,
            "struct",
            true,
            false,
            0,
            backingName,
            true,
            isUlid,
            SourceLocation.None,
            default,
            hasJsonConverter,
            false,
            SourceLocation.None,
            default,
            default,
            hasMessagePackFormatter,
            hasOrleansSerializer,
            false,
            true,
            reused,
            HasValidate: HasGeneratedTryCreate(type, backing),
            UncheckedMarkers: type.GetTypeMembers(UncheckedConstruction.MarkerType).FirstOrDefault()?.Arity ?? 0
        );
    }

    // The TryCreate the generator adds to an ID with a hook. A TryCreate of the user carries no such attribute on the method.
    private static bool HasGeneratedTryCreate(INamedTypeSymbol type, ITypeSymbol backing) =>
        type.GetMembers("TryCreate")
            .OfType<IMethodSymbol>()
            .Any(m =>
                m is { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 3 }
                && SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, backing)
                && SymbolEqualityComparer.Default.Equals(m.Parameters[1].Type, type)
                && m.GetAttributes()
                    .Any(a =>
                        a.AttributeClass is { } attributeClass
                        && IdDeclarationFactory.IsNamed(
                            attributeClass,
                            "System.CodeDom.Compiler",
                            "GeneratedCodeAttribute"
                        )
                        && a.ConstructorArguments.Length > 0
                        && a.ConstructorArguments[0].Value is "NetEvolve.Ids"
                    )
            );

    // The public members the generated code uses: the constructor and Value, and the explicit conversions the EF Core converter casts with.
    private static bool HasShape(INamedTypeSymbol type, ITypeSymbol backing) =>
        type.InstanceConstructors.Any(c =>
            c.DeclaredAccessibility == Accessibility.Public
            && c.Parameters.Length == 1
            && SymbolEqualityComparer.Default.Equals(c.Parameters[0].Type, backing)
        )
        && type.GetMembers("Value")
            .OfType<IPropertySymbol>()
            .Any(p =>
                p
                    is {
                        IsStatic: false,
                        DeclaredAccessibility: Accessibility.Public,
                        GetMethod.DeclaredAccessibility: Accessibility.Public
                    }
                && SymbolEqualityComparer.Default.Equals(p.Type, backing)
            )
        && HasConversion(type, backing, type)
        && HasConversion(type, type, backing);

    private static bool HasConversion(INamedTypeSymbol type, ITypeSymbol from, ITypeSymbol to) =>
        type.GetMembers("op_Explicit")
            .OfType<IMethodSymbol>()
            .Any(m =>
                m is { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1 }
                && SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, from)
                && SymbolEqualityComparer.Default.Equals(m.ReturnType, to)
            );

    private static bool NamesNestedType(AttributeData attribute, INamedTypeSymbol type, string name) =>
        attribute.ConstructorArguments.Length > 0
        && attribute.ConstructorArguments[0].Value is INamedTypeSymbol argument
        && argument.Name == name
        && SymbolEqualityComparer.Default.Equals(argument.ContainingType, type);

    private static bool HasAccessibleNestedType(Compilation compilation, INamedTypeSymbol type, string name) =>
        type.GetTypeMembers(name).Any(nested => IsAccessible(compilation, nested));

    // A type that is public along its whole containing chain is accessible from every assembly. That is the common case, and
    // IsSymbolAccessibleWithin costs a lookup through the references, so it is only asked for the rest.
    private static bool IsAccessible(Compilation compilation, INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);
            }
        }

        return true;
    }
}
