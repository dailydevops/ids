namespace NetEvolve.Ids.Tests.Integration;

internal sealed class GuidListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsGuidId>>("/guid-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsGuidId> request) => request.Ids.Cast<object>();
}
