namespace NetEvolve.Ids.Tests.Integration;

/// <summary>The generator of <c>[BsonId(IdGenerator = ...)]</c> needs a parameterless constructor.</summary>
public sealed class MongoDbAttributeIdGenerator() : MongoDbUserIdGenerator(typeof(MongoDbAttributeGuidId));
