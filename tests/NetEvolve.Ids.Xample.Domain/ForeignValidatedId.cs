namespace NetEvolve.Ids.Xample.Domain;

/// <summary>An ID of the sample domain with a validated value.</summary>
[Id<int>]
[IdInstance("Unknown", -1)]
public readonly partial struct ForeignValidatedId
{
    private static string? Validate(int value) => value >= 1 ? null : "The value must be at least 1.";
}
