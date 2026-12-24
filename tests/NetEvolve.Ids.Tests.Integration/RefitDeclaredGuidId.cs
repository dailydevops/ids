namespace NetEvolve.Ids.Tests.Integration;

// The hand-written IFormattable is what the Refit generator sees, see NEID0017.
[Id<Guid>]
public readonly partial struct RefitDeclaredGuidId : IFormattable;
