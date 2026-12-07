namespace NetEvolve.Ids.Tests.Integration;

internal sealed class IntRawEndpoint() : QueryEndpoint<ListRequest<int>>("/int-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<int> request) => request.Ids.Cast<object>();
}
