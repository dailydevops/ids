namespace NetEvolve.Ids.Tests.Integration;

/// <summary>An ID and its raw value in every shape: top level, nullable, collection element, dictionary key and member.</summary>
public sealed class OrleansCase<TId, TRaw>(string name, TId id, TRaw raw) : OrleansCase(name)
    where TId : struct, IEquatable<TId>
    where TRaw : notnull
{
    public override (string Id, string Raw)[] Compare(IServiceProvider services) =>
        [
            (Hex(services, id), Hex(services, raw)),
            (Hex(services, new List<TId> { id, id }), Hex(services, new List<TRaw> { raw, raw })),
            (
                Hex(services, new Dictionary<TId, TId> { [id] = id }),
                Hex(services, new Dictionary<TRaw, TRaw> { [raw] = raw })
            ),
            (
                Hex(services, new OrleansHolder<TId> { Id = id, Other = id }),
                Hex(services, new OrleansHolder<TRaw> { Id = raw, Other = raw })
            ),
        ];

    public override bool RoundTrips(IServiceProvider services)
    {
        var dictionary = OrleansSerializers.Back(services, new Dictionary<TId, TId> { [id] = id });
        var holder = OrleansSerializers.Back(services, new OrleansHolder<TId> { Id = id, Other = id });
        var list = OrleansSerializers.Back(services, new List<TId?> { id, null });
        return OrleansSerializers.Back(services, id).Equals(id)
            && OrleansSerializers.Back(services, (TId?)id).Equals(id)
            && OrleansSerializers.Back(services, (TId?)null) is null
            && dictionary[id].Equals(id)
            && holder.Id.Equals(id)
            && holder.Other.Equals(id)
            && list is [var first, null]
            && first.Equals(id)
            && OrleansSerializers.Back(services, new TId[] { id, id }).All(item => item.Equals(id));
    }

    public override bool Copies(IServiceProvider services)
    {
        var holder = OrleansSerializers.Copy(services, new OrleansHolder<TId> { Id = id, Other = id });
        var list = OrleansSerializers.Copy(services, new List<TId> { id, id });
        return OrleansSerializers.Copy(services, id).Equals(id)
            && holder.Id.Equals(id)
            && holder.Other.Equals(id)
            && list.All(item => item.Equals(id))
            && OrleansSerializers.Copy(services, new Dictionary<TId, TId> { [id] = id })[id].Equals(id);
    }

    private static string Hex<T>(IServiceProvider services, T value) =>
        Convert.ToHexString(OrleansSerializers.Bytes(services, value));
}
