namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using MessagePack;

/// <summary>
/// A stand-in for the formatter of a <see cref="Ulid"/> that an application registers: MessagePack has none. It writes the
/// 16 bytes as <c>bin</c>. The tests use it to show that a Ulid ID follows whatever the resolver has for the raw type.
/// </summary>
public sealed partial class MessagePackUlidFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Ulid>
{
    public void Initialize(MessagePackFormatterResolver resolver) { }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Ulid value) =>
        buffer.WriteBinary(value.ToByteArray());

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Ulid value) =>
        value = Ulid.New(buffer.ReadBinary());
}
