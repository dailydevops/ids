namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Ids;

/// <summary>Custom backing type; internal, so minimal APIs only.</summary>
internal readonly record struct Versioned(RevisionBoundId Version, RevisionBoundId? Optional);
