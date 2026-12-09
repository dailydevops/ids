namespace NetEvolve.Ids.Benchmarks.Docs;

/// <summary>Everything the updater reads from the BenchmarkDotNet result files.</summary>
/// <param name="Classes">Rows per benchmark class, keyed by the class name, in the order of the report.</param>
/// <param name="Host">The host of the run.</param>
/// <param name="Toolchain">The BenchmarkDotNet toolchain of the run.</param>
/// <param name="Generated">Generated file and character counts per configuration, as the build cost benchmark printed them.</param>
internal sealed record BenchmarkResults(
    IReadOnlyDictionary<string, IReadOnlyList<BenchmarkRow>> Classes,
    HostInfo Host,
    string Toolchain,
    IReadOnlyDictionary<string, (int Files, long Characters)> Generated
);
