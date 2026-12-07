namespace NetEvolve.Ids.Tests.Integration;

using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Ids.Tests.Integration.Domain;

/// <summary>
/// The OpenAPI schemas of IDs of a project that does not reference OpenAPI: the document of the API project describes them
/// like the raw value, as properties and as route parameters, and keeps them out of the component schemas.
/// </summary>
public class ForeignIdOpenApiTests
{
    [Test]
    [Arguments("order", "rawOrder")]
    [Arguments("parent", "rawParent")]
    [Arguments("customer", "rawCustomer")]
    [Arguments("code", "rawCode")]
    public async Task Property_OfForeignId_HasTheSchemaOfTheRawType(
        string idProperty,
        string rawProperty,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = await GetDocumentAsync(cancellationToken);

        var properties = document["components"]!["schemas"]!["ForeignPayload"]!["properties"]!;

        _ = await Assert
            .That(properties[idProperty]!.ToJsonString())
            .IsEqualTo(properties[rawProperty]!.ToJsonString());
        // Guard against a vacuous comparison: the raw schema is a type, not an empty object.
        _ = await Assert.That(properties[rawProperty]!.ToJsonString()).Contains("type");
    }

    [Test]
    [Arguments("orderId", "rawInt")]
    [Arguments("customerId", "rawGuid")]
    public async Task Parameter_OfForeignId_HasTheSchemaOfTheRawType(
        string idName,
        string rawName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = await GetDocumentAsync(cancellationToken);

        var parameters = document["paths"]![$"/route/{{{idName}}}/{{{rawName}}}"]!["get"]!["parameters"]!.AsArray();

        var idSchema = parameters.Single(p => (string)p!["name"]! == idName)!["schema"]!;
        var rawSchema = parameters.Single(p => (string)p!["name"]! == rawName)!["schema"]!;
        _ = await Assert.That(idSchema.ToJsonString()).IsEqualTo(rawSchema.ToJsonString());
    }

    [Test]
    public async Task Components_DoNotContainForeignIdTypes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = await GetDocumentAsync(cancellationToken);

        var names = document["components"]!["schemas"]!.AsObject().Select(p => p.Key).ToList();

        _ = await Assert.That(names).Contains("ForeignPayload");
        _ = await Assert
            .That(names.Where(n => n.Contains("Foreign", StringComparison.Ordinal) && n != "ForeignPayload"))
            .IsEmpty();
    }

    private static async Task<JsonNode> GetDocumentAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        _ = builder.Services.AddOpenApi(options => _ = options.AddNetEvolveIdsTestsIntegrationIdSchemas());
        await using var app = builder.Build();
        _ = app.MapOpenApi();
        _ = app.MapGet("/route/{orderId}/{rawInt}", (ForeignOrderId orderId, int rawInt) => ForeignPayload.Empty);
        _ = app.MapGet("/route/{customerId}/{rawGuid}", (ForeignCustomerId customerId, Guid rawGuid) =>
            ForeignPayload.Empty
        );
        await app.StartAsync(cancellationToken);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            var json = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), cancellationToken);
            return JsonNode.Parse(json)!;
        }
        finally
        {
            await app.StopAsync(cancellationToken);
        }
    }

    internal sealed record ForeignPayload(
        ForeignOrderId Order,
        ForeignOrderId? Parent,
        ForeignCustomerId Customer,
        ForeignCodeId Code,
        int RawOrder,
        int? RawParent,
        Guid RawCustomer,
        string RawCode
    )
    {
        internal static ForeignPayload Empty { get; } =
            new(ForeignOrderId.Empty, null, ForeignCustomerId.Empty, ForeignCodeId.Empty, 0, null, Guid.Empty, "");
    }
}
