namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the one <c>Add{Assembly}IdJsonSchemas</c> extension per compilation that gives every valid ID with the
/// System.Text.Json integration resolved the schema of its raw type in <c>JsonSchemaExporter</c>. The exporter cannot see
/// into a custom converter and emits <see langword="true"/> for an ID, so the schema comes from a <c>TransformSchemaNode</c> callback.
/// </summary>
internal static class JsonSchemaSourceBuilder
{
    internal const string HintName = "IdJsonSchemaExporterOptionsExtensions.g.cs";

    private static readonly string _header = GeneratedSource.CreateFixedHeader(
        "System",
        "System.Collections.Generic",
        "System.Text.Json.Nodes",
        "System.Text.Json.Schema",
        "System.Text.Json.Serialization",
        "System.Text.Json.Serialization.Metadata"
    );

    private const string ExporterOptionsMetadataName = "System.Text.Json.Schema.JsonSchemaExporterOptions";

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var entries = resolvedModels
            .Where(static resolved =>
                resolved.IsValid
                // A converter attribute the user applied wins and the exporter cannot be told what it writes.
                && !resolved.Declaration.HasJsonConverterAttribute
                && resolved.Integrations.HasFlag(Integrations.SystemTextJson)
            )
            .Select(
                static (resolved, _) =>
                    new IdSchemaEntry(
                        GeneratedSource.GetTypeName(resolved.Declaration),
                        resolved.Declaration.BackingType,
                        resolved.Declaration.BackingIsUlid
                    )
            )
            .Collect();

        // JsonSchemaExporter exists since .NET 9; the System.Text.Json of earlier frameworks has no such type.
        var hasExporter = context.CompilationProvider.Select(
            static (compilation, cancellationToken) => HasExporter(compilation, cancellationToken)
        );

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var schemas = entries.Combine(assemblyName).Combine(hasExporter).WithTrackingName(TrackingNames.JsonSchemas);

        context.RegisterSourceOutput(schemas, static (output, pair) =>
        {
            var ((ids, identifier), exporterExists) = pair;
            // An empty identifier yields AddIdJsonSchemas.
            if (!exporterExists || ids.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, Build(ids, identifier));
        });
    }

    private static bool HasExporter(Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (
                assembly.Name == "System.Text.Json"
                && assembly.GetTypeByMetadataName(ExporterOptionsMetadataName) is not null
            )
            {
                return true;
            }
        }

        return compilation.Assembly.GetTypeByMetadataName(ExporterOptionsMetadataName) is not null;
    }

    internal static string Build(ImmutableArray<IdSchemaEntry> ids, string assemblyIdentifier)
    {
        var source = new StringBuilder(_header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Gives the IDs of this assembly their schema in <c>JsonSchemaExporter</c>.</summary>
                    internal static class IdJsonSchemaExporterOptionsExtensions
                    {
                        /// <summary>
                        /// Returns options that give every ID the schema of its raw type and otherwise behave like <paramref name="options"/>.
                        /// A <c>TransformSchemaNode</c> of <paramref name="options"/> is kept and runs after the schema of the ID is set.
                        /// </summary>
                        internal static JsonSchemaExporterOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdJsonSchemas(
                            this JsonSchemaExporterOptions options
                        )
                        {
                            if (options is null)
                            {
                                throw new ArgumentNullException(nameof(options));
                            }

                            var next = options.TransformSchemaNode;
                            return new JsonSchemaExporterOptions
                            {
                                TreatNullObliviousAsNonNullable = options.TreatNullObliviousAsNonNullable,
                                TransformSchemaNode = (context, schema) =>
                                {
                                    schema = Transform(context, schema);
                                    return next is null ? schema : next(context, schema);
                                },
                            };
                        }

                        private static JsonNode Transform(
                            JsonSchemaExporterContext context,
                            JsonNode schema
                        )
                        {
                            var type = context.TypeInfo.Type;
                            var handling = context.TypeInfo.Options.NumberHandling;
                            var own = Create(type, handling, context.PropertyInfo is not null);
                            if (own is not null)
                            {
                                return own;
                            }

                            // The exporter does not visit the element of a collection when it has a custom converter, and leaves out its schema.
                            var kind = context.TypeInfo.Kind;
                            if (
                                schema is JsonObject node
                                && kind is JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary
                            )
                            {
                                // The element of an array, otherwise the last type argument: the item or the value (Dictionary<TKey, TValue>).
                                var element = type.GetElementType() ?? (type.IsGenericType ? type.GetGenericArguments()[^1] : null);
                                var elementSchema = element is null ? null : Create(element, handling, false);
                                if (elementSchema is not null)
                                {
                                    node[kind == JsonTypeInfoKind.Enumerable ? "items" : "additionalProperties"] = elementSchema;
                                }
                            }

                            return schema;
                        }

                        // The schema of the raw type of an ID, also for its Nullable form. Null for every other type.
                        private static JsonNode? Create(
                            global::System.Type type,
                            JsonNumberHandling handling,
                            bool isProperty
                        )
                        {
                            var underlying = Nullable.GetUnderlyingType(type);
                            return _schemas.TryGetValue(underlying ?? type, out var create)
                                ? create(handling, isProperty, underlying is not null)
                                : null;
                        }
                """
            );

        GeneratedSource.AppendTypeTable(
            source,
            "_schemas",
            "Func<JsonNumberHandling, bool, bool, JsonNode>",
            ids.OrderBy(static i => i.TypeName, StringComparer.Ordinal)
                .Select(static id => (id.TypeName, $"static (handling, isProperty, isNullable) => {GetSchemaCall(id)}"))
        );

        return source
            .Append(
                """
                        // The exporter writes {"type":"integer"}, or a string or an integer with a pattern when the options allow numbers in strings.
                        private static JsonNode IntegerSchema(
                            JsonNumberHandling handling,
                            bool isNullable
                        )
                        {
                            var inString =
                                (handling
                                    & (JsonNumberHandling.AllowReadingFromString
                                        | JsonNumberHandling.WriteAsString)) != 0;
                            var node = new JsonObject();
                            if (!inString && !isNullable)
                            {
                                node["type"] = "integer";
                                return node;
                            }

                            var types = inString
                                ? (isNullable ? new JsonArray("string", "integer", "null") : new JsonArray("string", "integer"))
                                : new JsonArray("integer", "null");
                            node["type"] = types;
                            if (inString)
                            {
                                node["pattern"] = "^-?(?:0|[1-9]\\d*)$";
                            }

                            return node;
                        }

                        private static JsonNode GuidSchema(bool isNullable)
                        {
                            var node = new JsonObject();
                            node["type"] = StringType(isNullable);
                            node["format"] = "uuid";
                            return node;
                        }

                        // The exporter allows null for a string unless a property is declared non-nullable, which a property of an ID type is.
                        private static JsonNode StringSchema(bool isProperty, bool isNullable)
                        {
                            var node = new JsonObject();
                            node["type"] = StringType(isNullable || !isProperty);
                            return node;
                        }

                        // The exporter has no schema for a ULID: a string.
                        private static JsonNode UlidSchema(bool isNullable)
                        {
                            var node = new JsonObject();
                            node["type"] = StringType(isNullable);
                            return node;
                        }

                        private static JsonNode StringType(bool allowNull) =>
                            allowNull
                                ? new JsonArray("string", "null")
                                : JsonValue.Create("string")!;
                    }
                }

                """
            )
            .ToGeneratedString();
    }

    private static string GetSchemaCall(IdSchemaEntry id) =>
        id.IsUlid ? "UlidSchema(isNullable)"
        : id.BackingType == "string" ? "StringSchema(isProperty, isNullable)"
        : id.BackingType == "global::System.Guid" ? "GuidSchema(isNullable)"
        : "IntegerSchema(handling, isNullable)";

    internal readonly record struct IdSchemaEntry(string TypeName, string BackingType, bool IsUlid);
}
