namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

/// <summary>
/// The generated BSON serializers through the real driver, without a server: an ID is stored as the raw value (a Ulid as 16 bytes of
/// binary data, see below) as <c>_id</c>, property, list element and dictionary key, and a query by an ID is the query by the raw value.
/// </summary>
public class MongoDbBsonTests
{
    private const string GuidText = "7f9619ff-8b86-d011-b42d-00c04fc964ff";
    private const string UlidText = "01ARZ3NDEKTSV4RRFFQ69G5FAV";

    // uint and ulong are in the range the driver can store: it writes them as int and long and fails above int.MaxValue and
    // long.MaxValue for the raw type as well.
    public static IEnumerable<Func<MongoDbCase>> Cases()
    {
        var ulid = Ulid.Parse(UlidText, null);
        yield return () => new MongoDbCase<MongoDbByteId, byte>("byte", new(200), 200);
        yield return () => new MongoDbCase<MongoDbSByteId, sbyte>("sbyte", new(-5), -5);
        yield return () => new MongoDbCase<MongoDbShortId, short>("short", new(-300), -300);
        yield return () => new MongoDbCase<MongoDbUShortId, ushort>("ushort", new(60_000), 60_000);
        yield return () => new MongoDbCase<MongoDbIntId, int>("int", new(42), 42);
        yield return () => new MongoDbCase<MongoDbUIntId, uint>("uint", new(2_000_000_000), 2_000_000_000);
        yield return () => new MongoDbCase<MongoDbLongId, long>("long", new(-5_000_000_000L), -5_000_000_000L);
        yield return () => new MongoDbCase<MongoDbULongId, ulong>("ulong", new(5_000_000_000UL), 5_000_000_000UL);
        yield return () => new MongoDbCase<MongoDbGuidId, Guid>("Guid", new(new Guid(GuidText)), new Guid(GuidText));
        yield return () => new MongoDbCase<MongoDbStringId, string>("string", new("alpha"), "alpha");
        // The driver knows no Ulid: it is stored as the 16 bytes, the same bytes as a byte array.
        yield return () => new MongoDbCase<MongoDbUlidId, byte[]>("Ulid", new(ulid), ulid.ToByteArray());
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_IsStoredAsTheRawValue(MongoDbCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);
        MongoDbConfiguration.Ensure();

        var (id, raw) = testCase.Compare();

        _ = await Assert.That(id).IsEqualTo(raw);
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_SurvivesARoundTrip(MongoDbCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.RoundTrips()).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Query_ByIdTranslatesLikeTheQueryByTheRawValue(
        MongoDbCase testCase,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        foreach (var (id, raw) in testCase.Queries())
        {
            _ = await Assert.That(id).IsEqualTo(raw);
            _ = await Assert.That(id).Contains("$match");
        }
    }

    // The driver stores a dictionary as a document only for string keys, an ID follows its raw value in that.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task DictionaryKey_AsDocumentBehavesLikeTheRawValue(
        MongoDbCase testCase,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        var (id, raw) = testCase.DictionaryAsDocument();

        _ = await Assert.That(id).IsEqualTo(raw);
    }

    [Test]
    public async Task DictionaryKey_StringIdIsStoredAsDocument(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();
        var map = new MongoDbDocumentKeyDocument<MongoDbStringId> { Map = { [new MongoDbStringId("alpha")] = 1 } };

        var document = map.ToBsonDocument();
        var back = BsonSerializer.Deserialize<MongoDbDocumentKeyDocument<MongoDbStringId>>(map.ToBson());

        _ = await Assert.That(document["Map"].AsBsonDocument["alpha"].AsInt32).IsEqualTo(1);
        _ = await Assert.That(back.Map[new MongoDbStringId("alpha")]).IsEqualTo(1);
    }

    [Test]
    public async Task Ulid_IsStoredAsBinaryDataOfItsSixteenBytes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();
        var ulid = Ulid.Parse(UlidText, null);

        var stored = new MongoDbIdOnlyDocument<MongoDbUlidId> { Id = new(ulid) }.ToBsonDocument()["_id"];

        _ = await Assert.That(stored.BsonType).IsEqualTo(BsonType.Binary);
        _ = await Assert.That(stored.AsBsonBinaryData.SubType).IsEqualTo(BsonBinarySubType.Binary);
        // Big-endian, starting with the timestamp, as in the converter of Entity Framework Core and the type handler of Dapper.
        _ = await Assert.That(stored.AsBsonBinaryData.Bytes).IsEquivalentTo(ulid.ToByteArray());
        _ = await Assert.That(stored.AsBsonBinaryData.Bytes.Length).IsEqualTo(16);
    }

    [Test]
    public async Task Guid_UsesTheRepresentationTheApplicationRegistered(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();

        var stored = new MongoDbIdOnlyDocument<MongoDbGuidId> { Id = new(new Guid(GuidText)) }.ToBsonDocument()["_id"];

        // The registration of the application is a GuidSerializer with the standard representation, see MongoDbConfiguration.
        _ = await Assert.That(stored.BsonType).IsEqualTo(BsonType.Binary);
        _ = await Assert.That(stored.AsBsonBinaryData.SubType).IsEqualTo(BsonBinarySubType.UuidStandard);
        _ = await Assert.That(stored.AsGuid).IsEqualTo(new Guid(GuidText));
    }

    [Test]
    public async Task NullableId_NullIsStoredAsNull(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();

        var document = new MongoDbNullableDocument<MongoDbIntId>().ToBsonDocument();

        _ = await Assert.That(document["Value"].IsBsonNull).IsTrue();
    }

    // A Ulid ID is binary data only: text is not read, and the reader of the driver refuses it.
    [Test]
    public async Task Ulid_FromTextInsteadOfBinaryData_IsRefused(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();
        var document = new BsonDocument { { "_id", UlidText } };

        _ = await Assert
            .That(() => BsonSerializer.Deserialize<MongoDbIdOnlyDocument<MongoDbUlidId>>(document))
            .Throws<FormatException>();
    }

    // The constructor of a string ID refuses null, and the driver reports that as a FormatException of the member. A default string ID
    // (its value is null) is therefore stored as null and cannot be read back, while a nullable one reads null as null.
    [Test]
    public async Task StringId_Null_IsRefusedUnlessNullable(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MongoDbConfiguration.Ensure();
        var document = new BsonDocument { { "_id", BsonNull.Value } };

        var stored = new MongoDbIdOnlyDocument<MongoDbStringId>().ToBsonDocument();

        _ = await Assert.That(stored["_id"].IsBsonNull).IsTrue();
        _ = await Assert
            .That(() => BsonSerializer.Deserialize<MongoDbIdOnlyDocument<MongoDbStringId>>(document))
            .Throws<FormatException>();
        var nullable = BsonSerializer.Deserialize<MongoDbNullableDocument<MongoDbStringId>>(
            new BsonDocument { { "Value", BsonNull.Value } }
        );
        _ = await Assert.That(nullable.Value).IsNull();
    }
}
