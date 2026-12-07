namespace NetEvolve.Ids.Tests.Integration;

/// <summary>The raw-value counterpart of <see cref="SerilogOrder"/>.</summary>
public sealed record SerilogRawOrder(
    Guid Id,
    int Line,
    int? Optional,
    string Code,
    ByteAether.Ulid.Ulid Trace,
    IReadOnlyList<int> Lines,
    IReadOnlyList<int?> OptionalLines,
    IReadOnlyDictionary<string, int> ByName
);
