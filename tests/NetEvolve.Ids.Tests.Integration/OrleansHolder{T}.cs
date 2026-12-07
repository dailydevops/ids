namespace NetEvolve.Ids.Tests.Integration;

using Orleans;

/// <summary>A type with two members of the same type, used for an ID and for its raw value alike.</summary>
[GenerateSerializer]
public sealed class OrleansHolder<T>
{
    [Id(0)]
    public T Id { get; set; } = default!;

    [Id(1)]
    public T Other { get; set; } = default!;
}
