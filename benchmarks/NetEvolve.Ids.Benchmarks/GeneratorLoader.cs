namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;

/// <summary>
/// Creates the generator under test. <c>Candidate</c> is the generator this project references. <c>Baseline</c> exists only
/// when the environment variable <c>IDS_BASELINE_GENERATOR</c> names the path of another build of
/// <c>NetEvolve.Ids.dll</c>; it is loaded into its own <see cref="AssemblyLoadContext"/>, so both run in one process.
/// </summary>
internal static class GeneratorLoader
{
    private const string BaselineVariable = "IDS_BASELINE_GENERATOR";
    internal const string Candidate = nameof(Candidate);
    internal const string Baseline = nameof(Baseline);
    internal const string TypeName = "NetEvolve.Ids.Generator.IdGenerator";

    /// <summary>The generators to measure: the candidate, and the baseline when the environment names one.</summary>
    internal static string[] Names =>
        string.IsNullOrEmpty(Environment.GetEnvironmentVariable(BaselineVariable))
            ? [Candidate]
            : [Candidate, Baseline];

    internal static IIncrementalGenerator Create(string name)
    {
        var assembly = Load(name);
        // By name: the code fix providers of the assembly need Roslyn workspaces, so not every type of it loads.
        return (IIncrementalGenerator)
            Activator.CreateInstance(assembly.GetType(TypeName, throwOnError: true)!, nonPublic: true)!;
    }

    /// <summary>The assembly of the candidate, or of the baseline in its own load context.</summary>
    internal static Assembly Load(string name) =>
        name == Baseline
            ? new AssemblyLoadContext(Baseline).LoadFromAssemblyPath(
                Path.GetFullPath(Environment.GetEnvironmentVariable(BaselineVariable)!)
            )
            : Assembly.Load("NetEvolve.Ids");
}
