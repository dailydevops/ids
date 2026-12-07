namespace NetEvolve.Ids.Tests.Integration;

using System.Text.Json;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using Dapper;
using MessagePack;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Ids.Xample.Domain;
using NJsonSchema;
using NJsonSchema.Generation;
using NJsonSchema.NewtonsoftJson.Generation;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;

/// <summary>
/// The remaining integrations for IDs of a project that references none of the libraries: each registration helper of this
/// project covers the IDs of the domain project, and the IDs behave like the raw value.
/// </summary>
public class ForeignIdIntegrationsTests
{
    private static readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");

    [Test]
    public async Task SystemTextJson_RegistersTheConverterTheDomainProjectGenerated()
    {
        var options = new JsonSerializerOptions().AddNetEvolveIdsTestsIntegrationIdConverters();

        // The domain project generates the converter itself (the library is part of the framework), so the registration reuses it.
        _ = await Assert
            .That(options.Converters.Select(c => c.GetType()))
            .Contains(typeof(ForeignOrderId.SystemTextJsonConverter));
        _ = await Assert.That(JsonSerializer.Serialize(new ForeignOrderId(5), options)).IsEqualTo("5");
        _ = await Assert
            .That(JsonSerializer.Serialize(new ForeignCustomerId(_guid), options))
            .IsEqualTo(JsonSerializer.Serialize(_guid));
        _ = await Assert.That(JsonSerializer.Deserialize<ForeignCodeId>("\"alpha\"", options).Value).IsEqualTo("alpha");
    }

    [Test]
    public async Task SystemTextJson_GivesTheForeignIdsTheSchemaOfTheRawValue()
    {
        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
        var exporter = new JsonSchemaExporterOptions().AddNetEvolveIdsTestsIntegrationIdJsonSchemas();

        var order = JsonSchemaExporter.GetJsonSchemaAsNode(options, typeof(ForeignOrderId), exporter);
        var customer = JsonSchemaExporter.GetJsonSchemaAsNode(options, typeof(ForeignCustomerId), exporter);

        _ = await Assert.That((string)order["type"]!).IsEqualTo("integer");
        _ = await Assert.That((string)customer["format"]!).IsEqualTo("uuid");
    }

    [Test]
    public async Task Dapper_ReadsAndWritesTheForeignIdsAsTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IdDapperTypeHandlerRegistration.AddNetEvolveIdsTestsIntegrationIdTypeHandlers();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);

        var order = await connection.QuerySingleAsync<ForeignOrderId>("select @id", new { id = new ForeignOrderId(5) });
        var customer = await connection.QuerySingleAsync<ForeignCustomerId>(
            "select @id",
            new { id = new ForeignCustomerId(_guid) }
        );

        _ = await Assert.That(order.Value).IsEqualTo(5);
        _ = await Assert.That(customer.Value).IsEqualTo(_guid);
    }

    [Test]
    public async Task MessagePack_WritesTheBytesOfTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackSerializerOptions.Standard.AddNetEvolveIdsTestsIntegrationIdFormatters();

        var order = MessagePackSerializer.Serialize(new ForeignOrderId(5), options, cancellationToken);
        var customer = MessagePackSerializer.Serialize(new ForeignCustomerId(_guid), options, cancellationToken);
        var code = MessagePackSerializer.Serialize("alpha", cancellationToken: cancellationToken);

        _ = await Assert
            .That(order)
            .IsEquivalentTo(MessagePackSerializer.Serialize(5, cancellationToken: cancellationToken));
        _ = await Assert
            .That(customer)
            .IsEquivalentTo(MessagePackSerializer.Serialize(_guid, cancellationToken: cancellationToken));
        _ = await Assert
            .That(MessagePackSerializer.Deserialize<ForeignCodeId>(code, options, cancellationToken).Value)
            .IsEqualTo("alpha");
    }

    [Test]
    public async Task Orleans_WritesTheBytesOfTheRawValueAndRoundTrips()
    {
        using var services = OrleansSerializers.Create();

        _ = await Assert
            .That(OrleansSerializers.Bytes(services, new ForeignOrderId(5)))
            .IsEquivalentTo(OrleansSerializers.Bytes(services, 5));
        _ = await Assert
            .That(OrleansSerializers.Bytes(services, new ForeignCustomerId(_guid)))
            .IsEquivalentTo(OrleansSerializers.Bytes(services, _guid));
        _ = await Assert.That(OrleansSerializers.Back(services, new ForeignCodeId("alpha")).Value).IsEqualTo("alpha");
        _ = await Assert.That(OrleansSerializers.Copy(services, new ForeignOrderId(5)).Value).IsEqualTo(5);
    }

    [Test]
    public async Task Orleans_ManifestHoldsSerializersAsASet() =>
        // The declaring and the requesting assembly each register a codec they share, so the manifest must hold it once.
        await Assert
            .That(
                typeof(Orleans.Serialization.Configuration.TypeManifestOptions).GetProperty("Serializers")!.PropertyType
            )
            .IsEqualTo(typeof(HashSet<Type>));

    [Test]
    public async Task Serilog_DestructuresTheForeignIdsAsTheRawValue()
    {
        _ = await Assert.That(Log(new ForeignOrderId(7))).IsEqualTo(Log(7));
        _ = await Assert.That(Log(new ForeignCustomerId(_guid))).IsEqualTo(Log(_guid));
        _ = await Assert.That(Log(new ForeignCodeId("alpha"))).IsEqualTo(Log("alpha"));
    }

    [Test]
    public async Task NSwag_GivesTheForeignIdsTheSchemaOfTheRawValue()
    {
        var generator = new JsonSchemaGenerator(
            new NewtonsoftJsonSchemaGeneratorSettings().AddNetEvolveIdsTestsIntegrationIdSchemas()
        );

        var order = generator.Generate(typeof(ForeignOrderId));
        var customer = generator.Generate(typeof(ForeignCustomerId));

        _ = await Assert.That(order.Type).IsEqualTo(JsonObjectType.Integer);
        _ = await Assert.That(customer.Format).IsEqualTo("guid");
    }

    [Test]
    public async Task Swashbuckle_GivesTheForeignIdsTheSchemaOfTheRawValue()
    {
        var options = new SwaggerGenOptions().AddNetEvolveIdsTestsIntegrationIdSchemas();

        var order = options.SchemaGeneratorOptions.CustomTypeMappings[typeof(ForeignOrderId)]();
        var customer = options.SchemaGeneratorOptions.CustomTypeMappings[typeof(ForeignCustomerId)]();

        _ = await Assert.That(order.Format).IsEqualTo("int32");
        _ = await Assert.That(customer.Format).IsEqualTo("uuid");
    }

    private static string Log(object value)
    {
        var sink = new SerilogCapturingSink();
        using var logger = new LoggerConfiguration()
            .Destructure.DestructureNetEvolveIdsTestsIntegrationIds()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information("{@Value}", value);

        return sink.Rendered.Single();
    }
}
