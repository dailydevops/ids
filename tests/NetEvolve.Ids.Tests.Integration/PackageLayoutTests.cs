namespace NetEvolve.Ids.Tests.Integration;

using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;

public class PackageLayoutTests
{
    private static string[] _entries = [];
    private static string _nuspec = string.Empty;

    [Before(Class)]
    public static async Task PackAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var output = Directory.CreateTempSubdirectory("NetEvolve.Ids.Pack").FullName;
        try
        {
            // Every target framework of this project packs at the same time: the nuspec must not land in the shared obj folder.
            using var process = Process.Start(
                new ProcessStartInfo(
                    "dotnet",
                    [
                        "pack",
                        Metadata("GeneratorProject"),
                        "--configuration",
                        Metadata("Configuration"),
                        "--no-build",
                        "--output",
                        output,
                        $"-p:NuspecOutputPath={output}/",
                    ]
                )
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                }
            )!;
            var log = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"dotnet pack failed with exit code {process.ExitCode}:{Environment.NewLine}{log}"
                );
            }

            var package = await ZipFile
                .OpenReadAsync(Directory.GetFiles(output, "*.nupkg").Single(), cancellationToken)
                .ConfigureAwait(false);
            await using (package.ConfigureAwait(false))
            {
                _entries = [.. package.Entries.Select(entry => entry.FullName)];
                var nuspec = package.Entries.Single(entry =>
                    entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)
                );
                using var reader = new StreamReader(await nuspec.OpenAsync(cancellationToken).ConfigureAwait(false));
                _nuspec = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }

    [Test]
    public async Task Package_ContainsGeneratorAssembly_AsAnalyzer() =>
        await Assert.That(_entries).Contains("analyzers/dotnet/cs/NetEvolve.Ids.dll");

    [Test]
    public async Task Package_ContainsNoLibFolder() =>
        await Assert.That(_entries.Where(entry => entry.StartsWith("lib/", StringComparison.Ordinal))).IsEmpty();

    [Test]
    public async Task Package_DeclaresNoDependencies() => await Assert.That(_nuspec).DoesNotContain("<dependenc");

    private static string Metadata(string key) =>
        typeof(PackageLayoutTests)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => string.Equals(attribute.Key, key, StringComparison.Ordinal))
            .Value!;
}
