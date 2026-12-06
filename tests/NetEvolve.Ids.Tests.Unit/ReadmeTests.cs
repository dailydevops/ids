namespace NetEvolve.Ids.Tests.Unit;

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Compiles every <c>csharp</c> block of the README together with the generator.
/// A block is a complete file. It must compile without diagnostics, unless its fence names the expected
/// diagnostics, for example <c>```csharp expect=NEID0010</c>: then exactly those diagnostics must be reported.
/// </summary>
public partial class ReadmeTests
{
    private static readonly string[] _expectedText =
    [
        "docs/rules/usage/neid0010.md",
        "docs/benchmarks.md",
        // docs/benchmarks.md links to these headings.
        "## Query performance (EF Core)",
        "## Serialization performance (System.Text.Json)",
        "## Parse performance (Guid)",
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
        var text = await File.ReadAllTextAsync(GetReadmePath(), cancellationToken);
        var blocks = CodeBlock().Matches(text);

        var failures = new List<string>();
        foreach (Match block in blocks)
        {
            var expected = new HashSet<string>(
                block.Groups["expect"].Success ? block.Groups["expect"].Value.Split(',') : []
            );
            var actual = GetDiagnosticIds(block.Groups["code"].Value, cancellationToken);
            if (!actual.SetEquals(expected))
            {
                var line = text[..block.Index].Count(c => c == '\n') + 1;
                failures.Add(
                    $"README.md line {line}: expected [{string.Join(", ", expected.Order())}], got [{string.Join(", ", actual.Order())}]"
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
        var text = await File.ReadAllTextAsync(GetReadmePath(), cancellationToken);

        foreach (var expected in _expectedText)
        {
            _ = await Assert.That(text).Contains(expected);
        }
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

    // Everything the test host itself loads: the framework, Entity Framework Core, ASP.NET Core OpenAPI and Ulid.
    private static IEnumerable<MetadataReference> GetAllReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));

    private static string GetReadmePath() =>
        Path.Combine(BenchmarkDocumentationTests.FindRepositoryRoot(), "README.md");

    [GeneratedRegex(
        @"^```csharp(?: expect=(?<expect>[\w,]+))?\r?\n(?<code>.*?)^```",
        RegexOptions.Multiline | RegexOptions.Singleline
    )]
    private static partial Regex CodeBlock();
}
