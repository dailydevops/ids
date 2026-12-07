namespace NetEvolve.Ids.Tests.Integration;

using Orleans;

public sealed class OrleansEchoGrain : Grain, IOrleansEchoGrain
{
    public Task<OrleansIntId> Echo(OrleansIntId id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(id);
    }

    public Task<OrleansStringId[]> EchoArray(OrleansStringId[] ids, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ids);
    }

    public Task<OrleansHolder<OrleansGuidId>> EchoHolder(
        OrleansHolder<OrleansGuidId> holder,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(holder);
    }

    public Task<Dictionary<OrleansLongId, OrleansLongId>> EchoMap(
        Dictionary<OrleansLongId, OrleansLongId> map,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(map);
    }

    public Task<OrleansIntId> Increment(OrleansIntId id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new OrleansIntId(id.Value + 1));
    }
}
