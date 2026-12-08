namespace NetEvolve.Ids.Benchmarks.VogenNoValidation;

using Vogen;

/// <summary>A Vogen value object compiled without the initialization field.</summary>
[ValueObject<string>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
public readonly partial struct VogenNoValidationStringId;
