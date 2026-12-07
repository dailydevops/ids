namespace NetEvolve.Ids.Tests.Integration;

using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Ids.Tests.Integration.OpenApiParity.Ids;
using NetEvolve.Ids.Tests.Integration.OpenApiParity.Raw;
using NSwag.Generation;

/// <summary>
/// The "ids" document describes <see cref="IdApi"/>, the "raw" document the same API written with raw types
/// (<see cref="RawApi"/>). Both live in one host and are separated by the API explorer group name.
/// The only normalization is <see cref="Normalize"/>: the two values that depend on the document name and the host.
/// Type, controller and parameter names are identical on purpose (the two APIs only differ in namespace).
/// </summary>
public class NSwagParityTests
{
    [Test]
    public async Task Document_OfIdApi_EqualsTheDocumentOfTheRawApi(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (ids, raw) = await GetDocumentsAsync(cancellationToken);

        _ = await Assert.That(ids.ToJsonString()).IsEqualTo(raw.ToJsonString());
    }

    [Test]
    public async Task Paths_OfIdApi_EqualThePathsOfTheRawApi(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (ids, raw) = await GetDocumentsAsync(cancellationToken);

        var idPaths = ids["paths"]!.AsObject();
        var rawPaths = raw["paths"]!.AsObject();

        _ = await Assert.That(idPaths.Select(p => p.Key)).IsEquivalentTo(rawPaths.Select(p => p.Key));
        _ = await Assert.That(idPaths.Count).IsEqualTo(12);
        foreach (var (path, value) in idPaths)
        {
            _ = await Assert.That(value!.ToJsonString()).IsEqualTo(rawPaths[path]!.ToJsonString());
        }
    }

    [Test]
    public async Task Components_OfIdApi_EqualTheComponentsOfTheRawApi(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (ids, raw) = await GetDocumentsAsync(cancellationToken);

        _ = await Assert.That(ids["components"]!.ToJsonString()).IsEqualTo(raw["components"]!.ToJsonString());
    }

    // The title contains the document name and the server URL contains the random port of the host.
    private static JsonNode Normalize(string json)
    {
        var document = JsonNode.Parse(json)!;
        document["info"]!["title"] = "api";
        _ = document.AsObject().Remove("servers");
        _ = document.AsObject().Remove("host");
        return document;
    }

    private static async Task<(JsonNode Ids, JsonNode Raw)> GetDocumentsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        _ = builder.Services.AddControllers();
        _ = builder.Services.AddEndpointsApiExplorer();
        _ = builder.Services.AddOpenApiDocument(settings =>
        {
            settings.DocumentName = "ids";
            settings.ApiGroupNames = ["ids"];
            _ = settings.SchemaSettings.AddNetEvolveIdsTestsIntegrationIdSchemas();
        });
        _ = builder.Services.AddOpenApiDocument(settings =>
        {
            settings.DocumentName = "raw";
            settings.ApiGroupNames = ["raw"];
        });
        await using var app = builder.Build();
        _ = app.UseOpenApi();
        _ = app.MapControllers();
        IdApi.Map(app);
        RawApi.Map(app);
        await app.StartAsync(cancellationToken);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            var ids = await client.GetStringAsync(
                new Uri("/swagger/ids/swagger.json", UriKind.Relative),
                cancellationToken
            );
            var raw = await client.GetStringAsync(
                new Uri("/swagger/raw/swagger.json", UriKind.Relative),
                cancellationToken
            );
            return (Normalize(ids), Normalize(raw));
        }
        finally
        {
            await app.StopAsync(cancellationToken);
        }
    }
}
