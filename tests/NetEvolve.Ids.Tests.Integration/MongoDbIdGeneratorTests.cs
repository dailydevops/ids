namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using MongoDB.Bson.Serialization;

/// <summary>
/// An unset Guid or Ulid ID that is the <c>_id</c> of a document gets its value from <c>New()</c> when the driver inserts the document.
/// The driver finds the generator of a class through the registry (<c>BsonSerializer.RegisterIdGenerator</c>) when it builds the
/// class map, and a generator of the class map or of <c>[BsonId]</c> wins over it.
/// </summary>
public class MongoDbIdGeneratorTests
{
    [Test]
    public async Task Guid_UnsetId_GetsAValueFromNew(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, id) = IdOf(new MongoDbIdOnlyDocument<MongoDbGuidId>());

        _ = await Assert.That(generator).IsTypeOf<MongoDbGuidId.MongoDbIdGenerator>();
        _ = await Assert.That(generator!.IsEmpty(id)).IsTrue();
        var created = (MongoDbGuidId)generator.GenerateId(new object(), new object());
        _ = await Assert.That(created.IsEmpty).IsFalse();
        _ = await Assert.That(generator.IsEmpty(created)).IsFalse();
        _ = await Assert.That(created.Value.Version).IsEqualTo(7);
    }

    [Test]
    public async Task Ulid_UnsetId_GetsAValueFromNew(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, id) = IdOf(new MongoDbIdOnlyDocument<MongoDbUlidId>());

        _ = await Assert.That(generator).IsTypeOf<MongoDbUlidId.MongoDbIdGenerator>();
        _ = await Assert.That(generator!.IsEmpty(id)).IsTrue();
        var created = (MongoDbUlidId)generator.GenerateId(new object(), new object());
        _ = await Assert.That(created.IsEmpty).IsFalse();
        _ = await Assert.That(generator.IsEmpty(created)).IsFalse();
        _ = await Assert.That(created.Value).IsNotEqualTo(Ulid.Empty);
    }

    [Test]
    public async Task Guid_SetId_IsNotEmpty(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, id) = IdOf(new MongoDbIdOnlyDocument<MongoDbGuidId> { Id = MongoDbGuidId.New() });

        _ = await Assert.That(generator!.IsEmpty(id)).IsFalse();
        _ = await Assert.That(generator.IsEmpty(null!)).IsTrue();
    }

    // Only Guid and Ulid IDs can create a value.
    [Test]
    public async Task OtherBackingTypes_HaveNoGenerator(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();

        _ = await Assert.That(IdOf(new MongoDbIdOnlyDocument<MongoDbIntId>()).Generator).IsNull();
        _ = await Assert.That(IdOf(new MongoDbIdOnlyDocument<MongoDbLongId>()).Generator).IsNull();
        _ = await Assert.That(BsonSerializer.LookupIdGenerator(typeof(MongoDbStringId))).IsNull();
    }

    // The application registered a generator before it called the generated registration: it stays.
    [Test]
    public async Task RegisteredBeforeTheHelper_IsKept(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, _) = IdOf(new MongoDbIdOnlyDocument<MongoDbPresetGuidId>());

        _ = await Assert.That(generator).IsTypeOf<MongoDbUserIdGenerator>();
    }

    [Test]
    public async Task RegisteredAfterTheHelper_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, _) = IdOf(new MongoDbIdOnlyDocument<MongoDbLateGuidId>());

        _ = await Assert.That(generator).IsTypeOf<MongoDbUserIdGenerator>();
    }

    [Test]
    public async Task ConfiguredOnTheClassMap_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, _) = IdOf(new MongoDbIdOnlyDocument<MongoDbClassMapGuidId>());

        _ = await Assert.That(generator).IsTypeOf<MongoDbUserIdGenerator>();
    }

    [Test]
    public async Task ConfiguredWithBsonIdAttribute_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (generator, _) = IdOf(new MongoDbAttributeDocument());

        _ = await Assert.That(generator).IsTypeOf<MongoDbAttributeIdGenerator>();
    }

    // What the driver does on insert: it asks the serializer of the document for the ID, the generator and whether the ID is empty.
    private static (IIdGenerator? Generator, object? Id) IdOf<TDocument>(TDocument document)
        where TDocument : class
    {
        MongoDbConfiguration.Ensure();
        var provider = (IBsonIdProvider)BsonSerializer.LookupSerializer<TDocument>();
        return provider.GetDocumentId(document, out var id, out _, out var generator) ? (generator, id) : default;
    }
}
