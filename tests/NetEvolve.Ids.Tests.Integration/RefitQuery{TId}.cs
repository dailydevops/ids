namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A query object with an ID property.</summary>
public sealed class RefitQuery<TId>
    where TId : struct
{
    public TId Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
