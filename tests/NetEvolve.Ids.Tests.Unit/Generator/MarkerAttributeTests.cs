namespace NetEvolve.Ids.Tests.Unit.Generator;

using Microsoft.CodeAnalysis;

public class MarkerAttributeTests
{
    private const string Consumer = """
        using NetEvolve.Ids;

        [assembly: IdAutoGeneration(true)]

        [Id<int>]
        [IdSupportEntityFrameworkAttribute]
        [IdSupportSystemTextJson]
        [IdSupportTypeConverter]
        [IdSupportOpenApi]
        public partial struct OrderId;
        """;

    [Test]
    public async Task Generator_EmitsMarkerAttributes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Synthetic",
            "public partial struct OrderId;",
            cancellationToken: cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        // Verify does not fail on a missing snapshot when the generator output is empty, so guard explicitly.
        _ = await Assert.That(driver.GetRunResult().GeneratedTrees).IsNotEmpty();
        _ = await Verify(driver);
    }

    [Test]
    [Arguments("[assembly: IdGuidGeneration(IdGuidKind.Version4)]", false)]
    [Arguments("[assembly: IdGuidGeneration(IdGuidKind.Auto)]", true)]
    [Arguments("", true)]
    public async Task Generator_GuidGenerationAttribute_DecidesBetweenVersion7AndRandom(
        string attribute,
        bool usesVersion7,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            $"using NetEvolve.Ids;\n{attribute}\n[Id<System.Guid>] public partial struct OrderId;",
            cancellationToken: cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var id = driver
            .GetRunResult()
            .GeneratedTrees.Select(tree => tree.GetText(cancellationToken).ToString())
            .Single(text => text.Contains("OrderId New()", StringComparison.Ordinal));
        _ = await Assert.That(id.Contains("CreateVersion7", StringComparison.Ordinal)).IsEqualTo(usesVersion7);
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Generator_ConsumerUsingAllMarkers_CompilesWithoutDiagnostics(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            Consumer,
            cancellationToken: cancellationToken
        );

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Generator_ProjectWithPartialEmbeddedAttribute_CompilesWithoutDiagnostics(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Other generators (for example TUnit) emit EmbeddedAttribute as a partial class into the same project.
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            namespace Microsoft.CodeAnalysis
            {
                internal sealed partial class EmbeddedAttribute : System.Attribute { }
            }

            [NetEvolve.Ids.Id<int>]
            public partial struct OrderId;
            """,
            cancellationToken: cancellationToken
        );

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Generator_TwoProjectsWithInternalsVisibleTo_CompileWithoutAmbiguity(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var first = GeneratorHarness.CreateCompilation(
            "First",
            """
            using System.Runtime.CompilerServices;
            using NetEvolve.Ids;

            [assembly: InternalsVisibleTo("Second")]
            [assembly: IdAutoGeneration(true)]

            [Id<int>]
            public partial struct CustomerId;
            """,
            cancellationToken: cancellationToken
        );
        var (firstUpdated, _) = GeneratorHarness.Run(first, cancellationToken);
        using var stream = new MemoryStream();
        var emitted = firstUpdated.Emit(stream, cancellationToken: cancellationToken);
        _ = await Assert.That(emitted.Success).IsTrue();
        _ = stream.Seek(0, SeekOrigin.Begin);

        var second = GeneratorHarness.CreateCompilation(
            "Second",
            Consumer,
            [MetadataReference.CreateFromStream(stream)],
            cancellationToken
        );
        var (secondUpdated, _) = GeneratorHarness.Run(second, cancellationToken);

        _ = await Assert.That(secondUpdated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    [Arguments("NetEvolve.Ids.IdAttribute`1", AttributeTargets.Struct)]
    [Arguments("NetEvolve.Ids.IdAutoGenerationAttribute", AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportEntityFrameworkAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportSystemTextJsonAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportTypeConverterAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportOpenApiAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportNSwagAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportSwashbuckleAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportDapperAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportMessagePackAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportOrleansAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportNewtonsoftJsonAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    [Arguments("NetEvolve.Ids.IdSupportSerilogAttribute", AttributeTargets.Struct | AttributeTargets.Assembly)]
    public async Task Generator_MarkerAttribute_IsInternalEmbeddedAndRestrictedToTarget(
        string metadataName,
        AttributeTargets expectedTarget,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Synthetic", "", cancellationToken: cancellationToken);

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var symbol = updated.GetTypeByMetadataName(metadataName);

        _ = await Assert.That(symbol).IsNotNull();
        _ = await Assert.That(symbol!.DeclaredAccessibility).IsEqualTo(Accessibility.Internal);
        _ = await Assert.That(symbol.IsSealed).IsTrue();
        var attributes = symbol.GetAttributes();
        _ = await Assert
            .That(attributes.Select(a => a.AttributeClass?.ToDisplayString()))
            .Contains("Microsoft.CodeAnalysis.EmbeddedAttribute");
        var usage = attributes.Single(a => a.AttributeClass?.ToDisplayString() == "System.AttributeUsageAttribute");
        _ = await Assert.That((AttributeTargets)(int)usage.ConstructorArguments[0].Value!).IsEqualTo(expectedTarget);
        _ = await Assert.That((bool)usage.NamedArguments.Single(a => a.Key == "AllowMultiple").Value.Value!).IsFalse();
    }

    [Test]
    public async Task Generator_IdAutoGenerationAttribute_RejectsStructTarget(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using NetEvolve.Ids;

            [IdAutoGeneration(true)]
            public partial struct OrderId;
            """,
            cancellationToken: cancellationToken
        );

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken).Select(d => d.Id)).Contains("CS0592");
    }
}
