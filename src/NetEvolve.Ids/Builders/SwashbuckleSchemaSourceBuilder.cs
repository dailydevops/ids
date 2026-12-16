namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the one <c>Add{Assembly}IdSchemas</c> extension per compilation that maps every valid ID with the
/// Swashbuckle integration resolved, and its <see cref="Nullable{T}"/> form, with <c>MapType</c> to the schema of its raw
/// type. The schemas are static: Swashbuckle 10 and later, Microsoft.OpenApi 2 and later.
/// </summary>
internal static class SwashbuckleSchemaSourceBuilder
{
    internal const string HintName = "IdSwashbuckleSchemaExtensions.g.cs";

    private static readonly string _header = GeneratedSource.CreateFixedHeader(
        "Microsoft.Extensions.DependencyInjection",
        "Microsoft.OpenApi",
        "Swashbuckle.AspNetCore.SwaggerGen",
        "System",
        "System.Collections.Generic"
    );

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var entries = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.Swashbuckle))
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

        var schemas = entries.Combine(assemblyName).WithTrackingName(TrackingNames.SwashbuckleSchemas);

        context.RegisterSourceOutput(schemas, static (output, pair) =>
        {
            var (ids, identifier) = pair;
            // An empty identifier yields AddIdSchemas. Only IDs with Swashbuckle resolved are in ids.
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
                    internal static class IdSwashbuckleSchemaExtensions
                    {
                        /// <summary>Gives every ID the schema of its raw type, also as <see cref="Nullable{T}"/>.</summary>
                        internal static SwaggerGenOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdSchemas(
                            this SwaggerGenOptions options
                        )
                        {
                            if (options is null)
                            {
                                throw new ArgumentNullException(nameof(options));
                            }


                """
            );

        foreach (var id in ids.OrderBy(static i => i.TypeName, StringComparer.Ordinal))
        {
            var (kind, format) = Describe(id.BackingType);
            // A string is nullable on its own, the others get the null type, as their Nullable form does in the raw schema.
            AppendMapping(source, id.TypeName, kind, format, false);
            AppendMapping(source, $"{id.TypeName}?", kind, format, id.BackingType != "string");
        }

        _ = source.Append(
            """
                        SwaggerGenOptionsExtensions.AddParameterFilterInstance(options, new IdParameterFilter());
                        return options;
                    }

                    // The schema of an ID, null for every other type.
                    private static IOpenApiSchema? GetSchema(global::System.Type type) =>
                        _schemas.TryGetValue(type, out var create) ? create() : null;
            """
        );

        GeneratedSource.AppendTypeTable(
            source,
            "_schemas",
            "Func<IOpenApiSchema>",
            ids.OrderBy(static i => i.TypeName, StringComparer.Ordinal)
                .Select(static id =>
                {
                    var (kind, format) = Describe(id.BackingType);
                    return (id.TypeName, $"static () => {kind}({(format is null ? "null" : $"\"{format}\"")})");
                })
        );

        return source
            .Append(
                """

                        // The ApiExplorer describes a route parameter of a type with TryParse (minimal APIs) as string, and MapType never sees
                        // the ID then, so the declared type of the parameter wins.
                        internal sealed class IdParameterFilter : IParameterFilter
                        {
                            public void Apply(
                                IOpenApiParameter parameter,
                                ParameterFilterContext context
                            )
                            {
                                // A parameter is never nullable in the document, whatever its type.
                                var declared = context.ApiParameterDescription.ParameterDescriptor?.ParameterType;
                                declared = declared is null ? null : Nullable.GetUnderlyingType(declared) ?? declared;
                                if (
                                    declared is not null
                                    && parameter is OpenApiParameter concrete
                                    && GetSchema(declared) is { } schema
                                )
                                {
                                    concrete.Schema = schema;
                                }
                            }
                        }

                        private static IOpenApiSchema Integer(string format, bool nullable = false) =>
                            new OpenApiSchema
                            {
                                Type = nullable
                                    ? JsonSchemaType.Integer | JsonSchemaType.Null
                                    : JsonSchemaType.Integer,
                                Format = format,
                            };

                        private static IOpenApiSchema Text(string? format, bool nullable = false) =>
                            new OpenApiSchema
                            {
                                Type = nullable
                                    ? JsonSchemaType.String | JsonSchemaType.Null
                                    : JsonSchemaType.String,
                                Format = format,
                            };
                    }
                }

                """
            )
            .ToGeneratedString();
    }

    // The schema of the raw type in Swashbuckle: 64-bit integers are int64, all other integers int32, a Guid is a uuid.
    // A ULID is a string, as the converter writes it; the raw Ulid would be an object schema of its members.
    private static (string Kind, string? Format) Describe(string backingType) =>
        backingType switch
        {
            "string" or "global::ByteAether.Ulid.Ulid" => ("Text", null),
            "global::System.Guid" => ("Text", "uuid"),
            "long" or "ulong" => ("Integer", "int64"),
            _ => ("Integer", "int32"),
        };

    private static void AppendMapping(
        StringBuilder source,
        string typeName,
        string kind,
        string? format,
        bool nullable
    ) =>
        source
            .Append("            SwaggerGenOptionsExtensions.MapType<")
            .Append(typeName)
            .Append(">(options, static () => ")
            .Append(kind)
            .Append('(')
            .Append(format is null ? "null" : $"\"{format}\"")
            .Append(nullable ? ", true" : string.Empty)
            .Append("));\n");
}
