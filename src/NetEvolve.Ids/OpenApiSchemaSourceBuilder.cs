namespace NetEvolve.Ids;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the one <c>Add{Assembly}IdSchemas</c> extension per compilation that registers a schema transformer for
/// every valid ID with the OpenAPI integration resolved. The transformer gives an ID the schema of its raw type.
/// </summary>
internal static class OpenApiSchemaSourceBuilder
{
    internal const string HintName = "IdOpenApiOptionsExtensions.g.cs";

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<IdDeclaration> declarations,
        IncrementalValueProvider<IntegrationSettings> integrations
    )
    {
        var entries = declarations
            .Combine(integrations)
            .Where(static pair =>
                EfCoreConventionSourceBuilder.IsValid(pair.Left)
                && pair.Right.Resolve(pair.Left).HasFlag(Integrations.OpenApi)
            )
            .Select(
                static (pair, _) =>
                    new IdSchemaEntry(EfCoreConventionSourceBuilder.GetTypeName(pair.Left), pair.Left.BackingType)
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
        var source = new StringBuilder(GeneratedSource.Header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the schema transformer of all IDs of this assembly.</summary>
                    internal static class IdOpenApiOptionsExtensions
                    {
                        /// <summary>Gives every ID the schema of its raw type and keeps IDs out of the named component schemas.</summary>
                        internal static global::Microsoft.AspNetCore.OpenApi.OpenApiOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdSchemas(
                            this global::Microsoft.AspNetCore.OpenApi.OpenApiOptions options
                        )
                        {
                            if (options is null)
                            {
                                throw new global::System.ArgumentNullException(nameof(options));
                            }

                            var createSchemaReferenceId =
                                options.CreateSchemaReferenceId
                                ?? global::Microsoft.AspNetCore.OpenApi.OpenApiOptions.CreateDefaultSchemaReferenceId;
                            options.CreateSchemaReferenceId = typeInfo =>
                                GetRawType(typeInfo.Type) is null ? createSchemaReferenceId(typeInfo) : null;
                            return options.AddSchemaTransformer(new IdSchemaTransformer());
                        }

                        // The raw type of an ID, also for its Nullable form. Null for every other type.
                        private static global::System.Type? GetRawType(global::System.Type type)
                        {
                            type = global::System.Nullable.GetUnderlyingType(type) ?? type;

                """
            );

        foreach (var id in ids.OrderBy(static i => i.TypeName, StringComparer.Ordinal))
        {
            _ = source
                .Append("            if (type == typeof(")
                .Append(id.TypeName)
                .Append("))\n            {\n                return typeof(")
                .Append(id.BackingType)
                .Append(");\n            }\n\n");
        }

        return source
            .Append(
                """
                            return null;
                        }

                        internal sealed class IdSchemaTransformer : global::Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer
                        {
                            public async global::System.Threading.Tasks.Task TransformAsync(
                                global::Microsoft.OpenApi.OpenApiSchema schema,
                                global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext context,
                                global::System.Threading.CancellationToken cancellationToken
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
                            private static async global::System.Threading.Tasks.Task FillElementAsync(
                                global::Microsoft.OpenApi.OpenApiSchema schema,
                                global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext context,
                                global::System.Threading.CancellationToken cancellationToken
                            )
                            {
                                var type = context.JsonTypeInfo.Type;
                                var kind = context.JsonTypeInfo.Kind;
                                if (kind is not (global::System.Text.Json.Serialization.Metadata.JsonTypeInfoKind.Enumerable or global::System.Text.Json.Serialization.Metadata.JsonTypeInfoKind.Dictionary))
                                {
                                    return;
                                }

                                // The element of an array, otherwise the last type argument: the item or the value (Dictionary<TKey, TValue>).
                                var element = type.GetElementType() ?? (type.IsGenericType ? type.GetGenericArguments()[^1] : null);
                                if (element is null || GetRawType(element) is null)
                                {
                                    return;
                                }

                                var filled = new global::Microsoft.OpenApi.OpenApiSchema();
                                await FillAsync(filled, element, true, context, cancellationToken).ConfigureAwait(false);
                                if (kind == global::System.Text.Json.Serialization.Metadata.JsonTypeInfoKind.Dictionary)
                                {
                                    schema.AdditionalProperties ??= filled;
                                }
                                else
                                {
                                    schema.Items ??= filled;
                                }
                            }

                            private static async global::System.Threading.Tasks.Task FillAsync(
                                global::Microsoft.OpenApi.OpenApiSchema schema,
                                global::System.Type type,
                                bool allowNull,
                                global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext context,
                                global::System.Threading.CancellationToken cancellationToken
                            )
                            {
                                var raw = await context.GetOrCreateSchemaAsync(GetRawType(type)!, null, cancellationToken).ConfigureAwait(false);
                                schema.Type = allowNull && global::System.Nullable.GetUnderlyingType(type) is not null
                                    ? raw.Type | global::Microsoft.OpenApi.JsonSchemaType.Null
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
            .ToString();
    }

    internal readonly record struct IdSchemaEntry(string TypeName, string BackingType);
}
