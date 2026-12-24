namespace NetEvolve.Ids.Tests.Unit.Generator;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>Compiles the generated code of every integration with C# 11, the oldest version the README names.</summary>
public class IntegrationLanguageVersionTests
{
    private static readonly string[] _backingTypes =
    [
        "byte",
        "sbyte",
        "short",
        "ushort",
        "int",
        "uint",
        "long",
        "ulong",
        "string",
        "System.Guid",
        "ByteAether.Ulid.Ulid",
    ];

    private static readonly string[] _integrations =
    [
        "EntityFramework",
        "SystemTextJson",
        "TypeConverter",
        "OpenApi",
        "NSwag",
        "Swashbuckle",
        "Dapper",
        "MessagePack",
        "Orleans",
        "NewtonsoftJson",
        "Serilog",
    ];

    // Orleans is not referenced by this project: the members the generated codec, copier and manifest use.
    private const string Orleans = """
        namespace Orleans.Serialization.WireProtocol { public struct Field { } }
        namespace Orleans.Serialization.Buffers
        {
            public ref struct Writer<TBufferWriter> where TBufferWriter : System.Buffers.IBufferWriter<byte> { }
            public ref struct Reader<TInput> { }
        }
        namespace Orleans.Serialization.Codecs
        {
            using Orleans.Serialization.Buffers;
            using Orleans.Serialization.WireProtocol;

            public interface IFieldCodec<T>
            {
                void WriteField<TBufferWriter>(ref Writer<TBufferWriter> writer, uint fieldIdDelta, System.Type? expectedType, T value)
                    where TBufferWriter : System.Buffers.IBufferWriter<byte>;
                T ReadValue<TInput>(ref Reader<TInput> reader, Field field);
            }
        }
        namespace Orleans.Serialization.Cloning
        {
            public sealed class CopyContext { }
            public interface IDeepCopier<T> { T DeepCopy(T input, CopyContext context); }
        }
        namespace Orleans.Serialization.Configuration
        {
            public sealed class TypeManifestOptions
            {
                public System.Collections.Generic.HashSet<System.Type> Serializers { get; } = new();
                public System.Collections.Generic.HashSet<System.Type> Copiers { get; } = new();
            }

            public abstract class TypeManifestProviderBase
            {
                protected abstract void ConfigureInner(TypeManifestOptions typeManifest);
            }

            [System.AttributeUsage(System.AttributeTargets.Assembly)]
            public sealed class TypeManifestProviderAttribute : System.Attribute
            {
                public TypeManifestProviderAttribute(System.Type type) { }
            }
        }
        """;

    // For net10.0, where this project does not reference Swashbuckle. Microsoft.OpenApi is the real one.
    private const string Swashbuckle = """
        namespace Swashbuckle.AspNetCore.SwaggerGen
        {
            public class SwaggerGenOptions { }
            public class ParameterFilterContext
            {
                public Microsoft.AspNetCore.Mvc.ApiExplorer.ApiParameterDescription ApiParameterDescription => null!;
            }
            public interface IParameterFilter
            {
                void Apply(Microsoft.OpenApi.IOpenApiParameter parameter, ParameterFilterContext context);
            }
        }
        namespace Microsoft.Extensions.DependencyInjection
        {
            using Swashbuckle.AspNetCore.SwaggerGen;

            public static class SwaggerGenOptionsExtensions
            {
                public static void MapType<T>(this SwaggerGenOptions options, System.Func<Microsoft.OpenApi.IOpenApiSchema> schemaFactory) { }
                public static void AddParameterFilterInstance(this SwaggerGenOptions options, IParameterFilter filter) { }
            }
        }
        """;

    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task EveryIntegration_WithCSharp11_Compiles(int messagePack, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ids = string.Join('\n', _backingTypes.Select(Declare));

        var (errors, generated) = Compile(
            // TypeConverter and Newtonsoft.Json are opt-in.
            "using NetEvolve.Ids;\n[assembly: IdSupportTypeConverter]\n[assembly: IdSupportNewtonsoftJson]\nnamespace Shop {\n"
                + ids
                + "\npublic partial class Outer { [Id<int>] public readonly partial struct NestedId { } } }",
            References(messagePack, cancellationToken),
            cancellationToken
        );

        _ = await Assert.That(errors).IsEmpty();
        // Guards against a compile that passes because an integration was not detected.
        foreach (
            var expected in (string[])
                [
                    "class EfCoreValueConverter",
                    "class SystemTextJsonConverter",
                    "class TypeConverter",
                    "class DapperTypeHandler",
                    "class MessagePackFormatter",
                    "class OrleansCodec",
                    "class NewtonsoftJsonConverter",
                    "class IdSchemaTransformer",
                    "class IdNSwagSchemaExtensions",
                    "class IdSwashbuckleSchemaExtensions",
                    "class IdSerilogDestructuringRegistration",
                ]
        )
        {
            _ = await Assert.That(generated).Contains(expected);
        }
    }

    [Test]
    [Arguments(3)]
    [Arguments(4)]
    public async Task EveryIntegrationOfForeignIds_WithCSharp11_Compiles(
        int messagePack,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            "#nullable enable\nusing NetEvolve.Ids;\nnamespace Domain {\n"
                + string.Join('\n', _backingTypes.Select(Declare))
                + "\n}",
            MessagePackReferences.Ulid(),
            cancellationToken
        );
        var attributes =
            from integration in _integrations
            from index in Enumerable.Range(0, _backingTypes.Length)
            select $"[assembly: IdSupport{integration}<Domain.Id{index}>]";

        var (errors, _) = Compile(
            "using NetEvolve.Ids;\n" + string.Join('\n', attributes),
            [MetadataReference.CreateFromImage(domain), .. References(messagePack, cancellationToken)],
            cancellationToken
        );

        _ = await Assert.That(errors).IsEmpty();
    }

    // An ID with both hooks and a pre-set instance.
    private static string Declare(string backing, int index)
    {
        var value = backing switch
        {
            "string" => "\"a\"",
            "System.Guid" => "\"01234567-89ab-cdef-8123-456789abcdef\"",
            "ByteAether.Ulid.Ulid" => "\"01ARZ3NDEKTSV4RRFFQ69G5FAV\"",
            _ => "1",
        };

        return $$"""
            [Id<{{backing}}>]
            [IdInstance("First", {{value}})]
            public readonly partial struct Id{{index}}
            {
                private static {{backing}} NormalizeInput({{backing}} value) => value;
                private static string? Validate({{backing}} value) => null;
            }
            """;
    }

    // Everything the test host loads, plus stand-ins for the libraries the target framework does not reference.
    private static MetadataReference[] References(int messagePack, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var platform = paths
            .Where(path =>
                messagePack == 4 || !Path.GetFileName(path).StartsWith("MessagePack", StringComparison.Ordinal)
            )
            .Select(GeneratorHarness.CreateFileReference)
            .ToList();
        if (messagePack == 3)
        {
            platform.AddRange(MessagePackReferences.RealV3().Where(r => !platform.Contains(r)));
        }

        bool Has(string name) => paths.Any(path => Path.GetFileName(path) == name + ".dll");

        platform.Add(StandIn("Orleans.Serialization", Orleans, platform, cancellationToken));
        if (!Has("Dapper"))
        {
            platform.Add(StandIn("Dapper", DapperReferences.Current, platform, cancellationToken));
        }

        if (!Has("Swashbuckle.AspNetCore.SwaggerGen"))
        {
            platform.Add(StandIn("Swashbuckle.AspNetCore.SwaggerGen", Swashbuckle, platform, cancellationToken));
        }

        return [.. platform];
    }

    // Fails on errors of the stand-in itself: they would show up as errors of the generated code.
    private static CompilationReference StandIn(
        string assemblyName,
        string source,
        IEnumerable<MetadataReference> references,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(assemblyName, source, references, cancellationToken);
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream, cancellationToken: cancellationToken);
        return result.Success
            ? compilation.ToMetadataReference()
            : throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
    }

    private static (string[] Errors, string Generated) Compile(
        string source,
        MetadataReference[] references,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The symbols of the test host's framework, so the members behind #if are compiled too.
        var options = new CSharpParseOptions(
            LanguageVersion.CSharp11,
            preprocessorSymbols: ["NET", "NET8_0_OR_GREATER", "NET9_0_OR_GREATER", "NET10_0_OR_GREATER"]
        );
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [TestSyntaxTree.ParseText(source, options, cancellationToken)],
            references,
            GeneratorHarness.CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, options);

        return (
            [
                .. updated
                    .GetDiagnostics(cancellationToken)
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Select(d => d.ToString()),
            ],
            string.Join('\n', updated.SyntaxTrees.Skip(1))
        );
    }
}
