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
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var typeNames = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.EntityFramework))
            .Select(
                static (resolved, _) =>
                    new ConventionId(
                        GeneratedSource.GetTypeName(resolved.Declaration),
                        GeneratesValue(resolved.Declaration),
                        GeneratedSource.GetOwnerName(resolved.Declaration, Integrations.EntityFramework)
                    )
            )
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => ToIdentifier(compilation.AssemblyName)
        );

        var conventions = typeNames.Combine(assemblyName).WithTrackingName(TrackingNames.Conventions);

        context.RegisterSourceOutput(conventions, static (output, pair) =>
        {
            var (names, identifier) = pair;
            // An empty identifier yields ConfigureIds. Only IDs with EF Core resolved are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, Build(names, identifier));
        });
    }

    /// <summary>
    /// An ID of the convention, whether EF Core generates its value on add (Guid and Ulid), and the type that owns the nested
    /// converter: the ID itself unless the converter of a foreign ID is emitted into the requesting assembly.
    /// </summary>
    internal readonly record struct ConventionId(string Name, bool GeneratesValue, string? Owner = null)
    {
        internal string ConverterOwner => Owner ?? Name;
    }

    private static bool GeneratesValue(IdDeclaration declaration) =>
        declaration.BackingIsUlid || declaration.BackingType == "global::System.Guid";

    internal static string Build(ImmutableArray<ConventionId> ids, string assemblyIdentifier)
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

        var ordered = ids.OrderBy(static n => n.Name, StringComparer.Ordinal).ToArray();
        foreach (var id in ordered)
        {
            var typeName = id.Name;
            _ = source
                .Append("            _ = configurationBuilder.Properties<")
                .Append(typeName)
                .Append(">().HaveConversion<")
                .Append(id.ConverterOwner)
                .Append(".EfCoreValueConverter>();\n");
            _ = source.Append("            AddCollections<").Append(typeName).Append(">(configurationBuilder);\n");
        }

        _ = source.Append(
            """
                        configurationBuilder.Conventions.Add(static _ => new CollectionConvention());
                        configurationBuilder.Conventions.Add(static _ => new KeyConvention());
                        return configurationBuilder;
                    }

                    // The collection shapes EF Core maps as a primitive collection of the raw type.
                    private static void AddCollections<T>(global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder configurationBuilder)
                    {
                        _ = configurationBuilder.Properties<global::System.Collections.Generic.List<T>>();
                        _ = configurationBuilder.Properties<T[]>();
                        _ = configurationBuilder.Properties<global::System.Collections.Generic.IList<T>>();
                        _ = configurationBuilder.Properties<global::System.Collections.Generic.ICollection<T>>();
                        _ = configurationBuilder.Properties<global::System.Collections.Generic.IReadOnlyList<T>>();
                        _ = configurationBuilder.Properties<global::System.Collections.Generic.IReadOnlyCollection<T>>();
                    }
            """
        );

        GeneratedSource.AppendTypeTable(
            source,
            "_converters",
            "global::System.Func<global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter>",
            ordered.Select(static id => (id.Name, "static () => new " + id.ConverterOwner + ".EfCoreValueConverter()"))
        );

        _ = source.Append(
            """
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
                            global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter? converter =
                                element is not null && _converters.TryGetValue(element, out var create) ? create() : null;

            """
        );

        _ = source.Append(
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
            """
        );

        var generating = ordered.Where(static i => i.GeneratesValue).ToArray();
        GeneratedSource.AppendTypeTable(
            source,
            "_generators",
            "global::System.Type",
            generating.Select(
                static (id, i) =>
                    (id.Name, "typeof(IdValueGeneratorFactory" + i.ToString(CultureInfo.InvariantCulture) + ")")
            )
        );

        _ = source.Append(
            """
                    // EF Core generates the value of a raw Guid key on add but not of a value-converted key. This does the same
                    // for the Guid and Ulid IDs by calling their New(). An explicit value generation configuration or a database default wins,
                    // composite keys are left alone, and so is a key that is also a foreign key.
                    private sealed class KeyConvention : global::Microsoft.EntityFrameworkCore.Metadata.Conventions.IModelFinalizingConvention
                    {
                        public void ProcessModelFinalizing(
                            global::Microsoft.EntityFrameworkCore.Metadata.Builders.IConventionModelBuilder modelBuilder,
                            global::Microsoft.EntityFrameworkCore.Metadata.Conventions.IConventionContext<global::Microsoft.EntityFrameworkCore.Metadata.Builders.IConventionModelBuilder> context
                        )
                        {
                            foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
                            {
                                var key = entityType.FindPrimaryKey();
                                if (key is null || key.Properties.Count != 1 || key.Properties[0].IsForeignKey())
                                {
                                    continue;
                                }

                                var property = key.Properties[0];
                                _generators.TryGetValue(property.ClrType, out var generator);

            """
        );

        _ = source.Append(
            """
                                    // A database default or computed column wins. The relational annotations are checked by name
                                    // so this code needs no reference to the relational package.
                                    if (generator is null
                                        || property.FindAnnotation("Relational:DefaultValueSql")?.Value is not null
                                        || property.FindAnnotation("Relational:DefaultValue")?.Value is not null
                                        || property.FindAnnotation("Relational:ComputedColumnSql")?.Value is not null)
                                    {
                                        continue;
                                    }

                                    // Both calls leave an explicit configuration of the user untouched. The generator is only
                                    // set when the value is generated on add, so ValueGeneratedNever() stays in effect.
                                    _ = property.Builder.ValueGenerated(global::Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd);
                                    if (property.ValueGenerated == global::Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd)
                                    {
                                        _ = property.Builder.HasValueGeneratorFactory(generator);
                                    }
                                }
                            }
                        }

            """
        );

        for (var i = 0; i < generating.Length; i++)
        {
            var name = generating[i].Name;
            _ = source
                .Append("        internal sealed class IdValueGenerator")
                .Append(i.ToString(CultureInfo.InvariantCulture))
                .Append(" : global::Microsoft.EntityFrameworkCore.ValueGeneration.ValueGenerator<")
                .Append(name)
                .Append(
                    ">\n        {\n            public override bool GeneratesTemporaryValues => false;\n\n            public override "
                )
                .Append(name)
                .Append(" Next(global::Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry) => ")
                .Append(name)
                .Append(".New();\n        }\n\n")
                .Append("        internal sealed class IdValueGeneratorFactory")
                .Append(i.ToString(CultureInfo.InvariantCulture))
                .Append(
                    " : global::Microsoft.EntityFrameworkCore.ValueGeneration.ValueGeneratorFactory\n        {\n            public override global::Microsoft.EntityFrameworkCore.ValueGeneration.ValueGenerator Create(\n                global::Microsoft.EntityFrameworkCore.Metadata.IProperty property,\n                global::Microsoft.EntityFrameworkCore.Metadata.ITypeBase typeBase\n            ) => new IdValueGenerator"
                )
                .Append(i.ToString(CultureInfo.InvariantCulture))
                .Append("();\n        }\n\n");
        }

        return source.Append("    }\n}\n").ToString();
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
