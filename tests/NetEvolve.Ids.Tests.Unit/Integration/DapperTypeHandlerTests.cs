namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class DapperTypeHandlerTests
{
    // The file of the ID, and a declaration that only the section of the handler in that file contains.
    private const string HandlerSuffix = ".Id.g.cs";
    private const string Section = "class DapperTypeHandler";
    private const string RegistrationHintName = "IdDapperTypeHandlerRegistration.g.cs";

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<int>] public partial struct OrderId; }", HandlerSuffix, cancellationToken);

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<System.Guid>] internal partial struct OrderId; }",
            HandlerSuffix,
            cancellationToken
        );

    [Test]
    public Task Snapshot_String(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<string>] public partial struct OrderId; }", HandlerSuffix, cancellationToken);

    [Test]
    public Task Snapshot_Ulid(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<ByteAether.Ulid.Ulid>] public partial struct OrderId; }",
            HandlerSuffix,
            cancellationToken
        );

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<ulong>] internal partial struct OrderId; } }",
            HandlerSuffix,
            cancellationToken
        );

    [Test]
    public Task Snapshot_Registration(CancellationToken cancellationToken) =>
        Snapshot(
            """
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                [Id<System.Guid>] internal partial struct CustomerId;
                public partial class Outer { [Id<long>] internal partial struct LineId; }
            }
            [Id<string>] partial struct GlobalId;
            """,
            RegistrationHintName,
            cancellationToken
        );

    [Test]
    public async Task Handler_DapperNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withDapper: false, cancellationToken);

        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Handler_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withDapper: true,
            cancellationToken
        );

        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Handler_AutoGenerationDisabled_ExplicitIdGetsHandlerAndRegistration(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportDapper] partial struct OrderId;\n[Id<int>] partial struct OtherId;",
            withDapper: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Single(s => s.HintName == "OrderId" + HandlerSuffix).SourceText.ToString())
            .Contains(Section);
        _ = await Assert
            .That(sources.Single(s => s.HintName == "OtherId" + HandlerSuffix).SourceText.ToString())
            .DoesNotContain(Section);
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(registration).Contains("global::OrderId.DapperTypeHandler");
        _ = await Assert.That(registration).DoesNotContain("OtherId");
    }

    [Test]
    public async Task Handler_InvalidId_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<int>] partial class BrokenId;",
            withDapper: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == "BrokenId" + HandlerSuffix)).IsFalse();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(registration).Contains("global::OrderId");
        _ = await Assert.That(registration).DoesNotContain("BrokenId");
    }

    [Test]
    public async Task Handler_NoValidId_GeneratesNoRegistration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withDapper: true, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == RegistrationHintName)).IsFalse();
    }

    // A nested type of the same name declared by the user wins, like the other generated nested types.
    [Test]
    public async Task Handler_UserDeclaredNestedType_IsNotGeneratedButRegistered(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId { public sealed class DapperTypeHandler : Dapper.SqlMapper.TypeHandler<OrderId> { public override void SetValue(System.Data.IDbDataParameter parameter, OrderId value) { } public override OrderId Parse(object value) => default; } }",
            withDapper: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Any(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsFalse();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(registration).Contains("new global::OrderId.DapperTypeHandler()");
    }

    [Test]
    [Arguments("Shop.Domain", "AddShopDomainIdTypeHandlers")]
    [Arguments("Acme-Shop.Core_1", "AddAcmeShopCore_1IdTypeHandlers")]
    [Arguments("Consumer", "AddConsumerIdTypeHandlers")]
    [Arguments("---", "AddIdTypeHandlers")]
    public async Task Registration_MethodName_CarriesTheReducedAssemblyName(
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
            .GeneratedSources.Single(s => s.HintName == RegistrationHintName)
            .SourceText.ToString();

        _ = await Assert.That(text).Contains(" " + expectedMethod + "(");
    }

    [Test]
    [SkipOnRoslyn44("the generated Dapper registration needs C# 12")]
    public async Task Handler_EveryBackingType_CompilesAgainstDapper(CancellationToken cancellationToken)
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
                GeneratorHarness
                    .CreateCompilation(
                        "Dapper",
                        DapperReferences.Current,
                        GeneratorHarness.EfCoreReferences(),
                        cancellationToken
                    )
                    .ToMetadataReference(),
                .. RealUlidReference(),
            ],
            cancellationToken
        );

        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity >= DiagnosticSeverity.Warning))
            .IsEmpty();
    }

    private static async Task Snapshot(string source, string hintSuffix, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sources = Generate(source, withDapper: true, cancellationToken);

        var generated = sources.Single(s => s.HintName.EndsWith(hintSuffix, StringComparison.Ordinal));

        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withDapper,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            withDapper ? [Reference(cancellationToken), UlidReference(cancellationToken)] : [],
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
        GeneratorHarness.CreateReference(DapperReferences.Current, cancellationToken);

    // The IDs of the Ulid type use its real members, so the compile test needs the library the test host loads.
    private static IEnumerable<MetadataReference> RealUlidReference() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) == "ByteAether.Ulid.dll")
            .Select(path => GeneratorHarness.CreateFileReference(path));

    private static CompilationReference UlidReference(CancellationToken cancellationToken) =>
        GeneratorHarness.CreateReference(
            "ByteAether.Ulid",
            "namespace ByteAether.Ulid { public readonly struct Ulid { } }",
            cancellationToken
        );
}
