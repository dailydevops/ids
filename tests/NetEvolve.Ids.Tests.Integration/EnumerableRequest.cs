namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class EnumerableRequest
{
    [QueryParam]
    public IEnumerable<FastEndpointsIntId> Ids { get; set; } = [];
}
