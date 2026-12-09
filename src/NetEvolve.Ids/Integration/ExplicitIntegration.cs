namespace NetEvolve.Ids.Integration;

using NetEvolve.Ids.Infrastructure;

/// <summary>Value-equatable <c>[IdSupport…]</c> request on one ID.</summary>
/// <param name="Integration">The requested integration.</param>
/// <param name="Location">Location of the attribute.</param>
internal sealed record ExplicitIntegration(Integrations Integration, SourceLocation Location);
