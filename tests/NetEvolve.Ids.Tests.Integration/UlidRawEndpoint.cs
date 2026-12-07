namespace NetEvolve.Ids.Tests.Integration;

internal sealed class UlidRawEndpoint() : QueryEndpoint<ListRequest<ByteAether.Ulid.Ulid>>("/ulid-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<ByteAether.Ulid.Ulid> request) => request.Ids.Cast<object>();
}
