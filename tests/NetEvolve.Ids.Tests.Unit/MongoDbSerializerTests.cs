namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

public class MongoDbSerializerTests
{
    private const string SerializerSuffix = ".MongoDb.g.cs";
    private const string RegistrationHintName = "IdMongoDbSerializerRegistration.g.cs";

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<int>] public partial struct OrderId; }", SerializerSuffix, cancellationToken);

    [Test]
    public Task Snapshot_String(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<string>] public partial struct OrderId; }", SerializerSuffix, cancellationToken);

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<System.Guid>] internal partial struct OrderId; }",
            SerializerSuffix,
            cancellationToken
        );

    [Test]
    public Task Snapshot_Ulid(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { [Id<ByteAether.Ulid.Ulid>] public partial struct OrderId; }",
            SerializerSuffix,
            cancellationToken
        );

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<ulong>] internal partial struct OrderId; } }",
            SerializerSuffix,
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
                [Id<ByteAether.Ulid.Ulid>] public partial struct EventId;
                public partial class Outer { [Id<long>] internal partial struct LineId; }
            }
            [Id<string>] partial struct GlobalId;
            """,
            RegistrationHintName,
            cancellationToken
        );

    [Test]
    public async Task Serializer_MongoDbNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withMongoDb: false, cancellationToken);

        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Serializer_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withMongoDb: true,
            cancellationToken
        );

        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Serializer_AutoGenerationDisabled_ExplicitIdGetsSerializerAndRegistration(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] [IdSupportMongoDb] partial struct OrderId;\n[Id<int>] partial struct OtherId;",
            withMongoDb: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Select(s => s.HintName)).Contains("OrderId" + SerializerSuffix);
        _ = await Assert.That(sources.Any(s => s.HintName == "OtherId" + SerializerSuffix)).IsFalse();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(registration).Contains("global::OrderId.MongoDbSerializer");
        _ = await Assert.That(registration).DoesNotContain("OtherId");
    }

    [Test]
    public async Task Serializer_InvalidId_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<int>] partial class BrokenId;",
            withMongoDb: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == "BrokenId" + SerializerSuffix)).IsFalse();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(registration).Contains("global::OrderId");
        _ = await Assert.That(registration).DoesNotContain("BrokenId");
    }

    [Test]
    public async Task Serializer_NoValidId_GeneratesNoRegistration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withMongoDb: true, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == RegistrationHintName)).IsFalse();
    }

    // The driver generates a value for an unset _id through an IIdGenerator; only IDs that can create a value get one.
    [Test]
    [Arguments("int", false)]
    [Arguments("long", false)]
    [Arguments("string", false)]
    [Arguments("System.Guid", true)]
    [Arguments("ByteAether.Ulid.Ulid", true)]
    public async Task IdGenerator_IsGeneratedForGuidAndUlidOnly(
        string backingType,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate($"[Id<{backingType}>] partial struct OrderId;", withMongoDb: true, cancellationToken);

        var text = sources.Single(s => s.HintName == "OrderId" + SerializerSuffix).SourceText.ToString();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(text.Contains("MongoDbIdGenerator", StringComparison.Ordinal)).IsEqualTo(expected);
        _ = await Assert
            .That(registration.Contains("new global::OrderId.MongoDbIdGenerator()", StringComparison.Ordinal))
            .IsEqualTo(expected);
    }

    // A nested type of the same name declared by the user wins, like the other generated nested types.
    [Test]
    public async Task Serializer_UserDeclaredNestedType_IsNotGeneratedButRegistered(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId { public sealed class MongoDbSerializer : MongoDB.Bson.Serialization.Serializers.SerializerBase<OrderId> { public override void Serialize(MongoDB.Bson.Serialization.BsonSerializationContext context, MongoDB.Bson.Serialization.BsonSerializationArgs args, OrderId value) { } public override OrderId Deserialize(MongoDB.Bson.Serialization.BsonDeserializationContext context, MongoDB.Bson.Serialization.BsonDeserializationArgs args) => default; } }",
            withMongoDb: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId" + SerializerSuffix)).IsFalse();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(registration).Contains("new global::OrderId.MongoDbSerializer()");
    }

    [Test]
    public async Task IdGenerator_UserDeclaredNestedType_OnlyTheSerializerIsGenerated(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<System.Guid>] partial struct OrderId { public sealed class MongoDbIdGenerator : MongoDB.Bson.Serialization.IIdGenerator { public object GenerateId(object container, object document) => New(); public bool IsEmpty(object id) => false; } }",
            withMongoDb: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == "OrderId" + SerializerSuffix).SourceText.ToString();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("class MongoDbSerializer");
        _ = await Assert.That(text).DoesNotContain("class MongoDbIdGenerator");
        _ = await Assert.That(registration).Contains("new global::OrderId.MongoDbIdGenerator()");
    }

    // A serializer attribute the user applied resolves through the driver itself; a registration would override it.
    [Test]
    public async Task Serializer_UserAppliedBsonSerializerAttribute_IsNeitherGeneratedNorRegistered(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<System.Guid>] [MongoDB.Bson.Serialization.Attributes.BsonSerializer(typeof(object))] partial struct OrderId;",
            withMongoDb: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == "OrderId" + SerializerSuffix).SourceText.ToString();
        var registration = sources.Single(s => s.HintName == RegistrationHintName).SourceText.ToString();
        _ = await Assert.That(text).DoesNotContain("class MongoDbSerializer");
        _ = await Assert.That(registration).DoesNotContain("TryRegisterSerializer");
        // The generator for the unset _id does not depend on the serializer.
        _ = await Assert.That(registration).Contains("new global::OrderId.MongoDbIdGenerator()");
    }

    [Test]
    public async Task Serializer_UserAppliedBsonSerializerAttributeOnIdWithoutGenerator_GeneratesNothing(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] [MongoDB.Bson.Serialization.Attributes.BsonSerializer(typeof(object))] partial struct OrderId;",
            withMongoDb: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == "OrderId" + SerializerSuffix)).IsFalse();
        _ = await Assert.That(sources.Any(s => s.HintName == RegistrationHintName)).IsFalse();
    }

    [Test]
    [Arguments("Shop.Domain", "AddShopDomainIdBsonSerializers")]
    [Arguments("Acme-Shop.Core_1", "AddAcmeShopCore_1IdBsonSerializers")]
    [Arguments("Consumer", "AddConsumerIdBsonSerializers")]
    [Arguments("---", "AddIdBsonSerializers")]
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
    public async Task Serializer_EveryBackingType_CompilesAgainstTheRealLibrary(CancellationToken cancellationToken)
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
            [.. MongoDbReferences.Real(), .. MongoDbReferences.Ulid()],
            cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        // Guard against a vacuous test: the library was detected and the code generated.
        _ = await Assert
            .That(
                driver
                    .GetRunResult()
                    .Results.Single()
                    .GeneratedSources.Count(s => s.HintName.EndsWith(SerializerSuffix, StringComparison.Ordinal))
            )
            .IsEqualTo(11);
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity >= DiagnosticSeverity.Warning))
            .IsEmpty();
    }

    private static async Task Snapshot(string source, string hintSuffix, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sources = Generate(source, withMongoDb: true, cancellationToken);

        var generated = sources.Single(s => s.HintName.EndsWith(hintSuffix, StringComparison.Ordinal));

        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withMongoDb,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            withMongoDb ? [Reference(cancellationToken), UlidReference(cancellationToken)] : [],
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
        GeneratorHarness.CreateReference(MongoDbReferences.Current, cancellationToken);

    private static CompilationReference UlidReference(CancellationToken cancellationToken) =>
        GeneratorHarness.CreateReference(
            "ByteAether.Ulid",
            "namespace ByteAether.Ulid { public readonly struct Ulid { } }",
            cancellationToken
        );
}
