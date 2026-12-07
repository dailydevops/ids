namespace NetEvolve.Ids.Tests.Integration;

using Orleans;

/// <summary>A grain that returns what it gets, so the IDs cross the wire between the client and the silo in both directions.</summary>
public interface IOrleansEchoGrain : IGrainWithIntegerKey
{
    Task<OrleansIntId> Echo(OrleansIntId id, CancellationToken cancellationToken);

    Task<OrleansStringId[]> EchoArray(OrleansStringId[] ids, CancellationToken cancellationToken);

    Task<OrleansHolder<OrleansGuidId>> EchoHolder(
        OrleansHolder<OrleansGuidId> holder,
        CancellationToken cancellationToken
    );

    Task<Dictionary<OrleansLongId, OrleansLongId>> EchoMap(
        Dictionary<OrleansLongId, OrleansLongId> map,
        CancellationToken cancellationToken
    );

    Task<OrleansIntId> Increment(OrleansIntId id, CancellationToken cancellationToken);
}
