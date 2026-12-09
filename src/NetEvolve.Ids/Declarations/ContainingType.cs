namespace NetEvolve.Ids.Declarations;

using Microsoft.CodeAnalysis;

/// <summary>Description of a type that encloses an ID declaration.</summary>
internal sealed record ContainingType(
    string Name,
    string Keyword,
    Accessibility Accessibility,
    bool IsPartial,
    int TypeParameterCount
);
