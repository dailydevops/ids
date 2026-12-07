namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Driver;

/// <summary>One ID type that is stored with the MongoDB driver, next to its raw value.</summary>
public abstract class MongoDbCase(string name)
{
    public override string ToString() => name;

    /// <summary>The BSON of the ID and of the raw value for the same document, as hex strings of the bytes.</summary>
    public abstract (string Id, string Raw) Compare();

    /// <summary>Whether the document survives a round trip through BSON, and so does a nullable ID, null included.</summary>
    public abstract bool RoundTrips();

    /// <summary>
    /// The query text of the ID and of the raw value for an equality and a contains query on <c>_id</c>. Translating needs no server.
    /// </summary>
    public abstract (string Id, string Raw)[] Queries();

    /// <summary>The outcome of a dictionary with the default representation (a BSON document), for the ID and for the raw value.</summary>
    public abstract (string Id, string Raw) DictionaryAsDocument();

    /// <summary>Stores, finds and reads a document against a server. <see langword="null"/> when everything is as expected, else what is not.</summary>
    public abstract Task<string?> VerifyAsync(IMongoDatabase database, CancellationToken cancellationToken);
}
