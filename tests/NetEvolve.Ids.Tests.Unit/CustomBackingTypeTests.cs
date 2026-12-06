namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public class CustomBackingTypeTests
{
    // Implements the required interfaces partly explicitly, so the generated code must not rely on public members.
    private const string Revision = """
        public readonly record struct Revision(int Major, int Minor)
            : IComparable<Revision>, ISpanParsable<Revision>, ISpanFormattable
        {
            int IComparable<Revision>.CompareTo(Revision other) =>
                Major != other.Major ? Major.CompareTo(other.Major) : Minor.CompareTo(other.Minor);

            static Revision IParsable<Revision>.Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

            static bool IParsable<Revision>.TryParse(string? s, IFormatProvider? provider, out Revision result) =>
                TryParse(s.AsSpan(), provider, out result);

            public static Revision Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
                TryParse(s, provider, out var result) ? result : throw new FormatException();

            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Revision result)
            {
                var dot = s.IndexOf('.');
                if (dot > 0 && int.TryParse(s[..dot], out var major) && int.TryParse(s[(dot + 1)..], out var minor))
                {
                    result = new Revision(major, minor);
                    return true;
                }

                result = default;
                return false;
            }

            public string ToString(string? format, IFormatProvider? provider) => $"{Major}.{Minor}";

            public bool TryFormat(
                Span<char> destination,
                out int charsWritten,
                ReadOnlySpan<char> format,
                IFormatProvider? provider
            ) => destination.TryWrite($"{Major}.{Minor}", out charsWritten);
        }

        """;

    [Test]
    public async Task Id_WithCustomValueType_CompilesAndBehavesLikeItsBackingType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadAssembly(
                """
                using System.ComponentModel;
                using System.Text.Json;
                using System.Collections.Generic;
                [Id<Revision>] public partial struct ReleaseId;
                public static class Probe
                {
                    public static ReleaseId Id(int major, int minor) => new ReleaseId(new Revision(major, minor));
                    public static string Json() => JsonSerializer.Serialize(Id(1, 2));
                    public static bool JsonRoundTrip() => JsonSerializer.Deserialize<ReleaseId>("{\"Major\":3,\"Minor\":4}") == Id(3, 4);
                    public static string FromConverter() =>
                        ((ReleaseId)TypeDescriptor.GetConverter(typeof(ReleaseId)).ConvertFromString("5.6")!).Value.ToString("", null);
                    public static string? ToConverter() => TypeDescriptor.GetConverter(typeof(ReleaseId)).ConvertToString(Id(7, 8));
                    public static int EfToProvider() => ((Revision)new ReleaseId.EfCoreValueConverter().ConvertToProvider(Id(9, 10))!).Major;
                    public static int EfFromProvider() =>
                        ((ReleaseId)new ReleaseId.EfCoreValueConverter().ConvertFromProvider(new Revision(11, 12))!).Value.Minor;
                    public static int Compare() => Id(1, 9).CompareTo(Id(2, 0));
                    public static bool Operators() => Id(1, 9) < Id(2, 0) && Id(2, 0) >= Id(2, 0) && Id(1, 1) != Id(1, 2);
                    public static bool EqualHash() => Id(1, 2).GetHashCode() == Id(1, 2).GetHashCode() && Id(1, 2).Equals(Id(1, 2));
                    public static bool IsEmpty() => ReleaseId.Empty.IsEmpty && !Id(1, 2).IsEmpty;
                    public static string Format() => Id(1, 2).ToString("", null);
                    public static string FormatSpan() { Span<char> d = stackalloc char[8]; return Id(1, 2).TryFormat(d, out var n, default, null) ? new string(d[..n]) : "-"; }
                    public static string Parse() => ReleaseId.Parse("4.5", null).Value.ToString("", null);
                    public static string ParseSpan() => ReleaseId.Parse("4.5".AsSpan(), null).Value.ToString("", null);
                    public static bool TryParse() => ReleaseId.TryParse("4.5", null, out var r) && r == Id(4, 5) && !ReleaseId.TryParse("x", null, out _);
                    public static bool TryParseSpan() => ReleaseId.TryParse("4.5".AsSpan(), null, out var r) && r == Id(4, 5) && !ReleaseId.TryParse("x".AsSpan(), null, out _);
                    public static string Sorted()
                    {
                        var list = new List<ReleaseId> { Id(2, 0), Id(1, 5), Id(1, 2) };
                        list.Sort();
                        return string.Join(",", list.ConvertAll(i => i.Value.ToString("", null)));
                    }
                }
                """,
                cancellationToken
            )
            .GetType("Probe", throwOnError: true)!;

        object? Call(string name) => probe.GetMethod(name)!.Invoke(null, null);

        _ = await Assert.That(Call("Json")).IsEqualTo("""{"Major":1,"Minor":2}""");
        _ = await Assert.That((bool)Call("JsonRoundTrip")!).IsTrue();
        _ = await Assert.That(Call("FromConverter")).IsEqualTo("5.6");
        _ = await Assert.That(Call("ToConverter")).IsEqualTo("7.8");
        _ = await Assert.That(Call("EfToProvider")).IsEqualTo(9);
        _ = await Assert.That(Call("EfFromProvider")).IsEqualTo(12);
        _ = await Assert.That((int)Call("Compare")!).IsLessThan(0);
        _ = await Assert.That((bool)Call("Operators")!).IsTrue();
        _ = await Assert.That((bool)Call("EqualHash")!).IsTrue();
        _ = await Assert.That((bool)Call("IsEmpty")!).IsTrue();
        _ = await Assert.That(Call("Format")).IsEqualTo("1.2");
        _ = await Assert.That(Call("FormatSpan")).IsEqualTo("1.2");
        _ = await Assert.That(Call("Parse")).IsEqualTo("4.5");
        _ = await Assert.That(Call("ParseSpan")).IsEqualTo("4.5");
        _ = await Assert.That((bool)Call("TryParse")!).IsTrue();
        _ = await Assert.That((bool)Call("TryParseSpan")!).IsTrue();
        _ = await Assert.That(Call("Sorted")).IsEqualTo("1.2,1.5,2.0");
    }

    [Test]
    public async Task Id_WithCustomValueType_JsonNull_ThrowsJsonExceptionOrMapsNullableToNull(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadAssembly(
                """
                using System.Text.Json;
                [Id<Revision>] public partial struct ReleaseId;
                public static class Probe
                {
                    public static string Null()
                    {
                        try { _ = JsonSerializer.Deserialize<ReleaseId>("null"); return "none"; }
                        catch (Exception exception) { return exception.GetType().Name; }
                    }

                    public static bool NullableNull() => JsonSerializer.Deserialize<ReleaseId?>("null") is null;
                }
                """,
                cancellationToken
            )
            .GetType("Probe", throwOnError: true)!;

        _ = await Assert.That(probe.GetMethod("Null")!.Invoke(null, null)).IsEqualTo("JsonException");
        _ = await Assert.That((bool)probe.GetMethod("NullableNull")!.Invoke(null, null)!).IsTrue();
    }

    [Test]
    public async Task Id_WithCustomValueTypeWithoutUtf8Support_DoesNotImplementUtf8Interfaces(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = LoadAssembly("[Id<Revision>] public partial struct ReleaseId;", cancellationToken)
            .GetType("ReleaseId", throwOnError: true)!;

        _ = await Assert.That(id.GetInterfaces().Any(i => i.Name.Contains("Utf8", StringComparison.Ordinal))).IsFalse();
    }

    [Test]
    public async Task Id_WithFrameworkValueTypeWithUtf8Support_KeepsTheUtf8Members(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = LoadAssembly(
            """
            [Id<decimal>] public partial struct PriceId;
            public static class Probe
            {
                public static string Utf8() => PriceId.Parse("12.5"u8, System.Globalization.CultureInfo.InvariantCulture).ToString("", System.Globalization.CultureInfo.InvariantCulture);
                public static bool TryUtf8() => PriceId.TryParse("12.5"u8, System.Globalization.CultureInfo.InvariantCulture, out var id) && id.Value == 12.5m;
                public static string FormatUtf8() { Span<byte> d = stackalloc byte[8]; return PriceId.Parse("1.5", System.Globalization.CultureInfo.InvariantCulture).TryFormat(d, out var n, default, System.Globalization.CultureInfo.InvariantCulture) ? System.Text.Encoding.UTF8.GetString(d[..n]) : "-"; }
            }
            """,
            cancellationToken
        );
        var probe = assembly.GetType("Probe", throwOnError: true)!;

        _ = await Assert.That(probe.GetMethod("Utf8")!.Invoke(null, null)).IsEqualTo("12.5");
        _ = await Assert.That((bool)probe.GetMethod("TryUtf8")!.Invoke(null, null)!).IsTrue();
        _ = await Assert.That(probe.GetMethod("FormatUtf8")!.Invoke(null, null)).IsEqualTo("1.5");
        _ = await Assert
            .That(
                assembly
                    .GetType("PriceId")!
                    .GetInterfaces()
                    .Any(i => i.Name.StartsWith("IUtf8SpanParsable", StringComparison.Ordinal))
            )
            .IsTrue();
    }

    [Test]
    public async Task Declaration_UnresolvedBackingType_ReportsNoBackingTypeDiagnostic(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = Run(
            "using NetEvolve.Ids;\n[Id<Missing>] public partial struct ReleaseId;",
            false,
            cancellationToken
        );

        _ = await Assert.That(result.Diagnostics.Any(d => d.Id == "NEID0010")).IsFalse();
    }

    [Test]
    public async Task Diagnostic_ValueTypeWithoutInterfaces_ListsAllMissingOnTheTypeArgument(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Declaration = "[Id<Bare>] public partial struct ReleaseId;";
        var source = "using NetEvolve.Ids;\npublic struct Bare { }\n" + Declaration;

        var result = Run(source, withIntegrations: false, cancellationToken);

        var diagnostic = result.Diagnostics.Single(d => d.Id == "NEID0010");
        var message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert.That(message).Contains("IEquatable<Bare>");
        _ = await Assert.That(message).Contains("IComparable<Bare>");
        _ = await Assert.That(message).Contains("ISpanParsable<Bare>");
        _ = await Assert.That(message).Contains("ISpanFormattable");
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.IndexOf("Bare>]", StringComparison.Ordinal));
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo("Bare".Length);
        _ = await Assert.That(result.GeneratedTrees).HasSingleItem();
    }

    [Test]
    public async Task Diagnostic_ValueTypeWithSomeInterfaces_ListsOnlyTheMissingOnes(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = """
            using NetEvolve.Ids;
            public readonly struct Half : System.IEquatable<Half>, System.ISpanFormattable
            {
                public bool Equals(Half other) => true;
                public string ToString(string? format, System.IFormatProvider? provider) => "";
                public bool TryFormat(System.Span<char> destination, out int charsWritten, System.ReadOnlySpan<char> format, System.IFormatProvider? provider)
                {
                    charsWritten = 0;
                    return true;
                }
            }
            [Id<Half>] public partial struct ReleaseId;
            """;

        var result = Run(source, withIntegrations: false, cancellationToken);

        var message = result
            .Diagnostics.Single(d => d.Id == "NEID0010")
            .GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        _ = await Assert.That(message).Contains("IComparable<Half>");
        _ = await Assert.That(message).Contains("ISpanParsable<Half>");
        _ = await Assert.That(message).DoesNotContain("IEquatable<Half>");
        _ = await Assert.That(message).DoesNotContain("ISpanFormattable");
    }

    [Test]
    [Arguments("public class Holder { }", "Holder")]
    [Arguments("public sealed record Holder(int Value);", "Holder")]
    public async Task Diagnostic_ReferenceType_IsReportedOnTheTypeArgument(
        string backing,
        string argument,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(backing);
        ArgumentNullException.ThrowIfNull(argument);
        var source = $"using NetEvolve.Ids;\n{backing}\n[Id<{argument}>] public partial struct ReleaseId;";

        var result = Run(source, withIntegrations: false, cancellationToken);

        var diagnostic = result.Diagnostics.Single(d => d.Id == "NEID0010");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert
            .That(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .Contains("value type");
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.IndexOf($"{argument}>]", StringComparison.Ordinal));
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(argument.Length);
        _ = await Assert.That(result.GeneratedTrees).HasSingleItem();
    }

    [Test]
    [Arguments("public struct Bare { }")]
    [Arguments("public class Holder { }")]
    public async Task Declaration_UnsupportedBackingType_GeneratesNoSourceAtAll(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(backing);
        var name = backing.Split(' ')[2];
        var source = $"using NetEvolve.Ids;\n{backing}\n[Id<{name}>] public partial struct ReleaseId;";

        var result = Run(source, withIntegrations: true, cancellationToken);

        // Only the marker attributes: no ID, no integration, no convention, registration or schema extension.
        _ = await Assert.That(result.GeneratedTrees).HasSingleItem();
        _ = await Assert.That(result.Diagnostics.Count(d => d.Id == "NEID0010")).IsEqualTo(1);
    }

    [Test]
    [Arguments("int")]
    [Arguments("ulong")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    public async Task Declaration_BuiltInBackingType_IsNotChecked(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = Run(
            $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct ReleaseId;",
            false,
            cancellationToken
        );

        _ = await Assert.That(result.Diagnostics.Any(d => d.Id == "NEID0010")).IsFalse();
        _ = await Assert.That(result.GeneratedTrees.Length).IsGreaterThan(1);
    }

    private static GeneratorDriverRunResult Run(
        string source,
        bool withIntegrations,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            withIntegrations ? References() : [],
            cancellationToken
        );
        return GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();
    }

    private static Assembly LoadAssembly(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using System;\nusing NetEvolve.Ids;\n" + source + "\n" + Revision,
            References(),
            cancellationToken
        );
        var assembly = GeneratorHarness.Load(GeneratorHarness.Run(compilation, cancellationToken).Compilation);
        // TypeDescriptor resolves the converter from the attribute by assembly-qualified name.
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) => args.Name == assembly.FullName ? assembly : null;
        return assembly;
    }

    private static IEnumerable<MetadataReference> References() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
            {
                var name = Path.GetFileName(path);
                return name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)
                    || name
                        is "System.Text.Json.dll"
                            or "System.Text.Encodings.Web.dll"
                            or "System.Memory.dll"
                            or "System.Runtime.InteropServices.dll"
                            or "System.Linq.Expressions.dll"
                            or "System.Linq.dll"
                            or "System.Collections.dll"
                            or "System.ComponentModel.dll"
                            or "System.ComponentModel.Primitives.dll"
                            or "System.ComponentModel.TypeConverter.dll"
                            or "System.ObjectModel.dll"
                            or "System.Globalization.dll"
                            or "System.Data.Common.dll"
                            or "System.Console.dll"
                            or "System.Threading.Tasks.dll";
            })
            .Select(path => MetadataReference.CreateFromFile(path));
}
