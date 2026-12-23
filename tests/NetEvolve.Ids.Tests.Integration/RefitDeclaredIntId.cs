namespace NetEvolve.Ids.Tests.Integration;

// The hand-written IFormattable is what the Refit generator sees, see NEID0017.
[Id<int>]
public readonly partial struct RefitDeclaredIntId : IFormattable;
