namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public class IntegrationDetectionTests
{
    private const string EntityFrameworkReference =
        "namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion { public class ValueConverter { } }";
    private const string SystemTextJsonReference =
        "namespace System.Text.Json.Serialization { public abstract class JsonConverter<T> { } }";
    private const string TypeConverterReference = "namespace System.ComponentModel { public class TypeConverter { } }";
    private const string OpenApiReference = "namespace Microsoft.OpenApi { public class OpenApiSchema { } }";
    private const string LegacyOpenApiReference =
        "namespace Microsoft.OpenApi.Models { public class OpenApiSchema { } }";

    private static readonly (Integrations Flag, string Source)[] _all =
    [
        (Integrations.EntityFramework, EntityFrameworkReference),
        (Integrations.SystemTextJson, SystemTextJsonReference),
        (Integrations.TypeConverter, TypeConverterReference),
        (Integrations.OpenApi, OpenApiReference),
    ];

    [Test]
    [Arguments(Integrations.EntityFramework, EntityFrameworkReference)]
    [Arguments(Integrations.SystemTextJson, SystemTextJsonReference)]
    [Arguments(Integrations.TypeConverter, TypeConverterReference)]
    [Arguments(Integrations.OpenApi, OpenApiReference)]
    [Arguments(Integrations.OpenApi, LegacyOpenApiReference)]
    public async Task Detection_ReferencedLibrary_EnablesIntegration(
        Integrations expected,
        string referenceSource,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [Reference(referenceSource)], cancellationToken);

        _ = await Assert.That(settings.Enabled).IsEqualTo(expected);
    }

    [Test]
    public async Task Detection_NoReferences_EnablesNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.None);
    }

    [Test]
    [Arguments(Integrations.EntityFramework)]
    [Arguments(Integrations.SystemTextJson)]
    [Arguments(Integrations.TypeConverter)]
    [Arguments(Integrations.OpenApi)]
    public async Task Detection_OtherLibrariesReferenced_LeavesIntegrationOff(
        Integrations notReferenced,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = _all.Where(entry => entry.Flag != notReferenced).Select(entry => Reference(entry.Source));

        var settings = Detect("", [.. references], cancellationToken);

        _ = await Assert.That(settings.Enabled.HasFlag(notReferenced)).IsFalse();
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.All & ~notReferenced);
    }

    [Test]
    [Arguments(Integrations.EntityFramework)]
    [Arguments(Integrations.SystemTextJson)]
    [Arguments(Integrations.TypeConverter)]
    [Arguments(Integrations.OpenApi)]
    public async Task Detection_AutoGenerationDisabled_EnablesNoIntegration(
        Integrations referenced,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = Reference(_all.Single(entry => entry.Flag == referenced).Source);

        var settings = Detect("[assembly: IdAutoGeneration(false)]", [reference], cancellationToken);

        _ = await Assert.That(settings.AutoGeneration).IsFalse();
        _ = await Assert.That(settings.Detected).IsEqualTo(referenced);
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.None);
    }

    [Test]
    public async Task Detection_AutoGenerationExplicitlyEnabled_EnablesReferencedIntegration(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect(
            "[assembly: IdAutoGeneration(true)]",
            [Reference(EntityFrameworkReference)],
            cancellationToken
        );

        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.EntityFramework);
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesDetectionCachedOrUnchanged(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = Create("", [Reference(EntityFrameworkReference)], cancellationToken)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var reasons = result
            .TrackedSteps[TrackingNames.Integrations]
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    [Test]
    public async Task Model_HoldsNoRoslynReferences()
    {
        var offending = typeof(IntegrationSettings)
            .GetProperties()
            .Select(p => p.PropertyType)
            .Where(t =>
                typeof(ISymbol).IsAssignableFrom(t)
                || typeof(SyntaxNode).IsAssignableFrom(t)
                || typeof(Compilation).IsAssignableFrom(t)
            );

        _ = await Assert.That(offending).IsEmpty();
    }

    private static MetadataReference Reference(string source) =>
        GeneratorHarness.CreateCompilation(Guid.NewGuid().ToString("N"), source).ToMetadataReference();

    private static CSharpCompilation Create(
        string source,
        MetadataReference[] references,
        CancellationToken cancellationToken
    ) =>
        GeneratorHarness.CreateCompilation(
            "Synthetic",
            "using NetEvolve.Ids;\n" + source,
            references,
            cancellationToken
        );

    private static IntegrationSettings Detect(
        string source,
        MetadataReference[] references,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = GeneratorHarness
            .CreateTrackingDriver()
            .RunGenerators(Create(source, references, cancellationToken), cancellationToken)
            .GetRunResult()
            .Results.Single();

        return (IntegrationSettings)result.TrackedSteps[TrackingNames.Integrations].Single().Outputs.Single().Value;
    }
}
