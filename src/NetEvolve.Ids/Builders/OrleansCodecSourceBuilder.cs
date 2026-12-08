namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the nested Orleans field codec and deep copier of an ID from its model, and the one type manifest provider per
/// compilation that registers them. The source generator of Orleans does not see the codec or the attribute that another
/// generator emits, so the registration is an assembly-level <c>TypeManifestProvider</c> written by this generator, the same
/// mechanism the generator of Orleans uses for its own types. Orleans picks it up with the assembly, in a host and in a plain
/// <c>AddSerializer</c> call.
/// </summary>
internal static class OrleansCodecSourceBuilder
{
    internal const string HintName = "IdOrleansTypeManifest.g.cs";

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var typeNames = resolvedModels
            .Where(static resolved =>
                resolved.IsValid
                // The codec of the Orleans generator for the type wins; registering ours would be a second one.
                && !resolved.Declaration.HasOrleansSerializerAttribute
                && resolved.Integrations.HasFlag(Integrations.Orleans)
            )
            .Select(static (resolved, _) => GeneratedSource.GetOwnerName(resolved.Declaration, Integrations.Orleans))
            .Collect()
            .WithTrackingName(TrackingNames.OrleansTypeManifest);

        context.RegisterSourceOutput(typeNames, static (output, names) =>
        {
            // Only IDs with Orleans resolved are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, BuildManifest(names));
        });
    }

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string orleans = "global::Orleans.Serialization";
        // The codec of string takes a non-nullable string; it writes a null as a null reference, as before.
        var writeValue = GeneratedSource.GetWriteValue(declaration, "value", "null!");
        var declared = declaration.DeclaredMembers.AsImmutableArray();

        // A nested type of the same name declared by the user wins; the registration then refers to it.
        var codec = declared.Contains("N:OrleansCodec")
            ? string.Empty
            : $$"""
                    /// <summary>Writes and reads <see cref="{{name}}"/> with the codec of its raw value, so the bytes equal those of the raw value.</summary>
                    {{accessibility}}sealed class OrleansCodec({{orleans}}.Codecs.IFieldCodec<{{type}}> raw) : {{orleans}}.Codecs.IFieldCodec<{{name}}>
                    {
                        public void WriteField<TBufferWriter>(
                            ref {{orleans}}.Buffers.Writer<TBufferWriter> writer,
                            uint fieldIdDelta,
                            global::System.Type? expectedType,
                            {{name}} value
                        )
                            where TBufferWriter : global::System.Buffers.IBufferWriter<byte> =>
                            raw.WriteField(ref writer, fieldIdDelta, expectedType == typeof({{name}}) ? typeof({{type}}) : expectedType, {{writeValue}});

                        public {{name}} ReadValue<TInput>(ref {{orleans}}.Buffers.Reader<TInput> reader, {{orleans}}.WireProtocol.Field field) =>
                            new {{name}}(raw.ReadValue(ref reader, field));
                    }
                """;

        var copier = declared.Contains("N:OrleansCopier")
            ? string.Empty
            : $$"""
                    /// <summary>An ID is immutable, so the copy is the value itself.</summary>
                    {{accessibility}}sealed class OrleansCopier : {{orleans}}.Cloning.IDeepCopier<{{name}}>
                    {
                        public {{name}} DeepCopy({{name}} input, {{orleans}}.Cloning.CopyContext context) => input;
                    }
                """;

        var header = $$"""
            {{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """;
        var members = string.Join("\n\n", new[] { codec, copier }.Where(static m => m.Length > 0));
        return members.Length == 0 ? header + "\n}" : header + "\n" + members + "\n}";
    }

    internal static string BuildManifest(ImmutableArray<string> typeNames)
    {
        var source = new StringBuilder(GeneratedSource.Header);
        _ = source.Append(
            """
            [assembly: global::Orleans.Serialization.Configuration.TypeManifestProvider(typeof(global::NetEvolve.Ids.IdOrleansTypeManifestProvider))]

            namespace NetEvolve.Ids
            {
                /// <summary>Registers the generated codecs and copiers of all IDs of this assembly with the Orleans serializer.</summary>
                internal sealed class IdOrleansTypeManifestProvider : global::Orleans.Serialization.Configuration.TypeManifestProviderBase
                {
                    protected override void ConfigureInner(global::Orleans.Serialization.Configuration.TypeManifestOptions typeManifest)
                    {

            """
        );

        foreach (var typeName in typeNames.OrderBy(static n => n, StringComparer.Ordinal))
        {
            _ = source
                .Append("            typeManifest.Serializers.Add(typeof(")
                .Append(typeName)
                .Append(".OrleansCodec));\n")
                .Append("            typeManifest.Copiers.Add(typeof(")
                .Append(typeName)
                .Append(".OrleansCopier));\n");
        }

        return source
            .Append(
                """
                        }
                    }
                }

                """
            )
            .ToString();
    }
}
