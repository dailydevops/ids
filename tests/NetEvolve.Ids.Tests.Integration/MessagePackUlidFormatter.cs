namespace NetEvolve.Ids.Tests.Integration;

using System.Buffers;
using ByteAether.Ulid;
using MessagePack;
using MessagePack.Formatters;

/// <summary>
/// A stand-in for the formatter of a <see cref="Ulid"/> that an application registers: MessagePack has none. It writes the
/// 16 bytes as <c>bin</c>. The tests use it to show that a Ulid ID follows whatever the resolver has for the raw type.
/// </summary>
public sealed class MessagePackUlidFormatter : IMessagePackFormatter<Ulid>
{
    public void Serialize(ref MessagePackWriter writer, Ulid value, MessagePackSerializerOptions options) =>
        writer.Write(value.ToByteArray());

    public Ulid Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options) =>
        Ulid.New(BuffersExtensions.ToArray(reader.ReadBytes()!.Value));
}
