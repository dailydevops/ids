namespace NetEvolve.Ids.Integration;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Infrastructure;

/// <summary>Detects the integrations of a compilation through a lookup of well-known types in their home assemblies and the auto-generation switch.</summary>
internal static class IntegrationDetector
{
    private const string AutoGenerationAttributeName = "NetEvolve.Ids.IdAutoGenerationAttribute";
    private const string GuidGenerationAttributeName = "NetEvolve.Ids.IdGuidGenerationAttribute";

    // MessagePack 4 moved the formatter interface to the namespace MessagePack and gave it the buffers as type arguments.
    private const string MessagePack4FormatterName = "MessagePack.IMessagePackFormatter`3";
    private const string MessagePackAssembly = "MessagePack";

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
        // Version 4 is found separately, see MessagePack4FormatterName.
        (Integrations.MessagePack, "MessagePack.Formatters.IMessagePackFormatter`1", ["MessagePack"], null),
        // The field codec interface is in Orleans.Serialization since Orleans 7 (Microsoft.Orleans.Serialization, part of the Orleans SDK).
        (Integrations.Orleans, "Orleans.Serialization.Codecs.IFieldCodec`1", ["Orleans.Serialization"], null),
        // The base class of every Newtonsoft.Json converter; Newtonsoft.Json is the one assembly that defines it.
        (Integrations.NewtonsoftJson, "Newtonsoft.Json.JsonConverter", ["Newtonsoft.Json"], null),
        // The logger configuration of Serilog; Serilog is the one assembly that defines it (the sinks and extensions packages only reference it).
        (Integrations.Serilog, "Serilog.LoggerConfiguration", ["Serilog"], null),
    ];

    internal static IntegrationSettings Detect(Compilation compilation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detected = Integrations.None;
        var hasMessagePack4 = false;
        var hasJsonSchemaExporter = false;

        // One pass over the references, comparing names only.
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (
                !hasMessagePack4
                && assembly.Name == MessagePackAssembly
                && assembly.GetTypeByMetadataName(MessagePack4FormatterName) is not null
            )
            {
                hasMessagePack4 = true;
            }

            if (
                !hasJsonSchemaExporter
                && assembly.Name == "System.Text.Json"
                && assembly.GetTypeByMetadataName(JsonSchemaSourceBuilder.ExporterOptionsMetadataName) is not null
            )
            {
                hasJsonSchemaExporter = true;
            }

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

        hasMessagePack4 |= compilation.Assembly.GetTypeByMetadataName(MessagePack4FormatterName) is not null;
        var shape = detected.HasFlag(Integrations.MessagePack) ? MessagePackShape.V3 : MessagePackShape.None;
        if (hasMessagePack4)
        {
            detected |= Integrations.MessagePack;
            shape = SupportsAllowsRefStruct(compilation) ? MessagePackShape.V4AllowsRefStruct : MessagePackShape.V4;
        }

        hasJsonSchemaExporter =
            hasJsonSchemaExporter
            || compilation.Assembly.GetTypeByMetadataName(JsonSchemaSourceBuilder.ExporterOptionsMetadataName)
                is not null;

        return new IntegrationSettings(
            detected,
            IsAutoGenerationEnabled(compilation),
            new EquatableArray<ExplicitIntegration>(
                IdDeclarationFactory.GetExplicitIntegrations(compilation.Assembly, cancellationToken)
            ),
            shape,
            GetGuidKind(compilation),
            hasJsonSchemaExporter
        );
    }

    // Auto unless the assembly asks for random Guids.
    private static GuidKind GetGuidKind(Compilation compilation)
    {
        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (
                attribute.AttributeClass is { Name: "IdGuidGenerationAttribute" } guidClass
                && guidClass.ToDisplayString() == GuidGenerationAttributeName
                && attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value is int kind
            )
            {
                return kind == (int)GuidKind.Version4 ? GuidKind.Version4 : GuidKind.Auto;
            }
        }

        return GuidKind.Auto;
    }

    // LanguageVersion.CSharp13 by its value: the older Roslyn builds have no such member.
    private const LanguageVersion CSharp13 = (LanguageVersion)1300;

    // The condition under which MessagePack itself constrains the buffers of a formatter with allows ref struct, evaluated on the
    // consuming compilation: the runtime can run it (corelib has RuntimeFeature.ByRefLikeGenerics) and the language can express it.
    private static bool SupportsAllowsRefStruct(Compilation compilation) =>
        compilation is CSharpCompilation csharp
        && csharp.LanguageVersion.MapSpecifiedToEffectiveVersion() >= CSharp13
        && compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.RuntimeFeature") is { } runtimeFeature
        && !runtimeFeature.GetMembers("ByRefLikeGenerics").IsEmpty;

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
                attribute.AttributeClass is { Name: "IdAutoGenerationAttribute" } autoClass
                && autoClass.ToDisplayString() == AutoGenerationAttributeName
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
