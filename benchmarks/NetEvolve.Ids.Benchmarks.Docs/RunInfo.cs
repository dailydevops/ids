namespace NetEvolve.Ids.Benchmarks.Docs;

/// <summary>What the result files do not say: when, from which commit and with which command the benchmarks ran.</summary>
internal sealed record RunInfo(string Date, string Commit, string Command);
