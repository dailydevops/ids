namespace NetEvolve.Ids.Tests.Integration;

using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;

public class OpenApiSchemaTests
{
    [Test]
    [Arguments("int", "rawInt")]
    [Arguments("long", "rawLong")]
    [Arguments("guid", "rawGuid")]
    [Arguments("nullableInt", "rawNullableInt")]
    [Arguments("revision", "rawRevision")]
    public async Task Property_OfId_HasTheSchemaOfTheRawType(
        string idProperty,
        string rawProperty,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = await GetDocumentAsync(cancellationToken);

        var properties = document["components"]!["schemas"]!["Payload"]!["properties"]!;

        // An object type of the backing type is a component schema; the ID shows the schema it refers to.
        _ = await Assert
            .That(properties[idProperty]!.ToJsonString())
            .IsEqualTo(Resolve(document, properties[rawProperty]!).ToJsonString());
    }

    [Test]
    [Arguments("intId", "rawInt")]
    [Arguments("longId", "rawLong")]
    [Arguments("guidId", "rawGuid")]
    public async Task Parameter_OfId_HasTheSchemaOfTheRawType(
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
    public async Task Components_DoNotContainIdTypes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = await GetDocumentAsync(cancellationToken);

        var names = document["components"]!["schemas"]!.AsObject().Select(p => p.Key).ToList();

        _ = await Assert.That(names).Contains("Payload");
        _ = await Assert.That(names.Where(n => n.Contains("BoundId", StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    public async Task Components_WhenCreateSchemaReferenceIdIsNull_KeepTheDefaultReferenceOfNonIdTypes(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = await GetDocumentAsync(
            options =>
            {
                options.CreateSchemaReferenceId = null!;
                ConfigureIds(options);
            },
            cancellationToken
        );

        var names = document["components"]!["schemas"]!.AsObject().Select(p => p.Key).ToList();
        var reference = document["paths"]!["/route/{intId}/{rawInt}"]!["get"]!["responses"]!["200"]!["content"]![
            "application/json"
        ]!["schema"]!["$ref"]!;

        _ = await Assert.That(names).Contains("Payload");
        _ = await Assert.That(names.Where(n => n.Contains("BoundId", StringComparison.Ordinal))).IsEmpty();
        _ = await Assert.That((string)reference!).IsEqualTo("#/components/schemas/Payload");
    }

    [Test]
    [Arguments("v1")]
    [Arguments("v2")]
    public async Task Documents_WithOneRegistrationEach_InlineAllIds(
        string documentName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        _ = builder.Services.AddOpenApi("v1", ConfigureIds);
        _ = builder.Services.AddOpenApi("v2", ConfigureIds);
        await using var app = builder.Build();
        _ = app.MapOpenApi();
        _ = app.MapGet("/route/{intId}/{rawInt}", (IntBoundId intId, int rawInt) => Payload.Empty);
        await app.StartAsync(cancellationToken);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            var json = await client.GetStringAsync(
                new Uri($"/openapi/{documentName}.json", UriKind.Relative),
                cancellationToken
            );
            var document = JsonNode.Parse(json)!;

            var properties = document["components"]!["schemas"]!["Payload"]!["properties"]!;
            var names = document["components"]!["schemas"]!.AsObject().Select(p => p.Key).ToList();
            _ = await Assert.That(properties["int"]!.ToJsonString()).IsEqualTo(properties["rawInt"]!.ToJsonString());
            _ = await Assert.That(names.Where(n => n.Contains("BoundId", StringComparison.Ordinal))).IsEmpty();
        }
        finally
        {
            await app.StopAsync(cancellationToken);
        }
    }

    private static JsonNode Resolve(JsonNode document, JsonNode schema) =>
        schema["$ref"] is { } reference
            ? document["components"]!["schemas"]![((string)reference!).Split('/')[^1]]!
            : schema;

    private static Task<JsonNode> GetDocumentAsync(CancellationToken cancellationToken) =>
        GetDocumentAsync(ConfigureIds, cancellationToken);

    private static async Task<JsonNode> GetDocumentAsync(
        Action<OpenApiOptions> configure,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
        _ = builder.Services.AddOpenApi(configure);
        await using var app = builder.Build();
        _ = app.MapOpenApi();
        _ = app.MapGet("/route/{intId}/{rawInt}", (IntBoundId intId, int rawInt) => Payload.Empty);
        _ = app.MapGet("/route/{longId}/{rawLong}", (LongBoundId longId, long rawLong) => Payload.Empty);
        _ = app.MapGet("/route/{guidId}/{rawGuid}", (GuidBoundId guidId, Guid rawGuid) => Payload.Empty);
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

    private static void ConfigureIds(OpenApiOptions options) => _ = options.AddNetEvolveIdsTestsIntegrationIdSchemas();

    internal sealed record Payload(
        IntBoundId Int,
        LongBoundId Long,
        GuidBoundId Guid,
        IntBoundId? NullableInt,
        RevisionBoundId Revision,
        int RawInt,
        long RawLong,
        Guid RawGuid,
        int? RawNullableInt,
        Revision RawRevision
    )
    {
        internal static Payload Empty { get; } =
            new(
                IntBoundId.Empty,
                LongBoundId.Empty,
                GuidBoundId.Empty,
                null,
                RevisionBoundId.Empty,
                0,
                0,
                System.Guid.Empty,
                null,
                default
            );
    }
}
