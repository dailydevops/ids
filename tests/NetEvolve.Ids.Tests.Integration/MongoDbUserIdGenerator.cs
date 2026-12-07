namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Bson.Serialization;

/// <summary>A generator the application configures itself. It always creates the same, recognizable value.</summary>
public class MongoDbUserIdGenerator(Type idType) : IIdGenerator
{
    public static readonly Guid UserValue = new("00000000-0000-0000-0000-00000000cafe");

    public object GenerateId(object container, object document) => Activator.CreateInstance(idType, UserValue)!;

    public bool IsEmpty(object id) => id is null || id.Equals(Activator.CreateInstance(idType));
}
