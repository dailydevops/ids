namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the one <c>Add{Assembly}IdSchemas</c> extension per compilation that registers a type mapper of
/// NJsonSchema (the schema generator of NSwag) for every valid ID with the NSwag integration resolved. The mapper
/// gives an ID, and its <see cref="Nullable{T}"/> form, the schema of its raw type.
/// </summary>
internal static class NSwagSchemaSourceBuilder
{
    internal const string HintName = "IdNSwagSchemaExtensions.g.cs";

    private static readonly string _header = GeneratedSource.CreateFixedHeader(
        "NJsonSchema",
        "NJsonSchema.Generation",
        "NJsonSchema.Generation.TypeMappers",
        "System",
        "System.Collections.Generic"
    );

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var entries = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.NSwag))
            .Select(
                static (resolved, _) =>
                    new OpenApiSchemaSourceBuilder.IdSchemaEntry(
                        GeneratedSource.GetTypeName(resolved.Declaration),
                        resolved.Declaration.BackingType
                    )
            )
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var schemas = entries.Combine(assemblyName).WithTrackingName(TrackingNames.NSwagSchemas);

        context.RegisterSourceOutput(schemas, static (output, pair) =>
        {
            var (ids, identifier) = pair;
            // An empty identifier yields AddIdSchemas. Only IDs with NSwag resolved are in ids.
            if (ids.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, Build(ids, identifier));
        });
    }

    internal static string Build(
        ImmutableArray<OpenApiSchemaSourceBuilder.IdSchemaEntry> ids,
        string assemblyIdentifier
    )
    {
        var source = new StringBuilder(_header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the schema mapping of all IDs of this assembly.</summary>
                    internal static class IdNSwagSchemaExtensions
                    {
                        /// <summary>Gives every ID the schema of its raw type, also as <see cref="Nullable{T}"/>.</summary>
                        internal static JsonSchemaGeneratorSettings Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdSchemas(
                            this JsonSchemaGeneratorSettings settings
                        )
                        {
                            if (settings is null)
                            {
                                throw new ArgumentNullException(nameof(settings));
                            }


                """
            );

        foreach (var id in ids.OrderBy(static i => i.TypeName, StringComparer.Ordinal))
        {
            _ = source
                .Append("            settings.TypeMappers.Add(new IdTypeMapper(typeof(")
                .Append(id.TypeName)
                .Append("), typeof(")
                .Append(id.BackingType)
                .Append(")));\n            settings.TypeMappers.Add(new IdTypeMapper(typeof(")
                .Append(id.TypeName)
                .Append("?), typeof(")
                .Append(id.BackingType)
                .Append(")));\n");
        }

        return source
            .Append(
                """
                            return settings;
                        }

                        internal sealed class IdTypeMapper : ITypeMapper
                        {
                            private readonly global::System.Type _rawType;

                            internal IdTypeMapper(global::System.Type mappedType, global::System.Type rawType)
                            {
                                MappedType = mappedType;
                                _rawType = rawType;
                            }

                            public global::System.Type MappedType { get; }

                            // The schema of an ID is inline, like the one of its raw type, and never a named definition.
                            public bool UseReference => false;

                            public void GenerateSchema(
                                JsonSchema schema,
                                TypeMapperContext context
                            )
                            {
                                var raw = context.JsonSchemaGenerator.Generate(_rawType, context.JsonSchemaResolver);
                                schema.Type = raw.Type;
                                schema.Format = raw.Format;
                                schema.Pattern = raw.Pattern;
                                schema.Minimum = raw.Minimum;
                                schema.Maximum = raw.Maximum;
                                schema.MinLength = raw.MinLength;
                                schema.MaxLength = raw.MaxLength;
                            }
                        }
                    }
                }

                """
            )
            .ToGeneratedString();
    }
}
