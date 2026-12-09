namespace NetEvolve.Ids.Benchmarks.Docs;

/// <summary>What the result files do not say: when, from which commit and with which command and packages the benchmarks ran.</summary>
/// <param name="Date">The date of the run, <c>yyyy-MM-dd</c>.</param>
/// <param name="Commit">The commit of the benchmark sources.</param>
/// <param name="Command">The command that ran the benchmarks.</param>
/// <param name="Packages">The compared packages with the versions that were measured.</param>
/// <param name="LoadStart">The load average (1, 5 and 15 minutes) before the run, if recorded.</param>
/// <param name="LoadEnd">The load average (1, 5 and 15 minutes) after the run, if recorded.</param>
internal sealed record RunInfo(
    string Date,
    string Commit,
    string Command,
    IReadOnlyList<(string Name, string Version)> Packages,
    string? LoadStart = null,
    string? LoadEnd = null
);
