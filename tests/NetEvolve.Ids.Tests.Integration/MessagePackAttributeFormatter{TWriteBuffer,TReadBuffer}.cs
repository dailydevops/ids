namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>The formatter of <see cref="MessagePackAttributeId"/>: it writes the value shifted by 1000.</summary>
public sealed partial class MessagePackAttributeFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, MessagePackAttributeId>
{
    public void Initialize(MessagePackFormatterResolver resolver) { }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, MessagePackAttributeId value) =>
        buffer.WriteInt32(value.Value + 1000);

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref MessagePackAttributeId value) =>
        value = new(buffer.ReadInt32() - 1000);
}
