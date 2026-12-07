namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Bson.Serialization.Attributes;

internal sealed class MongoDbAttributeDocument
{
    [BsonId(IdGenerator = typeof(MongoDbAttributeIdGenerator))]
    public MongoDbAttributeGuidId Id { get; set; }
}
