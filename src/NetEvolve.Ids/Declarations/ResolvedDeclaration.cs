namespace NetEvolve.Ids.Declarations;

using NetEvolve.Ids.Integration;

/// <summary>
/// Location-free declaration together with the integrations resolved for it and its validity. It is computed once
/// per ID and shared by every emitter.
/// </summary>
/// <param name="Declaration">The declaration without source locations.</param>
/// <param name="Integrations">The integrations generated for the declaration.</param>
/// <param name="IsValid">Whether the declaration passes every check that blocks generation.</param>
/// <param name="MessagePackShape">The API of the MessagePack the compilation references, for the formatter.</param>
/// <param name="GuidKind">How <c>New()</c> of a Guid ID creates its value.</param>
internal readonly record struct ResolvedDeclaration(
    IdDeclaration Declaration,
    Integrations Integrations,
    bool IsValid,
    MessagePackShape MessagePackShape = MessagePackShape.None,
    GuidKind GuidKind = GuidKind.Auto
);
