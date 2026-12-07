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

    private const string NSwagReference =
        "namespace NJsonSchema.Generation { public class JsonSchemaGeneratorSettings { } }";

    private const string SwashbuckleReference = SwashbuckleReferences.Current;

    private const string DapperReference = DapperReferences.Current;
    private const string MessagePackReference = MessagePackReferences.Current;
    private const string OrleansReference = OrleansReferences.Current;
    private const string MongoDbReference = MongoDbReferences.Current;
    private const string NewtonsoftJsonReference =
        "namespace Newtonsoft.Json { public abstract class JsonConverter { } }";

    private const string ConventionHintName = "IdModelConfigurationBuilderExtensions.g.cs";

    private static readonly string[] _allReferences =
    [
        EntityFrameworkReference,
        SystemTextJsonReference,
        TypeConverterReference,
        OpenApiReference,
        NSwagReference,
        SwashbuckleReference,
        DapperReference,
        MessagePackReference,
        OrleansReference,
        MongoDbReference,
        NewtonsoftJsonReference,
    ];

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference, "EfCore")]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference, "SystemTextJson")]
    [Arguments("IdSupportTypeConverter", TypeConverterReference, "TypeConverter")]
    [Arguments("IdSupportNewtonsoftJson", NewtonsoftJsonReference, "NewtonsoftJson")]
    [Arguments("IdSupportMessagePack", MessagePackReference, "MessagePack")]
    [Arguments("IdSupportOrleans", OrleansReference, "Orleans")]
    [Arguments("IdSupportMongoDb", MongoDbReference, "MongoDb")]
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
    [Arguments("IdSupportOpenApi", OpenApiReference, null)]
    [Arguments("IdSupportNSwag", NSwagReference, null)]
    [Arguments("IdSupportSwashbuckle", SwashbuckleReference, null)]
    [Arguments("IdSupportDapper", DapperReference, "OrderId.Dapper.g.cs")]
    [Arguments("IdSupportMessagePack", MessagePackReference, "OrderId.MessagePack.g.cs")]
    [Arguments("IdSupportOrleans", OrleansReference, "OrderId.Orleans.g.cs")]
    [Arguments("IdSupportMongoDb", MongoDbReference, "OrderId.MongoDb.g.cs")]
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
    [Arguments("IdSupportNewtonsoftJson", "OrderId.NewtonsoftJson.g.cs", true)]
    [Arguments("IdSupportTypeConverter", "OrderId.TypeConverter.g.cs", false)]
    [Arguments("IdSupportNewtonsoftJson", "OrderId.NewtonsoftJson.g.cs", false)]
    [Arguments("IdSupportOpenApi", null, true)]
    [Arguments("IdSupportOpenApi", null, false)]
    [Arguments("IdSupportNSwag", null, true)]
    [Arguments("IdSupportSwashbuckle", null, true)]
    [Arguments("IdSupportDapper", null, true)]
    [Arguments("IdSupportMessagePack", "OrderId.MessagePack.g.cs", true)]
    [Arguments("IdSupportOrleans", "OrderId.Orleans.g.cs", true)]
    [Arguments("IdSupportMongoDb", "OrderId.MongoDb.g.cs", true)]
    [Arguments("IdSupportNSwag", null, false)]
    [Arguments("IdSupportSwashbuckle", null, false)]
    [Arguments("IdSupportDapper", null, false)]
    [Arguments("IdSupportMessagePack", "OrderId.MessagePack.g.cs", false)]
    [Arguments("IdSupportOrleans", "OrderId.Orleans.g.cs", false)]
    [Arguments("IdSupportMongoDb", "OrderId.MongoDb.g.cs", false)]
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
    [Arguments("IdSupportNewtonsoftJson", NewtonsoftJsonReference)]
    [Arguments("IdSupportOpenApi", OpenApiReference)]
    [Arguments("IdSupportNSwag", NSwagReference)]
    [Arguments("IdSupportSwashbuckle", SwashbuckleReference)]
    [Arguments("IdSupportDapper", DapperReference)]
    [Arguments("IdSupportMessagePack", MessagePackReference)]
    [Arguments("IdSupportOrleans", OrleansReference)]
    [Arguments("IdSupportMongoDb", MongoDbReference)]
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

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference, "EfCore")]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference, "SystemTextJson")]
    [Arguments("IdSupportTypeConverter", TypeConverterReference, "TypeConverter")]
    [Arguments("IdSupportNewtonsoftJson", NewtonsoftJsonReference, "NewtonsoftJson")]
    [Arguments("IdSupportMessagePack", MessagePackReference, "MessagePack")]
    [Arguments("IdSupportOrleans", OrleansReference, "Orleans")]
    [Arguments("IdSupportMongoDb", MongoDbReference, "MongoDb")]
    public async Task Assembly_AutoGenerationOff_GeneratesIntegrationForEveryId(
        string attribute,
        string reference,
        string suffix,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            $"[assembly: IdAutoGeneration(false)]\n[assembly: {attribute}]\n[Id<int>] partial struct OrderId;\n[Id<int>] partial struct LineId;",
            [reference],
            cancellationToken
        );

        var hintNames = sources.Select(s => s.HintName).ToList();
        _ = await Assert.That(hintNames).Contains($"OrderId.{suffix}.g.cs");
        _ = await Assert.That(hintNames).Contains($"LineId.{suffix}.g.cs");
        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task Assembly_AutoGenerationOff_EntityFramework_RegistersConventionForEveryId(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, _) = Run(
            "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportEntityFramework]\n[Id<int>] partial struct OrderId;\n[Id<int>] partial struct LineId;",
            [EntityFrameworkReference],
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == ConventionHintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.EfCoreValueConverter");
        _ = await Assert.That(text).Contains("global::LineId.EfCoreValueConverter");
    }

    [Test]
    public async Task Assembly_AutoGenerationOff_SystemTextJson_GeneratesRegistrationHelper(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, _) = Run(
            "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportSystemTextJson]\n[Id<int>] partial struct OrderId;",
            [SystemTextJsonReference],
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == "IdJsonSerializerOptionsExtensions.g.cs")).IsTrue();
    }

    [Test]
    public async Task Assembly_AutoGenerationOff_OpenApi_GeneratesTransformerExtension(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportOpenApi]\n[Id<int>] partial struct OrderId;",
            [OpenApiReference],
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == "IdOpenApiOptionsExtensions.g.cs")).IsTrue();
        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task Assembly_OtherIntegrationsStayOff(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, _) = Run(
            "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportTypeConverter]\n[Id<int>] partial struct OrderId;",
            _allReferences,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Select(s => s.HintName))
            .IsEquivalentTo(["OrderId.Id.g.cs", "OrderId.TypeConverter.g.cs"]);
    }

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference)]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference)]
    [Arguments("IdSupportOpenApi", OpenApiReference)]
    [Arguments("IdSupportNSwag", NSwagReference)]
    [Arguments("IdSupportSwashbuckle", SwashbuckleReference)]
    [Arguments("IdSupportDapper", DapperReference)]
    [Arguments("IdSupportMessagePack", MessagePackReference)]
    [Arguments("IdSupportOrleans", OrleansReference)]
    [Arguments("IdSupportMongoDb", MongoDbReference)]
    public async Task Assembly_AutoGenerationActiveAndLibraryDetected_WarnsRedundant(
        string attribute,
        string reference,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $"using NetEvolve.Ids;\n[assembly: {attribute}]\n[Id<int>] partial struct OrderId;";

        var (_, diagnostics) = Run(source, [reference], cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0008");
        _ = await Assert.That(diagnostic.Descriptor.DefaultSeverity).IsEqualTo(DiagnosticSeverity.Warning);
        ArgumentNullException.ThrowIfNull(attribute);
        await AssertLocation(diagnostic, source, attribute);
    }

    [Test]
    public async Task Assembly_RedundantWithoutAnyId_StillReportsOnce(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, diagnostics) = Run("[assembly: IdSupportSystemTextJson]", [SystemTextJsonReference], cancellationToken);

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0008"]);
    }

    // TypeConverter and Newtonsoft.Json are opt-in, so their attributes are never redundant while auto generation is on.
    [Test]
    [Arguments(
        "[assembly: IdSupportTypeConverter]\n[Id<int>] partial struct OrderId;",
        TypeConverterReference,
        "TypeConverter"
    )]
    [Arguments("[Id<int>] [IdSupportTypeConverter] partial struct OrderId;", TypeConverterReference, "TypeConverter")]
    [Arguments(
        "[assembly: IdSupportNewtonsoftJson]\n[Id<int>] partial struct OrderId;",
        NewtonsoftJsonReference,
        "NewtonsoftJson"
    )]
    [Arguments(
        "[Id<int>] [IdSupportNewtonsoftJson] partial struct OrderId;",
        NewtonsoftJsonReference,
        "NewtonsoftJson"
    )]
    public async Task OptIn_AutoGenerationActive_IsNotRedundant(
        string source,
        string reference,
        string suffix,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(source);

        var (sources, diagnostics) = Run(source, [reference], cancellationToken);

        _ = await Assert.That(diagnostics).IsEmpty();
        _ = await Assert.That(sources.Any(s => s.HintName == $"OrderId.{suffix}.g.cs")).IsTrue();
    }

    [Test]
    [Arguments("IdSupportEntityFramework", EntityFrameworkReference)]
    [Arguments("IdSupportSystemTextJson", SystemTextJsonReference)]
    [Arguments("IdSupportTypeConverter", TypeConverterReference)]
    [Arguments("IdSupportNewtonsoftJson", NewtonsoftJsonReference)]
    [Arguments("IdSupportOpenApi", OpenApiReference)]
    [Arguments("IdSupportNSwag", NSwagReference)]
    [Arguments("IdSupportSwashbuckle", SwashbuckleReference)]
    [Arguments("IdSupportDapper", DapperReference)]
    [Arguments("IdSupportMessagePack", MessagePackReference)]
    [Arguments("IdSupportOrleans", OrleansReference)]
    [Arguments("IdSupportMongoDb", MongoDbReference)]
    public async Task IdLevel_AlreadyRequestedByAssembly_WarnsRedundantOnIdAttribute(
        string attribute,
        string reference,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            $"using NetEvolve.Ids;\n[assembly: IdAutoGeneration(false)]\n[assembly: {attribute}]\n[Id<int>] [{attribute}] partial struct OrderId;";

        var (_, diagnostics) = Run(source, [reference], cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0008");
        ArgumentNullException.ThrowIfNull(attribute);
        var idLevel = source.IndexOf($"[{attribute}] partial", StringComparison.Ordinal) + 1;
        _ = await Assert.That(diagnostic.Location.SourceSpan.Start).IsEqualTo(idLevel);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(attribute.Length);
    }

    [Test]
    [Arguments("IdSupportEntityFramework", true)]
    [Arguments("IdSupportEntityFramework", false)]
    [Arguments("IdSupportSystemTextJson", true)]
    [Arguments("IdSupportSystemTextJson", false)]
    [Arguments("IdSupportTypeConverter", true)]
    [Arguments("IdSupportNewtonsoftJson", true)]
    [Arguments("IdSupportTypeConverter", false)]
    [Arguments("IdSupportNewtonsoftJson", false)]
    [Arguments("IdSupportOpenApi", true)]
    [Arguments("IdSupportOpenApi", false)]
    [Arguments("IdSupportNSwag", true)]
    [Arguments("IdSupportSwashbuckle", true)]
    [Arguments("IdSupportDapper", true)]
    [Arguments("IdSupportMessagePack", true)]
    [Arguments("IdSupportOrleans", true)]
    [Arguments("IdSupportMongoDb", true)]
    [Arguments("IdSupportNSwag", false)]
    [Arguments("IdSupportSwashbuckle", false)]
    [Arguments("IdSupportDapper", false)]
    [Arguments("IdSupportMessagePack", false)]
    [Arguments("IdSupportOrleans", false)]
    [Arguments("IdSupportMongoDb", false)]
    public async Task Assembly_LibraryNotReferenced_ReportsErrorOnceAndSkipsOnlyThatIntegration(
        string attribute,
        bool autoGeneration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            $"using NetEvolve.Ids;\n[assembly: IdAutoGeneration({(autoGeneration ? "true" : "false")})]\n[assembly: {attribute}]\n[Id<int>] partial struct OrderId;\n[Id<int>] partial struct LineId;";

        var (sources, diagnostics) = Run(source, [], cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0009");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        ArgumentNullException.ThrowIfNull(attribute);
        await AssertLocation(diagnostic, source, attribute);
        _ = await Assert.That(sources.Select(s => s.HintName)).IsEquivalentTo(["OrderId.Id.g.cs", "LineId.Id.g.cs"]);
    }

    [Test]
    [Arguments("IdSupportEntityFramework")]
    [Arguments("IdSupportSystemTextJson")]
    [Arguments("IdSupportTypeConverter")]
    [Arguments("IdSupportNewtonsoftJson")]
    [Arguments("IdSupportOpenApi")]
    [Arguments("IdSupportNSwag")]
    [Arguments("IdSupportSwashbuckle")]
    [Arguments("IdSupportDapper")]
    [Arguments("IdSupportMessagePack")]
    [Arguments("IdSupportOrleans")]
    [Arguments("IdSupportMongoDb")]
    public async Task IdLevel_RequestedByAssemblyToo_LibraryNotReferenced_ReportsErrorOnBothAttributes(
        string attribute,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(attribute);
        var source =
            $"using NetEvolve.Ids;\n[assembly: IdAutoGeneration(false)]\n[assembly: {attribute}]\n[Id<int>] [{attribute}] partial struct OrderId;";

        var (_, diagnostics) = Run(source, [], cancellationToken);

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0009", "NEID0009"]);
        var starts = diagnostics.Select(d => d.Location.SourceSpan.Start).Order().ToList();
        _ = await Assert
            .That(starts)
            .IsEquivalentTo([
                source.IndexOf(attribute, StringComparison.Ordinal),
                source.LastIndexOf(attribute, StringComparison.Ordinal),
            ]);
        _ = await Assert.That(diagnostics.All(d => d.Location.SourceSpan.Length == attribute.Length)).IsTrue();
    }

    [Test]
    public async Task Assembly_MissingLibraryForOneIntegration_DoesNotAffectOthers(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportEntityFramework]\n[assembly: IdSupportTypeConverter]\n[Id<int>] partial struct OrderId;",
            [TypeConverterReference],
            cancellationToken
        );

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0009"]);
        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId.TypeConverter.g.cs")).IsTrue();
        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId.EfCore.g.cs")).IsFalse();
    }

    // Newtonsoft.Json never asks a JsonConverter for a dictionary key, so the attribute brings the TypeConverter that reads it.
    [Test]
    [Arguments("[Id<int>] [IdSupportNewtonsoftJson] partial struct OrderId;", true)]
    [Arguments("[Id<int>] [IdSupportNewtonsoftJson] partial struct OrderId;", false)]
    [Arguments("[assembly: IdSupportNewtonsoftJson]\n[Id<int>] partial struct OrderId;", true)]
    [Arguments("[assembly: IdSupportNewtonsoftJson]\n[Id<int>] partial struct OrderId;", false)]
    public async Task NewtonsoftJson_Referenced_AlsoGeneratesTheTypeConverter(
        string source,
        bool autoGeneration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(source);

        var (sources, diagnostics) = Run(
            $"[assembly: IdAutoGeneration({(autoGeneration ? "true" : "false")})]\n{source}",
            [NewtonsoftJsonReference, TypeConverterReference],
            cancellationToken
        );

        var hintNames = sources.Select(s => s.HintName).ToList();
        _ = await Assert.That(hintNames).Contains("OrderId.NewtonsoftJson.g.cs");
        _ = await Assert.That(hintNames.Count(n => n == "OrderId.TypeConverter.g.cs")).IsEqualTo(1);
        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NewtonsoftJson_WithTypeConverterAttribute_GeneratesTheTypeConverterOnce(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[Id<int>] [IdSupportNewtonsoftJson] [IdSupportTypeConverter] partial struct OrderId;",
            [NewtonsoftJsonReference, TypeConverterReference],
            cancellationToken
        );

        _ = await Assert.That(sources.Count(s => s.HintName == "OrderId.TypeConverter.g.cs")).IsEqualTo(1);
        _ = await Assert.That(sources.Count(s => s.HintName == "OrderId.NewtonsoftJson.g.cs")).IsEqualTo(1);
        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NewtonsoftJson_NotRequested_TypeConverterStaysOptIn(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[Id<int>] partial struct OrderId;",
            [NewtonsoftJsonReference, TypeConverterReference],
            cancellationToken
        );

        _ = await Assert.That(sources.Select(s => s.HintName)).IsEquivalentTo(["OrderId.Id.g.cs"]);
        _ = await Assert.That(diagnostics).IsEmpty();
    }

    // Without the library the attribute is reported (NEID0009) and nothing is generated for it, the TypeConverter included:
    // it is not what the attribute asked for, and it would silently cost build time.
    [Test]
    public async Task NewtonsoftJson_NotReferenced_ReportsAndGeneratesNoTypeConverter(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[Id<int>] [IdSupportNewtonsoftJson] partial struct OrderId;",
            [TypeConverterReference],
            cancellationToken
        );

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0009"]);
        _ = await Assert.That(sources.Select(s => s.HintName)).IsEquivalentTo(["OrderId.Id.g.cs"]);
    }

    // The TypeConverter needs its home assembly (System.ComponentModel.TypeConverter, netstandard or System). When it is
    // absent, the generated code would not compile, so only the JsonConverter is generated; dictionary keys then cannot be read.
    [Test]
    public async Task NewtonsoftJson_WithoutTypeConverterAssembly_GeneratesOnlyTheJsonConverter(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (sources, diagnostics) = Run(
            "[Id<int>] [IdSupportNewtonsoftJson] partial struct OrderId;",
            [NewtonsoftJsonReference],
            cancellationToken
        );

        _ = await Assert
            .That(sources.Select(s => s.HintName))
            .IsEquivalentTo(["OrderId.Id.g.cs", "OrderId.NewtonsoftJson.g.cs"]);
        _ = await Assert.That(diagnostics).IsEmpty();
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
        var references = referenceSources.Select(r => GeneratorHarness.CreateReference(r));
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
