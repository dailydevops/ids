namespace NetEvolve.Ids.Tests.Integration;

internal sealed class UlidListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsUlidId>>("/ulid-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsUlidId> request) => request.Ids.Cast<object>();
}
