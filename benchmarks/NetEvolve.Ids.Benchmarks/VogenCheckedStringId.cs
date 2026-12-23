namespace NetEvolve.Ids.Benchmarks;

using Vogen;

[ValueObject<string>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
internal readonly partial struct VogenCheckedStringId
{
    private static string NormalizeInput(string input) => CheckRules.Normalize(input);

    private static Validation Validate(string input) =>
        CheckRules.Validate(input) is { } error ? Validation.Invalid(error) : Validation.Ok;
}
