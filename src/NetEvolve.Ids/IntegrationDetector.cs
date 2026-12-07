namespace NetEvolve.Ids;

using Microsoft.CodeAnalysis;

/// <summary>Detects the integrations of a compilation through a lookup of well-known types in their home assemblies and the auto-generation switch.</summary>
internal static class IntegrationDetector
{
    private const string AutoGenerationAttributeName = "NetEvolve.Ids.IdAutoGenerationAttribute";

    // Every type is looked up only in the assemblies that define it, found by name among the references, and in the
    // source assembly. Compilation.GetTypeByMetadataName would search every reference for every name instead.
    private static readonly (
        Integrations Integration,
        string MetadataName,
        string[] HomeAssemblies,
        Func<INamedTypeSymbol, bool>? Accept
    )[] _wellKnownTypes =
    [
        (
            Integrations.EntityFramework,
            "Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter",
            ["Microsoft.EntityFrameworkCore"],
            null
        ),
        (Integrations.SystemTextJson, "System.Text.Json.Serialization.JsonConverter`1", ["System.Text.Json"], null),
        // The reference assemblies of netstandard2.0 and the .NET Framework define TypeConverter in other assemblies.
        (
            Integrations.TypeConverter,
            "System.ComponentModel.TypeConverter",
            ["System.ComponentModel.TypeConverter", "netstandard", "System"],
            null
        ),
        // Only Microsoft.AspNetCore.OpenApi is supported; the Microsoft.OpenApi library alone also ships with other stacks.
        (Integrations.OpenApi, "Microsoft.AspNetCore.OpenApi.OpenApiOptions", ["Microsoft.AspNetCore.OpenApi"], null),
        // NJsonSchema is the schema generator of NSwag and of FastEndpoints.Swagger.
        (Integrations.NSwag, "NJsonSchema.Generation.JsonSchemaGeneratorSettings", ["NJsonSchema"], null),
        // Swashbuckle.AspNetCore 10 and later (Microsoft.OpenApi 2 and later). The type of the options exists in older versions as well,
        // so the class with the MapType extensions has to offer the overload for the schema type of Microsoft.OpenApi 2.
        (
            Integrations.Swashbuckle,
            "Microsoft.Extensions.DependencyInjection.SwaggerGenOptionsExtensions",
            ["Swashbuckle.AspNetCore.SwaggerGen"],
            HasMapTypeForOpenApi2
        ),
        // The type handler base class of Dapper; Dapper is the one assembly that defines it.
        (Integrations.Dapper, "Dapper.SqlMapper+TypeHandler`1", ["Dapper"], null),
        // The formatter interface lives in the assembly MessagePack in the versions 2 and 3; the attribute is in MessagePack.Annotations.
        (Integrations.MessagePack, "MessagePack.Formatters.IMessagePackFormatter`1", ["MessagePack"], null),
        // The field codec interface is in Orleans.Serialization since Orleans 7 (Microsoft.Orleans.Serialization, part of the Orleans SDK).
        (Integrations.Orleans, "Orleans.Serialization.Codecs.IFieldCodec`1", ["Orleans.Serialization"], null),
        // The base class of every Newtonsoft.Json converter; Newtonsoft.Json is the one assembly that defines it.
        (Integrations.NewtonsoftJson, "Newtonsoft.Json.JsonConverter", ["Newtonsoft.Json"], null),
        // The serializer interface lives in MongoDB.Bson, which MongoDB.Driver references; the generated code needs nothing else.
        (Integrations.MongoDb, "MongoDB.Bson.Serialization.IBsonSerializer`1", ["MongoDB.Bson"], null),
    ];

    internal static IntegrationSettings Detect(Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detected = Integrations.None;

        // One pass over the references, comparing names only.
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            foreach (var (integration, metadataName, homeAssemblies, accept) in _wellKnownTypes)
            {
                if (
                    !detected.HasFlag(integration)
                    && Array.IndexOf(homeAssemblies, assembly.Name) >= 0
                    && IsMatch(assembly.GetTypeByMetadataName(metadataName), accept)
                )
                {
                    detected |= integration;
                }
            }
        }

        foreach (var (integration, metadataName, _, accept) in _wellKnownTypes)
        {
            if (
                !detected.HasFlag(integration)
                && IsMatch(compilation.Assembly.GetTypeByMetadataName(metadataName), accept)
            )
            {
                detected |= integration;
            }
        }

        return new IntegrationSettings(
            detected,
            IsAutoGenerationEnabled(compilation),
            new EquatableArray<ExplicitIntegration>(
                IdDeclarationFactory.GetExplicitIntegrations(compilation.Assembly, cancellationToken)
            )
        );
    }

    private static bool IsMatch(INamedTypeSymbol? type, Func<INamedTypeSymbol, bool>? accept) =>
        type is not null && (accept is null || accept(type));

    // MapType<T>(this SwaggerGenOptions, Func<IOpenApiSchema>) exists since Microsoft.OpenApi 2. The overloads of the older
    // versions take a Func of Microsoft.OpenApi.Models.OpenApiSchema, and the code this generator emits does not compile against them.
    private static bool HasMapTypeForOpenApi2(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers("MapType"))
        {
            if (
                member is IMethodSymbol { IsGenericMethod: true, Parameters.Length: 2 } method
                && method.Parameters[1].Type is INamedTypeSymbol { Name: "Func", TypeArguments.Length: 1 } factory
                && factory.TypeArguments[0] is { Name: "IOpenApiSchema" } schema
                && schema.ContainingNamespace?.ToDisplayString() == "Microsoft.OpenApi"
            )
            {
                return true;
            }
        }

        return false;
    }

    // Enabled unless the assembly explicitly turns it off.
    private static bool IsAutoGenerationEnabled(Compilation compilation)
    {
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (
                attribute.AttributeClass?.ToDisplayString() == AutoGenerationAttributeName
                && attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value is bool enabled
            )
            {
                return enabled;
            }
        }

        return true;
    }
}
