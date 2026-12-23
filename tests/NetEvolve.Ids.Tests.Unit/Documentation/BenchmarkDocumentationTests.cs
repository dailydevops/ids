namespace NetEvolve.Ids.Tests.Unit.Documentation;

using System.Globalization;
using System.Text.RegularExpressions;

public class BenchmarkDocumentationTests
{
    [Test]
    public async Task EveryBenchmarkClass_IsListedInBenchmarkPage(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = FindRepositoryRoot();
        var page = Path.Combine(root, "docs", "benchmarks.md");
        _ = await Assert.That(File.Exists(page)).IsTrue();
        var text = await File.ReadAllTextAsync(page, cancellationToken);

        var classes = Directory
            .GetFiles(Path.Combine(root, "benchmarks", "NetEvolve.Ids.Benchmarks"), "*Benchmarks.cs")
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();

        _ = await Assert.That(classes).IsNotEmpty();
        foreach (var name in classes)
        {
            _ = await Assert.That(text).Contains(name!);
        }
    }

    [Test]
    [Arguments("GeneratorBenchmarks")]
    [Arguments("ForeignGeneratorBenchmarks")]
    [Arguments("BuildCostBenchmarks")]
    [Arguments("AllIntegrationsEmitBenchmarks")]
    public async Task EveryBenchmarkMethod_OfGeneratorClasses_IsListedInBenchmarkPage(
        string className,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = FindRepositoryRoot();
        var text = await File.ReadAllTextAsync(Path.Combine(root, "docs", "benchmarks.md"), cancellationToken);
        var source = await File.ReadAllTextAsync(
            Path.Combine(root, "benchmarks", "NetEvolve.Ids.Benchmarks", className + ".cs"),
            cancellationToken
        );

        var methods = Regex
            .Matches(source, @"\[Benchmark(?:\([^)]*\))?\]\s+(?:\[[^\]]*\]\s+)*public \S+ (\w+)\(")
            .Select(match => match.Groups[1].Value)
            .ToArray();

        _ = await Assert.That(methods).IsNotEmpty();
        foreach (var method in methods)
        {
            _ = await Assert.That(text).Contains($"`{method}`");
        }
    }

    [Test]
    public async Task ComparisonPage_ListsEveryComparisonBenchmarkClass_AndIsLinked(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = FindRepositoryRoot();
        var page = Path.Combine(root, "docs", "comparison.md");
        _ = await Assert.That(File.Exists(page)).IsTrue();
        var text = await File.ReadAllTextAsync(page, cancellationToken);

        var classes = Directory
            .GetFiles(Path.Combine(root, "benchmarks", "NetEvolve.Ids.Benchmarks"), "Comparison*Benchmarks.cs")
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();

        _ = await Assert.That(classes).IsNotEmpty();
        foreach (var name in classes)
        {
            _ = await Assert.That(text).Contains(name!);
        }

        // Every generated table sits between its own marker pair, so a job can refresh the tables alone.
        var starts = Regex
            .Matches(text, @"^<!-- benchmarks:([a-z0-9]+(?:-[a-z0-9]+)*):start -->$", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value)
            .ToArray();
        var ends = Regex
            .Matches(text, @"^<!-- benchmarks:([a-z0-9]+(?:-[a-z0-9]+)*):end -->$", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value)
            .ToArray();

        _ = await Assert.That(starts).IsNotEmpty();
        _ = await Assert.That(starts.Distinct().Count()).IsEqualTo(starts.Length);
        _ = await Assert
            .That(ends.OrderBy(key => key, StringComparer.Ordinal).ToArray())
            .IsEquivalentTo(starts.OrderBy(key => key, StringComparer.Ordinal).ToArray());
        foreach (var linking in new[] { "README.md", Path.Combine("docs", "benchmarks.md") })
        {
            var linkingText = await File.ReadAllTextAsync(Path.Combine(root, linking), cancellationToken);
            _ = await Assert.That(linkingText).Contains("comparison.md");
        }
    }

    [Test]
    public async Task BuildCostSummary_MatchesItsTable(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = await File.ReadAllTextAsync(
            Path.Combine(FindRepositoryRoot(), "docs", "benchmarks.md"),
            cancellationToken
        );
        var start = page.IndexOf("## Build cost (BuildCostBenchmarks)", StringComparison.Ordinal);
        var section = page[start..page.IndexOf("Run order:", start, StringComparison.Ordinal)];

        // | Method | Mean | Error | StdDev | Ratio | Allocated | Alloc Ratio |
        var rows = section
            .Split('\n')
            .Where(line => line.StartsWith("| Emit", StringComparison.Ordinal))
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .ToDictionary(
                cells => cells[1],
                cells => (Mean: Number(cells[2]), Deviation: Number(cells[4]), Allocated: Number(cells[6]))
            );
        var core = rows["EmitCoreOnly"].Allocated;
        int Added(string method) => (int)Math.Round((rows[method].Allocated / core - 1) * 100);
        int[] single = [Added("EmitEntityFramework"), Added("EmitSystemTextJson"), Added("EmitTypeConverter")];
        var deviation = (int)Math.Round(rows.Values.Max(row => row.Deviation / row.Mean) * 100);

        _ = await Assert
            .That(section)
            .Contains(
                $"A single integration adds {single.Min()}-{single.Max()} % allocation to the emit of the core, the default configuration {Added("EmitAuto")} %."
            );
        _ = await Assert.That(section).Contains($"up to {deviation} % of the mean");
    }

    private static double Number(string cell) => double.Parse(cell.Split(' ')[0], CultureInfo.InvariantCulture);

    internal static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Ids.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
