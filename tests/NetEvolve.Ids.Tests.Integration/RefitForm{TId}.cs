namespace NetEvolve.Ids.Tests.Integration;

public sealed class RefitForm<TId>
    where TId : struct
{
    public TId Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public RefitQuery<TId>? Inner { get; set; }

    public Dictionary<string, TId>? Map { get; init; }
}
