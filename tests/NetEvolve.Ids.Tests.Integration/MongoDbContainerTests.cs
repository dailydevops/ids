namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Driver;

/// <summary>
/// An ID of every backing type through a MongoDB server in a container: stored as <c>_id</c>, property, list element and dictionary
/// key, found by LINQ and by filter, and stored as the BSON of the raw value. Needs Docker.
/// </summary>
public class MongoDbContainerTests
{
    [Test]
    [MethodDataSource(typeof(MongoDbBsonTests), nameof(MongoDbBsonTests.Cases))]
    public async Task Id_IsStoredFoundAndReadAsTheRawValue(MongoDbCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);
        var database = await MongoDbServer.GetDatabaseAsync(cancellationToken);

        var problem = await testCase.VerifyAsync(database, cancellationToken);

        _ = await Assert.That(problem).IsNull();
    }

    [Test]
    public async Task Guid_UnsetId_IsAssignedOnInsert(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var collection = (await MongoDbServer.GetDatabaseAsync(cancellationToken)).GetCollection<
            MongoDbIdOnlyDocument<MongoDbGuidId>
        >("c_" + Guid.NewGuid().ToString("N"));
        var document = new MongoDbIdOnlyDocument<MongoDbGuidId>();

        await collection.InsertOneAsync(document, cancellationToken: cancellationToken);

        _ = await Assert.That(document.Id.IsEmpty).IsFalse();
        using var cursor = await collection.FindAsync(d => d.Id == document.Id, cancellationToken: cancellationToken);
        var stored = await cursor.SingleAsync(cancellationToken);
        _ = await Assert.That(stored.Id).IsEqualTo(document.Id);
    }

    [Test]
    public async Task Ulid_UnsetId_IsAssignedOnInsert(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var collection = (await MongoDbServer.GetDatabaseAsync(cancellationToken)).GetCollection<
            MongoDbIdOnlyDocument<MongoDbUlidId>
        >("c_" + Guid.NewGuid().ToString("N"));
        var document = new MongoDbIdOnlyDocument<MongoDbUlidId>();

        await collection.InsertOneAsync(document, cancellationToken: cancellationToken);

        _ = await Assert.That(document.Id.IsEmpty).IsFalse();
        using var cursor = await collection.FindAsync(d => d.Id == document.Id, cancellationToken: cancellationToken);
        var stored = await cursor.SingleAsync(cancellationToken);
        _ = await Assert.That(stored.Id).IsEqualTo(document.Id);
    }

    [Test]
    public async Task Guid_UnsetIdWithGeneratorOfTheApplication_GetsItsValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var collection = (await MongoDbServer.GetDatabaseAsync(cancellationToken)).GetCollection<
            MongoDbIdOnlyDocument<MongoDbLateGuidId>
        >("c_" + Guid.NewGuid().ToString("N"));
        var document = new MongoDbIdOnlyDocument<MongoDbLateGuidId>();

        await collection.InsertOneAsync(document, cancellationToken: cancellationToken);

        _ = await Assert.That(document.Id.Value).IsEqualTo(MongoDbUserIdGenerator.UserValue);
    }
}
