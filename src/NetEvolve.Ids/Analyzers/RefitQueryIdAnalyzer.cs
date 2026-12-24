namespace NetEvolve.Ids.Analyzers;

using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;

/// <summary>
/// Warns when an ID of this project is sent as a query value of a Refit method and Refit would silently drop it: the
/// Refit source generator does not see what this generator adds to the ID, only the hand-written declarations.
/// </summary>
/// <remarks>
/// Mirrors the classification of the Refit generator (version 14 and later) as far as the loss is silent. Collections
/// of IDs make Refit build the whole request by reflection, which sends everything, so such a method is not reported.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class RefitQueryIdAnalyzer : DiagnosticAnalyzer
{
    internal static readonly DiagnosticDescriptor QueryId = new(
        "NEID0017",
        "ID is not sent as a Refit query value",
        "Refit leaves '{0}' out of the query without an error, declare it as 'partial struct {0} : System.IFormattable'",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: DeclarationDiagnostics.HelpLink("NEID0017")
    );

    private static readonly Regex _placeholder = new(
        @"\{(?:\*\*)?([^{}?]+)\??\}",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1)
    );

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(QueryId);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            // Without Refit nothing else is registered. Before version 14 Refit built every request by reflection.
            if (
                start.Compilation.GetTypeByMetadataName("Refit.HttpMethodAttribute") is not { } httpMethod
                || httpMethod.ContainingAssembly.Identity.Version.Major is > 0 and < 14
                || HasOption(start.Options, "RefitGeneratedRequestBuilding", "false")
                || HasOption(start.Options, "DisableRefitSourceGenerator", "true")
            )
            {
                return;
            }

            start.RegisterSymbolAction(symbol => Analyze(symbol, httpMethod), SymbolKind.Method);
        });
    }

    private static bool HasOption(AnalyzerOptions options, string property, string value) =>
        options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue($"build_property.{property}", out var actual)
        && string.Equals(actual, value, StringComparison.OrdinalIgnoreCase);

    private static void Analyze(SymbolAnalysisContext context, INamedTypeSymbol httpMethod)
    {
        var method = (IMethodSymbol)context.Symbol;
        if (
            method.ContainingType.TypeKind != TypeKind.Interface
            || method.GetAttributes().FirstOrDefault(a => Derives(a.AttributeClass, httpMethod)) is not { } verb
            || FirstString(verb) is not { } path
        )
        {
            return;
        }

        path = FirstString(Find(method.ContainingType, "PathPrefixAttribute")) + path;

        var placeholders = new HashSet<string>(
            _placeholder.Matches(path).Cast<Match>().Select(m => m.Groups[1].Value),
            StringComparer.OrdinalIgnoreCase
        );
        var search = new Search(context.Compilation.Assembly, placeholders);
        var isMultipart = Find(method, "MultipartAttribute") is not null;
        var hasImplicitBody = verb.AttributeClass!.Name is "PostAttribute" or "PutAttribute" or "PatchAttribute";

        foreach (var parameter in method.Parameters)
        {
            if (IsSentAsQuery(parameter, placeholders, isMultipart, hasImplicitBody, out var urlName))
            {
                search.Parameter(parameter, urlName);
            }
        }

        // One collection of IDs sends the whole method to the reflection request builder, which drops nothing.
        if (search.UsesReflection)
        {
            return;
        }

        foreach (var (parameter, id) in search.Lost.Distinct())
        {
            var declaration = id.GetAttributes()
                .Where(a =>
                    a.AttributeClass is { } type && IdDeclarationFactory.IsIdAttribute(type, id.ContainingAssembly)
                )
                .Select(a => a.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).Parent?.Parent)
                .OfType<TypeDeclarationSyntax>()
                .First();

            context.ReportDiagnostic(
                Diagnostic.Create(
                    QueryId,
                    parameter.Locations[0],
                    additionalLocations: [declaration.Identifier.GetLocation()],
                    messageArgs: id.Name
                )
            );
        }
    }

    private static bool IsSentAsQuery(
        IParameterSymbol parameter,
        HashSet<string> placeholders,
        bool isMultipart,
        bool hasImplicitBody,
        out string urlName
    )
    {
        urlName = FirstString(Find(parameter, "AliasAsAttribute")) ?? parameter.Name;
        var query = Find(parameter, "QueryAttribute");

        // [QueryName] sends the ToString of the value, a converter does what it wants with it.
        return !HasAny(
                parameter,
                "HeaderAttribute",
                "HeaderCollectionAttribute",
                "BodyAttribute",
                "AuthorizeAttribute",
                "UrlAttribute",
                "QueryNameAttribute",
                "QueryConverterAttribute"
            )
            && (query is not null || (!isMultipart && Find(parameter, "PropertyAttribute") is null))
            // Both send the ToString of the value, which is the raw value.
            && (query is null || (!Has(query, "TreatAsString", true) && !Has(query, "Format", "")))
            && !placeholders.Contains(urlName)
            // The first complex reference type of a POST, PUT or PATCH without [Query] is the body.
            && !(
                hasImplicitBody
                && query is null
                && !parameter.Type.IsValueType
                && parameter.Type.SpecialType != SpecialType.System_String
            );
    }

    // Not a list pattern: it needs System.Index, which netstandard2.0 does not have.
    private static string? FirstString(AttributeData? attribute) =>
        attribute is { ConstructorArguments.Length: > 0 } ? attribute.ConstructorArguments[0].Value as string : null;

    private static bool Has(AttributeData attribute, string argument, object value) =>
        attribute.NamedArguments.Any(a => a.Key == argument && value.Equals(a.Value.Value));

    private static bool HasAny(ISymbol symbol, params string[] attributes) =>
        attributes.Any(name => Find(symbol, name) is not null);

    private static AttributeData? Find(ISymbol symbol, string attribute) =>
        symbol
            .GetAttributes()
            .FirstOrDefault(a =>
                a.AttributeClass is { ContainingNamespace: { Name: "Refit" } ns } type
                && ns.ContainingNamespace.IsGlobalNamespace
                && type.Name == attribute
            );

    private static bool Derives(INamedTypeSymbol? type, INamedTypeSymbol baseType)
    {
        for (; type is not null; type = type.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(type, baseType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Walks the query parameters of one method the way the Refit generator flattens them.</summary>
    private sealed class Search(IAssemblySymbol assembly, HashSet<string> placeholders)
    {
        public List<(IParameterSymbol Parameter, INamedTypeSymbol Id)> Lost { get; } = [];

        public bool UsesReflection { get; private set; }

        public void Parameter(IParameterSymbol parameter, string urlName)
        {
            var type = Unwrap(parameter.Type);
            if (UnseenId(type) is { } id)
            {
                Lost.Add((parameter, id));
            }
            else if (ElementOf(type, "IDictionary", 2) is { } value)
            {
                if (UnseenId(Unwrap(value)) is { } valueId)
                {
                    Lost.Add((parameter, valueId));
                }
            }
            else if (ElementOf(type, "IEnumerable", 1) is { } element)
            {
                UsesReflection |= UnseenId(Unwrap(element)) is not null;
            }
            else
            {
                Properties(parameter, type, urlName, new(SymbolEqualityComparer.Default));
            }
        }

        private void Properties(
            IParameterSymbol parameter,
            ITypeSymbol type,
            string? urlName,
            HashSet<ITypeSymbol> visited
        )
        {
            // Scalars (every ID is IFormattable here) are sent as they are.
            if (
                type.SpecialType != SpecialType.None
                || type.AllInterfaces.Any(static i => i.Name == "IFormattable")
                || !visited.Add(type)
            )
            {
                return;
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            for (
                var current = type;
                current is { SpecialType: not SpecialType.System_Object };
                current = current.BaseType
            )
            {
                foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
                {
                    if (
                        !IsSent(property)
                        || !names.Add(property.Name)
                        // {filter.Name} puts the property into the path.
                        || (urlName is not null && placeholders.Contains($"{urlName}.{property.Name}"))
                    )
                    {
                        continue;
                    }

                    var propertyType = Unwrap(property.Type);
                    if (UnseenId(propertyType) is { } id)
                    {
                        Lost.Add((parameter, id));
                    }
                    else if (ElementOf(propertyType, "IEnumerable", 1) is { } element)
                    {
                        // A dictionary is an enumerable of pairs.
                        var value = ElementOf(propertyType, "IDictionary", 2) ?? element;
                        UsesReflection |= UnseenId(Unwrap(value)) is not null;
                    }
                    else
                    {
                        Properties(parameter, propertyType, urlName: null, visited);
                    }
                }
            }
        }

        // A property with a format is sent as one value, whatever its type is.
        private static bool IsSent(IPropertySymbol property) =>
            property
                is {
                    DeclaredAccessibility: Accessibility.Public,
                    IsStatic: false,
                    IsIndexer: false,
                    GetMethod.DeclaredAccessibility: Accessibility.Public,
                }
            && !property
                .GetAttributes()
                .Any(static a => a.AttributeClass?.Name is "JsonIgnoreAttribute" or "IgnoreDataMemberAttribute")
            && !(
                Find(property, "QueryAttribute") is { } query
                && query.NamedArguments.Any(static a => a.Key == "Format" && a.Value.Value is string { Length: > 0 })
            );

        // An ID of a referenced assembly is not unseen: its metadata has the generated members.
        private INamedTypeSymbol? UnseenId(ITypeSymbol type) =>
            type is INamedTypeSymbol { TypeKind: TypeKind.Struct } id
            && SymbolEqualityComparer.Default.Equals(id.ContainingAssembly, assembly)
            && DefaultIdAnalyzer.HasIdAttribute(id)
            && !DeclaresFormattable(id)
                ? id
                : null;

        // Only what stands in a hand-written base list reaches the Refit generator. Matched by name: an analyzer must
        // not ask for a semantic model, and the symbol has the generated interfaces in any case.
        private static bool DeclaresFormattable(INamedTypeSymbol id)
        {
            var declared = new HashSet<string>(
                id.DeclaringSyntaxReferences.Where(static r =>
                        !r.SyntaxTree.FilePath.Contains(typeof(IdGenerator).FullName!)
                    )
                    .Select(static r => r.GetSyntax())
                    .OfType<TypeDeclarationSyntax>()
                    .SelectMany(static d => d.BaseList?.Types ?? default)
                    .Select(static b => SimpleName(b.Type)),
                StringComparer.Ordinal
            );

            return id.AllInterfaces.Any(i =>
                declared.Contains(i.Name)
                && (i.Name == "IFormattable" || i.AllInterfaces.Any(static b => b.Name == "IFormattable"))
            );
        }

        private static string SimpleName(TypeSyntax type) =>
            type switch
            {
                QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
                AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
                _ => type.ToString(),
            };

        private static ITypeSymbol Unwrap(ITypeSymbol type) =>
            type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
                ? nullable.TypeArguments[0]
                : type;

        // The element type of an array or IEnumerable<T>, the value type of an IDictionary<TKey, TValue>.
        private static ITypeSymbol? ElementOf(ITypeSymbol type, string name, int arity)
        {
            if (type.SpecialType == SpecialType.System_String)
            {
                return null;
            }

            if (type is IArrayTypeSymbol array)
            {
                return arity == 1 ? array.ElementType : null;
            }

            var self = type is INamedTypeSymbol named ? new[] { named } : [];
            return self.Concat(type.AllInterfaces)
                .FirstOrDefault(i =>
                    i.TypeKind == TypeKind.Interface
                    && i.Name == name
                    && i.Arity == arity
                    && i.ContainingNamespace.ToDisplayString() == "System.Collections.Generic"
                )
                ?.TypeArguments[arity - 1];
        }
    }
}
