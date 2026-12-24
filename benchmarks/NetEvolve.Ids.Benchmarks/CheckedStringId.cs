namespace NetEvolve.Ids.Benchmarks;

[Id<string>]
internal readonly partial struct CheckedStringId
{
    private static string NormalizeInput(string value) => CheckRules.Normalize(value);

    private static string? Validate(string value) => CheckRules.Validate(value);
}
