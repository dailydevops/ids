namespace NetEvolve.Ids.Tests.Integration;

using Orleans.Serialization.Codecs;

/// <summary>What the user wins over the generated codec: a nested codec of the same name and a <c>[GenerateSerializer]</c> attribute.</summary>
public class OrleansUserCodecTests
{
    private static readonly IServiceProvider Services = OrleansSerializers.Create();

    [Test]
    public async Task NestedCodec_DeclaredByTheUser_IsRegisteredInsteadOfTheGeneratedOne(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = new OrleansNestedCodecId(5);
        // Constructible with the codec of the raw type, like the generated one.
        _ = await Assert.That(new OrleansNestedCodecId.OrleansCodec(new Int32Codec())).IsNotNull();

        var bytes = OrleansSerializers.Bytes(Services, id);

        _ = await Assert.That(bytes).IsEquivalentTo(OrleansSerializers.Bytes(Services, 1005));
        _ = await Assert.That(OrleansSerializers.Back(Services, id)).IsEqualTo(id);
        // The copier is the generated one.
        _ = await Assert.That(OrleansSerializers.Copy(Services, id)).IsEqualTo(id);
    }

    [Test]
    public async Task GenerateSerializer_OnTheId_UsesTheCodecOfOrleansAndGeneratesNone(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(typeof(OrleansSerializerAttributeId).GetNestedType("OrleansCodec")).IsNull();
        // The serializer still handles the type, with the codec of the Orleans generator and without the one of this generator.
        _ = await Assert
            .That(OrleansSerializers.Back(Services, new OrleansSerializerAttributeId(3)).Value)
            .IsEqualTo(0);
    }
}
