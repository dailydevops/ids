namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;

// The hand-written IFormattable is what the Refit generator sees, see NEID0017.
[Id<Ulid>]
public readonly partial struct RefitDeclaredUlidId : IFormattable;
