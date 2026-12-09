namespace NetEvolve.Ids.Tests.Unit.Generator;

using NetEvolve.Ids.Benchmarks.Docs;
using NetEvolve.Ids.Tests.Unit.Documentation;

public class ResultReaderTests
{
    [Test]
    public async Task Read_ResultDirectory_ReturnsRowsHostToolchainAndGeneratedCounts(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("ids-results-");
        try
        {
            var written = BenchmarkFixtures.Results();
            BenchmarkFixtures.Write(directory.FullName, written);
            var log = Path.Combine(directory.FullName, "run.log");
            await File.WriteAllTextAsync(log, BenchmarkFixtures.GeneratedLog(), cancellationToken);

            var results = ResultReader.Read(directory.FullName, log);

            _ = await Assert.That(results.Classes.Keys).IsEquivalentTo(written.Classes.Keys);
            _ = await Assert
                .That(results.Classes["ComparisonBuildCostBenchmarks"])
                .IsEquivalentTo(written.Classes["ComparisonBuildCostBenchmarks"]);
            _ = await Assert.That(results.Host).IsEqualTo(BenchmarkFixtures.Host);
            _ = await Assert.That(results.Toolchain).IsEqualTo("InProcessEmitToolchain");
            _ = await Assert.That(results.Generated["NetEvolve.Ids"]).IsEqualTo((153, 499_163L));
            _ = await Assert.That(results.Generated["Vogen"]).IsEqualTo((51, 1_435_881L));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Read_QuotedValueWithThousandsSeparator_KeepsTheValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("ids-results-");
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "NetEvolve.Ids.Benchmarks.ComparisonParseBenchmarks-report.csv"),
                BenchmarkFixtures.Csv("T", BenchmarkFixtures.Row("IntRaw", "1,358.27 ns", allocated: "40,500.31 KB")),
                cancellationToken
            );
            await File.WriteAllTextAsync(
                Path.Combine(
                    directory.FullName,
                    "NetEvolve.Ids.Benchmarks.ComparisonParseBenchmarks-report-full-compressed.json"
                ),
                BenchmarkFixtures.HostJson(),
                cancellationToken
            );

            var results = ResultReader.Read(directory.FullName, null);

            var row = results.Classes["ComparisonParseBenchmarks"].Single();
            _ = await Assert.That(row.Mean).IsEqualTo("1,358.27 ns");
            _ = await Assert.That(row.Allocated).IsEqualTo("40,500.31 KB");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Read_DirectoryWithoutCsv_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("ids-results-");
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => ResultReader.Read(directory.FullName, null));

            _ = await Assert.That(exception.Message).Contains("-report.csv");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Read_DirectoryWithoutJson_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("ids-results-");
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(directory.FullName, "NetEvolve.Ids.Benchmarks.ComparisonParseBenchmarks-report.csv"),
                BenchmarkFixtures.Csv("T", BenchmarkFixtures.Row("IntRaw")),
                cancellationToken
            );

            var exception = Assert.Throws<InvalidDataException>(() => ResultReader.Read(directory.FullName, null));

            _ = await Assert.That(exception.Message).Contains("-report-full");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
