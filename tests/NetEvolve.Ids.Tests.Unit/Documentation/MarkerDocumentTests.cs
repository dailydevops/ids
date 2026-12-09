namespace NetEvolve.Ids.Tests.Unit.Documentation;

using NetEvolve.Ids.Benchmarks.Docs;

public class MarkerDocumentTests
{
    private const string Document = """
        # Page

        Prose with `benchmarks:one:start` quoted in a sentence stays as it is.

        <!-- benchmarks:one:start -->

        | old |
        |---|
        | 1 |

        <!-- benchmarks:one:end -->

        Text between.

        <!-- benchmarks:two-b:start -->

        stale

        <!-- benchmarks:two-b:end -->

        The end.
        """;

    [Test]
    public async Task Replace_EveryPair_ReplacesOnlyTheContentBetweenTheMarkers(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tables = new Dictionary<string, string> { ["one"] = "| new |\n|---|\n| 2 |", ["two-b"] = "| other |" };

        var result = MarkerDocument.Replace(Document, tables);

        _ = await Assert
            .That(result)
            .IsEqualTo(
                Document
                    .Replace("| old |\n|---|\n| 1 |", "| new |\n|---|\n| 2 |", StringComparison.Ordinal)
                    .Replace("stale", "| other |", StringComparison.Ordinal)
            );
    }

    [Test]
    public async Task Replace_SameTables_IsIdempotent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tables = new Dictionary<string, string> { ["one"] = "| a |", ["two-b"] = "| b |" };

        var once = MarkerDocument.Replace(Document, tables);

        _ = await Assert.That(MarkerDocument.Replace(once, tables)).IsEqualTo(once);
    }

    [Test]
    public async Task Replace_CrLfDocument_KeepsTheLineEndings(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = Document.Replace("\n", "\r\n", StringComparison.Ordinal);
        var tables = new Dictionary<string, string> { ["one"] = "| a |\n| b |", ["two-b"] = "| c |" };

        var result = MarkerDocument.Replace(document, tables);

        _ = await Assert.That(result.Replace("\r\n", "", StringComparison.Ordinal)).DoesNotContain("\n");
    }

    [Test]
    public async Task Replace_KeyWithoutMarkers_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tables = new Dictionary<string, string>
        {
            ["one"] = "a",
            ["two-b"] = "b",
            ["three"] = "c",
        };

        var exception = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(Document, tables));

        _ = await Assert.That(exception.Message).Contains("three");
    }

    [Test]
    public async Task Replace_MarkerWithoutData_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tables = new Dictionary<string, string> { ["one"] = "a" };

        var exception = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(Document, tables));

        _ = await Assert.That(exception.Message).Contains("two-b");
    }

    [Test]
    public async Task Replace_StartWithoutEnd_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = "<!-- benchmarks:one:start -->\n\nx\n";
        var tables = new Dictionary<string, string> { ["one"] = "a" };

        var exception = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(document, tables));

        _ = await Assert.That(exception.Message).Contains("one").And.Contains("end");
    }

    [Test]
    public async Task Replace_EndWithoutStart_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = "x\n\n<!-- benchmarks:one:end -->\n";
        var tables = new Dictionary<string, string> { ["one"] = "a" };

        var exception = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(document, tables));

        _ = await Assert.That(exception.Message).Contains("one").And.Contains("start");
    }

    [Test]
    public async Task Replace_EndBeforeStart_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document = "<!-- benchmarks:one:end -->\n<!-- benchmarks:one:start -->\n";
        var tables = new Dictionary<string, string> { ["one"] = "a" };

        _ = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(document, tables));
        await Task.CompletedTask;
    }

    [Test]
    public async Task Replace_DuplicateKey_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document =
            "<!-- benchmarks:one:start -->\na\n<!-- benchmarks:one:end -->\n<!-- benchmarks:one:start -->\nb\n<!-- benchmarks:one:end -->\n";
        var tables = new Dictionary<string, string> { ["one"] = "a" };

        var exception = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(document, tables));

        _ = await Assert.That(exception.Message).Contains("one").And.Contains("more than once");
    }

    [Test]
    public async Task Replace_NestedPairs_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var document =
            "<!-- benchmarks:a:start -->\n<!-- benchmarks:b:start -->\n<!-- benchmarks:b:end -->\n<!-- benchmarks:a:end -->\n";
        var tables = new Dictionary<string, string> { ["a"] = "x", ["b"] = "y" };

        _ = Assert.Throws<InvalidDataException>(() => MarkerDocument.Replace(document, tables));
        await Task.CompletedTask;
    }
}
