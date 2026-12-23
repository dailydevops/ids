namespace NetEvolve.Ids.Benchmarks;

using Vogen;

[ValueObject<System.Guid>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
internal readonly partial struct VogenCheckedGuidId
{
    private static Guid NormalizeInput(Guid input) => CheckRules.Normalize(input);

    private static Validation Validate(Guid input) =>
        CheckRules.Validate(input) is { } error ? Validation.Invalid(error) : Validation.Ok;
}
