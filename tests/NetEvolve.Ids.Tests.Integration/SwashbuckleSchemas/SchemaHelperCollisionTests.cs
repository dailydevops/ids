namespace NetEvolve.Ids.Tests.Integration.SwashbuckleSchemas;

using Microsoft.AspNetCore.OpenApi;
using NSwag.Generation;
using Swashbuckle.AspNetCore.SwaggerGen;

/// <summary>
/// This assembly references Swashbuckle, NSwag, Microsoft.AspNetCore.OpenApi and System.Text.Json at once. The generated
/// helpers share the name <c>Add{Assembly}IdSchemas</c> and differ by receiver: all of them compile and can be called.
/// </summary>
public class SchemaHelperCollisionTests
{
    [Test]
    public async Task Helpers_OfEverySchemaStack_CanBeCalledInOneAssembly()
    {
        var swashbuckle = new SwaggerGenOptions();
        var nswag = new OpenApiDocumentGeneratorSettings();
        var openApi = new OpenApiOptions();
        var exporter = new System.Text.Json.Schema.JsonSchemaExporterOptions();

        _ = await Assert.That(swashbuckle.AddNetEvolveIdsTestsIntegrationIdSchemas()).IsSameReferenceAs(swashbuckle);
        _ = await Assert
            .That(nswag.SchemaSettings.AddNetEvolveIdsTestsIntegrationIdSchemas())
            .IsSameReferenceAs(nswag.SchemaSettings);
        _ = await Assert.That(openApi.AddNetEvolveIdsTestsIntegrationIdSchemas()).IsSameReferenceAs(openApi);
        _ = await Assert.That(exporter.AddNetEvolveIdsTestsIntegrationIdJsonSchemas()).IsNotNull();
    }
}
