namespace NetEvolve.Ids.Tests.Integration;

// The hand-written IFormattable is what the Refit generator sees, see NEID0017.
[Id<long>]
public readonly partial struct RefitDeclaredLongId : IFormattable;
