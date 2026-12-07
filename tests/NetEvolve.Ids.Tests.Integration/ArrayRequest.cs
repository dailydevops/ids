namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class ArrayRequest
{
    [QueryParam]
    public FastEndpointsIntId[] Ids { get; set; } = [];
}
