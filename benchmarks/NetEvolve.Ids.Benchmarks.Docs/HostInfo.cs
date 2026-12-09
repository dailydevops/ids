namespace NetEvolve.Ids.Benchmarks.Docs;

internal sealed record HostInfo(
    string BenchmarkDotNetVersion,
    string OsVersion,
    string ProcessorName,
    int PhysicalProcessorCount,
    int PhysicalCoreCount,
    int LogicalCoreCount,
    string RuntimeVersion,
    string Architecture,
    string DotNetCliVersion
);
