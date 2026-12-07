namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Options;

/// <summary>One document shape, with an ID or its raw value in every place: as <c>_id</c>, as property, in a list and as dictionary key.</summary>
internal sealed class MongoDbDocument<T>
    where T : notnull
{
    public T Id { get; set; } = default!;

    public T Other { get; set; } = default!;

    public List<T> Items { get; set; } = [];

    // The driver stores a dictionary as a document only when its keys are strings, which is a property of the raw type too.
    [BsonDictionaryOptions(DictionaryRepresentation.ArrayOfDocuments)]
    public Dictionary<T, int> Map { get; set; } = [];
}
