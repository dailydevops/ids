namespace NetEvolve.Ids.Xample.Domain;

/// <summary>An ID of the sample domain with a validated value and its own <c>TryCreate</c>.</summary>
[Id<int>]
public readonly partial struct ForeignTryCreateId
{
    private static string? Validate(int value) => value >= 1 ? null : "The value must be at least 1.";

    /// <summary>Creates the ID unless the value is rejected.</summary>
    public static bool TryCreate(int value, out ForeignTryCreateId id, out string? error)
    {
        error = Validate(value);
        id = error is null ? new ForeignTryCreateId(value) : default;
        return error is null;
    }
}
