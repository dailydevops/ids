namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A result row Dapper fills by property, with an ID and a nullable ID column.</summary>
public sealed class DapperRow<TId>
    where TId : struct
{
    public TId Id { get; set; }

    public TId? Other { get; set; }
}
