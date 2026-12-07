namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the cold run of the generator, the incremental re-run after an edit that only shifts the position of the
/// ID declarations (a comment line inserted above them) and the re-run after an edit in an unrelated file. The fresh
/// variant of the unrelated edit hands the driver a new compilation on every call, like a keystroke in an IDE, and so
/// pays everything that depends on the compilation, such as probing the references for the integrations.
/// </summary>
public class GeneratorBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;

    private SyntaxTree _unrelatedTree = null!;
    private SyntaxTree[] _unrelatedEdits = null!;
    private bool _flip;
    private GeneratorDriver _driver = null!;
    private GeneratorDriver _cold = null!;
    private CSharpCompilation _compilation = null!;
    private CSharpCompilation _shifted = null!;
    private CSharpCompilation _unrelated = null!;

    /// <summary>
    /// The metadata references: the runtime of the benchmark process, or additionally the ASP.NET Core shared framework
    /// (about 300 references together, like an ASP.NET Core and EF Core application).
    /// </summary>
    [Params(ReferenceSet.Runtime, ReferenceSet.AspNetCore)]
    public ReferenceSet References { get; set; }

#pragma warning disable CA1515 // BenchmarkDotNet requires public parameter types
    /// <summary>The reference sets of the generator benchmarks.</summary>
    public enum ReferenceSet
    {
        /// <summary>The trusted platform assemblies of the benchmark process.</summary>
        Runtime,

        /// <summary>The trusted platform assemblies plus the ASP.NET Core shared framework.</summary>
        AspNetCore,
    }
#pragma warning restore CA1515

    /// <summary>Runs the generator once, so the benchmark starts from a populated cache.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder("using NetEvolve.Ids;\n");
        for (var i = 0; i < DeclarationCount; i++)
        {
            _ = source.Append("[Id<int>] partial struct SyntheticId").Append(i).Append(";\n");
        }

        var tree = CSharpSyntaxTree.ParseText(source.ToString());
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).ToList();
        if (References == ReferenceSet.AspNetCore)
        {
            paths.AddRange(GetAspNetCoreAssemblies());
        }

        var references = paths.Select(path => MetadataReference.CreateFromFile(path)).ToList();
        Console.WriteLine($"References: {references.Count}");
        var compilation = CSharpCompilation.Create(
            "Synthetic",
            [tree, CSharpSyntaxTree.ParseText("class Unrelated { }")],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var generator = (IIncrementalGenerator)
            Activator.CreateInstance(
                Assembly
                    .Load("NetEvolve.Ids")
                    .GetTypes()
                    .Single(type => typeof(IIncrementalGenerator).IsAssignableFrom(type)),
                nonPublic: true
            )!;
        _compilation = compilation;
        _cold = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());
        _driver = CSharpGeneratorDriver
            .Create(
                [generator.AsSourceGenerator()],
                driverOptions: new GeneratorDriverOptions(
                    IncrementalGeneratorOutputKind.None,
                    trackIncrementalGeneratorSteps: true
                )
            )
            .RunGenerators(compilation);
        _unrelatedTree = compilation.SyntaxTrees[1];
        _unrelatedEdits =
        [
            CSharpSyntaxTree.ParseText("class Unrelated { int First; }"),
            CSharpSyntaxTree.ParseText("class Unrelated { int Second; }"),
        ];
        _unrelated = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees[1],
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }")
        );
        _shifted = compilation.ReplaceSyntaxTree(
            tree,
            CSharpSyntaxTree.ParseText("// shifts every span below\n" + source)
        );

        // Tracked step results of the incremental re-runs, printed once next to the timings.
        PrintTrackedSteps("shift", _driver.RunGenerators(_shifted));
        PrintTrackedSteps("fresh unrelated edit", _driver.RunGenerators(NextFreshCompilation()));
    }

    private static void PrintTrackedSteps(string scenario, GeneratorDriver driver)
    {
        Console.WriteLine($"Scenario {scenario}");
        var result = driver.GetRunResult().Results.Single();
        foreach (var (name, steps) in result.TrackedSteps.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var reasons = steps
                .SelectMany(step => step.Outputs)
                .GroupBy(output => output.Reason)
                .Select(group => $"{group.Key}={group.Count()}");
            Console.WriteLine($"TrackedStep {name}: {string.Join(", ", reasons)}");
        }

        var outputReasons = result
            .TrackedOutputSteps.SelectMany(pair => pair.Value)
            .SelectMany(step => step.Outputs)
            .GroupBy(output => output.Reason)
            .Select(group => $"{group.Key}={group.Count()}");
        Console.WriteLine($"TrackedOutputSteps: {string.Join(", ", outputReasons)}");
    }

    private CSharpCompilation NextFreshCompilation()
    {
        _flip = !_flip;
        return _compilation.ReplaceSyntaxTree(_unrelatedTree, _unrelatedEdits[_flip ? 0 : 1]);
    }

    private static List<string> GetAspNetCoreAssemblies()
    {
        var runtimeDirectory = new DirectoryInfo(
            System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory()
        );
        var framework = Path.Combine(
            runtimeDirectory.Parent!.Parent!.FullName,
            "Microsoft.AspNetCore.App",
            runtimeDirectory.Name
        );
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var path in Directory.GetFiles(framework, "*.dll"))
        {
            try
            {
                if (known.Add(AssemblyName.GetAssemblyName(path).Name!))
                {
                    result.Add(path);
                }
            }
            catch (BadImageFormatException)
            {
                // A native library next to the managed assemblies.
            }
        }

        return result;
    }

    /// <summary>Measures the first run on a fresh driver, so every step is computed.</summary>
    [Benchmark]
    public GeneratorDriver ColdRun() => _cold.RunGenerators(_compilation);

    /// <summary>Measures the incremental run after an edit in a file without IDs.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterUnrelatedEdit() => _driver.RunGenerators(_unrelated);

    /// <summary>Measures the incremental run after the declarations only moved.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterShift() => _driver.RunGenerators(_shifted);

    /// <summary>Measures the incremental run after an edit in a file without IDs, on a new compilation per call.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterFreshUnrelatedEdit() => _driver.RunGenerators(NextFreshCompilation());
}
