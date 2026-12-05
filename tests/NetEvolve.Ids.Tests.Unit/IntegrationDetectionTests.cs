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
    private const string OpenApiReference =
        "namespace Microsoft.AspNetCore.OpenApi { public class OpenApiOptions { } }";
    private const string MicrosoftOpenApiLibraryReference =
        "namespace Microsoft.OpenApi { public class OpenApiSchema { } }";
    private const string LegacyMicrosoftOpenApiLibraryReference =
        "namespace Microsoft.OpenApi.Models { public class OpenApiSchema { } }";

    private static readonly (Integrations Flag, string Source)[] _all =
    [
        (Integrations.EntityFramework, EntityFrameworkReference),
        (Integrations.SystemTextJson, SystemTextJsonReference),
        (Integrations.TypeConverter, TypeConverterReference),
        (Integrations.OpenApi, OpenApiReference),
    ];

    [Test]
    [Arguments((int)Integrations.EntityFramework, EntityFrameworkReference)]
    [Arguments((int)Integrations.SystemTextJson, SystemTextJsonReference)]
    [Arguments((int)Integrations.TypeConverter, TypeConverterReference)]
    [Arguments((int)Integrations.OpenApi, OpenApiReference)]
    public async Task Detection_ReferencedLibrary_EnablesIntegration(
        int expectedValue,
        string referenceSource,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [Reference(referenceSource)], cancellationToken);

        _ = await Assert.That(settings.Enabled).IsEqualTo((Integrations)expectedValue);
    }

    [Test]
    [Arguments(MicrosoftOpenApiLibraryReference)]
    [Arguments(LegacyMicrosoftOpenApiLibraryReference)]
    public async Task Detection_OnlyMicrosoftOpenApiLibrary_DoesNotEnableOpenApi(
        string referenceSource,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [Reference(referenceSource)], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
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
    [Arguments((int)Integrations.EntityFramework)]
    [Arguments((int)Integrations.SystemTextJson)]
    [Arguments((int)Integrations.TypeConverter)]
    [Arguments((int)Integrations.OpenApi)]
    public async Task Detection_OtherLibrariesReferenced_LeavesIntegrationOff(
        int notReferencedValue,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = _all.Where(entry => entry.Flag != (Integrations)notReferencedValue)
            .Select(entry => Reference(entry.Source));

        var settings = Detect("", [.. references], cancellationToken);

        _ = await Assert.That(settings.Enabled.HasFlag((Integrations)notReferencedValue)).IsFalse();
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.All & ~(Integrations)notReferencedValue);
    }

    [Test]
    [Arguments((int)Integrations.EntityFramework)]
    [Arguments((int)Integrations.SystemTextJson)]
    [Arguments((int)Integrations.TypeConverter)]
    [Arguments((int)Integrations.OpenApi)]
    public async Task Detection_AutoGenerationDisabled_EnablesNoIntegration(
        int referencedValue,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = Reference(_all.Single(entry => entry.Flag == (Integrations)referencedValue).Source);

        var settings = Detect("[assembly: IdAutoGeneration(false)]", [reference], cancellationToken);

        _ = await Assert.That(settings.AutoGeneration).IsFalse();
        _ = await Assert.That(settings.Detected).IsEqualTo((Integrations)referencedValue);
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

    private static CompilationReference Reference(string source) =>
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
