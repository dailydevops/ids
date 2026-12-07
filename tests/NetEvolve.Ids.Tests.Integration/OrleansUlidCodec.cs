namespace NetEvolve.Ids.Tests.Integration;

using System.Buffers;
using ByteAether.Ulid;
using Orleans.Serialization.Buffers;
using Orleans.Serialization.Codecs;
using Orleans.Serialization.WireProtocol;

/// <summary>
/// A stand-in for the codec of a <see cref="Ulid"/> that an application registers: Orleans has none. It writes the 16 bytes as
/// <c>byte[]</c>. The tests use it to show that a Ulid ID follows whatever the serializer has for the raw type.
/// </summary>
public sealed class OrleansUlidCodec(IFieldCodec<byte[]> bytes) : IFieldCodec<Ulid>
{
    public void WriteField<TBufferWriter>(
        ref Writer<TBufferWriter> writer,
        uint fieldIdDelta,
        Type? expectedType,
        Ulid value
    )
        where TBufferWriter : IBufferWriter<byte> =>
        bytes.WriteField(
            ref writer,
            fieldIdDelta,
            expectedType == typeof(Ulid) ? typeof(byte[]) : expectedType,
            value.ToByteArray()
        );

    public Ulid ReadValue<TInput>(ref Reader<TInput> reader, Field field) =>
        Ulid.New(bytes.ReadValue(ref reader, field));
}
