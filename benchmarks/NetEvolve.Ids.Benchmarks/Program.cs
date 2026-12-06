using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Running;

// Usage: `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net10.0 -- --filter "*"`
// A short run: append `--job short`.
// Always in-process: the out-of-process toolchain generates a project that cannot reference these internal types,
// and BenchmarkDotNet 0.15.8 does not recognize net11.0 at all.
if (!args.Contains("--inProcess", StringComparer.Ordinal))
{
    args = [.. args, "--inProcess"];
}

var config = ManualConfig.Create(DefaultConfig.Instance).AddDiagnoser(MemoryDiagnoser.Default);
_ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
