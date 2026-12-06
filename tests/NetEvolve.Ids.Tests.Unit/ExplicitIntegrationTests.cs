namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

public class ExplicitIntegrationTests
{
    private const string EntityFrameworkReference =
        "namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion { public class ValueConverter { } }";
    private const string SystemTextJsonReference =
        "namespace System.Text.Json.Serialization { public abstract class JsonConverter<T> { } }";
    private const string TypeConverterReference = "namespace System.ComponentModel { public class TypeConverter { } }";
    private const string OpenApiReference =
        "namespace Microsoft.AspNetCore.OpenApi { public class OpenApiOptions { } }";

    private const string ConventionHintName = "IdModelConfigurationBuilderExtensions.g.cs";

    private static readonly string[] _allReferences =
    [
        EntityFrameworkReference,
        SystemTextJsonReference,
        TypeConverterReference,
        OpenApiReference,
    ];

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference, "EfCore")]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference, "SystemTextJson")]
    [Arguments("IdSupportTypeConverter", TypeConverterReference, "TypeConverter")]
    public async Task Explicit_AutoGenerationOff_GeneratesIntegrationForThatIdOnly(
        string attribute,
        string reference,
        string suffix,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            $"[assembly: IdAutoGeneration(false)]\n[Id<int>] [{attribute}] partial struct OrderId;\n[Id<int>] partial struct LineId;",
            [reference],
            cancellationToken
        );

        var hintNames = sources.Select(s => s.HintName).ToList();
        _ = await Assert.That(hintNames).Contains($"OrderId.{suffix}.g.cs");
        _ = await Assert.That(hintNames.Count(n => n.StartsWith("OrderId.", StringComparison.Ordinal))).IsEqualTo(2);
        _ = await Assert.That(hintNames.Count(n => n.StartsWith("LineId.", StringComparison.Ordinal))).IsEqualTo(1);
        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task Explicit_AutoGenerationOff_ConventionRegistersOnlyIdsWithEfCore(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, _) = Run(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportEntityFramework] partial struct OrderId;\n[Id<int>] partial struct LineId;",
            [EntityFrameworkReference],
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == ConventionHintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.EfCoreValueConverter");
        _ = await Assert.That(text).DoesNotContain("LineId");
    }

    [Test]
    public async Task Explicit_AutoGenerationOff_NoEfCoreRequested_GeneratesNoConvention(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, _) = Run(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportSystemTextJson] partial struct OrderId;",
            _allReferences,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == ConventionHintName)).IsFalse();
    }

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference, "OrderId.EfCore.g.cs")]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference, "OrderId.SystemTextJson.g.cs")]
    [Arguments("IdSupportTypeConverter", TypeConverterReference, "OrderId.TypeConverter.g.cs")]
    [Arguments("IdSupportOpenApi", OpenApiReference, null)]
    public async Task Explicit_AutoGenerationActiveAndLibraryDetected_WarnsAndStillGenerates(
        string attribute,
        string reference,
        string? hintName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $"using NetEvolve.Ids;\n[Id<int>] [{attribute}] partial struct OrderId;";

        var (sources, diagnostics) = Run(source, [reference], cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0008");
        _ = await Assert.That(diagnostic.Descriptor.DefaultSeverity).IsEqualTo(DiagnosticSeverity.Warning);
        ArgumentNullException.ThrowIfNull(attribute);
        await AssertLocation(diagnostic, source, attribute);
        _ = await Assert.That(hintName is null || sources.Any(s => s.HintName == hintName)).IsTrue();
    }

    [Test]
    [Arguments("IdSupportEntityFramework", "OrderId.EfCore.g.cs", true)]
    [Arguments("IdSupportEntityFramework", "OrderId.EfCore.g.cs", false)]
    [Arguments("IdSupportSystemTextJson", "OrderId.SystemTextJson.g.cs", true)]
    [Arguments("IdSupportSystemTextJson", "OrderId.SystemTextJson.g.cs", false)]
    [Arguments("IdSupportTypeConverter", "OrderId.TypeConverter.g.cs", true)]
    [Arguments("IdSupportTypeConverter", "OrderId.TypeConverter.g.cs", false)]
    [Arguments("IdSupportOpenApi", null, true)]
    [Arguments("IdSupportOpenApi", null, false)]
    public async Task Explicit_LibraryNotReferenced_ReportsErrorAndGeneratesNothingForIntegration(
        string attribute,
        string? hintName,
        bool autoGeneration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            $"using NetEvolve.Ids;\n[assembly: IdAutoGeneration({(autoGeneration ? "true" : "false")})]\n[Id<int>] [{attribute}] partial struct OrderId;";

        var (sources, diagnostics) = Run(source, [], cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0009");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        ArgumentNullException.ThrowIfNull(attribute);
        await AssertLocation(diagnostic, source, attribute);
        _ = await Assert.That(sources.Select(s => s.HintName)).IsEquivalentTo(["OrderId.Id.g.cs"]);
        _ = await Assert.That(hintName is null || sources.All(s => s.HintName != hintName)).IsTrue();
    }

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference)]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference)]
    [Arguments("IdSupportTypeConverter", TypeConverterReference)]
    [Arguments("IdSupportOpenApi", OpenApiReference)]
    public async Task Explicit_AutoGenerationOffAndLibraryDetected_ReportsNothing(
        string attribute,
        string reference,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, diagnostics) = Run(
            $"[assembly: IdAutoGeneration(false)]\n[Id<int>] [{attribute}] partial struct OrderId;",
            [reference],
            cancellationToken
        );

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task Explicit_MissingLibraryOnOneId_DoesNotAffectOtherGeneration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[Id<int>] [IdSupportEntityFramework] partial struct OrderId;\n[Id<int>] partial struct LineId;",
            [SystemTextJsonReference],
            cancellationToken
        );

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0009"]);
        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId.Id.g.cs")).IsTrue();
        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId.SystemTextJson.g.cs")).IsTrue();
        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId.EfCore.g.cs")).IsFalse();
        _ = await Assert.That(sources.Any(s => s.HintName == "LineId.SystemTextJson.g.cs")).IsTrue();
    }

    [Test]
    [Arguments("[Id<int>] [IdSupportEntityFramework] struct OrderId;", "NEID0001")]
    [Arguments("[Id<int>] [IdSupportEntityFramework] [IdSupportOpenApi] partial struct OrderId<T>;", "NEID0003")]
    public async Task Explicit_InvalidId_ReportsOnlyTheDeclarationError(
        string source,
        string expectedId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentNullException.ThrowIfNull(source);
        var (_, diagnostics) = Run(source, [], cancellationToken);

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo([expectedId]);
    }

    private static async Task AssertLocation(Diagnostic diagnostic, string source, string expected)
    {
        var start = source.IndexOf(expected, StringComparison.Ordinal);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Start).IsEqualTo(start);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(expected.Length);
    }

    private static (List<GeneratedSourceResult> Sources, List<Diagnostic> Diagnostics) Run(
        string source,
        string[] referenceSources,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = referenceSources.Select(r =>
            GeneratorHarness.CreateCompilation(Guid.NewGuid().ToString("N"), r).ToMetadataReference()
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            source.StartsWith("using", StringComparison.Ordinal) ? source : "using NetEvolve.Ids;\n" + source,
            references,
            cancellationToken
        );
        var result = GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();
        return (
            [.. result.Results.Single().GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName)],
            [.. result.Diagnostics]
        );
    }
}
