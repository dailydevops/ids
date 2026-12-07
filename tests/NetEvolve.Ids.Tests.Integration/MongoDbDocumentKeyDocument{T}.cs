namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A dictionary with the default representation, which is a BSON document.</summary>
internal sealed class MongoDbDocumentKeyDocument<T>
    where T : notnull
{
    public Dictionary<T, int> Map { get; set; } = [];
}
