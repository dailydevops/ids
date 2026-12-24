namespace NetEvolve.Ids.Benchmarks;

[Id<int>]
internal readonly partial struct CheckedIntId
{
    private static int NormalizeInput(int value) => CheckRules.Normalize(value);

    private static string? Validate(int value) => CheckRules.Validate(value);
}
