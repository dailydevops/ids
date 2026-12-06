namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Ids;

public sealed record Body(
    ParityIntId Number,
    ParityLongId Big,
    ParityGuidId Key,
    ParityStringId Text,
    ParityIntId? Maybe,
    IReadOnlyList<ParityGuidId> Many,
    IReadOnlyList<ParityLongId> Items,
    IReadOnlyDictionary<ParityIntId, string> ByKey,
    IReadOnlyDictionary<ParityGuidId, ParityStringId> KeyAndValue
);
