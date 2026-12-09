namespace NetEvolve.Ids.Tests.Unit.Documentation;

public class ComparisonWorkflowTests
{
    [Test]
    public async Task Workflow_RunsTwiceAWeekOrOnRequest_AndNeverOnPushes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = await ReadAsync(cancellationToken);

        _ = await Assert.That(text).Contains("cron: '0 3 * * 1,4'").And.Contains("workflow_dispatch:");
        _ = await Assert.That(text).DoesNotContain("push:").And.DoesNotContain("pull_request");
    }

    [Test]
    public async Task Workflow_Job_RunsOnlyOnMainOfTheRepository(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = await ReadAsync(cancellationToken);

        _ = await Assert
            .That(text)
            .Contains("github.repository == 'dailydevops/ids'")
            .And.Contains("github.ref == 'refs/heads/main'");
    }

    [Test]
    public async Task Workflow_Push_UsesTheDeployKeyAndSkipsCi(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = await ReadAsync(cancellationToken);

        // The deploy key is the only credential that pushes; the push must not start CI (and with it a package release).
        _ = await Assert.That(text).Contains("ssh-key: ${{ secrets.BENCHMARKS_DEPLOY_KEY }}");
        _ = await Assert.That(text).Contains("docs: refresh the comparison benchmarks [skip ci]");
        _ = await Assert.That(text).DoesNotContain("secrets.GITHUB_TOKEN");
        _ = await Assert.That(text).Contains("contents: read").And.DoesNotContain("contents: write");
    }

    [Test]
    public async Task Workflow_MissingSecret_FailsBeforeTheBenchmarksRun(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = await ReadAsync(cancellationToken);

        var check = text.IndexOf("BENCHMARKS_DEPLOY_KEY is not set", StringComparison.Ordinal);
        var benchmarks = text.IndexOf("name: Run the comparison benchmarks", StringComparison.Ordinal);
        _ = await Assert.That(check).IsGreaterThan(0);
        _ = await Assert.That(benchmarks).IsGreaterThan(check);
    }

    private static async Task<string> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Path.Combine(
            BenchmarkDocumentationTests.FindRepositoryRoot(),
            ".github",
            "workflows",
            "comparison-benchmarks.yml"
        );
        return await File.ReadAllTextAsync(path, cancellationToken);
    }
}
