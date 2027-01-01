namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the nested MessagePack formatter of an ID from its model, and the one registration per compilation for the
/// formatters of all IDs. The source generator of MessagePack does not see the formatter or the attribute that another
/// generator emits, so a formatter that has to be known without a lookup through the attribute needs this registration.
/// </summary>
/// <remarks>
/// MessagePack 2 and 3 have <c>IMessagePackFormatter&lt;T&gt;</c> with the writer and reader of the options; the formatter
/// is registered by the <c>Add{Assembly}IdFormatters</c> extension on <c>MessagePackSerializerOptions</c>. MessagePack 4 has
/// <c>IMessagePackFormatter&lt;TWriteBuffer, TReadBuffer, T&gt;</c>, a formatter that is generic over the buffers and a
/// <c>MessagePackFormatterFactory</c> in place of the resolver, which the options do not expose; the registration is a factory
/// for <c>MessagePackFormatterFactory.Combine</c>. The generator of MessagePack 4 would add the constraints of the buffers
/// to a formatter, but it does not see this one, so they are written here.
/// </remarks>
internal static class MessagePackFormatterSourceBuilder
{
    internal const string HintName = "IdMessagePackSerializerOptionsExtensions.g.cs";

    /// <summary>The registration for MessagePack 4.</summary>
    internal const string FactoryHintName = "IdMessagePackFormatterFactories.g.cs";

    private static readonly GeneratedSource.Using[] _usings3 =
    [
        "MessagePack=MessagePack",
        "MessagePack.Formatters=IMessagePackFormatter<",
    ];

    private static readonly GeneratedSource.Using[] _usings4 =
    [
        "MessagePack=MessagePack",
        "SerializerFoundation=IWriteBuffer",
    ];

    private static readonly string _optionsHeader = GeneratedSource.CreateFixedHeader(
        "MessagePack",
        "MessagePack.Formatters",
        "MessagePack.Resolvers"
    );

    private static readonly string _factoryHeader = GeneratedSource.CreateFixedHeader(
        "MessagePack",
        "SerializerFoundation"
    );

    // The writer and reader methods of the primitives. Everything else (Guid, Ulid) has no method of its own and uses the
    // formatter of the raw type from the resolver, so the bytes and the options of the raw value apply by construction.
    private static readonly Dictionary<string, string> Primitives = new(StringComparer.Ordinal)
    {
        ["byte"] = "ReadByte",
        ["sbyte"] = "ReadSByte",
        ["short"] = "ReadInt16",
        ["ushort"] = "ReadUInt16",
        ["int"] = "ReadInt32",
        ["uint"] = "ReadUInt32",
        ["long"] = "ReadInt64",
        ["ulong"] = "ReadUInt64",
    };

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels,
        IncrementalValueProvider<string> assemblyName
    )
    {
        var models = resolvedModels
            .Where(static resolved =>
                resolved.IsValid
                // A formatter attribute the user applied wins; registering ours in the options would override it.
                && !resolved.Declaration.HasMessagePackFormatterAttribute
                && resolved.Integrations.HasFlag(Integrations.MessagePack)
            )
            .Select(
                static (resolved, _) =>
                    (
                        Owner: GeneratedSource.GetOwnerName(resolved.Declaration, Integrations.MessagePack),
                        Id: GeneratedSource.GetTypeName(resolved.Declaration),
                        resolved.MessagePackShape
                    )
            )
            .Collect();

        var registrations = models.Combine(assemblyName).WithTrackingName(TrackingNames.MessagePackFormatters);

        context.RegisterSourceOutput(registrations, static (output, pair) =>
        {
            var (resolved, identifier) = pair;
            // An empty identifier yields AddIdFormatters. Only IDs with MessagePack resolved are in names.
            if (resolved.IsDefaultOrEmpty)
            {
                return;
            }

            // Every ID of the compilation sees the same MessagePack.
            if (resolved[0].MessagePackShape is MessagePackShape.V4 or MessagePackShape.V4AllowsRefStruct)
            {
                output.AddSource(
                    FactoryHintName,
                    BuildFactoryRegistration(
                        resolved.Select(static model => (model.Owner, model.Id)).ToImmutableArray(),
                        identifier,
                        resolved[0].MessagePackShape == MessagePackShape.V4AllowsRefStruct
                    )
                );
                return;
            }

            output.AddSource(
                HintName,
                BuildRegistration(resolved.Select(static model => model.Owner).ToImmutableArray(), identifier)
            );
        });
    }

    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration,
        MessagePackShape shape = MessagePackShape.V3
    ) =>
        shape is MessagePackShape.V4 or MessagePackShape.V4AllowsRefStruct
            ? (_usings4, source => Write4(source, declaration, shape == MessagePackShape.V4AllowsRefStruct))
            : (_usings3, source => Write3(source, declaration));

    private static void Write4(CSharpCodeBuilder source, IdDeclaration declaration, bool allowsRefStruct)
    {
        var name = GeneratedSource.GetReference(declaration);
        var label = declaration.Name.TrimStart('@'); // message text only: no keyword escape
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        // The methods are extensions on the buffers; the call by name needs no extension-method lookup.
        const string write = "global::MessagePack.WriteBufferExtensions.";
        const string read = "global::MessagePack.ReadBufferExtensions.";
        var attribute = declaration.IsForeign
            ? string.Empty
            : $"[MessagePackFormatter(typeof({name}.MessagePackFormatter<,>))]\n";
        _ = source.AppendLines(
            $$"""
            {{attribute}}{{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """
        );

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        if (declaration.DeclaredMembers.AsImmutableArray().Contains("N:MessagePackFormatter"))
        {
            _ = source.AppendLines("}");
            return;
        }

        var create = declaration.HasValidate ? "__FromRaw" : $"new {name}";
        var validated = declaration.HasValidate
            ? $"\n\n{GeneratedSource.ValidatedCreation(declaration, name, "MessagePackSerializationException", string.Empty)}"
            : string.Empty;
        // allows ref struct only where the library has it: the generated formatter has to satisfy the constraint of the interface.
        var refStruct = allowsRefStruct ? ", allows ref struct" : string.Empty;
        string members;
        if (Primitives.TryGetValue(type, out var method))
        {
            members = $$"""
                public void Initialize(MessagePackFormatterResolver resolver) { }

                public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, {{name}} value) =>
                    {{write}}Write{{method.Substring(4)}}(ref buffer, value.Value);

                public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref {{name}} value) =>
                    value = {{create}}({{read}}{{method}}(ref buffer));
                """;
        }
        else
        {
            // Guid, Ulid and string: the formatter of the raw type from the resolver, so its bytes and settings apply by
            // construction (a string formatter with interning, for example). The raw string reads a nil as null and the ID of
            // a non-nullable type refuses it.
            var isString = type == "string";
            var raw = isString ? "string?" : type;
            var result = isString
                ? $"raw ?? throw new MessagePackSerializationException(\"A nil value cannot be converted to a non-nullable {label}.\")"
                : "raw";
            members = $$"""
                private IMessagePackFormatter<TWriteBuffer, TReadBuffer, {{raw}}> _raw = null!;

                public void Initialize(MessagePackFormatterResolver resolver) =>
                    _raw = resolver.GetFormatter<TWriteBuffer, TReadBuffer, {{raw}}>();

                public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, {{name}} value)
                {
                    state.Enter();
                    _raw.Serialize(ref buffer, ref state, value.Value);
                    state.Exit();
                }

                public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref {{name}} value)
                {
                    {{raw}} raw = default;
                    state.Enter();
                    _raw.Deserialize(ref buffer, ref state, ref raw);
                    state.Exit();
                    value = {{create}}({{result}});
                }
                """;
        }

        _ = source.AppendLines(
            $$"""
                /// <summary>Reads and writes <see cref="{{name}}"/> as its raw value, exactly like the backing type.</summary>
                {{GeneratedSource.Marks}}{{accessibility}}sealed class MessagePackFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, {{name}}>
                    where TWriteBuffer : struct, IWriteBuffer{{refStruct}}
                    where TReadBuffer : struct, IReadBuffer{{refStruct}}
                {
                    {{Indent(members + validated, "        ")}}
                }
            }
            """
        );
    }

    private static void Write3(CSharpCodeBuilder source, IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var label = declaration.Name.TrimStart('@'); // message text only: no keyword escape
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string options = "MessagePackSerializerOptions";
        // The holder of a foreign ID has no attribute: the formatter is registered in the options instead.
        var attribute = declaration.IsForeign
            ? string.Empty
            : $"[MessagePackFormatter(typeof({name}.MessagePackFormatter))]\n";
        _ = source.AppendLines(
            $$"""
            {{attribute}}{{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """
        );

        var create = declaration.HasValidate ? "__FromRaw" : $"new {name}";
        var validated = declaration.HasValidate
            ? $"\n\n            {GeneratedSource.ValidatedCreation(declaration, name, "MessagePackSerializationException", "            ")}"
            : string.Empty;
        string write;
        string read;
        if (Primitives.TryGetValue(type, out var method))
        {
            write = "writer.Write(value.Value)";
            read = $"{create}(reader.{method}())";
        }
        else if (type == "string")
        {
            // A nil is not a valid ID. The raw string reads it as null, the ID of a non-nullable type refuses it.
            write = "writer.Write(value.Value)";
            read =
                $"{create}(reader.ReadString() ?? throw new MessagePackSerializationException(\"A nil value cannot be converted to a non-nullable {label}.\"))";
        }
        else
        {
            var raw = $"FormatterResolverExtensions.GetFormatterWithVerify<{type}>(options.Resolver)";
            write = $"{raw}.Serialize(ref writer, value.Value, options)";
            read = $"{create}({raw}.Deserialize(ref reader, options))";
        }

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        if (!declaration.DeclaredMembers.AsImmutableArray().Contains("N:MessagePackFormatter"))
        {
            _ = source.AppendLines(
                $$"""
                    /// <summary>Reads and writes <see cref="{{name}}"/> as its raw value, exactly like the backing type.</summary>
                    {{GeneratedSource.Marks}}{{accessibility}}sealed class MessagePackFormatter : IMessagePackFormatter<{{name}}>
                    {
                        public void Serialize(
                            ref MessagePackWriter writer,
                            {{name}} value,
                            {{options}} options
                        ) => {{write}};

                        public {{name}} Deserialize(ref MessagePackReader reader, {{options}} options) =>
                            {{read}};{{validated}}
                    }
                """
            );
        }

        _ = source.AppendLines("}");
    }

    // Indents every line but the first and the empty ones.
    private static string Indent(string text, string prefix) =>
        text.Replace("\n", $"\n{prefix}").Replace($"\n{prefix}\n", "\n\n");

    internal static string BuildRegistration(ImmutableArray<string> typeNames, string assemblyIdentifier)
    {
        var source = GeneratedSource.NewBuilder(_optionsHeader);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the generated formatters of all IDs of this assembly.</summary>
                    internal static class IdMessagePackSerializerOptionsExtensions
                    {
                        /// <summary>
                        /// Returns new options that know the formatter of every ID and fall back to the resolver of <paramref name="options"/>.
                        /// The options are immutable, so use the return value. Needed when no lookup through the attribute of the ID
                        /// happens, for example with a source-generated or composite resolver without the standard ones.
                        /// </summary>
                        internal static MessagePackSerializerOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdFormatters(
                            this MessagePackSerializerOptions options
                        ) =>
                            options.WithResolver(
                                CompositeResolver.Create(
                                    new IMessagePackFormatter[]
                                    {

                """
            );

        foreach (var typeName in typeNames.OrderBy(static n => n, StringComparer.Ordinal))
        {
            _ = source.Append("                        new ").Append(typeName).Append(".MessagePackFormatter(),\n");
        }

        return source
            .Append(
                """
                                    },
                                    new IFormatterResolver[] { options.Resolver }
                                )
                            );
                    }
                }

                """
            )
            .ToGeneratedString();
    }

    // The pairs of buffers that the serializer of MessagePack 4 falls back to; the dispatch of its own factories lists the same.
    private static readonly string[] FallbackWriteBuffers =
    [
        "CompatibleArrayPoolListWriteBuffer",
        "CompatibleBufferWriterWriteBuffer",
    ];

    private static readonly string[] FallbackReadBuffers =
    [
        "CompatibleReadOnlySpanReadBuffer",
        "CompatibleReadOnlySequenceReadBuffer",
    ];

    /// <summary>
    /// The factory for MessagePack 4. Where the buffers allow ref structs the generic member of the library is overridden and the
    /// Type-based one answers "not mine", as its own generated factories do: a throw would abort the chain of a probe. Elsewhere
    /// the Type-based member dispatches over the fallback pairs of buffers, because the generic one does not exist or cannot be
    /// overridden without the keyword; no reflection is involved on either path.
    /// </summary>
    internal static string BuildFactoryRegistration(
        ImmutableArray<(string Owner, string Id)> ids,
        string assemblyIdentifier,
        bool allowsRefStruct
    )
    {
        var source = GeneratedSource.NewBuilder(_factoryHeader);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>The formatter factory for all IDs of this assembly.</summary>
                    internal static class IdMessagePackFormatterFactories
                    {
                        /// <summary>
                        /// Returns the factory that serves the formatter of every ID. The options of MessagePack 4 cannot be extended,
                        /// so build them with it in front of the default chain:
                        /// <c>new MessagePackSerializerOptions(MessagePackFormatterFactory.Combine(factory, MessagePackFormatterFactory.Default))</c>.
                        /// Needed when no lookup through the attribute of the ID happens, for example with an explicit chain without the default one.
                        /// </summary>
                        internal static MessagePackFormatterFactory Create
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdFormatterFactory() => Factory.Instance;

                        private sealed class Factory : MessagePackFormatterFactory
                        {
                            internal static readonly Factory Instance = new();


                """
            );

        if (allowsRefStruct)
        {
            _ = source.Append(
                "            public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(global::System.Type type)\n"
            );
        }
        else
        {
            _ = source.Append(
                """
                            private static object? Create<TWriteBuffer, TReadBuffer>(global::System.Type type)
                                where TWriteBuffer : struct, IWriteBuffer
                                where TReadBuffer : struct, IReadBuffer

                """
            );
        }

        _ = source.Append("            {\n");
        foreach (var (owner, id) in ids.OrderBy(static n => n.Id, StringComparer.Ordinal))
        {
            _ = source
                .Append("                if (type == typeof(")
                .Append(id)
                .Append("))\n                {\n                    return new ")
                .Append(owner)
                .Append(".MessagePackFormatter<TWriteBuffer, TReadBuffer>();\n                }\n\n");
        }

        _ = source.Append("                return null;\n            }\n\n");
        _ = source.Append(
            "            public override object? CreateFormatter(global::System.Type writeBufferType, global::System.Type readBufferType, global::System.Type valueType)"
        );
        if (allowsRefStruct)
        {
            _ = source.Append(" => null;\n");
        }
        else
        {
            _ = source.Append("\n            {\n");
            foreach (var write in FallbackWriteBuffers)
            {
                _ = source
                    .Append("                if (writeBufferType == typeof(")
                    .Append(write)
                    .Append("))\n                {\n");
                foreach (var read in FallbackReadBuffers)
                {
                    _ = source
                        .Append("                    if (readBufferType == typeof(")
                        .Append(read)
                        .Append("))\n                    {\n                        return Create<")
                        .Append(write)
                        .Append(", ")
                        .Append(read)
                        .Append(">(valueType);\n                    }\n");
                }

                _ = source.Append("                }\n\n");
            }

            _ = source.Append("                return null;\n            }\n");
        }

        return source.Append("        }\n    }\n}\n").ToGeneratedString();
    }
}
