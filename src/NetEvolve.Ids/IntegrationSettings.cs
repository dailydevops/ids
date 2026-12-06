namespace NetEvolve.Ids;

/// <summary>
/// Value-equatable, compilation-wide integration decision. It holds no symbol or compilation reference, so the
/// incremental pipeline stays cacheable.
/// </summary>
/// <param name="Detected">Integrations whose library is referenced by the compilation.</param>
/// <param name="AutoGeneration">Whether integrations are generated automatically, see <c>IdAutoGenerationAttribute</c>.</param>
internal sealed record IntegrationSettings(Integrations Detected, bool AutoGeneration)
{
    /// <summary>Integrations generated without an explicit request: all detected ones, or none when auto generation is off.</summary>
    internal Integrations Enabled => AutoGeneration ? Detected : Integrations.None;

    /// <summary>Integrations generated for the ID: the enabled ones plus every explicitly requested, detected one.</summary>
    internal Integrations Resolve(IdDeclaration declaration)
    {
        var resolved = Enabled;
        foreach (var request in declaration.ExplicitIntegrations.AsImmutableArray())
        {
            resolved |= request.Integration & Detected;
        }

        return resolved;
    }
}
