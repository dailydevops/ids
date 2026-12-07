namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;

/// <summary>
/// Orleans has no codec for a <see cref="Ulid"/>, so a raw Ulid cannot be serialized, and a Ulid ID fails in the same way: its codec
/// delegates to the one of the raw type and adds no storage format of its own. With a codec for the Ulid registered, the ID
/// round-trips and writes exactly the bytes of the raw value.
/// </summary>
public class OrleansUlidTests
{
    [Test]
    public async Task Ulid_WithoutCodecForTheRawType_FailsLikeTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var services = OrleansSerializers.Create();

        var raw = await Assert
            .That(() => OrleansSerializers.Bytes(services, Ulid.New()))
            .Throws<CodecNotFoundException>();
        var id = await Assert
            .That(() => OrleansSerializers.Bytes(services, OrleansUlidId.New()))
            .Throws<CodecNotFoundException>();

        _ = await Assert.That(id!.GetType()).IsEqualTo(raw!.GetType());
    }

    [Test]
    public async Task Ulid_WithCodecForTheRawType_RoundTripsWithTheBytesOfTheRawValue(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var services = OrleansSerializers.Create(builder =>
            builder.Configure(options => options.Serializers.Add(typeof(OrleansUlidCodec)))
        );
        var raw = Ulid.New();
        var id = new OrleansUlidId(raw);

        var bytes = OrleansSerializers.Bytes(services, id);

        _ = await Assert.That(bytes).IsEquivalentTo(OrleansSerializers.Bytes(services, raw));
        _ = await Assert.That(OrleansSerializers.Back(services, id)).IsEqualTo(id);
        var holder = OrleansSerializers.Back(services, new OrleansHolder<OrleansUlidId> { Id = id, Other = id });
        _ = await Assert.That(holder.Other).IsEqualTo(id);
        var map = OrleansSerializers.Back(services, new Dictionary<OrleansUlidId, OrleansUlidId> { [id] = id });
        _ = await Assert.That(map[id]).IsEqualTo(id);
        _ = await Assert.That(OrleansSerializers.Copy(services, id)).IsEqualTo(id);
    }
}
