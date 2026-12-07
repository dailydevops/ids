namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A type with two properties of the same type, used for an ID and for its raw value alike.</summary>
public sealed class NewtonsoftJsonHolder<T>
{
    public T Id { get; set; } = default!;

    public T Other { get; set; } = default!;
}
