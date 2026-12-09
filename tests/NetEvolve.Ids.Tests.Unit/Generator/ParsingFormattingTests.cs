namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Globalization;
using System.Reflection;

public class ParsingFormattingTests
{
    private const string ProbeSource = """
        using System;
        using System.Text;
        using NetEvolve.Ids;

        namespace Shop
        {
            [Id<__BACKING__>] public partial struct OrderId;

            public static class Probe
            {
                public static T Parse<T>(string s) where T : IParsable<T> => T.Parse(s, null);
                public static object? TryParse<T>(string? s) where T : IParsable<T> => T.TryParse(s, null, out var r) ? r : null;
                public static T ParseSpan<T>(string s) where T : ISpanParsable<T> => T.Parse(s.AsSpan(), null);
                public static object? TryParseSpan<T>(string s) where T : ISpanParsable<T> => T.TryParse(s.AsSpan(), null, out var r) ? r : null;
                public static T ParseUtf8<T>(byte[] s) where T : IUtf8SpanParsable<T> => T.Parse(s, null);
                public static object? TryParseUtf8<T>(byte[] s) where T : IUtf8SpanParsable<T> => T.TryParse(s, null, out var r) ? r : null;
                public static string Format<T>(T value, string? format, IFormatProvider? provider) where T : IFormattable => value.ToString(format, provider);
                public static string? FormatSpan<T>(T value, int size, string? format, IFormatProvider? provider) where T : ISpanFormattable
                {
                    Span<char> buffer = stackalloc char[size];
                    return value.TryFormat(buffer, out var written, format, provider) ? new string(buffer[..written]) : null;
                }
                public static string? FormatUtf8<T>(T value, int size, string? format, IFormatProvider? provider) where T : IUtf8SpanFormattable
                {
                    Span<byte> buffer = stackalloc byte[size];
                    return value.TryFormat(buffer, out var written, format, provider) ? Encoding.UTF8.GetString(buffer[..written]) : null;
                }
            }
        }
        """;

    [Test]
    [Arguments("int", typeof(int), "42", "D4")]
    [Arguments("long", typeof(long), "-4000000020", "D12")]
    [Arguments("System.Guid", typeof(Guid), "7f9619ff-8b86-d011-b42d-00c04fc964ff", "N")]
    public async Task Id_ParsesAndFormatsLikeItsRawValue(
        string backing,
        Type backingType,
        string text,
        string format,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            ProbeSource.Replace("__BACKING__", backing, StringComparison.Ordinal),
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
        var assembly = GeneratorHarness.Load(updated);
        var id = assembly.GetType("Shop.OrderId", throwOnError: true)!;
        var probe = assembly.GetType("Shop.Probe", throwOnError: true)!;
        object? Call(string method, params object?[] args) =>
            probe.GetMethod(method)!.MakeGenericMethod(id).Invoke(null, args);

        var raw =
            backingType == typeof(Guid)
                ? Guid.Parse(text)
                : Convert.ChangeType(text, backingType, CultureInfo.InvariantCulture)!;
        var expected = id.GetConstructor([backingType])!.Invoke([raw]);
        var provider = new NumberFormatInfo { NegativeSign = "~" };
        var utf8 = System.Text.Encoding.UTF8.GetBytes(text);

        // Parse, ISpanParsable and IUtf8SpanParsable agree with the raw value
        _ = await Assert.That(Call("Parse", text)).IsEqualTo(expected);
        _ = await Assert.That(Call("TryParse", text)).IsEqualTo(expected);
        _ = await Assert.That(Call("ParseSpan", text)).IsEqualTo(expected);
        _ = await Assert.That(Call("TryParseSpan", text)).IsEqualTo(expected);
        _ = await Assert.That(Call("ParseUtf8", utf8)).IsEqualTo(expected);
        _ = await Assert.That(Call("TryParseUtf8", utf8)).IsEqualTo(expected);

        // invalid input behaves like the raw value
        _ = await Assert.That(Call("TryParse", "not-a-value")).IsNull();
        _ = await Assert.That(Call("TryParse", (string?)null)).IsNull();
        _ = await Assert.That(Call("TryParseSpan", "not-a-value")).IsNull();
        _ = await Assert.That(Call("TryParseUtf8", "not-a-value"u8.ToArray())).IsNull();
        var thrown = await Assert.That(() => Call("Parse", "not-a-value")).Throws<TargetInvocationException>();
        _ = await Assert.That(thrown!.InnerException).IsTypeOf<FormatException>();

        // round trip Parse(ToString())
        _ = await Assert.That(Call("Parse", expected.ToString())).IsEqualTo(expected);

        // formatting equals the raw value for string, char span and UTF-8 span
        var formatted = ((IFormattable)raw).ToString(format, provider);
        _ = await Assert.That(Call("Format", expected, format, provider)).IsEqualTo(formatted);
        _ = await Assert.That(Call("FormatSpan", expected, 64, format, provider)).IsEqualTo(formatted);
        _ = await Assert.That(Call("FormatUtf8", expected, 64, format, provider)).IsEqualTo(formatted);
        _ = await Assert.That(Call("FormatSpan", expected, 1, format, provider)).IsNull();
        _ = await Assert.That(Call("FormatUtf8", expected, 1, format, provider)).IsNull();
    }
}
