namespace NetEvolve.Ids.Tests.Integration;

using System.Reflection;
using System.Text.Json;

public class RenovateConfigTests
{
    [Test]
    public async Task RenovateConfig_DisablesUpdates_ForRoslynCompilerPackages(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var names = await DisabledPackageNamesAsync(cancellationToken);

        // The Roslyn versions define the shipped generator variants and change only by a deliberate manual decision.
        _ = await Assert
            .That(names)
            .Contains("Microsoft.CodeAnalysis.CSharp")
            .And.Contains("Microsoft.CodeAnalysis.Common")
            .And.Contains("Microsoft.CodeAnalysis.CSharp.Workspaces");
    }

    [Test]
    public async Task RenovateConfig_KeepsUpdates_ForRoslynAnalyzerPackages(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var names = await DisabledPackageNamesAsync(cancellationToken);

        _ = await Assert
            .That(
                names.Where(name =>
                    name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)
                    && name.Contains('*', StringComparison.Ordinal)
                )
            )
            .IsEmpty();
        _ = await Assert
            .That(names)
            .DoesNotContain("Microsoft.CodeAnalysis.NetAnalyzers")
            .And.DoesNotContain("Microsoft.CodeAnalysis.BannedApiAnalyzers")
            .And.DoesNotContain("Microsoft.CodeAnalysis.Analyzers");
    }

    [Test]
    public async Task RenovateConfig_GroupsNSwagPackages_ToUpdateThemTogether(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = await LoadAsync(cancellationToken);

        // NSwag.AspNetCore and NSwag.Generation must move together under central package management (NU1109 otherwise).
        var rule = document
            .RootElement.GetProperty("packageRules")
            .EnumerateArray()
            .Single(rule => rule.TryGetProperty("groupName", out var group) && group.GetString() == "NSwag packages");
        _ = await Assert
            .That(rule.GetProperty("matchPackageNames").EnumerateArray().Select(name => name.GetString()))
            .Contains("NSwag.*");
        _ = await Assert
            .That(rule.GetProperty("matchManagers").EnumerateArray().Select(m => m.GetString()))
            .Contains("nuget");
        _ = await Assert
            .That(rule.TryGetProperty("enabled", out var enabled) && enabled.ValueKind == JsonValueKind.False)
            .IsFalse();
    }

    private static async Task<JsonDocument> LoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Assembly
            .GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "RenovateConfig")
            .Value!;
        return JsonDocument.Parse(await File.ReadAllTextAsync(path, cancellationToken));
    }

    private static async Task<string[]> DisabledPackageNamesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = await LoadAsync(cancellationToken);

        return
        [
            .. document
                .RootElement.GetProperty("packageRules")
                .EnumerateArray()
                .Where(rule =>
                    rule.TryGetProperty("enabled", out var enabled) && enabled.ValueKind == JsonValueKind.False
                )
                .Where(rule => rule.TryGetProperty("matchPackageNames", out _))
                .SelectMany(rule => rule.GetProperty("matchPackageNames").EnumerateArray())
                .Select(name => name.GetString()!),
        ];
    }
}
