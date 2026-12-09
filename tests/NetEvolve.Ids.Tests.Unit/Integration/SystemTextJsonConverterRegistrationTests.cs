namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class SystemTextJsonConverterRegistrationTests
{
    private const string HintName = "IdJsonSerializerOptionsExtensions.g.cs";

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
                public partial class Outer { [Id<long>] internal partial struct LineId; }
            }
            [Id<string>] partial struct GlobalId;
            """,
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
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Helper_ExplicitAttributeWithAutoGenerationDisabled_RegistersOnlyThatId(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportSystemTextJson] partial struct OrderId;\n[Id<int>] partial struct LineId;",
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.SystemTextJsonConverter");
        _ = await Assert.That(text).DoesNotContain("LineId");
    }

    [Test]
    public async Task Helper_NoValidId_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Helper_InvalidId_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<int>] partial class BrokenId;",
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.SystemTextJsonConverter");
        _ = await Assert.That(text).DoesNotContain("BrokenId");
    }

    [Test]
    [Arguments("Shop.Domain", "AddShopDomainIdConverters")]
    [Arguments("Acme-Shop.Core_1", "AddAcmeShopCore_1IdConverters")]
    [Arguments("Consumer", "AddConsumerIdConverters")]
    [Arguments("---", "AddIdConverters")]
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
            JsonReferences(),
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
    public async Task Helper_IdWithUserAppliedJsonConverter_IsNotRegistered(CancellationToken cancellationToken)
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
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.SystemTextJsonConverter");
        _ = await Assert.That(text).DoesNotContain("LineId");
    }

    [Test]
    public async Task Helper_IdWithUserAppliedJsonConverter_KeepsTheUserConverter(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assemblyName = "Shop.Domain" + Guid.NewGuid().ToString("N");
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            """
            using System.Text.Json;
            using System.Text.Json.Serialization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                [Id<int>, JsonConverter(typeof(CustomConverter))] public partial struct LineId;
                public sealed class CustomConverter : JsonConverter<LineId>
                {
                    public override LineId Read(ref Utf8JsonReader reader, System.Type typeToConvert, JsonSerializerOptions options) => new LineId(reader.GetInt32() - 1000);
                    public override void Write(Utf8JsonWriter writer, LineId value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Value + 1000);
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        var options = new JsonSerializerOptions().ADD();
                        return JsonSerializer.Serialize(new LineId(5), options) + "|" + JsonSerializer.Serialize(new OrderId(5), options);
                    }
                }
            }
            """.Replace(
                "ADD()",
                "AddShopDomain" + assemblyName["Shop.Domain".Length..] + "IdConverters()",
                StringComparison.Ordinal
            ),
            JsonReferences(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var assembly = GeneratorHarness.Load(updated);

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("1005|5");
    }

    [Test]
    public async Task Helper_RegistersTheConverterOfEveryId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assemblyName = "Shop.Domain" + Guid.NewGuid().ToString("N");
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            """
            using System.Linq;
            using System.Text.Json;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                [Id<System.Guid>] internal partial struct CustomerId;
                public static class Probe
                {
                    public static string Run()
                    {
                        var options = new JsonSerializerOptions().ADD();
                        return string.Join(",", options.Converters.Select(c => c.GetType().FullName).OrderBy(n => n));
                    }
                }
            }
            """.Replace(
                "ADD()",
                "AddShopDomain" + assemblyName["Shop.Domain".Length..] + "IdConverters()",
                StringComparison.Ordinal
            ),
            JsonReferences(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var assembly = GeneratorHarness.Load(updated);

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert
            .That(result)
            .IsEqualTo("Shop.CustomerId+SystemTextJsonConverter,Shop.OrderId+SystemTextJsonConverter");
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesHelperOutputCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            JsonReferences(),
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
            .TrackedSteps.Where(s => s.Key == TrackingNames.JsonConverters)
            .SelectMany(s => s.Value)
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    private static List<GeneratedSourceResult> Generate(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            JsonReferences(),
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

    private static IEnumerable<MetadataReference> JsonReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
                Path.GetFileName(path)
                    is "System.Text.Json.dll"
                        or "System.Collections.dll"
                        or "System.Memory.dll"
                        or "System.Linq.dll"
                        or "System.Runtime.InteropServices.dll"
                        or "System.Text.Encodings.Web.dll"
            )
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
