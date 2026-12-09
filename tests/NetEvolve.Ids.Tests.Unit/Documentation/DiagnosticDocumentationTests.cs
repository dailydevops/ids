namespace NetEvolve.Ids.Tests.Unit.Documentation;

using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;

public class DiagnosticDocumentationTests
{
    private const string HelpLinkBase = "https://github.com/dailydevops/ids/blob/main/docs/rules/";

    [Test]
    public async Task Descriptors_CoverAllRuleIds()
    {
        var ids = GetDescriptors().Select(d => d.Id).Order(StringComparer.Ordinal).ToArray();

        _ = await Assert.That(ids).IsEquivalentTo(Enumerable.Range(1, 12).Select(i => $"NEID{i:0000}"));
    }

    [Test]
    public async Task EveryDescriptor_HasMatchingHelpLinkUri()
    {
        foreach (var descriptor in GetDescriptors())
        {
            _ = await Assert.That(descriptor.Category).IsEqualTo("Usage");
            _ = await Assert.That(descriptor.HelpLinkUri).IsEqualTo($"{HelpLinkBase}usage/{Slug(descriptor)}.md");
        }
    }

    [Test]
    public async Task EveryDescriptor_HasDocumentationPage(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = FindRepositoryRoot();

        foreach (var descriptor in GetDescriptors())
        {
            var page = Path.Combine(root, "docs", "rules", "usage", $"{Slug(descriptor)}.md");

            _ = await Assert.That(File.Exists(page)).IsTrue();
            _ = await Assert.That(await File.ReadAllTextAsync(page, cancellationToken)).Contains(descriptor.Id);
        }
    }

    private static string Slug(DiagnosticDescriptor descriptor) =>
        descriptor.Id.Replace("NEID", "neid", StringComparison.Ordinal);

    private static DiagnosticDescriptor[] GetDescriptors() =>
        [
            .. typeof(DeclarationDiagnostics)
                .Assembly.GetTypes()
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Where(f => f.FieldType == typeof(DiagnosticDescriptor))
                .Select(f => (DiagnosticDescriptor)f.GetValue(null)!),
        ];

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Ids.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
