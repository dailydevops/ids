namespace NetEvolve.Ids.Tests.Unit.Foreign;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids.Tests.Unit.Generator;
using NetEvolve.Ids.Tests.Unit.Integration;

public class ForeignIdGenerationTests
{
    private const string DomainSource =
        "using NetEvolve.Ids;\nnamespace Domain { [Id<int>] public partial struct OrderId; [Id<System.Guid>] public partial struct CustomerId; }";

    private const string Holder = "global::NetEvolve.Ids.ForeignIds.Domain_OrderId";

    private const string JsonStub =
        "namespace System.Text.Json.Serialization { public abstract class JsonConverter<T> { } }";

    private const string OpenApiStub = "namespace Microsoft.AspNetCore.OpenApi { public class OpenApiOptions { } }";

    private const string NSwagStub =
        "namespace NJsonSchema.Generation { public class JsonSchemaGeneratorSettings { } }";

    private const string ForeignHint = ".Foreign.";

    [Test]
    public async Task EfCore_RequestForForeignId_EmitsConverterIntoTheRequestingAssemblyAndRegistersIt(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (updated, result) = Run(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Domain.OrderId>]\n[Id<long>] public partial struct LocalId;",
            [.. GeneratorHarness.EfCoreReferences()],
            cancellationToken
        );

        var hints = result.GeneratedSources.Select(s => s.HintName).ToList();
        _ = await Assert.That(hints).Contains("Domain.OrderId.Foreign.g.cs");
        _ = await Assert.That(hints).DoesNotContain("Domain.CustomerId.Foreign.g.cs");
        var convention = result
            .GeneratedSources.Single(s => s.HintName == "IdModelConfigurationBuilderExtensions.g.cs")
            .SourceText.ToString();
        _ = await Assert
            .That(convention)
            .Contains($"Properties<global::Domain.OrderId>().HaveConversion<{Holder}.EfCoreValueConverter>()");
        _ = await Assert.That(convention).Contains("global::LocalId.EfCoreValueConverter");
        _ = await Assert.That(convention).DoesNotContain("CustomerId");
        _ = await Assert.That(Errors(updated, cancellationToken)).IsEmpty();
        _ = await Assert.That(result.Diagnostics).IsEmpty();
    }

    [Test]
    public async Task EfCore_ModelOfTheRequestingProject_MapsForeignIdsLikeTheRawValue(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var infra = "Infra" + Guid.NewGuid().ToString("N");
        var domainImage = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            DomainSource,
            cancellationToken: cancellationToken
        );
        // The image is loaded from memory, so the runtime does not find it by name on its own.
        var domainAssembly = Assembly.Load(domainImage);
        Assembly? Resolve(object? sender, ResolveEventArgs args) =>
            args.Name == domainAssembly.FullName ? domainAssembly : null;
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        var compilation = GeneratorHarness.CreateCompilation(
            infra,
            $$"""
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            [assembly: IdSupportEntityFramework<Domain.OrderId>]
            [assembly: IdSupportEntityFramework<Domain.CustomerId>]
            namespace Infra
            {
                public class Order
                {
                    public Domain.OrderId Id { get; set; }
                    public Domain.OrderId? Parent { get; set; }
                    public Domain.CustomerId Customer { get; set; }
                    public System.Collections.Generic.List<Domain.OrderId> Related { get; set; } = new();
                }
                public class Ctx : DbContext
                {
                    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
                        options.UseSqlite("Data Source=:memory:");
                    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
                        builder.Configure{{infra}}Ids();
                    protected override void OnModelCreating(ModelBuilder builder) =>
                        builder.Entity<Order>().Property(o => o.Id).ValueGeneratedNever();
                }
            }
            """,
            [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domainImage)],
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        try
        {
            var assembly = GeneratorHarness.Load(updated);
            var order = assembly.GetType("Infra.Order", throwOnError: true)!;
            using var context = (DbContext)
                Activator.CreateInstance(assembly.GetType("Infra.Ctx", throwOnError: true)!)!;

            var entity = context.Model.FindEntityType(order)!;

            foreach (
                var (name, provider, column) in new[]
                {
                    ("Id", typeof(int), "INTEGER"),
                    ("Parent", typeof(int), "INTEGER"),
                    ("Customer", typeof(Guid), "TEXT"),
                }
            )
            {
                var property = entity.FindProperty(name)!;
                _ = await Assert.That(property.GetValueConverter()!.ProviderClrType).IsEqualTo(provider);
                _ = await Assert.That(property.GetColumnType()).IsEqualTo(column);
            }

            _ = await Assert.That(entity.FindProperty("Related")!.IsPrimitiveCollection).IsTrue();
            _ = await Assert.That(entity.GetNavigations()).IsEmpty();
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyResolve -= Resolve;
        }
    }

    [Test]
    public async Task EfCore_BothProjectsRegisterTheIntegration_MapTheIdOnceWithTheConverterOfTheDeclaringProject(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domainName = "Domain" + Guid.NewGuid().ToString("N");
        var infra = "Infra" + Guid.NewGuid().ToString("N");
        // The declaring project references EF Core and generates the converter and its own registration. The registration
        // methods are internal, so the requesting project sees them through InternalsVisibleTo and calls both.
        var domainImage = GeneratorHarness.EmitDomain(
            domainName,
            $"using NetEvolve.Ids;\n[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"{infra}\")]\nnamespace Domain {{ [Id<int>] public partial struct OrderId; }}",
            GeneratorHarness.EfCoreReferences(),
            cancellationToken
        );
        var domainAssembly = Assembly.Load(domainImage);
        Assembly? Resolve(object? sender, ResolveEventArgs args) =>
            args.Name == domainAssembly.FullName ? domainAssembly : null;
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            var compilation = GeneratorHarness.CreateCompilation(
                infra,
                $$"""
                using Microsoft.EntityFrameworkCore;
                using NetEvolve.Ids;
                [assembly: IdSupportEntityFramework<Domain.OrderId>]
                namespace Infra
                {
                    public class Order { public Domain.OrderId Id { get; set; } }
                    public class Ctx : DbContext
                    {
                        protected override void OnConfiguring(DbContextOptionsBuilder options) =>
                            options.UseSqlite("Data Source=:memory:");
                        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
                            builder.Configure{{domainName}}Ids().Configure{{infra}}Ids();
                        protected override void OnModelCreating(ModelBuilder builder) =>
                            builder.Entity<Order>().Property(o => o.Id).ValueGeneratedNever();
                    }
                }
                """,
                [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domainImage)],
                cancellationToken
            );
            var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
            var assembly = GeneratorHarness.Load(updated);
            using var context = (DbContext)
                Activator.CreateInstance(assembly.GetType("Infra.Ctx", throwOnError: true)!)!;

            var property = context
                .Model.FindEntityType(assembly.GetType("Infra.Order", throwOnError: true)!)!
                .FindProperty("Id")!;

            _ = await Assert
                .That(property.GetValueConverter()!.GetType())
                .IsEqualTo(domainAssembly.GetType("Domain.OrderId+EfCoreValueConverter"));
            _ = await Assert.That(property.GetColumnType()).IsEqualTo("INTEGER");
            _ = await Assert.That(HasForeignSource(driver.GetRunResult().Results.Single())).IsFalse();
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyResolve -= Resolve;
        }
    }

    [Test]
    [Arguments(
        "IdSupportDapper",
        DapperReferences.Current,
        "DapperTypeHandler",
        "IdDapperTypeHandlerRegistration.g.cs",
        $"Add(new {Holder}.DapperTypeHandler());"
    )]
    [Arguments(
        "IdSupportMessagePack",
        MessagePackReferences.Current,
        "MessagePackFormatter",
        "IdMessagePackSerializerOptionsExtensions.g.cs",
        $"new {Holder}.MessagePackFormatter(),"
    )]
    [Arguments(
        "IdSupportOrleans",
        OrleansReferences.Current,
        "OrleansCodec",
        "IdOrleansTypeManifest.g.cs",
        $"typeof({Holder}.OrleansCodec)"
    )]
    [Arguments(
        "IdSupportSystemTextJson",
        JsonStub,
        "SystemTextJsonConverter",
        "IdJsonSerializerOptionsExtensions.g.cs",
        $"new {Holder}.SystemTextJsonConverter()"
    )]
    public async Task Integration_WithNestedConverter_EmitsItNextToTheRegistration(
        string attribute,
        string reference,
        string nested,
        string registrationHint,
        string expectedRegistration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, result) = Run(
            "Infra",
            $"using NetEvolve.Ids;\n[assembly: {attribute}<Domain.OrderId>]",
            [GeneratorHarness.CreateReference(reference, cancellationToken)],
            cancellationToken
        );

        var holder = result
            .GeneratedSources.Single(s => s.HintName == "Domain.OrderId.Foreign.g.cs")
            .SourceText.ToString();
        _ = await Assert.That(holder).Contains("namespace NetEvolve.Ids.ForeignIds");
        _ = await Assert.That(holder).Contains($"sealed class {nested}");
        _ = await Assert.That(holder).Contains("static partial class Domain_OrderId");
        _ = await Assert.That(holder).Contains("global::Domain.OrderId");
        _ = await Assert
            .That(result.GeneratedSources.Single(s => s.HintName == registrationHint).SourceText.ToString())
            .Contains(expectedRegistration);
        _ = await Assert.That(result.Diagnostics).IsEmpty();
    }

    [Test]
    [Arguments("IdSupportOpenApi", OpenApiStub, "IdOpenApiOptionsExtensions.g.cs", "typeof(global::Domain.OrderId)")]
    [Arguments("IdSupportNSwag", NSwagStub, "IdNSwagSchemaExtensions.g.cs", "typeof(global::Domain.OrderId)")]
    [Arguments(
        "IdSupportSwashbuckle",
        SwashbuckleReferences.Current,
        "IdSwashbuckleSchemaExtensions.g.cs",
        "MapType<global::Domain.OrderId>"
    )]
    [Arguments(
        "IdSupportSerilog",
        SerilogReferences.Current,
        "IdSerilogDestructuringRegistration.g.cs",
        "[typeof(global::Domain.OrderId)]"
    )]
    public async Task Integration_WithRegistrationOnly_ListsForeignAndLocalIds(
        string attribute,
        string reference,
        string registrationHint,
        string expectedRegistration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, result) = Run(
            "Infra",
            $"using NetEvolve.Ids;\n[assembly: {attribute}<Domain.OrderId>]\n[Id<long>] public partial struct LocalId;",
            [GeneratorHarness.CreateReference(reference, cancellationToken)],
            cancellationToken
        );

        var registration = result.GeneratedSources.Single(s => s.HintName == registrationHint).SourceText.ToString();
        _ = await Assert.That(registration).Contains(expectedRegistration);
        _ = await Assert.That(registration).Contains("global::LocalId");
        _ = await Assert.That(registration).DoesNotContain("CustomerId");
        _ = await Assert.That(HasForeignSource(result)).IsFalse();
        _ = await Assert.That(result.Diagnostics).IsEmpty();
    }

    [Test]
    public async Task SystemTextJson_RequestForForeignId_RegistersConverterAndSchemaAndCompiles(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        var (updated, result) = Run(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportSystemTextJson<Domain.OrderId>]\n[assembly: IdSupportSystemTextJson<Domain.CustomerId>]",
            [
                GeneratorHarness.CreateFileReference(typeof(System.Text.Json.JsonSerializer).Assembly.Location),
                GeneratorHarness.CreateFileReference(typeof(System.Text.Json.Nodes.JsonNode).Assembly.Location),
                GeneratorHarness.CreateFileReference(Path.Combine(runtime, "System.Collections.dll")),
                GeneratorHarness.CreateFileReference(Path.Combine(runtime, "System.Memory.dll")),
            ],
            cancellationToken
        );

        var converters = result
            .GeneratedSources.Single(s => s.HintName == "IdJsonSerializerOptionsExtensions.g.cs")
            .SourceText.ToString();
        _ = await Assert.That(converters).Contains($"new {Holder}.SystemTextJsonConverter()");
        _ = await Assert
            .That(converters)
            .Contains("new global::NetEvolve.Ids.ForeignIds.Domain_CustomerId.SystemTextJsonConverter()");
        var schemas = result
            .GeneratedSources.Single(s => s.HintName == "IdJsonSchemaExporterOptionsExtensions.g.cs")
            .SourceText.ToString();
        _ = await Assert.That(schemas).Contains("typeof(global::Domain.OrderId)");
        _ = await Assert.That(Errors(updated, cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Request_DeclaringAssemblyGeneratedTheIntegration_ReusesItsNestedTypeInsteadOfEmittingASecondOne(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainWithEf" + Guid.NewGuid().ToString("N"),
            DomainSource,
            GeneratorHarness.EfCoreReferences(),
            cancellationToken
        );

        var (updated, result) = Run(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Domain.OrderId>]",
            [.. GeneratorHarness.EfCoreReferences()],
            cancellationToken,
            domain
        );

        _ = await Assert.That(HasForeignSource(result)).IsFalse();
        var convention = result
            .GeneratedSources.Single(s => s.HintName == "IdModelConfigurationBuilderExtensions.g.cs")
            .SourceText.ToString();
        _ = await Assert.That(convention).Contains("HaveConversion<global::Domain.OrderId.EfCoreValueConverter>()");
        _ = await Assert.That(Errors(updated, cancellationToken)).IsEmpty();
    }

    [Test]
    [Arguments("[assembly: IdSupportEntityFramework<Domain.NotAnId>]", "Domain.NotAnId")]
    [Arguments("[assembly: IdSupportEntityFramework<LocalId>]\n[Id<int>] public partial struct LocalId;", "LocalId")]
    public async Task Request_TypeIsNoIdOfAReferencedAssembly_ReportsNeid0012AndGeneratesNothing(
        string request,
        string typeName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainPlain" + Guid.NewGuid().ToString("N"),
            "namespace Domain { public struct NotAnId { } }",
            cancellationToken: cancellationToken
        );

        var (_, result) = Run(
            "Infra",
            $"using NetEvolve.Ids;\n{request}",
            [.. GeneratorHarness.EfCoreReferences()],
            cancellationToken,
            domain
        );

        var diagnostic = result.Diagnostics.Single(d => d.Id == "NEID0012");
        _ = await Assert
            .That(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .Contains(typeName);
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert.That(diagnostic.Location.GetLineSpan().StartLinePosition.Line).IsEqualTo(1);
        _ = await Assert.That(HasForeignSource(result)).IsFalse();
        _ = await Assert
            .That(
                result.GeneratedSources.Any(s =>
                    s.HintName == "IdModelConfigurationBuilderExtensions.g.cs"
                    && s.SourceText.ToString().Contains("NotAnId", StringComparison.Ordinal)
                )
            )
            .IsFalse();
    }

    [Test]
    public async Task Request_LibraryNotReferenced_ReportsNeid0009AndGeneratesNothing(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, result) = Run(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Domain.OrderId>]",
            [],
            cancellationToken
        );

        _ = await Assert.That(result.Diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0009"]);
        _ = await Assert.That(HasForeignSource(result)).IsFalse();
    }

    [Test]
    public async Task Request_Duplicate_GeneratesOnce(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (updated, result) = Run(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Domain.OrderId>]\n[assembly: IdSupportEntityFramework<Domain.OrderId>]",
            [.. GeneratorHarness.EfCoreReferences()],
            cancellationToken
        );

        _ = await Assert
            .That(result.GeneratedSources.Count(s => s.HintName == "Domain.OrderId.Foreign.g.cs"))
            .IsEqualTo(1);
        _ = await Assert.That(Errors(updated, cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Request_GenericAssemblyAttribute_DoesNotRequestTheLocalIds(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (_, result) = Run(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportEntityFramework<Domain.OrderId>]\n[Id<long>] public partial struct LocalId;",
            [.. GeneratorHarness.EfCoreReferences()],
            cancellationToken
        );

        // The generic request names one foreign ID. It must not act as the assembly-wide request of the local IDs.
        _ = await Assert
            .That(result.GeneratedSources.Single(s => s.HintName == "LocalId.Id.g.cs").SourceText.ToString())
            .DoesNotContain("class EfCoreValueConverter");
        // A request for a foreign ID does not depend on the automatic generation.
        _ = await Assert
            .That(
                result.GeneratedSources.Single(s => s.HintName == "Domain.OrderId.Foreign.g.cs").SourceText.ToString()
            )
            .Contains("class EfCoreValueConverter");
        _ = await Assert.That(result.Diagnostics).IsEmpty();
    }

    private static bool HasForeignSource(GeneratorRunResult result) =>
        result.GeneratedSources.Any(s => s.HintName.Contains(ForeignHint, StringComparison.Ordinal));

    private static IEnumerable<Diagnostic> Errors(Compilation compilation, CancellationToken cancellationToken) =>
        compilation.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error);

    private static (Compilation Updated, GeneratorRunResult Result) Run(
        string assemblyName,
        string source,
        IEnumerable<MetadataReference> references,
        CancellationToken cancellationToken,
        byte[]? domain = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        domain ??= GeneratorHarness.EmitDomain("DomainAssembly", DomainSource, cancellationToken: cancellationToken);
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            source,
            [.. references, MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return (updated, driver.GetRunResult().Results.Single());
    }
}
