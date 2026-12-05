namespace NetEvolve.Ids.Tests.Integration;

using System.Reflection;
using System.Text.Json;

public class RenovateConfigTests
{
    [Test]
    public async Task RenovateConfig_DisablesUpdates_ForRoslynPackages(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Assembly
            .GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "RenovateConfig")
            .Value!;
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path, cancellationToken));

        // The Roslyn versions define the shipped generator variants and change only by a deliberate manual decision.
        var disabled = document
            .RootElement.GetProperty("packageRules")
            .EnumerateArray()
            .Any(rule =>
                rule.TryGetProperty("enabled", out var enabled)
                && enabled.ValueKind == JsonValueKind.False
                && rule.TryGetProperty("matchPackageNames", out var names)
                && names.EnumerateArray().Any(name => name.GetString() == "Microsoft.CodeAnalysis.*")
            );

        _ = await Assert.That(disabled).IsTrue();
    }
}
