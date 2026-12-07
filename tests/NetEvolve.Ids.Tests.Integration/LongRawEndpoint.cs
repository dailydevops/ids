namespace NetEvolve.Ids.Tests.Integration;

internal sealed class LongRawEndpoint() : QueryEndpoint<ListRequest<long>>("/long-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<long> request) => request.Ids.Cast<object>();
}
