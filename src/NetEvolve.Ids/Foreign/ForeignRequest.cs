namespace NetEvolve.Ids.Foreign;

using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Integration;

/// <summary>
/// Value-equatable <c>[assembly: IdSupport…&lt;T&gt;]</c> request for an ID of a referenced assembly.
/// </summary>
/// <param name="Integration">The requested integration.</param>
/// <param name="TypeName">Display name of the type argument, for diagnostics.</param>
/// <param name="Declaration">Model of the ID built from the referenced type, <see langword="null"/> when the type is no ID of a referenced assembly.</param>
/// <param name="Location">Location of the attribute.</param>
internal sealed record ForeignRequest(
    Integrations Integration,
    string TypeName,
    IdDeclaration? Declaration,
    SourceLocation Location
);
