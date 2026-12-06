namespace NetEvolve.Ids;

using System.Collections.Immutable;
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
            .Select(static (pair, _) => GetTypeName(pair.Left))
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

        foreach (var typeName in typeNames.OrderBy(static n => n, StringComparer.Ordinal))
        {
            _ = source
                .Append("            _ = configurationBuilder.Properties<")
                .Append(typeName)
                .Append(">().HaveConversion<")
                .Append(typeName)
                .Append(".EfCoreValueConverter>();\n");
        }

        return source
            .Append(
                """
                            return configurationBuilder;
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

    internal static string GetTypeName(IdDeclaration declaration)
    {
        var name = new StringBuilder("global::");
        if (declaration.Namespace is not null)
        {
            _ = name.Append(declaration.Namespace).Append('.');
        }

        foreach (var containingType in declaration.ContainingTypes.AsImmutableArray())
        {
            _ = name.Append(containingType.Name).Append('.');
        }

        return name.Append(declaration.Name).ToString();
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
