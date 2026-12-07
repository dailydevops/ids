namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the nested MessagePack <c>IMessagePackFormatter&lt;T&gt;</c> of an ID from its model, and the one
/// <c>Add{Assembly}IdFormatters</c> extension per compilation that registers the formatters of all IDs on
/// <c>MessagePackSerializerOptions</c>. The source generator of MessagePack does not see the formatter or the attribute that
/// another generator emits, so a formatter that has to be known without a lookup through the attribute needs this registration.
/// </summary>
internal static class MessagePackFormatterSourceBuilder
{
    internal const string HintName = "IdMessagePackSerializerOptionsExtensions.g.cs";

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
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var typeNames = resolvedModels
            .Where(static resolved =>
                resolved.IsValid
                // A formatter attribute the user applied wins; registering ours in the options would override it.
                && !resolved.Declaration.HasMessagePackFormatterAttribute
                && resolved.Integrations.HasFlag(Integrations.MessagePack)
            )
            .Select(
                static (resolved, _) => GeneratedSource.GetOwnerName(resolved.Declaration, Integrations.MessagePack)
            )
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var registrations = typeNames.Combine(assemblyName).WithTrackingName(TrackingNames.MessagePackFormatters);

        context.RegisterSourceOutput(registrations, static (output, pair) =>
        {
            var (names, identifier) = pair;
            // An empty identifier yields AddIdFormatters. Only IDs with MessagePack resolved are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, BuildRegistration(names, identifier));
        });
    }

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var label = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string pack = "global::MessagePack";
        const string options = pack + ".MessagePackSerializerOptions";
        // The holder of a foreign ID has no attribute: the formatter is registered in the options instead.
        var attribute = declaration.IsForeign
            ? string.Empty
            : $"[{pack}.MessagePackFormatter(typeof({name}.MessagePackFormatter))]\n";
        var header = $$"""
            {{attribute}}{{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """;

        string write;
        string read;
        if (Primitives.TryGetValue(type, out var method))
        {
            write = "writer.Write(value.Value)";
            read = $"new {name}(reader.{method}())";
        }
        else if (type == "string")
        {
            // A nil is not a valid ID. The raw string reads it as null, the ID of a non-nullable type refuses it.
            write = "writer.Write(value.Value)";
            read =
                $"new {name}(reader.ReadString() ?? throw new {pack}.MessagePackSerializationException(\"A nil value cannot be converted to a non-nullable {label}.\"))";
        }
        else
        {
            var raw = $"{pack}.FormatterResolverExtensions.GetFormatterWithVerify<{type}>(options.Resolver)";
            write = $"{raw}.Serialize(ref writer, value.Value, options)";
            read = $"new {name}({raw}.Deserialize(ref reader, options))";
        }

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        var formatter = declaration.DeclaredMembers.AsImmutableArray().Contains("N:MessagePackFormatter")
            ? string.Empty
            : $$"""
                    /// <summary>Reads and writes <see cref="{{name}}"/> as its raw value, exactly like the backing type.</summary>
                    {{accessibility}}sealed class MessagePackFormatter : {{pack}}.Formatters.IMessagePackFormatter<{{name}}>
                    {
                        public void Serialize(
                            ref {{pack}}.MessagePackWriter writer,
                            {{name}} value,
                            {{options}} options
                        ) => {{write}};

                        public {{name}} Deserialize(ref {{pack}}.MessagePackReader reader, {{options}} options) =>
                            {{read}};
                    }
                """;

        return formatter.Length == 0 ? header + "\n}" : header + "\n" + formatter + "\n}";
    }

    internal static string BuildRegistration(ImmutableArray<string> typeNames, string assemblyIdentifier)
    {
        var source = new StringBuilder(GeneratedSource.Header);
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
                        internal static global::MessagePack.MessagePackSerializerOptions Add
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                IdFormatters(
                            this global::MessagePack.MessagePackSerializerOptions options
                        ) =>
                            options.WithResolver(
                                global::MessagePack.Resolvers.CompositeResolver.Create(
                                    new global::MessagePack.Formatters.IMessagePackFormatter[]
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
                                    new global::MessagePack.IFormatterResolver[] { options.Resolver }
                                )
                            );
                    }
                }

                """
            )
            .ToString();
    }
}
