namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A type with a nullable property.</summary>
public sealed class NewtonsoftJsonNullableHolder<T>
    where T : struct
{
    public T? Id { get; set; }
}
