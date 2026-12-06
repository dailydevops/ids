namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the one <c>Configure{Assembly}Ids</c> extension per compilation that registers the nested EF Core
/// converter of every valid ID as a model convention.
/// </summary>
internal static class EfCoreConventionSourceBuilder
{
    internal const string HintName = "IdModelConfigurationBuilderExtensions.g.cs";

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<IdDeclaration> declarations,
        IncrementalValueProvider<IntegrationSettings> integrations
    )
    {
        var typeNames = declarations
            .Combine(integrations)
            .Where(static pair =>
                IsValid(pair.Left) && pair.Right.Resolve(pair.Left).HasFlag(Integrations.EntityFramework)
            )
            .Select(static (pair, _) => GeneratedSource.GetTypeName(pair.Left))
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => ToIdentifier(compilation.AssemblyName)
        );

        var conventions = typeNames
            .Combine(assemblyName)
            .Combine(integrations)
            .WithTrackingName(TrackingNames.Conventions);

        context.RegisterSourceOutput(conventions, static (output, pair) =>
        {
            var ((names, identifier), _) = pair;
            // An empty identifier yields ConfigureIds. Only IDs with EF Core resolved are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, Build(names, identifier));
        });
    }

    // The collection shapes EF Core maps as a primitive collection of the raw type.
    private static readonly string[] CollectionShapes =
    [
        "global::System.Collections.Generic.List<{0}>",
        "{0}[]",
        "global::System.Collections.Generic.IList<{0}>",
        "global::System.Collections.Generic.ICollection<{0}>",
        "global::System.Collections.Generic.IReadOnlyList<{0}>",
        "global::System.Collections.Generic.IReadOnlyCollection<{0}>",
    ];

    internal static string Build(ImmutableArray<string> typeNames, string assemblyIdentifier)
    {
        var source = new StringBuilder(GeneratedSource.Header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the generated converters of all IDs of this assembly.</summary>
                    internal static class IdModelConfigurationBuilderExtensions
                    {
                        /// <summary>Registers the converter of every ID as a convention, so no per-property <c>HasConversion</c> is needed.</summary>
                        internal static global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder Configure
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                Ids(
                            this global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder configurationBuilder
                        )
                        {

                """
            );

        var ordered = typeNames.OrderBy(static n => n, StringComparer.Ordinal).ToArray();
        foreach (var typeName in ordered)
        {
            _ = source
                .Append("            _ = configurationBuilder.Properties<")
                .Append(typeName)
                .Append(">().HaveConversion<")
                .Append(typeName)
                .Append(".EfCoreValueConverter>();\n");
            foreach (var collection in CollectionShapes)
            {
                _ = source
                    .Append("            _ = configurationBuilder.Properties<")
                    .Append(string.Format(CultureInfo.InvariantCulture, collection, typeName))
                    .Append(">();\n");
            }
        }

        _ = source.Append(
            """
                        configurationBuilder.Conventions.Add(static _ => new CollectionConvention());
                        return configurationBuilder;
                    }

                    // Without this, EF Core cannot tell that a collection of IDs is a collection of mapped values and takes
                    // the property for a navigation. The shapes are registered as properties above, the element is mapped here.
                    private sealed class CollectionConvention : global::Microsoft.EntityFrameworkCore.Metadata.Conventions.IPropertyAddedConvention
                    {
                        public void ProcessPropertyAdded(
                            global::Microsoft.EntityFrameworkCore.Metadata.Builders.IConventionPropertyBuilder propertyBuilder,
                            global::Microsoft.EntityFrameworkCore.Metadata.Conventions.IConventionContext<global::Microsoft.EntityFrameworkCore.Metadata.Builders.IConventionPropertyBuilder> context
                        )
                        {
                            var type = propertyBuilder.Metadata.ClrType;
                            var element = type.IsArray ? type.GetElementType() : IsCollectionShape(type) ? type.GetGenericArguments()[0] : null;
                            global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter? converter = null;

            """
        );

        var keyword = "if";
        foreach (var typeName in ordered)
        {
            _ = source
                .Append("                ")
                .Append(keyword)
                .Append(" (element == typeof(")
                .Append(typeName)
                .Append("))\n                {\n                    converter = new ")
                .Append(typeName)
                .Append(".EfCoreValueConverter();\n                }\n");
            keyword = "else if";
        }

        return source
            .Append(
                """
                                if (converter is null)
                                {
                                    return;
                                }

                                // EF Core 11 creates the element type with the primitive collection and obsoletes SetElementType,
                                // which no longer creates one. EF Core 10 and earlier still need it.
                #pragma warning disable CS0618
                                if (propertyBuilder.Metadata.GetElementType() is null)
                                {
                                    _ = propertyBuilder.Metadata.SetElementType(element!);
                                }
                #pragma warning restore CS0618

                                _ = propertyBuilder.Metadata.GetElementType()?.SetValueConverter(converter);
                            }

                            private static bool IsCollectionShape(global::System.Type type)
                            {
                                if (!type.IsGenericType)
                                {
                                    return false;
                                }

                                var definition = type.GetGenericTypeDefinition();
                                return definition == typeof(global::System.Collections.Generic.List<>)
                                    || definition == typeof(global::System.Collections.Generic.IList<>)
                                    || definition == typeof(global::System.Collections.Generic.ICollection<>)
                                    || definition == typeof(global::System.Collections.Generic.IReadOnlyList<>)
                                    || definition == typeof(global::System.Collections.Generic.IReadOnlyCollection<>);
                            }
                        }
                    }
                }

                """
            )
            .ToString();
    }

    // Mirrors the checks of DeclarationDiagnostics, which reports through a SourceProductionContext.
    internal static bool IsValid(IdDeclaration declaration)
    {
        var containingTypes = declaration.ContainingTypes.AsImmutableArray();
        return declaration.Keyword == "struct"
            && !declaration.HasUnsupportedBackingType
            && !declaration.IsRefLike
            && declaration.IsPartial
            && declaration.TypeParameterCount == 0
            && containingTypes.All(static t => t.IsPartial && t.TypeParameterCount == 0)
            && declaration.DuplicateAttributeLocations.AsImmutableArray().IsEmpty
            && DeclarationDiagnostics.GetEffectiveAccessibility(declaration)
                is Accessibility.Public
                    or Accessibility.Internal;
    }

    /// <summary>Keeps letters, digits and underscores of the assembly name, which drops dots and every other character.</summary>
    internal static string ToIdentifier(string? assemblyName)
    {
        var identifier = new StringBuilder();
        foreach (var character in assemblyName ?? string.Empty)
        {
            if (char.IsLetterOrDigit(character) || character == '_')
            {
                _ = identifier.Append(character);
            }
        }

        return identifier.ToString();
    }
}
