namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the nested MongoDB <c>SerializerBase&lt;T&gt;</c> and, for Guid and Ulid IDs, the nested <c>IIdGenerator</c> of an ID
/// from its model, and the one <c>Add{Assembly}IdBsonSerializers</c> method per compilation that registers them for all IDs.
/// </summary>
internal static class MongoDbSerializerSourceBuilder
{
    internal const string HintName = "IdMongoDbSerializerRegistration.g.cs";

    private const string Bson = "global::MongoDB.Bson";
    private const string Serialization = "global::MongoDB.Bson.Serialization";

    /// <summary>Whether the ID gets a generator for an unset <c>_id</c>: only the types that can create a value.</summary>
    internal static bool HasIdGenerator(IdDeclaration declaration) =>
        declaration.BackingIsUlid || declaration.BackingType == "global::System.Guid";

    /// <summary>
    /// Whether the serializer of the ID is registered: not when the user applied <c>[BsonSerializer]</c>, which the driver resolves
    /// itself and a registration would override.
    /// </summary>
    internal static bool RegistersSerializer(IdDeclaration declaration) => !declaration.HasBsonSerializerAttribute;

    // A nested type of the same name declared by the user wins; the registration then refers to it.
    internal static bool GeneratesSerializer(IdDeclaration declaration) =>
        RegistersSerializer(declaration) && !Declares(declaration, "MongoDbSerializer");

    internal static bool GeneratesIdGenerator(IdDeclaration declaration) =>
        HasIdGenerator(declaration) && !Declares(declaration, "MongoDbIdGenerator");

    /// <summary>Whether there is anything to emit for the ID.</summary>
    internal static bool Generates(IdDeclaration declaration) =>
        GeneratesSerializer(declaration) || GeneratesIdGenerator(declaration);

    private static bool Declares(IdDeclaration declaration, string name) =>
        declaration.DeclaredMembers.AsImmutableArray().Contains("N:" + name);

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = declaration.Name;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        var source = new StringBuilder();
        _ = source.Append(accessibility).Append("readonly partial struct ").Append(name).Append("\n{\n");

        if (GeneratesSerializer(declaration))
        {
            _ = source.Append(
                declaration.BackingIsUlid
                    ? BuildUlidSerializer(name, accessibility)
                    : BuildSerializer(declaration, accessibility)
            );
        }

        if (GeneratesIdGenerator(declaration))
        {
            if (GeneratesSerializer(declaration))
            {
                _ = source.Append('\n');
            }

            _ = source.Append(BuildIdGenerator(name, accessibility));
        }

        return source.Append('}').ToString();
    }

    // Everything but the Ulid is stored as the driver stores the raw value, so the stored BSON is the one of the raw value, and
    // the application configures it (GuidRepresentation, for example) once for the raw type.
    private static string BuildSerializer(IdDeclaration declaration, string accessibility)
    {
        var name = declaration.Name;
        var raw = declaration.BackingType;
        return $$"""
                /// <summary>
                /// Reads and writes <see cref="{{name}}"/> for the MongoDB driver by delegating to the serializer that is registered for its raw
                /// value, so the stored BSON equals the BSON of the raw value.
                /// </summary>
                {{accessibility}}sealed class MongoDbSerializer : {{Serialization}}.Serializers.SerializerBase<{{name}}>
                {
                    // Resolved on first use: a serializer the application registers for the raw type after the registration of the IDs counts.
                    private {{Serialization}}.IBsonSerializer<{{raw}}>? _raw;

                    private {{Serialization}}.IBsonSerializer<{{raw}}> Raw =>
                        _raw ??= {{Serialization}}.BsonSerializer.LookupSerializer<{{raw}}>();

                    public override void Serialize(
                        {{Serialization}}.BsonSerializationContext context,
                        {{Serialization}}.BsonSerializationArgs args,
                        {{name}} value
                    ) => Raw.Serialize(context, args, value.Value);

                    public override {{name}} Deserialize(
                        {{Serialization}}.BsonDeserializationContext context,
                        {{Serialization}}.BsonDeserializationArgs args
                    ) => new {{name}}(Raw.Deserialize(context, args));
                }

            """;
    }

    // The driver knows no Ulid. It is stored as the 16 bytes, big-endian and starting with the timestamp, as in the Entity Framework Core
    // converter and the Dapper type handler.
    private static string BuildUlidSerializer(string name, string accessibility) => $$"""
            /// <summary>
            /// Reads and writes <see cref="{{name}}"/> for the MongoDB driver as binary data of its 16 bytes, big-endian and starting
            /// with the timestamp, as the Entity Framework Core converter does.
            /// </summary>
            {{accessibility}}sealed class MongoDbSerializer : {{Serialization}}.Serializers.SerializerBase<{{name}}>
            {
                public override void Serialize(
                    {{Serialization}}.BsonSerializationContext context,
                    {{Serialization}}.BsonSerializationArgs args,
                    {{name}} value
                ) =>
                    context.Writer.WriteBinaryData(
                        new {{Bson}}.BsonBinaryData(value.Value.ToByteArray(), {{Bson}}.BsonBinarySubType.Binary)
                    );

                public override {{name}} Deserialize(
                    {{Serialization}}.BsonDeserializationContext context,
                    {{Serialization}}.BsonDeserializationArgs args
                ) => new {{name}}(global::ByteAether.Ulid.Ulid.New(context.Reader.ReadBinaryData().Bytes));
            }

        """;

    private static string BuildIdGenerator(string name, string accessibility) => $$"""
            /// <summary>
            /// Creates the value of an unset <see cref="{{name}}"/> that is the <c>_id</c> of a document, with <see cref="{{name}}.New()"/>, when
            /// the document is inserted.
            /// </summary>
            {{accessibility}}sealed class MongoDbIdGenerator : {{Serialization}}.IIdGenerator
            {
                public object GenerateId(object container, object document) => {{name}}.New();

                public bool IsEmpty(object? id) => id is null || (({{name}})id).IsEmpty;
            }

        """;

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var entries = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.MongoDb))
            .Select(
                static (resolved, _) =>
                    (
                        TypeName: GeneratedSource.GetTypeName(resolved.Declaration),
                        Serializer: RegistersSerializer(resolved.Declaration),
                        IdGenerator: HasIdGenerator(resolved.Declaration)
                    )
            )
            .Where(static entry => entry.Serializer || entry.IdGenerator)
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var registrations = entries.Combine(assemblyName).WithTrackingName(TrackingNames.MongoDbSerializers);

        context.RegisterSourceOutput(registrations, static (output, pair) =>
        {
            var (names, identifier) = pair;
            // An empty identifier yields AddIdBsonSerializers. Only IDs with something to register are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, BuildRegistration(names, identifier));
        });
    }

    internal static string BuildRegistration(
        ImmutableArray<(string TypeName, bool Serializer, bool IdGenerator)> entries,
        string assemblyIdentifier
    )
    {
        var source = new StringBuilder(GeneratedSource.Header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the generated MongoDB serializers and ID generators of all IDs of this assembly.</summary>
                    internal static class IdMongoDbSerializerRegistration
                    {
                        /// <summary>
                        /// Registers the serializer of every ID with the BSON serializer registry and the generator of every Guid and Ulid ID
                        /// for the documents whose <c>_id</c> is such an ID. Call it once at startup, before the first use of a collection:
                        /// the driver keeps both process-wide, and a class map that exists already does not see a generator registered later.
                        /// It resolves no serializer, so the application can still register one for the raw type, a <c>GuidSerializer</c> with
                        /// its <c>GuidRepresentation</c>, for example.
                        /// </summary>
                        internal static void Add
                """
            )
            .Append(assemblyIdentifier)
            .Append("IdBsonSerializers()\n        {\n");

        foreach (var entry in entries.OrderBy(static e => e.TypeName, StringComparer.Ordinal))
        {
            if (entry.Serializer)
            {
                _ = source
                    .Append("            _ = ")
                    .Append(Serialization)
                    .Append(".BsonSerializer.TryRegisterSerializer(new ")
                    .Append(entry.TypeName)
                    .Append(".MongoDbSerializer());\n");
            }

            if (entry.IdGenerator)
            {
                _ = source
                    .Append("            AddIdGenerator(typeof(")
                    .Append(entry.TypeName)
                    .Append("), new ")
                    .Append(entry.TypeName)
                    .Append(".MongoDbIdGenerator());\n");
            }
        }

        return source
            .Append(
                """
                        }

                        // The registry keeps one generator per type and replaces it silently. A generator the application registered
                        // before stays; one it registers afterwards, or sets on the class map or with [BsonId], replaces this one.
                        private static void AddIdGenerator(global::System.Type type, global::MongoDB.Bson.Serialization.IIdGenerator generator)
                        {
                            if (global::MongoDB.Bson.Serialization.BsonSerializer.LookupIdGenerator(type) is null)
                            {
                                global::MongoDB.Bson.Serialization.BsonSerializer.RegisterIdGenerator(type, generator);
                            }
                        }
                    }
                }

                """
            )
            .ToString();
    }
}
