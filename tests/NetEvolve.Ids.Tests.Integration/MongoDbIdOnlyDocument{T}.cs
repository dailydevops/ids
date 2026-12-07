namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A document that has nothing but its <c>_id</c>.</summary>
internal sealed class MongoDbIdOnlyDocument<T>
    where T : struct
{
    public T Id { get; set; }
}
