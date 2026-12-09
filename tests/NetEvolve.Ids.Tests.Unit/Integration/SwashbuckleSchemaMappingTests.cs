namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class SwashbuckleSchemaMappingTests
{
    private const string HintName = "IdSwashbuckleSchemaExtensions.g.cs";
    private const string SwashbuckleReference = SwashbuckleReferences.Current;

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
            true,
            cancellationToken
        );

        var generated = sources.Single(s => s.HintName == HintName);
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    [Test]
    public async Task Lookup_IsATable_NotAChainPerId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<System.Guid>] partial struct CustomerId;",
            true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("[typeof(global::OrderId)] =");
        _ = await Assert.That(text).Contains("[typeof(global::CustomerId)] =");
        _ = await Assert.That(text).DoesNotContain("if (type == typeof(");
    }

    [Test]
    public async Task Extension_SwashbuckleNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", false, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            true,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_AutoGenerationDisabled_ExplicitIdIsIncluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportSwashbuckle] partial struct OrderId;\n[Id<int>] partial struct OtherId;",
            true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId");
        _ = await Assert.That(text).DoesNotContain("OtherId");
    }

    [Test]
    public async Task Extension_MicrosoftOpenApi1Shape_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            [GeneratorHarness.CreateReference(SwashbuckleReferences.Legacy, cancellationToken)],
            cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var result = driver.GetRunResult();
        _ = await Assert.That(result.Results.Single().GeneratedSources.Any(s => s.HintName == HintName)).IsFalse();
        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity >= DiagnosticSeverity.Warning))
            .IsEmpty();
    }

    // Explicit request with Swashbuckle 9 or older: the library is not usable, so NEID0009 and no helper.
    [Test]
    public async Task Extension_ExplicitAttributeWithMicrosoftOpenApi1Shape_ReportsNeid0009AndGeneratesNothing(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportSwashbuckle] partial struct OrderId;",
            [GeneratorHarness.CreateReference(SwashbuckleReferences.Legacy, cancellationToken)],
            cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var result = driver.GetRunResult();
        _ = await Assert.That(result.Diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0009"]);
        _ = await Assert.That(result.Results.Single().GeneratedSources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_ValueOfEveryBackingType_UsesTheSchemaOfTheRawType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n"
                + """
                [Id<byte>] partial struct ByteId;
                [Id<sbyte>] partial struct SByteId;
                [Id<short>] partial struct ShortId;
                [Id<ushort>] partial struct UShortId;
                [Id<int>] partial struct IntId;
                [Id<uint>] partial struct UIntId;
                [Id<long>] partial struct LongId;
                [Id<ulong>] partial struct ULongId;
                [Id<System.Guid>] partial struct GuidId;
                [Id<string>] partial struct StringId;
                [Id<ByteAether.Ulid.Ulid>] partial struct UlidId;
                """,
            [
                Reference(cancellationToken),
                GeneratorHarness.CreateReference(
                    "ByteAether.Ulid",
                    "namespace ByteAether.Ulid { public readonly struct Ulid { } }",
                    cancellationToken
                ),
            ],
            cancellationToken
        );
        var sources = GeneratorHarness
            .Run(compilation, cancellationToken)
            .Driver.GetRunResult()
            .Results.Single()
            .GeneratedSources;

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("MapType<global::IntId>(options, static () => Integer(\"int32\"))");
        _ = await Assert.That(text).Contains("MapType<global::LongId>(options, static () => Integer(\"int64\"))");
        _ = await Assert.That(text).Contains("MapType<global::GuidId>(options, static () => Text(\"uuid\"))");
        _ = await Assert.That(text).Contains("MapType<global::StringId>(options, static () => Text(null))");
        _ = await Assert.That(text).Contains("MapType<global::UlidId>(options, static () => Text(null))");
    }

    [Test]
    public async Task Extension_NoValidId_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", true, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_InvalidId_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<int>] partial class BrokenId;",
            true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId");
        _ = await Assert.That(text).DoesNotContain("BrokenId");
    }

    [Test]
    [Arguments("Shop.Domain", "AddShopDomainIdSchemas")]
    [Arguments("Acme-Shop.Core_1", "AddAcmeShopCore_1IdSchemas")]
    [Arguments("Consumer", "AddConsumerIdSchemas")]
    [Arguments("---", "AddIdSchemas")]
    public async Task Extension_MethodName_CarriesTheReducedAssemblyName(
        string assemblyName,
        string expectedMethod,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            [Reference(cancellationToken)],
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
    public async Task Pipeline_UnrelatedEdit_LeavesExtensionOutputCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            [Reference(cancellationToken)],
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
            .TrackedSteps.Where(s => s.Key == TrackingNames.SwashbuckleSchemas)
            .SelectMany(s => s.Value)
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withSwashbuckle,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            !withSwashbuckle ? [] : [Reference(cancellationToken)],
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

    private static CompilationReference Reference(CancellationToken cancellationToken) =>
        GeneratorHarness.CreateReference(SwashbuckleReference, cancellationToken);
}
