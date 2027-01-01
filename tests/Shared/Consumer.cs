namespace NetEvolve.Ids.Tests;

using System.Diagnostics;
using System.Reflection;

/// <summary>
/// Runs the tools that build and start the generated consumer projects. Compiled into every test project that links this file.
/// </summary>
internal static class Consumer
{
    internal static async Task<(int ExitCode, string Log)> RunAsync(
        string fileName,
        string[] arguments,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var process = Process.Start(
            new ProcessStartInfo(fileName, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            }
        )!;
        // Both streams are read, so the log of a failed run carries the errors that tools print to stderr.
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, await output + await error);
    }

    internal static string Metadata(string key) =>
        typeof(Consumer)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == key)
            .Value!;
}
