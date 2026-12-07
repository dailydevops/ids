namespace NetEvolve.Ids.Tests.Integration;

/// <summary>The entity of <see cref="ForeignIdRow"/> written with raw values.</summary>
internal sealed class ForeignRawRow
{
    public int Id { get; set; }

    public int? Parent { get; set; }

    public Guid Customer { get; set; }

    public string Code { get; set; } = string.Empty;

    public List<int> Related { get; set; } = [];
}
