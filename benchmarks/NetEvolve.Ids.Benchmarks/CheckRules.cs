namespace NetEvolve.Ids.Benchmarks;

/// <summary>
/// The rules of the checked IDs, written once: the hooks of NetEvolve.Ids and Vogen call <c>Normalize</c> and
/// <c>Validate</c>, the raw rows call <c>Create</c> and <c>TryCreate</c>, which apply them by hand.
/// </summary>
internal static class CheckRules
{
    internal const int MaxLength = 64;

    internal static int Normalize(int value) => value;

    internal static Guid Normalize(Guid value) => value;

    internal static string Normalize(string value) => value.Trim();

    internal static string? Validate(int value) => value > 0 ? null : "The value must be greater than 0.";

    internal static string? Validate(Guid value) => value != Guid.Empty ? null : "The value must not be empty.";

    internal static string? Validate(string value) =>
        value.Length is > 0 and <= MaxLength ? null : "The value must have 1 to 64 characters.";

    internal static int Create(int value)
    {
        value = Normalize(value);
        return Validate(value) is { } error ? throw new ArgumentException(error, nameof(value)) : value;
    }

    internal static Guid Create(Guid value)
    {
        value = Normalize(value);
        return Validate(value) is { } error ? throw new ArgumentException(error, nameof(value)) : value;
    }

    internal static string Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        value = Normalize(value);
        return Validate(value) is { } error ? throw new ArgumentException(error, nameof(value)) : value;
    }

    internal static bool TryCreate(int value, out int result)
    {
        result = Normalize(value);
        return Validate(result) is null;
    }

    internal static bool TryCreate(Guid value, out Guid result)
    {
        result = Normalize(value);
        return Validate(result) is null;
    }

    internal static bool TryCreate(string? value, out string result)
    {
        result = value is null ? string.Empty : Normalize(value);
        return value is not null && Validate(result) is null;
    }
}
