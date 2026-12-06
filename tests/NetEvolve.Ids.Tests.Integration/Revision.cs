namespace NetEvolve.Ids.Tests.Integration;

using System.Globalization;

/// <summary>Custom backing type with its own JSON shape (an object), neither a built-in nor a string.</summary>
internal readonly record struct Revision(int Major, int Minor)
    : IComparable<Revision>,
        ISpanParsable<Revision>,
        ISpanFormattable
{
    public int CompareTo(Revision other) =>
        Major != other.Major ? Major.CompareTo(other.Major) : Minor.CompareTo(other.Minor);

    public static Revision Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static bool TryParse(string? s, IFormatProvider? provider, out Revision result) =>
        TryParse(s.AsSpan(), provider, out result);

    public static Revision Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
        TryParse(s, provider, out var result) ? result : throw new FormatException("Not a revision.");

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Revision result)
    {
        var dot = s.IndexOf('.');
        if (
            dot > 0
            && int.TryParse(s[..dot], NumberStyles.None, provider, out var major)
            && int.TryParse(s[(dot + 1)..], NumberStyles.None, provider, out var minor)
        )
        {
            result = new Revision(major, minor);
            return true;
        }

        result = default;
        return false;
    }

    public string ToString(string? format, IFormatProvider? provider) => string.Create(provider, $"{Major}.{Minor}");

    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider
    ) => destination.TryWrite(provider, $"{Major}.{Minor}", out charsWritten);
}
