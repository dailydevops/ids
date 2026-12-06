namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

internal sealed class Child<TId>
{
    public TId Id { get; set; } = default!;

    public TId ParentId { get; set; } = default!;

    public Parent<TId> Parent { get; set; } = null!;
}
