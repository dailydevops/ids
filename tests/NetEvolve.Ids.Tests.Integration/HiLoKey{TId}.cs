namespace NetEvolve.Ids.Tests.Integration;

internal sealed class HiLoKey<TId>
{
    public TId Id { get; set; } = default!;

    public string Name { get; set; } = string.Empty;
}
