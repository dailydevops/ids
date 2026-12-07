namespace NetEvolve.Ids.Tests.Integration;

internal sealed class LongListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsLongId>>("/long-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsLongId> request) => request.Ids.Cast<object>();
}
