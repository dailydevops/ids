namespace NetEvolve.Ids.Tests.Integration;

using System.Buffers;
using Orleans.Serialization.Buffers;
using Orleans.Serialization.Codecs;
using Orleans.Serialization.WireProtocol;

/// <summary>An ID whose user-declared nested codec wins over the generated one: it writes the value shifted by 1000.</summary>
[Id<int>]
internal readonly partial struct OrleansNestedCodecId
{
    internal sealed class OrleansCodec(IFieldCodec<int> raw) : IFieldCodec<OrleansNestedCodecId>
    {
        public void WriteField<TBufferWriter>(
            ref Writer<TBufferWriter> writer,
            uint fieldIdDelta,
            Type? expectedType,
            OrleansNestedCodecId value
        )
            where TBufferWriter : IBufferWriter<byte> =>
            raw.WriteField(
                ref writer,
                fieldIdDelta,
                expectedType == typeof(OrleansNestedCodecId) ? typeof(int) : expectedType,
                value.Value + 1000
            );

        public OrleansNestedCodecId ReadValue<TInput>(ref Reader<TInput> reader, Field field) =>
            new(raw.ReadValue(ref reader, field) - 1000);
    }
}
