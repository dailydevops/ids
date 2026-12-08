namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>An ID whose user-declared nested formatter wins over the generated one: it writes the value shifted by 1000.</summary>
[Id<int>]
internal readonly partial struct MessagePackNestedFormatterId
{
    internal sealed partial class MessagePackFormatter<TWriteBuffer, TReadBuffer>
        : IMessagePackFormatter<TWriteBuffer, TReadBuffer, MessagePackNestedFormatterId>
    {
        public void Initialize(MessagePackFormatterResolver resolver) { }

        public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, MessagePackNestedFormatterId value) =>
            buffer.WriteInt32(value.Value + 1000);

        public void Deserialize(
            ref TReadBuffer buffer,
            ref DeserializeState state,
            ref MessagePackNestedFormatterId value
        ) => value = new(buffer.ReadInt32() - 1000);
    }
}
