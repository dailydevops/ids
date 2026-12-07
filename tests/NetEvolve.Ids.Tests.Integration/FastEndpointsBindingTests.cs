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

internal sealed class ListRequest<T>
{
    [QueryParam]
    public List<T> Ids { get; set; } = [];
}

internal sealed class ArrayRequest
{
    [QueryParam]
    public FastEndpointsIntId[] Ids { get; set; } = [];
}

internal sealed class EnumerableRequest
{
    [QueryParam]
    public IEnumerable<FastEndpointsIntId> Ids { get; set; } = [];
}

internal abstract class QueryEndpoint<TRequest>(string route) : Endpoint<TRequest>
    where TRequest : notnull
{
    public sealed override void Configure()
    {
        Get(route);
        AllowAnonymous();
    }

    protected abstract IEnumerable<object> Ids(TRequest request);

    public sealed override Task HandleAsync(TRequest request, CancellationToken ct) =>
        Send.OkAsync(Ids(request).Select(id => id.ToString()).ToArray(), ct);
}

internal sealed class IntListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsIntId>>("/int-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsIntId> request) => request.Ids.Cast<object>();
}

internal sealed class IntRawEndpoint() : QueryEndpoint<ListRequest<int>>("/int-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<int> request) => request.Ids.Cast<object>();
}

internal sealed class IntArrayEndpoint() : QueryEndpoint<ArrayRequest>("/int-array")
{
    protected override IEnumerable<object> Ids(ArrayRequest request) => request.Ids.Cast<object>();
}

internal sealed class IntEnumerableEndpoint() : QueryEndpoint<EnumerableRequest>("/int-enumerable")
{
    protected override IEnumerable<object> Ids(EnumerableRequest request) => request.Ids.Cast<object>();
}

internal sealed class LongListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsLongId>>("/long-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsLongId> request) => request.Ids.Cast<object>();
}

internal sealed class LongRawEndpoint() : QueryEndpoint<ListRequest<long>>("/long-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<long> request) => request.Ids.Cast<object>();
}

internal sealed class GuidListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsGuidId>>("/guid-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsGuidId> request) => request.Ids.Cast<object>();
}

internal sealed class GuidRawEndpoint() : QueryEndpoint<ListRequest<Guid>>("/guid-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<Guid> request) => request.Ids.Cast<object>();
}

internal sealed class UlidListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsUlidId>>("/ulid-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsUlidId> request) => request.Ids.Cast<object>();
}

internal sealed class UlidRawEndpoint() : QueryEndpoint<ListRequest<ByteAether.Ulid.Ulid>>("/ulid-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<ByteAether.Ulid.Ulid> request) => request.Ids.Cast<object>();
}

internal sealed class StringListEndpoint() : QueryEndpoint<ListRequest<FastEndpointsStringId>>("/string-list")
{
    protected override IEnumerable<object> Ids(ListRequest<FastEndpointsStringId> request) =>
        request.Ids.Cast<object>();
}

internal sealed class StringRawEndpoint() : QueryEndpoint<ListRequest<string>>("/string-raw")
{
    protected override IEnumerable<object> Ids(ListRequest<string> request) => request.Ids.Cast<object>();
}
