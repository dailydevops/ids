namespace NetEvolve.Ids.Tests.Integration;

internal sealed class IntArrayEndpoint() : QueryEndpoint<ArrayRequest>("/int-array")
{
    protected override IEnumerable<object> Ids(ArrayRequest request) => request.Ids.Cast<object>();
}
