namespace NetEvolve.Ids.Xample.Domain;

/// <summary>An ID of the sample domain with a normalized string value.</summary>
[Id<string>]
public readonly partial struct ForeignNormalizedId
{
    private static string NormalizeInput(string value) => value.ToUpperInvariant();
}
