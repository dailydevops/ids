namespace NetEvolve.Ids.Tests.Unit;

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Compiles every <c>csharp</c> block of the package README together with the generator.
/// A block is a complete file. It must compile without diagnostics, unless its fence names the expected
/// diagnostics, for example <c>```csharp expect=NEID0010</c>: then exactly those diagnostics must be reported.
/// </summary>
public partial class ReadmeTests
{
    private static readonly string[] _solutionText =
    [
        "src/NetEvolve.Ids/README.md",
        "docs/benchmarks.md",
        // docs/benchmarks.md links to these headings.
        "## Query performance (EF Core)",
        "## Serialization performance (System.Text.Json)",
        "## Parse performance (Guid)",
    ];

    private static readonly string[] _packageText =
    [
        // nuget.org does not resolve relative links.
        "https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0010.md",
        "`string`",
        "`byte`",
        "`sbyte`",
        "`short`",
        "`ushort`",
        "`int`",
        "`uint`",
        "`long`",
        "`ulong`",
        "`System.Guid`",
        "`ByteAether.Ulid.Ulid`",
    ];

    [Test]
    public async Task Readme_CodeBlocks_CompileWithTheGenerator(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = await File.ReadAllTextAsync(GetPackageReadmePath(), cancellationToken);
        var blocks = CodeBlock().Matches(text);

        var failures = new List<string>();
        foreach (Match block in blocks)
        {
            // The project references Swashbuckle only on net11.0, see the project file.
            if (!HasSwashbuckle() && block.Groups["code"].Value.Contains("AddSwaggerGen", StringComparison.Ordinal))
            {
                continue;
            }

            // The project references Dapper only on net10.0, see the project file.
            if (!HasDapper() && block.Groups["code"].Value.Contains("using Dapper;", StringComparison.Ordinal))
            {
                continue;
            }

            // MessagePack is not referenced by this project: its System.Memory reference makes every in-memory compilation that
            // loads it report CS1701. MessagePackReadmeTests in the integration tests builds these blocks against the real package.
            if (block.Groups["code"].Value.Contains("using MessagePack;", StringComparison.Ordinal))
            {
                continue;
            }

            // Orleans is not referenced by this project, and its code generator and hosting are heavy for in-memory compilations.
            // OrleansReadmeTests in the integration tests builds these blocks against the real packages.
            if (block.Groups["code"].Value.Contains("using Orleans", StringComparison.Ordinal))
            {
                continue;
            }

            var expected = new HashSet<string>(
                block.Groups["expect"].Success ? block.Groups["expect"].Value.Split(',') : []
            );
            var actual = GetDiagnosticIds(block.Groups["code"].Value, cancellationToken);
            if (!actual.SetEquals(expected))
            {
                var line = text[..block.Index].Count(c => c == '\n') + 1;
                failures.Add(
                    $"src/NetEvolve.Ids/README.md line {line}: expected [{string.Join(", ", expected.Order())}], got [{string.Join(", ", actual.Order())}]"
                );
            }
        }

        _ = await Assert.That(failures).IsEmpty();
        _ = await Assert.That(blocks.Count).IsGreaterThanOrEqualTo(8);
    }

    [Test]
    public async Task Readme_DocumentsBackingTypesAndLinksTheDetails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var package = await File.ReadAllTextAsync(GetPackageReadmePath(), cancellationToken);
        var solution = await File.ReadAllTextAsync(
            Path.Combine(BenchmarkDocumentationTests.FindRepositoryRoot(), "README.md"),
            cancellationToken
        );

        foreach (var expected in _packageText)
        {
            _ = await Assert.That(package).Contains(expected);
        }

        foreach (var expected in _solutionText)
        {
            _ = await Assert.That(solution).Contains(expected);
        }

        // nuget.org shows the package README: every link must be absolute.
        _ = await Assert.That(RelativeLink().IsMatch(package)).IsFalse();
    }

    private static HashSet<string> GetDiagnosticIds(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // A console application, so a block may use top-level statements.
        var compilation = CSharpCompilation.Create(
            "MyShop",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)],
            GetAllReferences(),
            new CSharpCompilationOptions(
                OutputKind.ConsoleApplication,
                nullableContextOptions: NullableContextOptions.Enable,
                generalDiagnosticOption: ReportDiagnostic.Error
            )
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return
        [
            .. updated
                .GetDiagnostics(cancellationToken)
                .Concat(driver.GetRunResult().Diagnostics)
                // CS5001: a block without top-level statements has no entry point, which does not matter here.
                .Where(d => d.Severity >= DiagnosticSeverity.Warning && d.Id != "CS5001")
                .Select(d => d.Id),
        ];
    }

    private static bool HasSwashbuckle() => HasAssembly("Swashbuckle.AspNetCore.SwaggerGen.dll");

    private static bool HasDapper() => HasAssembly("Dapper.dll");

    private static bool HasAssembly(string fileName) =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Any(path => Path.GetFileName(path) == fileName);

    // Everything the test host itself loads: the framework, Entity Framework Core, ASP.NET Core OpenAPI, NSwag, Swashbuckle (net11.0 only), Dapper (net10.0 only), Serilog and Ulid.
    private static IEnumerable<MetadataReference> GetAllReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => GeneratorHarness.CreateFileReference(path));

    private static string GetPackageReadmePath() =>
        Path.Combine(BenchmarkDocumentationTests.FindRepositoryRoot(), "src", "NetEvolve.Ids", "README.md");

    [GeneratedRegex(
        @"^```csharp(?: expect=(?<expect>[\w,]+))?\r?\n(?<code>.*?)^```",
        RegexOptions.Multiline | RegexOptions.Singleline
    )]
    private static partial Regex CodeBlock();

    [GeneratedRegex(@"\]\((?!https://)[^)]*\)")]
    private static partial Regex RelativeLink();
}
