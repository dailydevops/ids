namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class SystemTextJsonSchemaTests
{
    private const string HintName = "IdJsonSchemaExporterOptionsExtensions.g.cs";

    private static readonly string[] _backings =
    [
        "sbyte",
        "byte",
        "short",
        "ushort",
        "int",
        "uint",
        "long",
        "ulong",
        "System.Guid",
        "string",
    ];

    private static readonly Lazy<Assembly> _assembly = new(CompileProbe);

    public static IEnumerable<Func<(int, JsonNumberHandling)>> Cases() =>
        from index in Enumerable.Range(0, _backings.Length)
        from handling in new[]
        {
            JsonNumberHandling.Strict,
            JsonNumberHandling.AllowReadingFromString,
            JsonNumberHandling.WriteAsString,
            JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString,
        }
        select (Func<(int, JsonNumberHandling)>)(() => (index, handling));

    // Property, nullable property, collection, array and dictionary value, each against the raw type under the same options.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Schema_OfIdsInAType_EqualsTheSchemaOfTheRawType(int index, JsonNumberHandling handling)
    {
        var withIds = Schema("Shop.Holder" + index, handling);
        var raw = Schema("Shop.RawHolder" + index, handling, ids: false);

        _ = await Assert.That(withIds).IsEqualTo(raw);
        // The raw type has a real schema: the premise of the comparison.
        _ = await Assert.That(raw).DoesNotContain(":true");
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Schema_OfIdAsRootType_EqualsTheSchemaOfTheRawType(int index, JsonNumberHandling handling)
    {
        var withIds = Schema("Shop.Id" + index, handling);
        var raw = Schema(_backings[index], handling, ids: false);

        _ = await Assert.That(withIds).IsEqualTo(raw);
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Schema_OfNullableIdAsRootType_EqualsTheSchemaOfTheRawType(int index, JsonNumberHandling handling)
    {
        // A string is a reference type: it has no Nullable form.
        if (_backings[index] == "string")
        {
            return;
        }

        var id = _assembly.Value.GetType("Shop.Id" + index, throwOnError: true)!;
        var raw = RawType(_backings[index]);

        var withIds = Probe("Schema", typeof(Nullable<>).MakeGenericType(id), handling, true);
        var expected = Probe("Schema", typeof(Nullable<>).MakeGenericType(raw), handling, false);

        _ = await Assert.That(withIds).IsEqualTo(expected);
    }

    [Test]
    public async Task Schema_OfNullableIntId_IsTheNullableRawSchema()
    {
        var schema = Schema("Shop.Holder4", JsonNumberHandling.Strict);

        _ = await Assert.That(schema).Contains("\"Maybe\":{\"type\":[\"integer\",\"null\"]}");
    }

    [Test]
    public async Task Schema_OfUlidId_IsAStringSchema()
    {
        var schema = Schema("Shop.UlidHolder", JsonNumberHandling.Strict);
        var root = Schema("Shop.UlidId", JsonNumberHandling.Strict);
        var nullableRoot = Probe(
            "Schema",
            typeof(Nullable<>).MakeGenericType(_assembly.Value.GetType("Shop.UlidId", throwOnError: true)!),
            JsonNumberHandling.Strict,
            true
        );

        _ = await Assert
            .That(schema)
            .IsEqualTo(
                "{\"type\":[\"object\",\"null\"],\"properties\":{\"Id\":{\"type\":\"string\"},\"Maybe\":{\"type\":[\"string\",\"null\"]},"
                    + "\"List\":{\"type\":\"array\",\"items\":{\"type\":\"string\"}}},\"required\":[\"Id\",\"Maybe\",\"List\"]}"
            );
        _ = await Assert.That(root).IsEqualTo("{\"type\":\"string\"}");
        _ = await Assert.That(nullableRoot).IsEqualTo("{\"type\":[\"string\",\"null\"]}");
    }

    [Test]
    public async Task Schema_OfSeveralIdTypesInOneType_EqualsTheRawSchema()
    {
        var withIds = Schema("Shop.Mixed", JsonNumberHandling.AllowReadingFromString);
        var raw = Schema("Shop.RawMixed", JsonNumberHandling.AllowReadingFromString, ids: false);

        _ = await Assert.That(withIds).IsEqualTo(raw);
        _ = await Assert.That(withIds).Contains("\"format\":\"uuid\"").And.Contains("\"pattern\"");
    }

    [Test]
    public async Task Schema_WithUserTransform_KeepsTheUserTransformAndTheOptions()
    {
        // The user transform sees the schema the ID got, and TreatNullObliviousAsNonNullable survives the helper.
        var result = (string)
            _assembly
                .Value.GetType("Shop.Probe", throwOnError: true)!
                .GetMethod("WithUserTransform")!
                .Invoke(null, [_assembly.Value.GetType("Shop.Mixed", throwOnError: true)])!;

        _ = await Assert
            .That(result)
            .IsEqualTo(
                "{\"type\":\"object\",\"properties\":{\"Number\":{\"type\":\"integer\",\"x-seen\":\"IntId\"},"
                    + "\"Key\":{\"type\":\"string\",\"format\":\"uuid\",\"x-seen\":\"GuidId\"},"
                    + "\"Name\":{\"type\":\"string\",\"x-seen\":\"TextId\"}},\"required\":[\"Number\",\"Key\",\"Name\"]}"
            );
    }

    [Test]
    public async Task Helper_NullOptions_Throws()
    {
        var exception = await Assert
            .That(() =>
                _assembly.Value.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Null")!.Invoke(null, null)
            )
            .Throws<TargetInvocationException>();

        _ = await Assert.That(exception!.InnerException).IsTypeOf<ArgumentNullException>();
    }

    [Test]
    public async Task Snapshot_ReachableIds(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sources = Generate(
            """
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                [Id<System.Guid>] internal partial struct CustomerId;
                [Id<string>] internal partial struct CodeId;
                [Id<ByteAether.Ulid.Ulid>] internal partial struct EventId;
                public partial class Outer { [Id<long>] internal partial struct LineId; }
            }
            [Id<byte>] partial struct GlobalId;
            """,
            AllReferences(),
            cancellationToken
        );

        var generated = sources.Single(s => s.HintName == HintName);
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    [Test]
    public async Task Helper_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            AllReferences(),
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Helper_NoValidId_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", AllReferences(), cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Lookup_IsATable_NotAChainPerId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<System.Guid>] partial struct CustomerId;",
            AllReferences(),
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("[typeof(global::OrderId)] =");
        _ = await Assert.That(text).Contains("[typeof(global::CustomerId)] =");
        _ = await Assert.That(text).DoesNotContain("if (type == typeof(");
    }

    [Test]
    public async Task Helper_IdWithUserAppliedJsonConverter_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            """
            [Id<int>] partial struct OrderId;
            [Id<int>, System.Text.Json.Serialization.JsonConverter(typeof(CustomConverter))] partial struct LineId;
            sealed class CustomConverter : System.Text.Json.Serialization.JsonConverter<LineId>
            {
                public override LineId Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => default;
                public override void Write(System.Text.Json.Utf8JsonWriter writer, LineId value, System.Text.Json.JsonSerializerOptions options) { }
            }
            """,
            AllReferences(),
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId");
        _ = await Assert.That(text).DoesNotContain("LineId");
    }

    [Test]
    public async Task Helpers_WithNSwagAndSchemaExporter_DoNotCollideInOneAssembly(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using NetEvolve.Ids;
            [Id<int>] public partial struct OrderId;
            public static class Probe
            {
                public static void Run(NJsonSchema.Generation.JsonSchemaGeneratorSettings settings)
                {
                    _ = settings.AddConsumerIdSchemas();
                    _ = new System.Text.Json.Schema.JsonSchemaExporterOptions().AddConsumerIdJsonSchemas();
                }
            }
            """,
            AllReferences(),
            cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var hintNames = driver.GetRunResult().Results.Single().GeneratedSources.Select(s => s.HintName).ToList();
        _ = await Assert.That(hintNames).Contains("IdNSwagSchemaExtensions.g.cs").And.Contains(HintName);
        // Emitting proves that both extensions exist, are unambiguous and the generated sources compile together.
        _ = await Assert.That(GeneratorHarness.Load(updated)).IsNotNull();
    }

    [Test]
    public async Task Helper_WithoutTheSchemaExporterApi_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // System.Text.Json with the converter API but without JsonSchemaExporter, as before .NET 9.
        var json = GeneratorHarness.CreateReference(
            "System.Text.Json",
            """
            namespace System.Text.Json
            {
                public sealed class JsonSerializerOptions { public System.Collections.Generic.IList<Serialization.JsonConverter> Converters { get; } = null!; }
                public ref struct Utf8JsonReader { }
                public sealed class Utf8JsonWriter { }
            }
            namespace System.Text.Json.Serialization
            {
                public abstract class JsonConverter { }
                public abstract class JsonConverter<T> : JsonConverter { }
            }
            """,
            cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            [json],
            cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var hints = driver.GetRunResult().Results.Single().GeneratedSources.Select(s => s.HintName).ToList();
        _ = await Assert.That(hints).Contains("IdJsonSerializerOptionsExtensions.g.cs");
        _ = await Assert.That(hints).DoesNotContain(HintName);
    }

    [Test]
    [Arguments("Shop.Domain", "AddShopDomainIdJsonSchemas")]
    [Arguments("Acme-Shop.Core_1", "AddAcmeShopCore_1IdJsonSchemas")]
    [Arguments("---", "AddIdJsonSchemas")]
    public async Task Helper_MethodName_CarriesTheReducedAssemblyName(
        string assemblyName,
        string expectedMethod,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            AllReferences(),
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var text = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName == HintName)
            .SourceText.ToString();

        _ = await Assert.That(text).Contains(" " + expectedMethod + "(");
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesHelperOutputCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            AllReferences(),
            cancellationToken
        );
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            CSharpSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;\nclass Unrelated { int Changed; }",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var reasons = result
            .TrackedSteps.Where(s => s.Key == TrackingNames.JsonSchemas)
            .SelectMany(s => s.Value)
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    private static Type RawType(string backing) =>
        backing switch
        {
            "sbyte" => typeof(sbyte),
            "byte" => typeof(byte),
            "short" => typeof(short),
            "ushort" => typeof(ushort),
            "int" => typeof(int),
            "uint" => typeof(uint),
            "long" => typeof(long),
            "ulong" => typeof(ulong),
            "System.Guid" => typeof(Guid),
            "string" => typeof(string),
            _ => throw new ArgumentOutOfRangeException(nameof(backing)),
        };

    private static string Schema(string typeName, JsonNumberHandling handling, bool ids = true)
    {
        var type = typeName.StartsWith("Shop.", StringComparison.Ordinal)
            ? _assembly.Value.GetType(typeName, throwOnError: true)!
            : RawType(typeName);
        return Probe("Schema", type, handling, ids);
    }

    private static string Probe(string method, Type type, JsonNumberHandling handling, bool ids) =>
        (string)
            _assembly
                .Value.GetType("Shop.Probe", throwOnError: true)!
                .GetMethod(method)!
                .Invoke(null, [type, handling, ids])!;

    private static Assembly CompileProbe()
    {
        var assemblyName = "Shop" + Guid.NewGuid().ToString("N");
        var declarations = new List<string>();
        for (var i = 0; i < _backings.Length; i++)
        {
            var raw = _backings[i];
            var rawNullable = raw == "string" ? "string?" : raw + "?";
            // A byte[] is a base64 string for the exporter, so the raw side uses another collection of bytes.
            var rawArray = raw == "byte" ? "IList<byte>" : raw + "[]";
            declarations.Add(
                $$"""
                [Id<{{raw}}>] public partial struct Id{{i}};
                public record Holder{{i}}(Id{{i}} Id, Id{{i}}? Maybe, List<Id{{i}}> List, Id{{i}}[] Array, Dictionary<string, Id{{i}}> Map);
                public record RawHolder{{i}}({{raw}} Id, {{rawNullable}} Maybe, List<{{raw}}> List, {{rawArray}} Array, Dictionary<string, {{raw}}> Map);

                """
            );
        }

        var source = $$"""
            using System.Collections.Generic;
            using System.Text.Json;
            using System.Text.Json.Nodes;
            using System.Text.Json.Schema;
            using System.Text.Json.Serialization.Metadata;
            using NetEvolve.Ids;
            namespace Shop
            {
                {{string.Join("\n", declarations)}}
                [Id<ByteAether.Ulid.Ulid>] public partial struct UlidId;
                public record UlidHolder(UlidId Id, UlidId? Maybe, List<UlidId> List);
                [Id<int>] public partial struct IntId;
                [Id<System.Guid>] public partial struct GuidId;
                [Id<string>] public partial struct TextId;
                public record Mixed(IntId Number, GuidId Key, TextId Name);
                public record RawMixed(int Number, System.Guid Key, string Name);

                public static class Probe
                {
                    public static string Schema(System.Type type, System.Text.Json.Serialization.JsonNumberHandling handling, bool ids)
                    {
                        var options = new JsonSerializerOptions { NumberHandling = handling, TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
                        var exporter = ids ? JsonSchemaExporterOptions.Default.ADD() : JsonSchemaExporterOptions.Default;
                        return options.GetJsonSchemaAsNode(type, exporter).ToJsonString();
                    }

                    public static string WithUserTransform(System.Type type)
                    {
                        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
                        var user = new JsonSchemaExporterOptions
                        {
                            TreatNullObliviousAsNonNullable = true,
                            TransformSchemaNode = (context, schema) =>
                            {
                                if (schema is JsonObject node && context.PropertyInfo is not null)
                                {
                                    node["x-seen"] = context.TypeInfo.Type.Name;
                                }

                                return schema;
                            },
                        };
                        return options.GetJsonSchemaAsNode(type, user.ADD()).ToJsonString();
                    }

                    public static void Null() => ((JsonSchemaExporterOptions)null!).ADD();
                }
            }
            """.Replace("ADD()", "Add" + assemblyName + "IdJsonSchemas()", StringComparison.Ordinal);

        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            source,
            AllReferences(),
            CancellationToken.None
        );
        var (updated, _) = GeneratorHarness.Run(compilation, CancellationToken.None);
        return GeneratorHarness.Load(updated);
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        IEnumerable<MetadataReference> references,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            references,
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return
        [
            .. driver
                .GetRunResult()
                .Results.Single()
                .GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName),
        ];
    }

    // Everything the test host loads except the two assemblies the harness already references.
    private static IEnumerable<MetadataReference> AllReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is not ("System.Runtime.dll" or "System.Private.CoreLib.dll"))
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
