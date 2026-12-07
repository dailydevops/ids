namespace NetEvolve.Ids.Tests.Integration;

internal sealed class IntEnumerableEndpoint() : QueryEndpoint<EnumerableRequest>("/int-enumerable")
{
    protected override IEnumerable<object> Ids(EnumerableRequest request) => request.Ids.Cast<object>();
}
