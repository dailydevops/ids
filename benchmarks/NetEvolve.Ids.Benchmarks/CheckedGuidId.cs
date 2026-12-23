namespace NetEvolve.Ids.Benchmarks;

[Id<Guid>]
internal readonly partial struct CheckedGuidId
{
    private static Guid NormalizeInput(Guid value) => CheckRules.Normalize(value);

    private static string? Validate(Guid value) => CheckRules.Validate(value);
}
