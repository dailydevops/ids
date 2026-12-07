namespace NetEvolve.Ids.Tests.Integration;

using System.Buffers;
using ByteAether.Ulid;
using MessagePack;
using MessagePack.Formatters;
using MessagePack.Resolvers;

/// <summary>
/// The standard resolvers of MessagePack have no formatter for a <see cref="Ulid"/>, so a raw Ulid cannot be serialized, and a
/// Ulid ID fails in the same way: its formatter delegates to the one of the raw type and adds no storage format of its own.
/// With a formatter for the Ulid in the resolver, the ID round-trips and writes exactly the bytes of the raw value.
/// </summary>
public class MessagePackUlidTests
{
    private static readonly MessagePackSerializerOptions WithFormatter =
        MessagePackSerializerOptions.Standard.WithResolver(
            CompositeResolver.Create(
                new IMessagePackFormatter[] { new MessagePackUlidFormatter() },
                [StandardResolver.Instance]
            )
        );

    [Test]
    public async Task Ulid_WithoutFormatterInTheResolver_FailsLikeTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var raw = await Assert
            .That(() => MessagePackSerializer.Serialize(Ulid.New(), cancellationToken: cancellationToken))
            .Throws<MessagePackSerializationException>();
        var id = await Assert
            .That(() => MessagePackSerializer.Serialize(MessagePackUlidId.New(), cancellationToken: cancellationToken))
            .Throws<MessagePackSerializationException>();

        _ = await Assert.That(raw!.InnerException).IsTypeOf<FormatterNotRegisteredException>();
        _ = await Assert.That(id!.InnerException).IsTypeOf<FormatterNotRegisteredException>();
        _ = await Assert.That(id.InnerException!.Message).IsEqualTo(raw.InnerException!.Message);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Ulid_WithFormatterInTheResolver_RoundTripsWithTheBytesOfTheRawValue(
        bool registered,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The registration keeps the resolver it was given as the fallback, so it is applied on top of the one with the Ulid.
        var options = registered ? WithFormatter.AddNetEvolveIdsTestsIntegrationIdFormatters() : WithFormatter;
        var raw = Ulid.New();
        var id = new MessagePackUlidId(raw);

        var bytes = MessagePackSerializer.Serialize(id, options, cancellationToken);

        _ = await Assert.That(bytes).IsEquivalentTo(MessagePackSerializer.Serialize(raw, options, cancellationToken));
        _ = await Assert.That(bytes.Length).IsEqualTo(18);
        _ = await Assert
            .That(MessagePackSerializer.Deserialize<MessagePackUlidId>(bytes, options, cancellationToken))
            .IsEqualTo(id);
        var holder = MessagePackSerializer.Deserialize<MessagePackHolder<MessagePackUlidId>>(
            MessagePackSerializer.Serialize(
                new MessagePackHolder<MessagePackUlidId> { Id = id, Other = id },
                options,
                cancellationToken
            ),
            options,
            cancellationToken
        );
        _ = await Assert.That(holder.Other).IsEqualTo(id);
        var map = MessagePackSerializer.Deserialize<Dictionary<MessagePackUlidId, int>>(
            MessagePackSerializer.Serialize(
                new Dictionary<MessagePackUlidId, int> { [id] = 3 },
                options,
                cancellationToken
            ),
            options,
            cancellationToken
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
            MessagePackSerializer.Serialize(buffer, id, WithFormatter, cancellationToken);
        });
        var rawWrite = Measure(() =>
        {
            buffer.Clear();
            MessagePackSerializer.Serialize(buffer, raw, WithFormatter, cancellationToken);
        });

        _ = await Assert.That(idWrite).IsLessThanOrEqualTo(rawWrite);
    }
}
