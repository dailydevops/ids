namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class ListRequest<T>
{
    [QueryParam]
    public List<T> Ids { get; set; } = [];
}
