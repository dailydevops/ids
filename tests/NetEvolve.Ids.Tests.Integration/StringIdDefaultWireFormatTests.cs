namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;
using Newtonsoft.Json;
using Serilog;

/// <summary>
/// The default instance of a string ID has an empty <c>Value</c>, but is written exactly like a null string, as it was before
/// <c>Value</c> changed: Newtonsoft.Json writes null, MessagePack nil, Orleans a null reference and Serilog a null property.
/// </summary>
public class StringIdDefaultWireFormatTests
{
    private static readonly IServiceProvider Services = OrleansSerializers.Create();

    [Test]
    public async Task Newtonsoft_Default_IsWrittenAsNull(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(JsonConvert.SerializeObject(NewtonsoftJsonStringId.Empty)).IsEqualTo("null");
    }

    [Test]
    public async Task MessagePack_Default_IsWrittenAsNil(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackCase.Options();

        var bytes = MessagePackSerializer.Serialize(MessagePackStringId.Empty, options);

        _ = await Assert.That(Convert.ToHexString(bytes)).IsEqualTo("C0");
        _ = await Assert
            .That(Convert.ToHexString(MessagePackSerializer.Serialize<string?>(null, options)))
            .IsEqualTo("C0");
    }

    [Test]
    public async Task Orleans_Default_IsWrittenLikeANullString(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = OrleansSerializers.Bytes(Services, OrleansStringId.Empty);
        var raw = OrleansSerializers.Bytes<string?>(Services, null);

        _ = await Assert.That(Convert.ToHexString(id)).IsEqualTo(Convert.ToHexString(raw));
    }

    [Test]
    public async Task Serilog_Default_IsDestructuredLikeANullString(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sink = new SerilogCapturingSink();
        using var logger = new LoggerConfiguration()
            .Destructure.DestructureNetEvolveIdsTestsIntegrationIds()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information("{@Id}", SerilogCodeId.Empty);
        logger.Information("{@Id}", (string?)null);

        _ = await Assert.That(sink.Rendered[0]).IsEqualTo(sink.Rendered[1]);
        _ = await Assert.That(sink.Rendered[0]).IsEqualTo("Id=null");
    }
}
