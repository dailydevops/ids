namespace NetEvolve.Ids.Tests.Unit.Declarations;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

public class UnsupportedBackingTypeTests
{
    // Implements everything the removed custom backing type support required.
    private const string Revision = """
        public readonly record struct Revision(int Major, int Minor)
            : IComparable<Revision>, ISpanParsable<Revision>, ISpanFormattable
        {
            public int CompareTo(Revision other) => Major.CompareTo(other.Major);
            public static Revision Parse(string s, IFormatProvider? provider) => default;
            public static bool TryParse(string? s, IFormatProvider? provider, out Revision result) { result = default; return true; }
            public static Revision Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => default;
            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Revision result) { result = default; return true; }
            public string ToString(string? format, IFormatProvider? provider) => "";
            public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) { charsWritten = 0; return true; }
        }
        """;

    [Test]
    [Arguments("decimal", "decimal")]
    [Arguments("System.DateTime", "System.DateTime")]
    [Arguments("bool", "bool")]
    [Arguments("System.TimeSpan", "System.TimeSpan")]
    [Arguments("Revision", "Revision")]
    [Arguments("Bare", "Bare")]
    [Arguments("Holder", "Holder")]
    public async Task Diagnostic_UnsupportedBackingType_IsReportedOnTheTypeArgument(
        string argument,
        string displayName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(argument);
        var source =
            $"using System;\nusing NetEvolve.Ids;\n{Revision}\npublic struct Bare {{ }}\npublic class Holder {{ }}\n[Id<{argument}>] public partial struct ReleaseId;";

        var result = Run(source, withIntegrations: true, [], cancellationToken);

        var diagnostic = result.Diagnostics.Single(d => d.Id == "NEID0010");
        var message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert.That(message).Contains($"The backing type '{displayName}' is not supported");
        foreach (
            var supported in new[] { "string", "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong" }
        )
        {
            _ = await Assert.That(message).Contains(supported);
        }

        _ = await Assert.That(message).Contains("System.Guid");
        _ = await Assert.That(message).Contains("ByteAether.Ulid.Ulid");
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.IndexOf($"[Id<{argument}>]", StringComparison.Ordinal) + "[Id<".Length);
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo(argument.Length);
        // Only the marker attributes: no ID, no integration, no convention, registration or schema extension.
        _ = await Assert.That(result.GeneratedTrees).HasSingleItem();
    }

    [Test]
    [Arguments("using Marker = NetEvolve.Ids;", "Marker::Id<decimal>", "decimal")]
    // The name of the attribute has no type argument to point at, so the name of the ID is marked.
    [Arguments("using DecimalId = NetEvolve.Ids.IdAttribute<decimal>;", "DecimalId", "ReleaseId")]
    public async Task Diagnostic_UnsupportedBackingType_ThroughAnAlias_IsReported(
        string directive,
        string attribute,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $"{directive}\n[{attribute}] public partial struct ReleaseId;";

        var result = Run(source, withIntegrations: false, [], cancellationToken);

        var span = result.Diagnostics.Single(d => d.Id == "NEID0010").Location.SourceSpan;
        _ = await Assert.That(source.Substring(span.Start, span.Length)).IsEqualTo(expected);
    }

    [Test]
    public async Task Diagnostic_LookAlikeUlidFromAnotherAssembly_IsReported(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Source = """
            using System;
            using NetEvolve.Ids;
            namespace ByteAether.Ulid { public readonly record struct Ulid; }
            [Id<ByteAether.Ulid.Ulid>] public partial struct OrderId;
            """;

        var result = Run(Source, withIntegrations: false, [], cancellationToken);

        _ = await Assert.That(result.Diagnostics.Count(d => d.Id == "NEID0010")).IsEqualTo(1);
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
            [],
            cancellationToken
        );

        _ = await Assert.That(result.Diagnostics.Any(d => d.Id == "NEID0010")).IsFalse();
    }

    [Test]
    [Arguments("string")]
    [Arguments("byte")]
    [Arguments("sbyte")]
    [Arguments("short")]
    [Arguments("ushort")]
    [Arguments("int")]
    [Arguments("uint")]
    [Arguments("long")]
    [Arguments("ulong")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task Declaration_SupportedBackingType_IsAccepted(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = Run(
            $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct ReleaseId;",
            withIntegrations: false,
            [GeneratorHarness.CreateFileReference(typeof(ByteAether.Ulid.Ulid).Assembly.Location)],
            cancellationToken
        );

        _ = await Assert.That(result.Diagnostics.Any(d => d.Id == "NEID0010")).IsFalse();
        _ = await Assert.That(result.GeneratedTrees.Length).IsGreaterThan(1);
    }

    private static GeneratorDriverRunResult Run(
        string source,
        bool withIntegrations,
        MetadataReference[] extra,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            [.. withIntegrations ? References() : [], .. extra],
            cancellationToken
        );
        return GeneratorHarness.Run(compilation, cancellationToken).Driver.GetRunResult();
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
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
