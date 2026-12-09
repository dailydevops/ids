namespace NetEvolve.Ids.Tests.Unit.Documentation;

using System.Text.RegularExpressions;
using NetEvolve.Ids.Benchmarks.Docs;

public class ComparisonUpdaterCliTests
{
    private const string PackageProps = """
        <Project><ItemGroup>
          <PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.1" Condition=" '$(TargetFramework)' == 'net10.0' " />
          <PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="11.0.2" Condition=" '$(TargetFramework)' == 'net11.0' " />
          <PackageVersion Include="StronglyTypedId" Version="1.0.0" />
          <PackageVersion Include="StronglyTypedId.Templates" Version="1.0.1" />
          <PackageVersion Include="Vogen" Version="8.0.0" />
        </ItemGroup></Project>
        """;

    [Test]
    public async Task Run_ResultsAndDocument_ReplacesOnlyTheMarkedTables(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("ids-cli-");
        try
        {
            var results = Directory.CreateDirectory(Path.Combine(directory.FullName, "results"));
            BenchmarkFixtures.Write(results.FullName, BenchmarkFixtures.Results());
            var log = Path.Combine(directory.FullName, "run.log");
            await File.WriteAllTextAsync(log, BenchmarkFixtures.GeneratedLog(), cancellationToken);
            var documentPath = Path.Combine(directory.FullName, "comparison.md");
            var keys = ComparisonTables
                .Build(BenchmarkFixtures.Results(), BenchmarkFixtures.Run)
                .Keys.Order(StringComparer.Ordinal)
                .ToArray();
            var document =
                "# Title\n\nHand-written text.\n\n"
                + string.Concat(
                    keys.Select(key =>
                        $"## {key}\n\n<!-- benchmarks:{key}:start -->\n\nstale\n\n<!-- benchmarks:{key}:end -->\n\n"
                    )
                )
                + "Closing text.\n";
            await File.WriteAllTextAsync(documentPath, document, cancellationToken);
            using var error = new StringWriter();
            var props = Path.Combine(directory.FullName, "Directory.Packages.props");
            await File.WriteAllTextAsync(props, PackageProps, cancellationToken);

            var exitCode = Cli.Run(
                [
                    "--results",
                    results.FullName,
                    "--log",
                    log,
                    "--document",
                    documentPath,
                    "--date",
                    BenchmarkFixtures.Run.Date,
                    "--commit",
                    BenchmarkFixtures.Run.Commit,
                    "--command",
                    BenchmarkFixtures.Run.Command,
                    "--packages",
                    props,
                    "--load-start",
                    "0.10 0.20 0.30",
                    "--load-end",
                    "0.40 0.50 0.60",
                ],
                error
            );

            var updated = await File.ReadAllTextAsync(documentPath, cancellationToken);
            _ = await Assert.That(exitCode).IsEqualTo(0);
            _ = await Assert.That(error.ToString()).IsEmpty();
            _ = await Assert.That(updated).DoesNotContain("stale");
            _ = await Assert
                .That(
                    Regex.Replace(
                        updated,
                        @"(?s)(<!-- benchmarks:[a-z0-9-]+:start -->).*?(<!-- benchmarks:[a-z0-9-]+:end -->)",
                        "$1$2"
                    )
                )
                .IsEqualTo(
                    Regex.Replace(
                        document,
                        @"(?s)(<!-- benchmarks:[a-z0-9-]+:start -->).*?(<!-- benchmarks:[a-z0-9-]+:end -->)",
                        "$1$2"
                    )
                );
            _ = await Assert.That(updated).Contains("| Equals, `int` | 1.10 | 1.20 | 1.30 | 1.40 |");
            _ = await Assert
                .That(updated)
                .Contains(
                    "StronglyTypedId 1.0.0, StronglyTypedId.Templates 1.0.1, Vogen 8.0.0, Microsoft.EntityFrameworkCore.Sqlite 11.0.2"
                )
                .And.Contains("0.10 0.20 0.30 at the start, 0.40 0.50 0.60 at the end");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Run_DocumentWithoutAKeyOfTheResults_FailsAndLeavesTheDocument(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("ids-cli-");
        try
        {
            BenchmarkFixtures.Write(directory.FullName, BenchmarkFixtures.Results());
            var log = Path.Combine(directory.FullName, "run.log");
            await File.WriteAllTextAsync(log, BenchmarkFixtures.GeneratedLog(), cancellationToken);
            var documentPath = Path.Combine(directory.FullName, "comparison.md");
            const string Document =
                "text\n\n<!-- benchmarks:environment:start -->\n\nold\n\n<!-- benchmarks:environment:end -->\n";
            await File.WriteAllTextAsync(documentPath, Document, cancellationToken);
            using var error = new StringWriter();
            var props = Path.Combine(directory.FullName, "Directory.Packages.props");
            await File.WriteAllTextAsync(props, PackageProps, cancellationToken);

            var exitCode = Cli.Run(
                [
                    "--results",
                    directory.FullName,
                    "--log",
                    log,
                    "--document",
                    documentPath,
                    "--date",
                    "2030-01-02",
                    "--commit",
                    "0123456789",
                    "--command",
                    "c",
                    "--packages",
                    props,
                ],
                error
            );

            _ = await Assert.That(exitCode).IsEqualTo(1);
            _ = await Assert.That(error.ToString()).Contains("build-cost");
            _ = await Assert.That(await File.ReadAllTextAsync(documentPath, cancellationToken)).IsEqualTo(Document);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Run_MissingArgument_FailsWithUsage(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var error = new StringWriter();

        var exitCode = Cli.Run(["--results", "x"], error);

        _ = await Assert.That(exitCode).IsEqualTo(1);
        _ = await Assert.That(error.ToString()).Contains("--document");
    }
}
