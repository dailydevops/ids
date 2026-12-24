namespace NetEvolve.Ids.Tests.Unit.Documentation;

using System.Text.RegularExpressions;
using NetEvolve.Ids.Benchmarks.Docs;

public class ComparisonTablesTests
{
    private const string Noisy = "5.000 ns";

    [Test]
    public async Task Raw_RowsAsPrinted_MarksNoisyRowsWithADagger(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        BenchmarkRow[] rows =
        [
            BenchmarkFixtures.Row("IntRaw", "3.218 ns", "1.00", allocated: "0 B"),
            BenchmarkFixtures.Row("IntVogenNoValidation", "4.558 ns", "1.42", Noisy, "8.03 KB"),
            BenchmarkFixtures.Row("StringRaw", "27.895 ns", "1.00", Noisy, "80 B"),
        ];

        var table = ComparisonTables.Raw(rows);

        _ = await Assert
            .That(table)
            .IsEqualTo(
                """
                | Method | Ratio | Mean | Allocated |
                |--------|------:|-----:|----------:|
                | IntRaw | 1.00 | 3.218 ns | 0 B |
                | IntVogenNoValidation † | 1.42 | 4.558 ns | 8.03 KB |
                | StringRaw † | 1.00 | 27.895 ns | 80 B |
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Ratio_Equality_ListsEveryOperationAndTypeInOrder(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var replace = new Dictionary<string, BenchmarkRow>
        {
            ["ComparisonDictionaryLookupBenchmarks.IntVogenNoValidation"] = BenchmarkFixtures.Row(
                "IntVogenNoValidation",
                ratio: "1.42",
                standardDeviation: Noisy
            ),
        };

        var table = ComparisonTables.Ratio("ratio-equality", BenchmarkFixtures.Results(replace));

        _ = await Assert
            .That(table)
            .IsEqualTo(
                """
                | Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
                |---|---:|---:|---:|---:|
                | Equals, `int` | 1.10 | 1.20 | 1.30 | 1.40 |
                | Equals, `Guid` | 1.10 | 1.20 | 1.30 | 1.40 |
                | Equals, `string` | 1.10 | 1.20 | 1.30 | 1.40 |
                | GetHashCode, `int` | 1.10 | 1.20 | 1.30 | 1.40 |
                | GetHashCode, `Guid` | 1.10 | 1.20 | 1.30 | 1.40 |
                | GetHashCode, `string` | 1.10 | 1.20 | 1.30 | 1.40 |
                | Dictionary lookup, `int` | 1.10 | 1.20 | 1.30 | 1.42 † |
                | Dictionary lookup, `Guid` | 1.10 | 1.20 | 1.30 | 1.40 |
                | Dictionary lookup, `string` | 1.10 | 1.20 | 1.30 | 1.40 |
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Ratio_FormatParse_ListsBytesBeforeCharsAndParse(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var table = ComparisonTables.Ratio("ratio-format-parse", BenchmarkFixtures.Results());

        var labels = table.Split('\n').Skip(2).Select(line => line.Split('|')[1].Trim()).ToArray();
        _ = await Assert
            .That(string.Join("; ", labels))
            .IsEqualTo(
                "TryFormat to UTF-8, `int`; TryFormat to UTF-8, `Guid`; TryFormat to chars, `int`; TryFormat to chars, `Guid`; Parse, `int`; Parse, `Guid`"
            );
    }

    [Test]
    public async Task Ratio_JsonAndEfCore_ReadsWriteRowsAndQueryRows(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var table = ComparisonTables.Ratio("ratio-json-efcore", BenchmarkFixtures.Results());

        var labels = table.Split('\n').Skip(2).Select(line => line.Split('|')[1].Trim()).ToArray();
        _ = await Assert
            .That(string.Join("; ", labels))
            .IsEqualTo(
                "JSON read, `int`; JSON write, `int`; JSON read, `Guid`; JSON write, `Guid`; JSON read, `string`; JSON write, `string`; EF Core query, `int`; EF Core query, `Guid`; EF Core query, `string`"
            );
    }

    [Test]
    public async Task Ratio_Hooks_ComparesNetEvolveIdsAndVogenPerOperationAndType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var table = ComparisonTables.Ratio("ratio-hooks", BenchmarkFixtures.Results());

        _ = await Assert
            .That(table)
            .IsEqualTo(
                """
                | Operation, type | NetEvolve.Ids | Vogen |
                |---|---:|---:|
                | Create, `int` | 1.10 | 1.30 |
                | Create, `Guid` | 1.10 | 1.30 |
                | Create, `string` | 1.10 | 1.30 |
                | TryCreate, `int` | 1.10 | 1.30 |
                | TryCreate, `Guid` | 1.10 | 1.30 |
                | TryCreate, `string` | 1.10 | 1.30 |
                | Parse, `int` | 1.10 | 1.30 |
                | Parse, `Guid` | 1.10 | 1.30 |
                | Parse, `string` | 1.10 | 1.30 |
                | JSON read, `int` | 1.10 | 1.30 |
                | JSON read, `Guid` | 1.10 | 1.30 |
                | JSON read, `string` | 1.10 | 1.30 |
                | EF Core query, `int` | 1.10 | 1.30 |
                | EF Core query, `Guid` | 1.10 | 1.30 |
                | EF Core query, `string` | 1.10 | 1.30 |
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Ratio_BaselineIsNoisy_LeavesTheGroupOut(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var replace = new Dictionary<string, BenchmarkRow>
        {
            ["ComparisonEfCoreBenchmarks.GuidRaw"] = BenchmarkFixtures.Row(
                "GuidRaw",
                ratio: "1.10",
                standardDeviation: Noisy
            ),
        };

        var table = ComparisonTables.Ratio("ratio-json-efcore", BenchmarkFixtures.Results(replace));

        _ = await Assert.That(table).DoesNotContain("EF Core query, `Guid`");
        _ = await Assert.That(table).Contains("EF Core query, `int`").And.Contains("EF Core query, `string`");
    }

    [Test]
    public async Task Ratio_ClassWithoutResults_FailsWithTheClassName(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var results = BenchmarkFixtures.Results();
        var classes = results.Classes.Where(pair => pair.Key != "ComparisonJsonBenchmarks").ToDictionary();

        var exception = Assert.Throws<InvalidDataException>(() =>
            ComparisonTables.Ratio("ratio-json-efcore", results with { Classes = classes })
        );

        _ = await Assert.That(exception.Message).Contains("ComparisonJsonBenchmarks");
    }

    [Test]
    public async Task Ratio_UnknownKey_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var exception = Assert.Throws<InvalidDataException>(() =>
            ComparisonTables.Ratio("ratio-nothing", BenchmarkFixtures.Results())
        );

        _ = await Assert.That(exception.Message).Contains("ratio-nothing");
    }

    [Test]
    public async Task BuildCost_Rows_ConvertToMillisecondsAndMegabytes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var table = ComparisonTables.BuildCost(BenchmarkFixtures.Results());

        _ = await Assert
            .That(table)
            .IsEqualTo(
                """
                | | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
                |---|---:|---:|---:|---:|
                | Generator run, ms | 5.055 | 3.259 | 530.102 | |
                | Generator run, MB allocated | 4.55 | 4.32 | 117.70 | |
                | Emit, ms | 375.131 | 265.023 | 749.603 | 1.294 |
                | Emit, MB allocated | 39.55 | 30.09 | 84.55 | 0.67 |
                | Generated files | 153 | 53 | 51 | |
                | Generated characters | 499,163 | 518,735 | 1,435,881 | |
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task BuildCost_WithoutTheGeneratedCounts_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var results = BenchmarkFixtures.Results() with
        {
            Generated = new Dictionary<string, (int, long)>(StringComparer.Ordinal),
        };

        var exception = Assert.Throws<InvalidDataException>(() => ComparisonTables.BuildCost(results));

        _ = await Assert.That(exception.Message).Contains("NetEvolve.Ids");
    }

    [Test]
    public async Task Environment_HostAndRun_ListsTheFacts(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var table = ComparisonTables.Environment(BenchmarkFixtures.Results(), BenchmarkFixtures.Run);

        _ = await Assert
            .That(table)
            .IsEqualTo(
                """
                | | |
                |---|---|
                | Date | 2030-01-02 |
                | Benchmark sources | commit `0123456` |
                | Command | `synthetic command`, the full default job, in-process |
                | BenchmarkDotNet | 0.0.1, `InProcessEmitToolchain` |
                | Runtime | .NET 11.0.0 (1.2.3), X64 RyuJIT; SDK 11.0.100 |
                | Machine | Synthetic CPU 3.00GHz, 1 CPU, 4 logical and 2 physical cores, Synthetic OS 1 |
                | Load average (1, 5, 15 minutes) | 0.10 0.20 0.30 at the start, 0.40 0.50 0.60 at the end |
                | Packages | NetEvolve.Ids from commit `0123456`, PackageA 1.0.0-beta01, PackageB 2.3.4 |
                | Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |
                """.ReplaceLineEndings("\n")
            );
    }

    [Test]
    public async Task Environment_WithoutLoadAverage_LeavesTheRowOut(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var run = BenchmarkFixtures.Run with { LoadStart = null, LoadEnd = null };

        var table = ComparisonTables.Environment(BenchmarkFixtures.Results(), run);

        _ = await Assert.That(table).DoesNotContain("Load average").And.Contains("| Packages |");
    }

    [Test]
    public async Task Build_AllResults_YieldsEveryKeyOfTheComparisonPage(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = await File.ReadAllTextAsync(
            Path.Combine(BenchmarkDocumentationTests.FindRepositoryRoot(), "docs", "comparison.md"),
            cancellationToken
        );
        var keys = Regex
            .Matches(page, @"^<!-- benchmarks:([a-z0-9-]+):start -->$", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var tables = ComparisonTables.Build(BenchmarkFixtures.Results(), BenchmarkFixtures.Run);

        _ = await Assert.That(tables.Keys.Order(StringComparer.Ordinal).ToArray()).IsEquivalentTo(keys);
    }
}
