namespace NetEvolve.Ids.Foreign;

using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;

/// <summary>One ID of a referenced assembly with every integration requested for it, free of source locations.</summary>
/// <param name="Declaration">Model of the ID built from the referenced type.</param>
/// <param name="Requested">Union of the integrations of all requests for the ID.</param>
internal sealed record ForeignModel(IdDeclaration Declaration, Integrations Requested);
