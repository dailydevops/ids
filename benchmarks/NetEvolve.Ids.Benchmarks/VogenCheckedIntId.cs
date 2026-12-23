namespace NetEvolve.Ids.Benchmarks;

using Vogen;

[ValueObject<int>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
internal readonly partial struct VogenCheckedIntId
{
    private static int NormalizeInput(int input) => CheckRules.Normalize(input);

    private static Validation Validate(int input) =>
        CheckRules.Validate(input) is { } error ? Validation.Invalid(error) : Validation.Ok;
}
