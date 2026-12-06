namespace NetEvolve.Ids;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the one <c>Add{Assembly}IdConverters</c> extension per compilation that registers the nested System.Text.Json
/// converter of every valid ID on <c>JsonSerializerOptions</c>. The serializer generator of a <c>JsonSerializerContext</c>
/// does not see the converter attribute of another generator, so the options of the context need this registration.
/// </summary>
internal static class SystemTextJsonRegistrationSourceBuilder
{
    internal const string HintName = "IdJsonSerializerOptionsExtensions.g.cs";

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<IdDeclaration> declarations,
        IncrementalValueProvider<IntegrationSettings> integrations
    )
    {
        var typeNames = declarations
            .Combine(integrations)
            .Where(static pair =>
                EfCoreConventionSourceBuilder.IsValid(pair.Left)
                // A converter attribute the user applied wins; registering ours in the options would override it.
                && !pair.Left.HasJsonConverterAttribute
                && pair.Right.Resolve(pair.Left).HasFlag(Integrations.SystemTextJson)
            )
            .Select(static (pair, _) => EfCoreConventionSourceBuilder.GetTypeName(pair.Left))
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var registrations = typeNames.Combine(assemblyName).WithTrackingName(TrackingNames.JsonConverters);

        context.RegisterSourceOutput(registrations, static (output, pair) =>
        {
            var (names, identifier) = pair;
            // An empty identifier yields AddIdConverters. Only IDs with System.Text.Json resolved are in names.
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
                    internal static class IdJsonSerializerOptionsExtensions
                    {
                        /// <summary>Registers the converter of every ID, so the IDs work inside a <c>JsonSerializerContext</c> that uses these options.</summary>
                        internal static global::System.Text.Json.JsonSerializerOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdConverters(
                            this global::System.Text.Json.JsonSerializerOptions options
                        )
                        {

                """
            );

        foreach (var typeName in typeNames.OrderBy(static n => n, StringComparer.Ordinal))
        {
            _ = source
                .Append("            options.Converters.Add(new ")
                .Append(typeName)
                .Append(".SystemTextJsonConverter());\n");
        }

        return source
            .Append(
                """
                            return options;
                        }
                    }
                }

                """
            )
            .ToString();
    }
}
