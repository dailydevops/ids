namespace NetEvolve.Ids.Integration;

using System.Collections.Immutable;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Infrastructure;

/// <summary>
/// Value-equatable, compilation-wide integration decision. It holds no symbol or compilation reference, so the
/// incremental pipeline stays cacheable.
/// </summary>
/// <param name="Detected">Integrations whose library is referenced by the compilation.</param>
/// <param name="AutoGeneration">Whether integrations are generated automatically, see <c>IdAutoGenerationAttribute</c>.</param>
/// <param name="AssemblyRequests">Integrations requested through assembly-level <c>[IdSupport…]</c> attributes.</param>
/// <param name="MessagePackShape">The API of the referenced MessagePack, which decides how its formatter is emitted.</param>
/// <param name="GuidKind">How <c>New()</c> of a Guid ID creates its value, see <c>IdGuidGenerationAttribute</c>.</param>
/// <param name="HasJsonSchemaExporter">Whether System.Text.Json has the schema exporter.</param>
internal sealed record IntegrationSettings(
    Integrations Detected,
    bool AutoGeneration,
    EquatableArray<ExplicitIntegration> AssemblyRequests = default,
    MessagePackShape MessagePackShape = MessagePackShape.None,
    GuidKind GuidKind = GuidKind.Auto,
    bool HasJsonSchemaExporter = false
)
{
    /// <summary>
    /// Copy without the positions of the assembly-level requests, so an edit that only moves them leaves it equal. Only
    /// the diagnostics of the assembly-level requests need the positions.
    /// </summary>
    internal IntegrationSettings WithoutLocations() =>
        AssemblyRequests.AsImmutableArray().IsEmpty
            ? this
            : this with
            {
                AssemblyRequests = new EquatableArray<ExplicitIntegration>(
                    AssemblyRequests
                        .AsImmutableArray()
                        .Select(static request => request with { Location = SourceLocation.None })
                        .ToImmutableArray()
                ),
            };

    /// <summary>Whether an assembly-level attribute requests the integration.</summary>
    internal bool IsRequestedByAssembly(Integrations integration) =>
        AssemblyRequests.AsImmutableArray().Any(request => request.Integration == integration);

    /// <summary>
    /// Integrations generated without an explicit request: all detected ones except the opt-in ones, or none when auto
    /// generation is off. The TypeConverter is opt-in because its library is referenced by practically every project, so
    /// detection says nothing about use; it is generated only on <c>[IdSupportTypeConverter]</c>. The same holds for Newtonsoft.Json,
    /// which many projects reference transitively without using it; its converter is generated only on <c>[IdSupportNewtonsoftJson]</c>.
    /// </summary>
    internal Integrations Enabled => AutoGeneration ? Detected & ~OptIn : Integrations.None;

    private const Integrations OptIn = Integrations.TypeConverter | Integrations.NewtonsoftJson;

    /// <summary>Integrations generated for the ID: the enabled ones plus every requested (assembly or ID level), detected one.</summary>
    internal Integrations Resolve(IdDeclaration declaration)
    {
        var resolved = Enabled;
        foreach (var request in AssemblyRequests.AsImmutableArray())
        {
            resolved |= request.Integration & Detected;
        }

        foreach (var request in declaration.ExplicitIntegrations.AsImmutableArray())
        {
            resolved |= request.Integration & Detected;
        }

        // Newtonsoft.Json asks no JsonConverter for a dictionary key; it reads the key through the TypeConverter only. The
        // converter is therefore generated with it, through the same flag as [IdSupportTypeConverter]. Without the home
        // assembly of the TypeConverter its code would not compile, so it is then left out.
        if (resolved.HasFlag(Integrations.NewtonsoftJson))
        {
            resolved |= Integrations.TypeConverter & Detected;
        }

        return resolved;
    }
}
