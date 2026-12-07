namespace NetEvolve.Ids.Tests.Integration;

internal sealed class StringRawEndpoint() : QueryEndpoint<ListRequest<string>>("/string-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<string> request) => request.Ids.Cast<object>();
}
