namespace NetEvolve.Ids.Tests.Integration;

internal sealed class StringListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsStringId>>("/string-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsStringId> request) =>
        request.Ids.Cast<object>();
}
