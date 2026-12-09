namespace NetEvolve.Ids.Tests.Unit.Documentation;

public class WorkflowPermissionsTests
{
    [Test]
    public async Task CiWorkflow_GrantsOnlyContentsReadAtTopLevel(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lines = await ReadCiWorkflowAsync(cancellationToken);

        var start = Array.IndexOf(lines, "permissions:");
        _ = await Assert.That(start).IsGreaterThanOrEqualTo(0);
        var block = lines
            .Skip(start + 1)
            .TakeWhile(line => line.StartsWith("  ", StringComparison.Ordinal))
            .Select(line => line.Trim());

        _ = await Assert.That(block).IsEquivalentTo(["contents: read"]);
    }

    [Test]
    public async Task CiWorkflow_DeclaresPermissionsForEveryJob(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lines = await ReadCiWorkflowAsync(cancellationToken);

        var jobs = lines.SkipWhile(line => line != "jobs:").Skip(1).ToArray();
        var jobStarts = Enumerable
            .Range(0, jobs.Length)
            .Where(i => jobs[i].Length > 2 && jobs[i][..2] == "  " && jobs[i][2] != ' ' && jobs[i][2] != '#')
            .ToArray();

        _ = await Assert.That(jobStarts).IsNotEmpty();
        foreach (var start in jobStarts)
        {
            var body = jobs.Skip(start + 1)
                .TakeWhile(line => line.Length == 0 || line.StartsWith("    ", StringComparison.Ordinal));
            _ = await Assert
                .That(body)
                .Contains("    permissions:")
                .Because($"job '{jobs[start].Trim()}' must declare its permissions");
        }
    }

    private static async Task<string[]> ReadCiWorkflowAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Path.Combine(BenchmarkDocumentationTests.FindRepositoryRoot(), ".github", "workflows", "cicd.yml");
        var text = await File.ReadAllTextAsync(path, cancellationToken);
        return text.ReplaceLineEndings("\n").Split('\n');
    }
}
