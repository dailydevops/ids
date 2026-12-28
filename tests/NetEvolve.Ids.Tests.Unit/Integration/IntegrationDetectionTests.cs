namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;
using NetEvolve.Ids.Tests.Unit.Generator;

public class IntegrationDetectionTests
{
    private const string EntityFrameworkReference =
        "namespace Microsoft.EntityFrameworkCore.Storage.ValueConversion { public class ValueConverter { } }";
    private const string SystemTextJsonReference =
        "namespace System.Text.Json.Serialization { public abstract class JsonConverter<T> { } }";
    private const string TypeConverterReference = "namespace System.ComponentModel { public class TypeConverter { } }";
    private const string OpenApiReference =
        "namespace Microsoft.AspNetCore.OpenApi { public class OpenApiOptions { } }";
    private const string NSwagReference =
        "namespace NJsonSchema.Generation { public class JsonSchemaGeneratorSettings { } }";
    private const string SwashbuckleReference = SwashbuckleReferences.Current;
    private const string DapperReference = DapperReferences.Current;
    private const string MessagePackReference = MessagePackReferences.Current;
    private const string OrleansReference = OrleansReferences.Current;
    private const string NewtonsoftJsonReference =
        "namespace Newtonsoft.Json { public abstract class JsonConverter { } }";
    private const string SerilogReference = SerilogReferences.Current;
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
        (Integrations.NSwag, NSwagReference),
        (Integrations.Swashbuckle, SwashbuckleReference),
        (Integrations.Dapper, DapperReference),
        (Integrations.MessagePack, MessagePackReference),
        (Integrations.Orleans, OrleansReference),
        (Integrations.NewtonsoftJson, NewtonsoftJsonReference),
        (Integrations.Serilog, SerilogReference),
    ];

    private const int ReferenceMaskCount = 2048;

    // Compiled once; a reference is immutable and shared by every combination.
    private static readonly CompilationReference[] _cachedReferences =
    [
        .. _all.Select(entry => GeneratorHarness.CreateReference(entry.Source)),
    ];

    [Test]
    public async Task Detection_TypeConverterReferenced_IsDetectedButNotEnabledAutomatically(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [Reference(TypeConverterReference)], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.TypeConverter);
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.None);
    }

    [Test]
    public async Task Detection_NewtonsoftJsonReferenced_IsDetectedButNotEnabledAutomatically(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [Reference(NewtonsoftJsonReference)], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.NewtonsoftJson);
        _ = await Assert.That(settings.Enabled).IsEqualTo(Integrations.None);
    }

    [Test]
    [Arguments((int)Integrations.EntityFramework, EntityFrameworkReference)]
    [Arguments((int)Integrations.SystemTextJson, SystemTextJsonReference)]
    [Arguments((int)Integrations.OpenApi, OpenApiReference)]
    [Arguments((int)Integrations.NSwag, NSwagReference)]
    [Arguments((int)Integrations.Dapper, DapperReference)]
    [Arguments((int)Integrations.MessagePack, MessagePackReference)]
    [Arguments((int)Integrations.Orleans, OrleansReference)]
    [Arguments((int)Integrations.Serilog, SerilogReference)]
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
    [Arguments((int)Integrations.NewtonsoftJson)]
    [Arguments((int)Integrations.OpenApi)]
    [Arguments((int)Integrations.NSwag)]
    [Arguments((int)Integrations.Swashbuckle)]
    [Arguments((int)Integrations.Dapper)]
    [Arguments((int)Integrations.MessagePack)]
    [Arguments((int)Integrations.Orleans)]
    [Arguments((int)Integrations.Serilog)]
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
        _ = await Assert
            .That(settings.Enabled)
            .IsEqualTo(
                Integrations.All
                    & ~Integrations.TypeConverter
                    & ~Integrations.NewtonsoftJson
                    & ~(Integrations)notReferencedValue
            );
    }

    [Test]
    [Arguments((int)Integrations.EntityFramework)]
    [Arguments((int)Integrations.SystemTextJson)]
    [Arguments((int)Integrations.TypeConverter)]
    [Arguments((int)Integrations.NewtonsoftJson)]
    [Arguments((int)Integrations.OpenApi)]
    [Arguments((int)Integrations.NSwag)]
    [Arguments((int)Integrations.Swashbuckle)]
    [Arguments((int)Integrations.Dapper)]
    [Arguments((int)Integrations.MessagePack)]
    [Arguments((int)Integrations.Orleans)]
    [Arguments((int)Integrations.Serilog)]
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
    public async Task Detection_AssemblySwitchesOfAnotherNamespace_AreIgnored(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect(SwitchesOfAnotherNamespace(""), [], cancellationToken);

        _ = await Assert.That(settings.AutoGeneration).IsTrue();
        _ = await Assert.That(settings.GuidKind).IsEqualTo(GuidKind.Auto);
    }

    [Test]
    public async Task Detection_AssemblySwitchesAfterThoseOfAnotherNamespace_AreApplied(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = SwitchesOfAnotherNamespace(
            "[assembly: IdAutoGeneration(false)]\n[assembly: IdGuidGeneration(IdGuidKind.Version4)]\n"
        );

        var settings = Detect(source, [], cancellationToken);

        _ = await Assert.That(settings.AutoGeneration).IsFalse();
        _ = await Assert.That(settings.GuidKind).IsEqualTo(GuidKind.Version4);
    }

    [Test]
    public async Task Detection_UnrelatedAssemblyAttributes_AllocateNothingPerAttribute(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        const int count = 1000;
        var none = Create("", [], cancellationToken);
        var many = Create(
            string.Concat(
                Enumerable
                    .Range(0, count)
                    .Select(i => $"[assembly: System.Reflection.AssemblyMetadata(\"{i}\", \"\")]\n")
            ),
            [],
            cancellationToken
        );

        var additional = Measure(many) - Measure(none);

        // Rendering the full name of an attribute class takes more than a hundred bytes, twice per attribute.
        _ = await Assert.That(additional).IsLessThan(count * 16L);

        long Measure(Compilation compilation)
        {
            // The first run binds the attributes and loads the symbols; the minimum leaves out unrelated noise.
            _ = IntegrationDetector.Detect(compilation, cancellationToken);
            var min = long.MaxValue;
            for (var round = 0; round < 5; round++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                _ = IntegrationDetector.Detect(compilation, cancellationToken);
                min = Math.Min(min, GC.GetAllocatedBytesForCurrentThread() - before);
            }

            return min;
        }
    }

    private static string SwitchesOfAnotherNamespace(string switches) =>
        "[assembly: Other.IdAutoGeneration(false)]\n[assembly: Other.IdGuidGeneration(1)]\n"
        + switches
        + """
            namespace Other
            {
                sealed class IdAutoGenerationAttribute : System.Attribute { public IdAutoGenerationAttribute(bool enabled) { } }
                sealed class IdGuidGenerationAttribute : System.Attribute { public IdGuidGenerationAttribute(int kind) { } }
            }
            """;

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesDetectionCachedOrUnchanged(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = Create("", [Reference(EntityFrameworkReference)], cancellationToken)
            .AddSyntaxTrees(TestSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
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
    public async Task Pipeline_RelevantReferenceAddedAndRemoved_ChangesDetectedIntegrations(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = Reference(SystemTextJsonReference);
        var without = Create("", [], cancellationToken);
        var with = without.AddReferences(reference);
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(without, cancellationToken);

        driver = driver.RunGenerators(with, cancellationToken);
        var added = driver.GetRunResult().Results.Single();
        driver = driver.RunGenerators(without, cancellationToken);
        var removed = driver.GetRunResult().Results.Single();

        _ = await Assert.That(DetectedOf(added)).IsEqualTo(Integrations.SystemTextJson);
        _ = await Assert
            .That(Reasons(added, TrackingNames.Integrations))
            .IsEquivalentTo([IncrementalStepRunReason.Modified]);
        _ = await Assert.That(DetectedOf(removed)).IsEqualTo(Integrations.None);
        _ = await Assert
            .That(Reasons(removed, TrackingNames.Integrations))
            .IsEquivalentTo([IncrementalStepRunReason.Modified]);
    }

    [Test]
    public async Task Pipeline_IrrelevantReferenceAdded_KeepsIntegrationsUnchanged(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var without = Create("", [Reference(EntityFrameworkReference)], cancellationToken);
        var with = without.AddReferences(Reference(MicrosoftOpenApiLibraryReference));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(without, cancellationToken);

        var result = driver.RunGenerators(with, cancellationToken).GetRunResult().Results.Single();

        _ = await Assert
            .That(Reasons(result, TrackingNames.Integrations))
            .IsEquivalentTo([IncrementalStepRunReason.Unchanged]);
        _ = await Assert.That(DetectedOf(result)).IsEqualTo(Integrations.EntityFramework);
    }

    // Every combination of the referenced libraries and of the same types declared in source must match the
    // compilation-wide lookup, including the case where source and a reference both declare a type. One case per
    // source mask loops over all reference masks, so the run does not materialize one test per combination; a
    // failure names every combination that differs.
    [Test]
    [MethodDataSource(nameof(DeclaredCombinations))]
    public async Task Detection_EveryReferenceAndSourceCombination_MatchesCompilationWideLookup(
        int declaredInSource,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = string.Concat(
            _all.Where(entry => ((Integrations)declaredInSource).HasFlag(entry.Flag)).Select(entry => entry.Source)
        );
        var mismatches = new List<string>();

        for (var referenced = 0; referenced < ReferenceMaskCount; referenced++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var references = _cachedReferences
                .Where((_, index) => ((Integrations)referenced).HasFlag(_all[index].Flag))
                .ToArray();
            var compilation = Create(source, references, cancellationToken);
            var expected = Integrations.None;
            foreach (var (flag, name) in _names)
            {
                if (compilation.GetTypeByMetadataName(name) is not null)
                {
                    expected |= flag;
                }
            }

            var actual = IntegrationDetector.Detect(compilation, cancellationToken).Detected;

            if (actual != expected)
            {
                mismatches.Add(
                    $"referenced={(Integrations)referenced} ({referenced}), declared={(Integrations)declaredInSource} ({declaredInSource}): expected {expected}, detected {actual}"
                );
            }
        }

        _ = await Assert.That(mismatches).IsEmpty();
    }

    // Behavior change: only the home assembly counts. The same type in an assembly of another name used to be found
    // by the compilation-wide lookup and is not detected now.
    [Test]
    [Arguments(EntityFrameworkReference)]
    [Arguments(SystemTextJsonReference)]
    [Arguments(TypeConverterReference)]
    [Arguments(NewtonsoftJsonReference)]
    [Arguments(OpenApiReference)]
    [Arguments(NSwagReference)]
    [Arguments(SwashbuckleReference)]
    [Arguments(DapperReference)]
    [Arguments(MessagePackReference)]
    [Arguments(OrleansReference)]
    [Arguments(SerilogReference)]
    public async Task Detection_TypeInDifferentlyNamedAssembly_IsNotDetected(
        string referenceSource,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = GeneratorHarness.CreateReference("Vendor.Copy", referenceSource, cancellationToken);

        var settings = Detect("", [reference], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
    }

    // Behavior change: a type that a home assembly only forwards to an assembly of another name is not detected,
    // although the compilation-wide lookup found it in the assembly that defines it.
    [Test]
    public async Task Detection_TypeForwardedFromHomeAssembly_IsNotDetected(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var implementation = GeneratorHarness.CreateReference(
            "Vendor.Implementation",
            SystemTextJsonReference,
            cancellationToken
        );
        var facade = GeneratorHarness
            .CreateCompilation(
                "System.Text.Json",
                "[assembly: System.Runtime.CompilerServices.TypeForwardedTo(typeof(System.Text.Json.Serialization.JsonConverter<>))]",
                [implementation],
                cancellationToken
            )
            .ToMetadataReference();

        var settings = Detect("", [facade, implementation], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
    }

    // Swashbuckle.AspNetCore 9 and older describe schemas with Microsoft.OpenApi 1 (Microsoft.OpenApi.Models.OpenApiSchema).
    // The generated code is written for Microsoft.OpenApi 2 and later, so those versions get no integration.
    [Test]
    public async Task Detection_SwashbuckleWithMicrosoftOpenApi1Shape_IsNotDetected(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = Detect("", [Reference(SwashbuckleReferences.Legacy)], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
    }

    [Test]
    public async Task Detection_SwashbuckleOptionsWithoutMapTypeExtensions_IsNotDetected(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = Reference("namespace Swashbuckle.AspNetCore.SwaggerGen { public class SwaggerGenOptions { } }");

        var settings = Detect("", [reference], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
    }

    [Test]
    public async Task Detection_DapperWithoutTypeHandler_IsNotDetected(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = GeneratorHarness.CreateReference(
            "Dapper",
            "namespace Dapper { public static class SqlMapper { } }",
            cancellationToken
        );

        var settings = Detect("", [reference], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.None);
    }

    // The reference assemblies of netstandard2.0 and the .NET Framework define TypeConverter outside of its home
    // assembly, so those names count as well.
    [Test]
    [Arguments("netstandard")]
    [Arguments("System")]
    public async Task Detection_TypeConverterInFrameworkFacadeAssembly_IsDetected(
        string assemblyName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = GeneratorHarness.CreateReference(assemblyName, TypeConverterReference, cancellationToken);

        var settings = Detect("", [reference], cancellationToken);

        _ = await Assert.That(settings.Detected).IsEqualTo(Integrations.TypeConverter);
    }

    public static IEnumerable<Func<int>> DeclaredCombinations() =>
        _declaredCombinations.Select(declared => (Func<int>)(() => declared));

    private static readonly int[] _declaredCombinations =
    [
        0,
        1,
        2,
        5,
        15,
        16,
        31,
        32,
        63,
        64,
        127,
        128,
        255,
        256,
        511,
        512,
        1023,
        1024,
        2047,
    ];

    private static readonly (Integrations Flag, string Name)[] _names =
    [
        (Integrations.EntityFramework, "Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter"),
        (Integrations.SystemTextJson, "System.Text.Json.Serialization.JsonConverter`1"),
        (Integrations.TypeConverter, "System.ComponentModel.TypeConverter"),
        (Integrations.OpenApi, "Microsoft.AspNetCore.OpenApi.OpenApiOptions"),
        (Integrations.NSwag, "NJsonSchema.Generation.JsonSchemaGeneratorSettings"),
        (Integrations.Swashbuckle, "Microsoft.Extensions.DependencyInjection.SwaggerGenOptionsExtensions"),
        (Integrations.Dapper, "Dapper.SqlMapper+TypeHandler`1"),
        (Integrations.MessagePack, "MessagePack.Formatters.IMessagePackFormatter`1"),
        (Integrations.Orleans, "Orleans.Serialization.Codecs.IFieldCodec`1"),
        (Integrations.NewtonsoftJson, "Newtonsoft.Json.JsonConverter"),
        (Integrations.Serilog, "Serilog.LoggerConfiguration"),
    ];

    private static List<IncrementalStepRunReason> Reasons(GeneratorRunResult result, string step) =>
        [.. result.TrackedSteps[step].SelectMany(s => s.Outputs).Select(o => o.Reason)];

    private static Integrations DetectedOf(GeneratorRunResult result) =>
        ((IntegrationSettings)result.TrackedSteps[TrackingNames.Integrations].Single().Outputs.Single().Value).Detected;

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

    private const string SchemaExporter =
        "namespace System.Text.Json.Schema { public sealed class JsonSchemaExporterOptions { } }";

    [Test]
    public async Task Detect_ExporterInSystemTextJsonReference_HasJsonSchemaExporter(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = GeneratorHarness.CreateReference("System.Text.Json", SchemaExporter, cancellationToken);

        var settings = Detect("", [reference], cancellationToken);

        _ = await Assert.That(settings.HasJsonSchemaExporter).IsTrue();
    }

    [Test]
    public async Task Detect_ExporterOnlyInSource_HasJsonSchemaExporter(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = GeneratorHarness.CreateReference("System.Text.Json", "", cancellationToken);

        var settings = IntegrationDetector.Detect(
            GeneratorHarness.CreateCompilation("Synthetic", SchemaExporter, [reference], cancellationToken),
            cancellationToken
        );

        _ = await Assert.That(settings.HasJsonSchemaExporter).IsTrue();
    }

    [Test]
    public async Task Detect_NoExporter_HasNoJsonSchemaExporter(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The type counts only in the reference of that name.
        MetadataReference[] references =
        [
            GeneratorHarness.CreateReference("System.Text.Json", "", cancellationToken),
            GeneratorHarness.CreateReference("Other", SchemaExporter, cancellationToken),
        ];

        var settings = Detect("", references, cancellationToken);

        _ = await Assert.That(settings.HasJsonSchemaExporter).IsFalse();
    }

    [Test]
    public async Task Equals_DifferentJsonSchemaExporter_NotEqual()
    {
        var without = new IntegrationSettings(Integrations.SystemTextJson, true);

        _ = await Assert.That(without with { HasJsonSchemaExporter = true }).IsNotEqualTo(without);
    }

    private static CompilationReference Reference(string source) => GeneratorHarness.CreateReference(source);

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
