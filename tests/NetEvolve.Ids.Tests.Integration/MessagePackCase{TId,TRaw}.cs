namespace NetEvolve.Ids.Tests.Integration;

using System.Buffers;
using MessagePack;

/// <summary>An ID and its raw value in every shape: top level, nullable, collection element, dictionary key and property.</summary>
public sealed class MessagePackCase<TId, TRaw>(string name, TId id, TRaw raw) : MessagePackCase(name)
    where TId : struct
    where TRaw : notnull
{
    public override (string Id, string Raw)[] Compare(MessagePackSerializerOptions options) =>
        [
            (Hex(id, options), Hex(raw, options)),
            (Hex((TId?)id, options), Hex(raw, options)),
            (Hex((TId?)null, options), "C0"),
            (Hex(new List<TId> { id, id }, options), Hex(new List<TRaw> { raw, raw }, options)),
            (
                Hex(new Dictionary<TId, int> { [id] = 1 }, options),
                Hex(new Dictionary<TRaw, int> { [raw] = 1 }, options)
            ),
            (
                Hex(new MessagePackHolder<TId> { Id = id, Other = id }, options),
                Hex(new MessagePackHolder<TRaw> { Id = raw, Other = raw }, options)
            ),
        ];

    public override bool RoundTrips(MessagePackSerializerOptions options)
    {
        var dictionary = Back(new Dictionary<TId, int> { [id] = 7 }, options);
        var holder = Back(new MessagePackHolder<TId> { Id = id, Other = id }, options);
        var list = Back(new List<TId?> { id, null }, options);
        return Back(id, options).Equals(id)
            && Back((TId?)id, options).Equals(id)
            && Back((TId?)null, options) is null
            && dictionary[id] == 7
            && holder.Id.Equals(id)
            && holder.Other.Equals(id)
            && list is [var first, null]
            && first.Equals(id)
            && Back(new TId[] { id, id }, options).All(item => item.Equals(id));
    }

    public override long[] Allocations(MessagePackSerializerOptions options)
    {
        var idMap = new Dictionary<TId, TId> { [id] = id };
        var rawMap = new Dictionary<TRaw, TRaw> { [raw] = raw };
        var bytes = MessagePackSerializer.Serialize(rawMap, options);
        var buffer = new ArrayBufferWriter<byte>(256);
        return
        [
            Measure(() =>
            {
                buffer.Clear();
                MessagePackSerializer.Serialize(buffer, idMap, options);
            }),
            Measure(() =>
            {
                buffer.Clear();
                MessagePackSerializer.Serialize(buffer, rawMap, options);
            }),
            Measure(() => MessagePackSerializer.Deserialize<Dictionary<TId, TId>>(bytes, options)),
            Measure(() => MessagePackSerializer.Deserialize<Dictionary<TRaw, TRaw>>(bytes, options)),
        ];
    }

    private static string Hex<T>(T value, MessagePackSerializerOptions options) =>
        Convert.ToHexString(MessagePackSerializer.Serialize(value, options));

    private static T Back<T>(T value, MessagePackSerializerOptions options) =>
        MessagePackSerializer.Deserialize<T>(MessagePackSerializer.Serialize(value, options), options);

    // Generic serializer code over a user-defined struct boxes while it is unoptimized. One warm-up round absorbs one-time
    // caches and initialization. The runtime can still allocate a few bytes on the thread unrelated to the action, so the
    // cheapest of five rounds is taken and reported per operation: a one-off allocation disappears, a real per-operation
    // allocation does not.
    private static long Measure(Action action)
    {
        for (var i = 0; i < 100; i++)
        {
            action();
        }

        var min = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++)
            {
                action();
            }

            min = Math.Min(min, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        return min / 100;
    }
}
