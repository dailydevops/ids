namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Raw;

/// <summary>Custom backing type; internal, so minimal APIs only.</summary>
internal readonly record struct Versioned(Revision Version, Revision? Optional);
