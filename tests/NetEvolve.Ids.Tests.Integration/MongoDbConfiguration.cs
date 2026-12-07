namespace NetEvolve.Ids.Tests.Integration;

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

/// <summary>
/// What an application does once at startup. The BSON registries are process-wide and the tests run in parallel, so every test calls
/// <see cref="Ensure"/> and no test registers anything itself.
/// </summary>
internal static class MongoDbConfiguration
{
    private static readonly Lazy<bool> Configured = new(Configure);

    internal static void Ensure() => _ = Configured.Value;

    private static bool Configure()
    {
        // A generator the application registered before the helper stays.
        BsonSerializer.RegisterIdGenerator(
            typeof(MongoDbPresetGuidId),
            new MongoDbUserIdGenerator(typeof(MongoDbPresetGuidId))
        );

        IdMongoDbSerializerRegistration.AddNetEvolveIdsTestsIntegrationIdBsonSerializers();

        // A generator registered after the helper replaces the generated one, and so does one of a class map or of [BsonId].
        BsonSerializer.RegisterIdGenerator(
            typeof(MongoDbLateGuidId),
            new MongoDbUserIdGenerator(typeof(MongoDbLateGuidId))
        );
        _ = BsonClassMap.RegisterClassMap<MongoDbIdOnlyDocument<MongoDbClassMapGuidId>>(map =>
        {
            map.AutoMap();
            _ = map.IdMemberMap.SetIdGenerator(new MongoDbUserIdGenerator(typeof(MongoDbClassMapGuidId)));
        });

        // The representation of a Guid is the choice of the application. The helper above did not look the Guid serializer up,
        // so this registration does not fail with "there is already a serializer registered for type Guid".
        BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        return true;
    }
}
