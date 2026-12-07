namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Driver;
using Testcontainers.MongoDb;

/// <summary>Starts MongoDB once per test run, in the container of its own. Ryuk removes it when the run ends.</summary>
internal static class MongoDbServer
{
    private static readonly AsyncOnce<IMongoDatabase> Database = new(async ct =>
    {
        MongoDbConfiguration.Ensure();
        var container = new MongoDbBuilder( /* dockerimage */
            "mongo:8.0"
        ).Build();
        await container.StartAsync(ct);
        return new MongoClient(container.GetConnectionString()).GetDatabase("ids");
    });

    public static Task<IMongoDatabase> GetDatabaseAsync(CancellationToken cancellationToken) =>
        Database.GetAsync(cancellationToken);
}
