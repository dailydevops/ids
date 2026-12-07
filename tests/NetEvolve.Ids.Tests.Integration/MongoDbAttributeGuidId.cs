namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A Guid ID whose generator the application configures itself, see <see cref="MongoDbConfiguration"/>.</summary>
[Id<System.Guid>]
public readonly partial struct MongoDbAttributeGuidId;
