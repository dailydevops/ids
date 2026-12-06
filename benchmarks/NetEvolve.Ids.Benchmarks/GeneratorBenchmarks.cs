namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the cold run of the generator, the incremental re-run after an edit that only shifts the position of the
/// ID declarations (a comment line inserted above them) and the re-run after an edit in an unrelated file.
/// </summary>
public class GeneratorBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;

    private GeneratorDriver _driver = null!;
    private GeneratorDriver _cold = null!;
    private CSharpCompilation _compilation = null!;
    private CSharpCompilation _shifted = null!;
    private CSharpCompilation _unrelated = null!;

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
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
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
        _unrelated = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees[1],
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }")
        );
        _shifted = compilation.ReplaceSyntaxTree(
            tree,
            CSharpSyntaxTree.ParseText("// shifts every span below\n" + source)
        );

        // Tracked step results of one incremental re-run, printed once next to the timings.
        var result = _driver.RunGenerators(_shifted).GetRunResult().Results.Single();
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

    /// <summary>Measures the first run on a fresh driver, so every step is computed.</summary>
    [Benchmark]
    public GeneratorDriver ColdRun() => _cold.RunGenerators(_compilation);

    /// <summary>Measures the incremental run after an edit in a file without IDs.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterUnrelatedEdit() => _driver.RunGenerators(_unrelated);

    /// <summary>Measures the incremental run after the declarations only moved.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterShift() => _driver.RunGenerators(_shifted);
}
