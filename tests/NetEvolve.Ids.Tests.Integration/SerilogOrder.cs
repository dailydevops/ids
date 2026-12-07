namespace NetEvolve.Ids.Tests.Integration;

/// <summary>A type that uses IDs in every shape the destructuring has to handle; <see cref="SerilogRawOrder"/> is the same type with raw values.</summary>
public sealed record SerilogOrder(
    SerilogOrderId Id,
    SerilogLineId Line,
    SerilogLineId? Optional,
    SerilogCodeId Code,
    SerilogTraceId Trace,
    IReadOnlyList<SerilogLineId> Lines,
    IReadOnlyList<SerilogLineId?> OptionalLines,
    IReadOnlyDictionary<string, SerilogLineId> ByName
);
