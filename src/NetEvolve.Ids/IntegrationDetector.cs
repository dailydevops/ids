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
        string[] HomeAssemblies
    )[] _wellKnownTypes =
    [
        (
            Integrations.EntityFramework,
            "Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter",
            ["Microsoft.EntityFrameworkCore"]
        ),
        (Integrations.SystemTextJson, "System.Text.Json.Serialization.JsonConverter`1", ["System.Text.Json"]),
        // The reference assemblies of netstandard2.0 and the .NET Framework define TypeConverter in other assemblies.
        (
            Integrations.TypeConverter,
            "System.ComponentModel.TypeConverter",
            ["System.ComponentModel.TypeConverter", "netstandard", "System"]
        ),
        // Only Microsoft.AspNetCore.OpenApi is supported; the Microsoft.OpenApi library alone also ships with other stacks.
        (Integrations.OpenApi, "Microsoft.AspNetCore.OpenApi.OpenApiOptions", ["Microsoft.AspNetCore.OpenApi"]),
        // NJsonSchema is the schema generator of NSwag and of FastEndpoints.Swagger.
        (Integrations.NSwag, "NJsonSchema.Generation.JsonSchemaGeneratorSettings", ["NJsonSchema"]),
    ];

    internal static IntegrationSettings Detect(Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detected = Integrations.None;

        // One pass over the references, comparing names only.
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            foreach (var (integration, metadataName, homeAssemblies) in _wellKnownTypes)
            {
                if (
                    !detected.HasFlag(integration)
                    && Array.IndexOf(homeAssemblies, assembly.Name) >= 0
                    && assembly.GetTypeByMetadataName(metadataName) is not null
                )
                {
                    detected |= integration;
                }
            }
        }

        foreach (var (integration, metadataName, _) in _wellKnownTypes)
        {
            if (!detected.HasFlag(integration) && compilation.Assembly.GetTypeByMetadataName(metadataName) is not null)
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
