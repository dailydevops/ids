namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using MessagePack;

/// <summary>The factory of <see cref="MessagePackUlidFormatter{TWriteBuffer, TReadBuffer}"/>, which the resolver needs to find it.</summary>
public sealed partial class MessagePackUlidFormatterFactory : MessagePackFormatterFactory
{
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type) =>
        type == typeof(Ulid) ? new MessagePackUlidFormatter<TWriteBuffer, TReadBuffer>() : null;
}
