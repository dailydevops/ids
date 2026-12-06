namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Raw;

public sealed record Body(
    int Number,
    long Big,
    Guid Key,
    string Text,
    int? Maybe,
    IReadOnlyList<Guid> Many,
    IReadOnlyList<long> Items,
    IReadOnlyDictionary<int, string> ByKey,
    IReadOnlyDictionary<Guid, string> KeyAndValue
);
