namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;
using MessagePack.Formatters;

/// <summary>An ID whose user-declared nested formatter wins over the generated one: it writes the value shifted by 1000.</summary>
[Id<int>]
internal readonly partial struct MessagePackNestedFormatterId
{
    internal sealed class MessagePackFormatter : IMessagePackFormatter<MessagePackNestedFormatterId>
    {
        public void Serialize(
            ref MessagePackWriter writer,
            MessagePackNestedFormatterId value,
            MessagePackSerializerOptions options
        ) => writer.Write(value.Value + 1000);

        public MessagePackNestedFormatterId Deserialize(
            ref MessagePackReader reader,
            MessagePackSerializerOptions options
        ) => new(reader.ReadInt32() - 1000);
    }
}
