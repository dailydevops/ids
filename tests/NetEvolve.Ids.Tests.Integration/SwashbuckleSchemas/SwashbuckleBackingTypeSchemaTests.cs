namespace NetEvolve.Ids.Tests.Integration.SwashbuckleSchemas;

using System.Text.Json;
using Microsoft.OpenApi;
using NetEvolve.Ids.Tests.Integration.OpenApiParity;
using Swashbuckle.AspNetCore.SwaggerGen;

/// <summary>
/// Runs the generated <c>Add{Assembly}IdSchemas</c> against the real Swashbuckle schema generator and compares the
/// schema of an ID with the schema of its raw type, for every backing type.
/// </summary>
public class SwashbuckleBackingTypeSchemaTests
{
    private static readonly SchemaGenerator _generator = CreateGenerator();

    [Test]
    [Arguments(typeof(SchemaByteId), typeof(byte))]
    [Arguments(typeof(SchemaSByteId), typeof(sbyte))]
    [Arguments(typeof(SchemaShortId), typeof(short))]
    [Arguments(typeof(SchemaUShortId), typeof(ushort))]
    [Arguments(typeof(ParityIntId), typeof(int))]
    [Arguments(typeof(SchemaUIntId), typeof(uint))]
    [Arguments(typeof(ParityLongId), typeof(long))]
    [Arguments(typeof(SchemaULongId), typeof(ulong))]
    [Arguments(typeof(ParityGuidId), typeof(Guid))]
    [Arguments(typeof(ParityStringId), typeof(string))]
    public async Task Schema_OfId_EqualsTheSchemaOfTheRawType(Type idType, Type rawType) =>
        await Assert.That(Describe(idType)).IsEqualTo(Describe(rawType));

    [Test]
    [Arguments(typeof(SchemaByteId), typeof(byte))]
    [Arguments(typeof(SchemaSByteId), typeof(sbyte))]
    [Arguments(typeof(SchemaShortId), typeof(short))]
    [Arguments(typeof(SchemaUShortId), typeof(ushort))]
    [Arguments(typeof(ParityIntId), typeof(int))]
    [Arguments(typeof(SchemaUIntId), typeof(uint))]
    [Arguments(typeof(ParityLongId), typeof(long))]
    [Arguments(typeof(SchemaULongId), typeof(ulong))]
    [Arguments(typeof(ParityGuidId), typeof(Guid))]
    public async Task Schema_OfNullableId_EqualsTheSchemaOfTheNullableRawType(Type idType, Type rawType) =>
        await Assert
            .That(Describe(typeof(Nullable<>).MakeGenericType(idType)))
            .IsEqualTo(Describe(typeof(Nullable<>).MakeGenericType(rawType)));

    // The raw Ulid is an object schema of its members (a named component) in Swashbuckle, which is not what the JSON
    // converter writes, so there is no raw-type comparison. An ID with a Ulid is a string, as with the other schema integrations.
    [Test]
    public async Task Schema_OfUlidId_IsAString()
    {
        var id = Describe(typeof(ProviderUlidId));
        var nullable = Describe(typeof(ProviderUlidId?));

        _ = await Assert.That(id).IsEqualTo("String|||0|0");
        _ = await Assert.That(nullable).IsEqualTo("Null, String|||0|0");
    }

    private static string Describe(Type type)
    {
        var repository = new SchemaRepository();
        var schema = (OpenApiSchema)_generator.GenerateSchema(type, repository);
        // A mapped schema is inline: nothing is registered as a named component and no member is described.
        return $"{schema.Type}|{schema.Format}|{schema.Pattern}|{repository.Schemas.Count}|{schema.Properties?.Count ?? 0}";
    }

    private static SchemaGenerator CreateGenerator()
    {
        var options = new SwaggerGenOptions();
        _ = options.AddNetEvolveIdsTestsIntegrationIdSchemas();
        return new SchemaGenerator(
            options.SchemaGeneratorOptions,
            new JsonSerializerDataContractResolver(new JsonSerializerOptions())
        );
    }
}
