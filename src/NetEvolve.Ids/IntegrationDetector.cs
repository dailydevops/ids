namespace NetEvolve.Ids;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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

    /// <summary>
    /// Looks the well-known types up in the referenced assemblies only. The input changes with the references, not with
    /// every edit, so the expensive scan of all references runs once per reference set instead of once per compilation.
    /// </summary>
    internal static Integrations ProbeReferences(
        ImmutableArray<MetadataReference> references,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = CSharpCompilation.Create("NetEvolve.Ids.ReferenceProbe", references: references);
        var detected = Integrations.None;
        foreach (var (integration, metadataNames) in _wellKnownTypes)
        {
            if (metadataNames.Any(name => probe.GetTypeByMetadataName(name) is not null))
            {
                detected |= integration;
            }
        }

        return detected;
    }

    internal static IntegrationSettings Detect(
        Compilation compilation,
        Integrations referenceDetected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detected = Integrations.None;
        foreach (var (integration, metadataNames) in _wellKnownTypes)
        {
            // Without a declaration in source the references alone decide. A source declaration can make the lookup
            // ambiguous with a reference, so that rare case asks the compilation, as the lookup always did.
            var found = metadataNames.Any(name =>
                compilation.Assembly.GetTypeByMetadataName(name) is null
                    ? referenceDetected.HasFlag(integration)
                    : compilation.GetTypeByMetadataName(name) is not null
            );
            if (found)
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
