namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Globalization;

/// <summary>One row of a BenchmarkDotNet CSV report; the values are the strings BenchmarkDotNet printed, with their unit.</summary>
internal sealed record BenchmarkRow(string Method, string Mean, string StdDev, string Ratio, string Allocated)
{
    /// <summary>The standard deviation is above 10 % of the mean, so the row is a measurement with a wide spread, not a difference.</summary>
    internal bool IsNoisy => 10 * Parse(StdDev, Time) > MeanNanoseconds;

    internal double MeanNanoseconds => Parse(Mean, Time);

    internal double AllocatedBytes => Parse(Allocated, Size);

    private static readonly Dictionary<string, double> Time = new(StringComparer.Ordinal)
    {
        ["ns"] = 1,
        ["us"] = 1e3,
        ["μs"] = 1e3,
        ["ms"] = 1e6,
        ["s"] = 1e9,
    };

    private static readonly Dictionary<string, double> Size = new(StringComparer.Ordinal)
    {
        ["B"] = 1,
        ["KB"] = 1024,
        ["MB"] = 1024 * 1024,
        ["GB"] = 1024.0 * 1024 * 1024,
    };

    private static double Parse(string text, Dictionary<string, double> units)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (
            parts.Length != 2
            || !units.TryGetValue(parts[1], out var factor)
            || !double.TryParse(
                parts[0],
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out var value
            )
        )
        {
            throw new InvalidDataException($"'{text}' is not a value with a known unit.");
        }

        return value * factor;
    }
}
