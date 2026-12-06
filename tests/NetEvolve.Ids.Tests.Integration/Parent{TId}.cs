namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

internal sealed class Parent<TId>
{
    public TId Id { get; set; } = default!;

    public string Name { get; set; } = string.Empty;
}
