namespace NetEvolve.Ids;

using Microsoft.CodeAnalysis;

/// <summary>Detects the integrations of a compilation through well-known type lookup and the auto-generation switch.</summary>
internal static class IntegrationDetector
{
    private const string AutoGenerationAttributeName = "NetEvolve.Ids.IdAutoGenerationAttribute";

    private static readonly (Integrations Integration, string[] MetadataNames)[] _wellKnownTypes =
    [
        (Integrations.EntityFramework, ["Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter"]),
        (Integrations.SystemTextJson, ["System.Text.Json.Serialization.JsonConverter`1"]),
        (Integrations.TypeConverter, ["System.ComponentModel.TypeConverter"]),
        // Only Microsoft.AspNetCore.OpenApi is supported; the Microsoft.OpenApi library alone also ships with other stacks.
        (Integrations.OpenApi, ["Microsoft.AspNetCore.OpenApi.OpenApiOptions"]),
    ];

    internal static IntegrationSettings Detect(Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detected = Integrations.None;
        foreach (var (integration, metadataNames) in _wellKnownTypes)
        {
            if (metadataNames.Any(name => compilation.GetTypeByMetadataName(name) is not null))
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
