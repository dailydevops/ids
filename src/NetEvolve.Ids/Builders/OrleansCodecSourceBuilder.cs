namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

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

    private static readonly GeneratedSource.Using[] _usings =
    [
        "System.Buffers=IBufferWriter",
        "Orleans.Serialization.Buffers=Writer<,Reader<",
        "Orleans.Serialization.Cloning=IDeepCopier,CopyContext",
        "Orleans.Serialization.Codecs=IFieldCodec",
        "Orleans.Serialization.WireProtocol=Field field",
    ];

    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration
    ) => (_usings, source => Write(source, declaration));

    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        var declared = declaration.DeclaredMembers.AsImmutableArray();

        _ = source.AppendLines(
            $$"""
            {{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """
        );

        // A nested type of the same name declared by the user wins; the registration then refers to it.
        var writesCodec = !declared.Contains("N:OrleansCodec");
        if (writesCodec)
        {
            _ = source.AppendLines(
                $$"""
                    /// <summary>Writes and reads <see cref="{{name}}"/> with the codec of its raw value, so the bytes equal those of the raw value.</summary>
                    {{GeneratedSource.Marks}}{{accessibility}}sealed class OrleansCodec : IFieldCodec<{{name}}>
                    {
                        private readonly IFieldCodec<{{type}}> _raw;

                        public OrleansCodec(IFieldCodec<{{type}}> raw) => _raw = raw;

                        public void WriteField<TBufferWriter>(
                            ref Writer<TBufferWriter> writer,
                            uint fieldIdDelta,
                            global::System.Type? expectedType,
                            {{name}} value
                        )
                            where TBufferWriter : IBufferWriter<byte> =>
                            _raw.WriteField(ref writer, fieldIdDelta, expectedType == typeof({{name}}) ? typeof({{type}}) : expectedType, value.Value);

                        public {{name}} ReadValue<TInput>(ref Reader<TInput> reader, Field field) =>
                            new {{name}}(_raw.ReadValue(ref reader, field));
                    }
                """
            );
        }

        if (!declared.Contains("N:OrleansCopier"))
        {
            if (writesCodec)
            {
                _ = source.AppendLine();
            }

            _ = source.AppendLines(
                $$"""
                    /// <summary>An ID is immutable, so the copy is the value itself.</summary>
                    {{GeneratedSource.Marks}}{{accessibility}}sealed class OrleansCopier : IDeepCopier<{{name}}>
                    {
                        public {{name}} DeepCopy({{name}} input, CopyContext context) => input;
                    }
                """
            );
        }

        _ = source.AppendLines("}");
    }

    private static readonly string _manifestHeader = GeneratedSource.CreateFixedHeader(
        "Orleans.Serialization.Configuration"
    );

    internal static string BuildManifest(ImmutableArray<string> typeNames)
    {
        var source = GeneratedSource.NewBuilder(_manifestHeader);
        _ = source.Append(
            """
            [assembly: TypeManifestProvider(typeof(global::NetEvolve.Ids.IdOrleansTypeManifestProvider))]

            namespace NetEvolve.Ids
            {
                /// <summary>Registers the generated codecs and copiers of all IDs of this assembly with the Orleans serializer.</summary>
                internal sealed class IdOrleansTypeManifestProvider : TypeManifestProviderBase
                {
                    protected override void ConfigureInner(TypeManifestOptions typeManifest)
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
            .ToGeneratedString();
    }
}
