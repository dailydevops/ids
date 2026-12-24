namespace NetEvolve.Ids.Tests.Integration;

using System.Net;
using FastEndpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

public class FastEndpointsBindingTests
{
    private const string GuidA = "7f9619ff-8b86-d011-b42d-00c04fc964ff";
    private const string GuidB = "00000000-0000-0000-0000-000000000001";
    private const string UlidA = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
    private const string UlidB = "01BX5ZZKBKACTAV9WEVGEMMVRZ";

    // FastEndpoints discovers and creates the endpoints by reflection; naming them here keeps the
    // internal test endpoints, which mirror the DTO shapes of an application, free of CA1812.
    internal static readonly object[] Endpoints =
    [
        new IntListEndpoint(),
        new IntRawEndpoint(),
        new IntArrayEndpoint(),
        new IntEnumerableEndpoint(),
        new LongListEndpoint(),
        new LongRawEndpoint(),
        new GuidListEndpoint(),
        new GuidRawEndpoint(),
        new UlidListEndpoint(),
        new UlidRawEndpoint(),
        new StringListEndpoint(),
        new StringRawEndpoint(),
        new ListRequest<int>(),
        new ArrayRequest(),
        new EnumerableRequest(),
        new ValidatedRouteEndpoint(),
        new ValidatedQueryEndpoint(),
        new ValidatedBodyEndpoint(),
        new ValidatedQueryRequest(),
    ];

    [Test]
    [Arguments("/int-list?ids=1&ids=2", """["1","2"]""")]
    [Arguments("/int-array?ids=1&ids=2", """["1","2"]""")]
    [Arguments("/int-enumerable?ids=1&ids=2", """["1","2"]""")]
    [Arguments("/int-list?ids=[1,2]", """["1","2"]""")]
    [Arguments("/int-list?ids=1,2", """["1","2"]""")]
    [Arguments("/int-raw?ids=1&ids=2", """["1","2"]""")]
    [Arguments("/int-raw?ids=[1,2]", """["1","2"]""")]
    [Arguments("/int-raw?ids=1,2", """["1","2"]""")]
    [Arguments("/long-list?ids=1&ids=2", """["1","2"]""")]
    [Arguments("/long-raw?ids=1&ids=2", """["1","2"]""")]
    [Arguments($"/guid-list?ids={GuidA}&ids={GuidB}", $"""["{GuidA}","{GuidB}"]""")]
    [Arguments($"/guid-raw?ids={GuidA}&ids={GuidB}", $"""["{GuidA}","{GuidB}"]""")]
    [Arguments($"/ulid-list?ids={UlidA}&ids={UlidB}", $"""["{UlidA}","{UlidB}"]""")]
    [Arguments($"/ulid-raw?ids={UlidA}&ids={UlidB}", $"""["{UlidA}","{UlidB}"]""")]
    [Arguments("/string-list?ids=a&ids=b", """["a","b"]""")]
    [Arguments("/string-raw?ids=a&ids=b", """["a","b"]""")]
    public async Task QueryCollection_Binds(string path, string expectedBody, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        _ = builder.Services.AddFastEndpoints(o => o.Assemblies = [typeof(FastEndpointsBindingTests).Assembly]);
        await using var app = builder.Build();
        _ = app.UseFastEndpoints();
        await app.StartAsync(cancellationToken);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            _ = await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
            _ = await Assert.That(body).IsEqualTo(expectedBody);
        }
        finally
        {
            await app.StopAsync(cancellationToken);
        }
    }
}
