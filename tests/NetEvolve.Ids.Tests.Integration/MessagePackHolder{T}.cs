namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>A type with two properties of the same type, used for an ID and for its raw value alike.</summary>
[MessagePackObject]
public sealed class MessagePackHolder<T>
{
    [Key(0)]
    public T Id { get; set; } = default!;

    [Key(1)]
    public T Other { get; set; } = default!;
}
