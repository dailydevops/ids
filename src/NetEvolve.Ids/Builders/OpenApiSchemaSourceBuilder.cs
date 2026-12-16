namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the one <c>Add{Assembly}IdSchemas</c> extension per compilation that registers a schema transformer for
/// every valid ID with the OpenAPI integration resolved. The transformer gives an ID the schema of its raw type.
/// </summary>
internal static class OpenApiSchemaSourceBuilder
{
    internal const string HintName = "IdOpenApiOptionsExtensions.g.cs";

    private static readonly string _header = GeneratedSource.CreateFixedHeader(
        "Microsoft.AspNetCore.OpenApi",
        "Microsoft.OpenApi",
        "System",
        "System.Collections.Generic",
        "System.Text.Json.Serialization.Metadata",
        "System.Threading",
        "System.Threading.Tasks"
    );

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var entries = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.OpenApi))
            .Select(
                static (resolved, _) =>
                    new IdSchemaEntry(
                        GeneratedSource.GetTypeName(resolved.Declaration),
                        resolved.Declaration.BackingType
                    )
            )
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var schemas = entries.Combine(assemblyName).WithTrackingName(TrackingNames.OpenApiSchemas);

        context.RegisterSourceOutput(schemas, static (output, pair) =>
        {
            var (ids, identifier) = pair;
            // An empty identifier yields AddIdSchemas. Only IDs with OpenAPI resolved are in ids.
            if (ids.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, Build(ids, identifier));
        });
    }

    internal static string Build(ImmutableArray<IdSchemaEntry> ids, string assemblyIdentifier)
    {
        var source = new StringBuilder(_header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the schema transformer of all IDs of this assembly.</summary>
                    internal static class IdOpenApiOptionsExtensions
                    {
                        /// <summary>Gives every ID the schema of its raw type and keeps IDs out of the named component schemas.</summary>
                        internal static OpenApiOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdSchemas(
                            this OpenApiOptions options
                        )
                        {
                            if (options is null)
                            {
                                throw new ArgumentNullException(nameof(options));
                            }

                            var createSchemaReferenceId =
                                options.CreateSchemaReferenceId
                                ?? OpenApiOptions.CreateDefaultSchemaReferenceId;
                            options.CreateSchemaReferenceId = typeInfo =>
                                GetRawType(typeInfo.Type) is null ? createSchemaReferenceId(typeInfo) : null;
                            return options.AddSchemaTransformer(new IdSchemaTransformer());
                        }

                        // The raw type of an ID, also for its Nullable form. Null for every other type.
                        private static global::System.Type? GetRawType(global::System.Type type) =>
                            _rawTypes.TryGetValue(Nullable.GetUnderlyingType(type) ?? type, out var raw) ? raw : null;
                """
            );

        GeneratedSource.AppendTypeTable(
            source,
            "_rawTypes",
            "global::System.Type",
            ids.OrderBy(static i => i.TypeName, StringComparer.Ordinal)
                .Select(static i => (i.TypeName, $"typeof({i.BackingType})"))
        );

        return source
            .Append(
                """
                        internal sealed class IdSchemaTransformer : IOpenApiSchemaTransformer
                        {
                            public async Task TransformAsync(
                                OpenApiSchema schema,
                                OpenApiSchemaTransformerContext context,
                                CancellationToken cancellationToken
                            )
                            {
                                // Route and query parameters of a parsable type are described as string (MVC reports the model type as string
                                // as well), so the declared type wins. A parameter is never nullable in the document, whatever its type.
                                var declared = context.ParameterDescription?.ParameterDescriptor?.ParameterType ?? context.ParameterDescription?.Type;
                                var isParameter = declared is not null && GetRawType(declared) is not null;
                                var type = isParameter ? declared! : context.JsonTypeInfo.Type;
                                if (GetRawType(type) is null)
                                {
                                    await FillElementAsync(schema, context, cancellationToken).ConfigureAwait(false);
                                    return;
                                }

                                await FillAsync(schema, type, !isParameter, context, cancellationToken).ConfigureAwait(false);
                            }

                            // The framework drops the empty schema of an ID, so the items of a collection and the values of a dictionary are filled here.
                            private static async Task FillElementAsync(
                                OpenApiSchema schema,
                                OpenApiSchemaTransformerContext context,
                                CancellationToken cancellationToken
                            )
                            {
                                var type = context.JsonTypeInfo.Type;
                                var kind = context.JsonTypeInfo.Kind;
                                if (kind is not (JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary))
                                {
                                    return;
                                }

                                // The element of an array, otherwise the last type argument: the item or the value (Dictionary<TKey, TValue>).
                                var element = type.GetElementType() ?? (type.IsGenericType ? type.GetGenericArguments()[^1] : null);
                                if (element is null || GetRawType(element) is null)
                                {
                                    return;
                                }

                                var filled = new OpenApiSchema();
                                await FillAsync(filled, element, true, context, cancellationToken).ConfigureAwait(false);
                                if (kind == JsonTypeInfoKind.Dictionary)
                                {
                                    schema.AdditionalProperties ??= filled;
                                }
                                else
                                {
                                    schema.Items ??= filled;
                                }
                            }

                            private static async Task FillAsync(
                                OpenApiSchema schema,
                                global::System.Type type,
                                bool allowNull,
                                OpenApiSchemaTransformerContext context,
                                CancellationToken cancellationToken
                            )
                            {
                                var raw = await context.GetOrCreateSchemaAsync(GetRawType(type)!, null, cancellationToken).ConfigureAwait(false);
                                schema.Type = allowNull && Nullable.GetUnderlyingType(type) is not null
                                    ? raw.Type | JsonSchemaType.Null
                                    : raw.Type;
                                schema.Format = raw.Format;
                                schema.Pattern = raw.Pattern;
                                schema.Minimum = raw.Minimum;
                                schema.Maximum = raw.Maximum;
                                schema.MinLength = raw.MinLength;
                                schema.MaxLength = raw.MaxLength;
                                // The ID's own members (such as Value) never apply.
                                schema.Properties?.Clear();
                                schema.Required?.Clear();
                            }
                        }
                    }
                }

                """
            )
            .ToGeneratedString();
    }

    internal readonly record struct IdSchemaEntry(string TypeName, string BackingType);
}
