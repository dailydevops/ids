namespace NetEvolve.Ids.Tests.Integration;

internal sealed class GuidRawEndpoint() : QueryEndpoint<ListRequest<Guid>>("/guid-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<Guid> request) => request.Ids.Cast<object>();
}
