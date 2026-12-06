namespace NetEvolve.Ids.Tests.Unit;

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
