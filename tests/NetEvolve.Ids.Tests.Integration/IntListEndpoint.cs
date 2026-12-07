namespace NetEvolve.Ids.Tests.Integration;

internal sealed class IntListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsIntId>>("/int-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsIntId> request) => request.Ids.Cast<object>();
}
