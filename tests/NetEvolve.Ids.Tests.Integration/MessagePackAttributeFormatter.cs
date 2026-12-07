namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;
using MessagePack.Formatters;

/// <summary>The formatter of <see cref="MessagePackAttributeId"/>: it writes the value shifted by 1000.</summary>
public sealed class MessagePackAttributeFormatter : IMessagePackFormatter<MessagePackAttributeId>
{
    public void Serialize(
        ref MessagePackWriter writer,
        MessagePackAttributeId value,
        MessagePackSerializerOptions options
    ) => writer.Write(value.Value + 1000);

    public MessagePackAttributeId Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options) =>
        new(reader.ReadInt32() - 1000);
}
