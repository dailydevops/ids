namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>A nil is not a valid non-nullable ID, whatever the backing type, and a nullable ID keeps mapping nil to null.</summary>
public class MessagePackNilTests
{
    private static readonly byte[] Nil = [0xC0];
    private static readonly byte[] NilProperty = [0x92, 0xC0, 0xC0];
    private static readonly byte[] NilElement = [0x91, 0xC0];

    [Test]
    public async Task Nil_IntoNonNullableIntId_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(() => Read<MessagePackIntId>(Nil)).Throws<MessagePackSerializationException>();
        _ = await Assert
            .That(() => Read<MessagePackHolder<MessagePackIntId>>(NilProperty))
            .Throws<MessagePackSerializationException>();
        _ = await Assert
            .That(() => Read<List<MessagePackIntId>>(NilElement))
            .Throws<MessagePackSerializationException>();
    }

    [Test]
    public async Task Nil_IntoNonNullableGuidId_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(() => Read<MessagePackGuidId>(Nil)).Throws<MessagePackSerializationException>();
        _ = await Assert
            .That(() => Read<MessagePackHolder<MessagePackGuidId>>(NilProperty))
            .Throws<MessagePackSerializationException>();
        _ = await Assert
            .That(() => Read<List<MessagePackGuidId>>(NilElement))
            .Throws<MessagePackSerializationException>();
    }

    // The raw string reads a nil as null. A string ID has no null value, so it refuses the nil like the other IDs.
    [Test]
    public async Task Nil_IntoNonNullableStringId_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(Read<string?>(Nil)).IsNull();
        _ = await Assert.That(() => Read<MessagePackStringId>(Nil)).Throws<MessagePackSerializationException>();
        _ = await Assert
            .That(() => Read<MessagePackHolder<MessagePackStringId>>(NilProperty))
            .Throws<MessagePackSerializationException>();
        _ = await Assert
            .That(() => Read<List<MessagePackStringId>>(NilElement))
            .Throws<MessagePackSerializationException>();
    }

    [Test]
    public async Task Nil_IntoNullableId_IsNull(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(Read<MessagePackIntId?>(Nil)).IsNull();
        _ = await Assert.That(Read<MessagePackStringId?>(Nil)).IsNull();
        _ = await Assert.That(Read<MessagePackGuidId?>(Nil)).IsNull();
    }

    private static T Read<T>(byte[] bytes) => MessagePackSerializer.Deserialize<T>(bytes, MessagePackCase.Options());
}
