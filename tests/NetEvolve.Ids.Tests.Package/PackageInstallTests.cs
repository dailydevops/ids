namespace NetEvolve.Ids.Tests.Package;

using TUnit.Core.Enums;

public class PackageInstallTests
{
    // Two consumers are restored into an empty package folder, built twice and run.
    [Test]
    [ExcludeOn(OS.Windows)]
    [Timeout(600_000)]
    public async Task Package_InstalledWithSdk8AndSdk9_BuildsRunsAndReportsDiagnostics(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await SkipWithoutOlderSdksAsync(cancellationToken);

        var output = Directory.CreateTempSubdirectory("NetEvolve.Ids.PackageInstall").FullName;
        try
        {
            // Other test projects pack at the same time: the nuspec must not land in the shared obj folder.
            var (packExitCode, packLog) = await Consumer.RunAsync(
                "dotnet",
                [
                    "pack",
                    Consumer.Metadata("GeneratorProject"),
                    "--configuration",
                    Consumer.Metadata("Configuration"),
                    "--no-build",
                    "--output",
                    output,
                    $"-p:NuspecOutputPath={output}/",
                ],
                cancellationToken
            );

            _ = await Assert.That(packExitCode).IsEqualTo(0).Because(packLog);

            var (checkExitCode, checkLog) = await Consumer.RunAsync(
                "bash",
                [Path.Combine(AppContext.BaseDirectory, "check.sh"), output],
                cancellationToken
            );

            _ = await Assert.That(checkExitCode).IsEqualTo(0).Because(checkLog);
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }

    // A developer machine may lack the older SDKs. In CI the check must run, so a missing SDK fails it there.
    private static async Task SkipWithoutOlderSdksAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (_, sdks) = await Consumer.RunAsync("dotnet", ["--list-sdks"], cancellationToken);
        var lines = sdks.Split('\n');
        var installed =
            lines.Any(line => line.StartsWith("8.", StringComparison.Ordinal))
            && lines.Any(line => line.StartsWith("9.", StringComparison.Ordinal));

        Skip.Unless(
            installed || Environment.GetEnvironmentVariable("CI") is not null,
            "The .NET 8 and .NET 9 SDKs are not installed."
        );
    }
}
