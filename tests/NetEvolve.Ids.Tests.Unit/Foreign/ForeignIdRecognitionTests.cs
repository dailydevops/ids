namespace NetEvolve.Ids.Tests.Unit.Foreign;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Integration;
using NetEvolve.Ids.Tests.Unit.Generator;
using NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>
/// Which types of a referenced assembly count as generated IDs: the attribute of their own assembly and the public shape of the
/// generated code, read from compiled metadata like a build does.
/// </summary>
public class ForeignIdRecognitionTests
{
    [Test]
    [Arguments("[Id<int>] public partial struct Good;", "Good", true)]
    [Arguments("[Id<System.Guid>] public partial struct Good;", "Good", true)]
    [Arguments("[Id<string>] public partial struct Good;", "Good", true)]
    [Arguments("public class Good;", "Good", false)]
    [Arguments("public struct Good;", "Good", false)]
    [Arguments("[Id<int>] public partial struct Good<T>;", "Good`1", false)]
    [Arguments("[Id<int>] public partial record struct Good;", "Good", false)]
    [Arguments("[Id<decimal>] public partial struct Good;", "Good", false)]
    [Arguments("[Id<int>] public struct Good;", "Good", false)]
    [Arguments("[Id<int>] internal partial struct Good;", "Good", false)]
    [Arguments("public partial class Outer<T> { [Id<int>] public partial struct Good; }", "Outer`1+Good", false)]
    [Arguments("public partial class Outer { [Id<int>] public partial struct Good; }", "Outer+Good", true)]
    public async Task Create_RecognizesTheGeneratedShapeOnly(
        string declaration,
        string metadataName,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = Recognize($"using NetEvolve.Ids;\n{declaration}", metadataName, [], "Infra", cancellationToken);

        _ = await Assert.That(model is not null).IsEqualTo(expected);
    }

    [Test]
    public async Task Create_NestedId_KeepsTheContainingTypesAndNamesItsHolderByTheWholePath(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = Recognize(
            "using NetEvolve.Ids;\nnamespace Domain { public partial class Outer { [Id<long>] public partial struct OrderId; } }",
            "Domain.Outer+OrderId",
            [],
            "Infra",
            cancellationToken
        )!;

        _ = await Assert.That(model.ContainingTypes.AsImmutableArray().Select(t => t.Name)).IsEquivalentTo(["Outer"]);
        _ = await Assert.That(model.IsForeign).IsTrue();
        _ = await Assert.That(model.BackingType).IsEqualTo("long");
        _ = await Assert.That(GeneratedSource.GetTypeName(model)).IsEqualTo("global::Domain.Outer.OrderId");
        _ = await Assert
            .That(GeneratedSource.GetOwnerName(model, Integrations.Dapper))
            .IsEqualTo("global::NetEvolve.Ids.ForeignIds.Domain_Outer_OrderId");
    }

    [Test]
    public async Task Create_NamesWithUnderscores_GetDistinctHolders(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var first = Recognize(
            "using NetEvolve.Ids;\nnamespace A.B_C { [Id<int>] public partial struct X; }",
            "A.B_C.X",
            [],
            "Infra",
            cancellationToken
        )!;
        var second = Recognize(
            "using NetEvolve.Ids;\nnamespace A_B.C { [Id<int>] public partial struct X; }",
            "A_B.C.X",
            [],
            "Infra",
            cancellationToken
        )!;

        _ = await Assert
            .That(GeneratedSource.GetOwnerName(first, Integrations.Dapper))
            .IsNotEqualTo(GeneratedSource.GetOwnerName(second, Integrations.Dapper));
    }

    [Test]
    public async Task Create_UlidId_IsRecognizedWithItsBackingType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = Recognize(
            "using NetEvolve.Ids;\n[Id<ByteAether.Ulid.Ulid>] public partial struct Good;",
            "Good",
            [.. MessagePackReferences.Ulid()],
            "Infra",
            cancellationToken
        )!;

        _ = await Assert.That(model.BackingIsUlid).IsTrue();
        _ = await Assert.That(model.BackingType).IsEqualTo("global::ByteAether.Ulid.Ulid");
    }

    [Test]
    public async Task Create_InternalId_IsRecognizedOnlyForAFriendAssembly(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Source =
            "using NetEvolve.Ids;\n[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Friend\")]\n[Id<int>] internal partial struct Good;";

        var friend = Recognize(Source, "Good", [], "Friend", cancellationToken);
        var stranger = Recognize(Source, "Good", [], "Stranger", cancellationToken);

        _ = await Assert.That(friend?.Accessibility).IsEqualTo(Accessibility.Internal);
        _ = await Assert.That(stranger).IsNull();
    }

    [Test]
    public async Task Create_UsesTheNestedTypesOfTheDeclaringAssemblyAndKeepsTheConvertersOfTheUser(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        MetadataReference[] stubs =
        {
            GeneratorHarness.CreateReference(MessagePackReferences.Current, cancellationToken),
            GeneratorHarness.CreateReference(OrleansReferences.Current, cancellationToken),
            GeneratorHarness.CreateFileReference(typeof(System.Text.Json.JsonSerializer).Assembly.Location),
        };
        const string Source = """
            using NetEvolve.Ids;
            using System.Text.Json;
            using System.Text.Json.Serialization;

            // Only the System.Text.Json converter is generated; the stubs of the other libraries only stand in for their attributes.
            [assembly: IdAutoGeneration(false)]
            [assembly: IdSupportSystemTextJson]

            // The generator adds its own nested converter and the attribute that names it.
            [Id<int>] public partial struct Generated;

            // The converter of the user wins over the generated one.
            [Id<int>, JsonConverter(typeof(OwnConverter))] public partial struct OwnJson;

            public sealed class OwnConverter : JsonConverter<OwnJson>
            {
                public override OwnJson Read(ref Utf8JsonReader reader, System.Type typeToConvert, JsonSerializerOptions options) => default;
                public override void Write(Utf8JsonWriter writer, OwnJson value, JsonSerializerOptions options) { }
            }

            // The formatter of the user: once a nested type, once a type elsewhere.
            [Id<int>, MessagePack.MessagePackFormatter(typeof(NestedFormatter.MessagePackFormatter))]
            public partial struct NestedFormatter
            {
                public sealed class MessagePackFormatter : MessagePack.Formatters.IMessagePackFormatter<NestedFormatter> { }
            }

            [Id<int>, MessagePack.MessagePackFormatter(typeof(OtherFormatter))]
            public partial struct OwnFormatter;

            public sealed class OtherFormatter { }

            [Id<int>, Orleans.GenerateSerializer] public partial struct OwnOrleans;
            """;
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            Source,
            stubs,
            cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            string.Empty,
            [.. stubs, MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );
        IdDeclaration Create(string name) =>
            ForeignIdFactory.Create(compilation, compilation.GetTypeByMetadataName(name)!)!;

        var generated = Create("Generated");
        var ownJson = Create("OwnJson");
        var nestedFormatter = Create("NestedFormatter");
        var ownFormatter = Create("OwnFormatter");
        var ownOrleans = Create("OwnOrleans");

        _ = await Assert.That(generated.HasJsonConverterAttribute).IsFalse();
        _ = await Assert.That(generated.ReusedIntegrations.HasFlag(Integrations.SystemTextJson)).IsTrue();
        _ = await Assert.That(ownJson.HasJsonConverterAttribute).IsTrue();
        _ = await Assert.That(nestedFormatter.HasMessagePackFormatterAttribute).IsFalse();
        _ = await Assert.That(nestedFormatter.ReusedIntegrations.HasFlag(Integrations.MessagePack)).IsTrue();
        _ = await Assert.That(ownFormatter.HasMessagePackFormatterAttribute).IsTrue();
        _ = await Assert.That(ownFormatter.ReusedIntegrations.HasFlag(Integrations.MessagePack)).IsFalse();
        _ = await Assert.That(ownOrleans.HasOrleansSerializerAttribute).IsTrue();
        // Nothing of the other integrations exists in the declaring assembly.
        _ = await Assert.That(generated.ReusedIntegrations.HasFlag(Integrations.EntityFramework)).IsFalse();
    }

    [Test]
    public async Task Request_ForAnUnresolvedType_IsLeftToTheCompiler(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Missing.OrderId>]",
            GeneratorHarness.EfCoreReferences(),
            cancellationToken
        );

        var result = GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();

        _ = await Assert
            .That(result.Diagnostics.Where(d => d.Id.StartsWith("NEID", StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(ForeignIdFactory.Collect(compilation, cancellationToken).AsImmutableArray()).IsEmpty();
    }

    private static IdDeclaration? Recognize(
        string domainSource,
        string metadataName,
        MetadataReference[] references,
        string infraName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            domainSource,
            references,
            cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            infraName,
            string.Empty,
            [.. references, MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );
        return ForeignIdFactory.Create(compilation, compilation.GetTypeByMetadataName(metadataName)!);
    }
}
