namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class SerilogDestructuringTests
{
    private const string HintName = "IdSerilogDestructuringRegistration.g.cs";

    [Test]
    public async Task Snapshot_Registration(CancellationToken cancellationToken)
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
            withSerilog: true,
            cancellationToken
        );

        _ = await Verify(sources.Single(s => s.HintName == HintName).SourceText.ToString(), "cs");
    }

    [Test]
    public async Task Helper_SerilogNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withSerilog: false, cancellationToken);

        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Helper_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withSerilog: true,
            cancellationToken
        );

        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Helper_AutoGenerationDisabled_RegistersOnlyTheExplicitId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportSerilog] partial struct OrderId;\n[Id<int>] partial struct OtherId;",
            withSerilog: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("[typeof(global::OrderId)]");
        _ = await Assert.That(text).DoesNotContain("OtherId");
    }

    [Test]
    public async Task Helper_Registration_UsesOnePolicyForAllIds(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<long>] partial struct LineId;",
            withSerilog: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).DoesNotContain("ByTransforming");
        _ = await Assert.That(Regex.Matches(text, @"\.With\(")).HasSingleItem();
    }

    [Test]
    public async Task Helper_InvalidId_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<int>] partial class BrokenId;",
            withSerilog: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId");
        _ = await Assert.That(text).DoesNotContain("BrokenId");
    }

    [Test]
    public async Task Helper_NoValidId_GeneratesNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withSerilog: true, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    [Arguments("Shop.Domain", "DestructureShopDomainIds")]
    [Arguments("Acme-Shop.Core_1", "DestructureAcmeShopCore_1Ids")]
    [Arguments("Consumer", "DestructureConsumerIds")]
    [Arguments("---", "DestructureIds")]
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
            [GeneratorHarness.CreateReference(SerilogReferences.Current, cancellationToken)],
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
    public async Task Helper_EveryBackingType_CompilesAgainstSerilog(CancellationToken cancellationToken)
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
                .. GeneratorHarness.EfCoreReferences(),
                GeneratorHarness.CreateReference(SerilogReferences.Current, cancellationToken),
                .. RealUlidReference(),
            ],
            cancellationToken
        );

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity >= DiagnosticSeverity.Warning))
            .IsEmpty();
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesHelperOutputCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            [GeneratorHarness.CreateReference(SerilogReferences.Current, cancellationToken)],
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
            .TrackedSteps.Where(s => s.Key == TrackingNames.SerilogDestructuring)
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
        bool withSerilog,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            withSerilog ? [GeneratorHarness.CreateReference(SerilogReferences.Current, cancellationToken)] : [],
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

    // The IDs of the Ulid type use its real members, so the compile test needs the library the test host loads.
    private static IEnumerable<MetadataReference> RealUlidReference() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) == "ByteAether.Ulid.dll")
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
