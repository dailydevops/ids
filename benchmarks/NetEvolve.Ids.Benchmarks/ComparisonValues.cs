namespace NetEvolve.Ids.Benchmarks;

using System.Globalization;

/// <summary>Synthetic, reproducible raw values shared by the comparison benchmarks.</summary>
internal static class ComparisonValues
{
    public const int Count = 1024;

    public static int IntValue(int i) => unchecked((i * 1_103_515_245) + 12_345);

    public static Guid GuidValue(int i) => new(i, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);

    // A new string per call, so two arrays hold equal but distinct instances.
    public static string StringValue(int i) => $"order-2024-{i:D7}-eu-west-1";

    public static string[] Texts<T>(Func<int, T> value)
        where T : IFormattable =>
        [.. Enumerable.Range(0, Count).Select(i => value(i).ToString(null, CultureInfo.InvariantCulture))];
}
