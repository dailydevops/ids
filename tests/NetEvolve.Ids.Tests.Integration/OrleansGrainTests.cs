namespace NetEvolve.Ids.Tests.Integration;

using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans;

/// <summary>
/// A silo and a client in this process, connected through the gateway, so every argument and result of a grain call is serialized
/// and sent over a socket. Neither host registers an assembly by hand: the generated codecs come with the type manifest of this
/// assembly, which the hosts find by themselves. No container is needed, the cluster runs on loopback.
/// </summary>
public class OrleansGrainTests
{
    private static IHost? _silo;
    private static IHost? _client;

    [Before(Class)]
    public static async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var siloPort = FreePort();
        var gatewayPort = FreePort();
        _silo = Host.CreateDefaultBuilder()
            .UseOrleans(silo => silo.UseLocalhostClustering(siloPort, gatewayPort))
            .ConfigureLogging(logging => logging.ClearProviders())
            .Build();
        await _silo.StartAsync(cancellationToken);
        _client = Host.CreateDefaultBuilder()
            .UseOrleansClient(client => client.UseLocalhostClustering(gatewayPort))
            .ConfigureLogging(logging => logging.ClearProviders())
            .Build();
        await _client.StartAsync(cancellationToken);
    }

    [After(Class)]
    public static async Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_client is not null)
        {
            await _client.StopAsync(cancellationToken);
            _client.Dispose();
        }

        if (_silo is not null)
        {
            await _silo.StopAsync(cancellationToken);
            _silo.Dispose();
        }
    }

    [Test]
    [Timeout(120_000)]
    public async Task GrainCall_IdAsArgumentAndResult_RoundTrips(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var next = await Grain().Increment(new OrleansIntId(41), cancellationToken);
        var echo = await Grain().Echo(new OrleansIntId(7), cancellationToken);

        _ = await Assert.That(next).IsEqualTo(new OrleansIntId(42));
        _ = await Assert.That(echo).IsEqualTo(new OrleansIntId(7));
    }

    [Test]
    [Timeout(120_000)]
    public async Task GrainCall_IdsInCollectionsAndGenerateSerializerTypes_RoundTrip(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guid = new OrleansGuidId(new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff"));

        var list = await Grain()
            .EchoArray([new OrleansStringId("alpha"), new OrleansStringId("beta")], cancellationToken);
        var holder = await Grain()
            .EchoHolder(new OrleansHolder<OrleansGuidId> { Id = guid, Other = guid }, cancellationToken);
        var map = await Grain()
            .EchoMap(new Dictionary<OrleansLongId, OrleansLongId> { [new(1)] = new(2) }, cancellationToken);

        _ = await Assert.That(list).IsEquivalentTo([new OrleansStringId("alpha"), new OrleansStringId("beta")]);
        _ = await Assert.That(holder.Id).IsEqualTo(guid);
        _ = await Assert.That(holder.Other).IsEqualTo(guid);
        _ = await Assert.That(map[new OrleansLongId(1)]).IsEqualTo(new OrleansLongId(2));
    }

    private static IOrleansEchoGrain Grain() =>
        _client!.Services.GetRequiredService<IGrainFactory>().GetGrain<IOrleansEchoGrain>(1);

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
