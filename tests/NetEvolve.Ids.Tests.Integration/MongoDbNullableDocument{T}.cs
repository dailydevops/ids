namespace NetEvolve.Ids.Tests.Integration;

internal sealed class MongoDbNullableDocument<T>
    where T : struct
{
    public T? Value { get; set; }
}
