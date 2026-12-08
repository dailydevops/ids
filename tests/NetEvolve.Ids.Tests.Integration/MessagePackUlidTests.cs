namespace NetEvolve.Ids.Tests.Integration;

using System.Buffers;
using ByteAether.Ulid;
using MessagePack;

/// <summary>
/// The standard resolvers of MessagePack have no formatter for a <see cref="Ulid"/>, so a raw Ulid cannot be serialized, and a
/// Ulid ID fails in the same way: its formatter delegates to the one of the raw type and adds no storage format of its own.
/// With a formatter for the Ulid in the resolver, the ID round-trips and writes exactly the bytes of the raw value.
/// </summary>
public class MessagePackUlidTests
{
    private static readonly MessagePackFormatterFactory UlidFactory = MessagePackFormatterFactory.Combine(
        new MessagePackUlidFormatterFactory(),
        MessagePackFormatterFactory.Default
    );

    private static readonly MessagePackSerializerOptions WithFormatter = new(
        MessagePackFormatterFactory.Combine(
            IdMessagePackFormatterFactories.CreateNetEvolveIdsTestsIntegrationIdFormatterFactory(),
            UlidFactory
        )
    );

    [Test]
    public async Task Ulid_WithoutFormatterInTheResolver_FailsLikeTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackCase.Options();

        var raw = await Assert
            .That(() => MessagePackSerializer.Serialize(Ulid.New()))
            .Throws<InvalidOperationException>();
        var id = await Assert
            .That(() => MessagePackSerializer.Serialize(MessagePackUlidId.New(), options))
            .Throws<InvalidOperationException>();

        // The formatter of the ID asks the resolver for the one of the Ulid and fails with the error of the raw value.
        _ = await Assert.That(id!.Message).IsEqualTo(raw!.Message);
    }

    [Test]
    public async Task Ulid_WithFormatterInTheResolver_RoundTripsWithTheBytesOfTheRawValue(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The options of MessagePack 4 cannot be extended, so the factory of the registration is in front of the one with the Ulid.
        var options = WithFormatter;
        var raw = Ulid.New();
        var id = new MessagePackUlidId(raw);

        var bytes = MessagePackSerializer.Serialize(id, options);

        _ = await Assert.That(bytes).IsEquivalentTo(MessagePackSerializer.Serialize(raw, options));
        _ = await Assert.That(bytes.Length).IsEqualTo(18);
        _ = await Assert.That(MessagePackSerializer.Deserialize<MessagePackUlidId>(bytes, options)).IsEqualTo(id);
        var holder = MessagePackSerializer.Deserialize<MessagePackHolder<MessagePackUlidId>>(
            MessagePackSerializer.Serialize(new MessagePackHolder<MessagePackUlidId> { Id = id, Other = id }, options),
            options
        );
        _ = await Assert.That(holder.Other).IsEqualTo(id);
        var map = MessagePackSerializer.Deserialize<Dictionary<MessagePackUlidId, int>>(
            MessagePackSerializer.Serialize(new Dictionary<MessagePackUlidId, int> { [id] = 3 }, options),
            options
        );
        _ = await Assert.That(map[id]).IsEqualTo(3);
    }

    [Test]
    public async Task Ulid_WithFormatterInTheResolver_AllocatesNoMoreThanTheRawValue(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var raw = Ulid.New();
        var id = new MessagePackUlidId(raw);
        var buffer = new ArrayBufferWriter<byte>(64);

        long Measure(Action action)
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

        var idWrite = Measure(() =>
        {
            buffer.Clear();
            MessagePackSerializer.Serialize(buffer, id, WithFormatter);
        });
        var rawWrite = Measure(() =>
        {
            buffer.Clear();
            MessagePackSerializer.Serialize(buffer, raw, WithFormatter);
        });

        _ = await Assert.That(idWrite).IsLessThanOrEqualTo(rawWrite);
    }
}
