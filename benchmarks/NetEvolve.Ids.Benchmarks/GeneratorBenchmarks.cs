namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the incremental re-run of the generator after an edit that only shifts the position of the ID
/// declarations (a comment line inserted above them).
/// </summary>
public class GeneratorBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;

    private GeneratorDriver _driver = null!;
    private CSharpCompilation _shifted = null!;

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
            [tree],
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
        _driver = CSharpGeneratorDriver
            .Create(
                [generator.AsSourceGenerator()],
                driverOptions: new GeneratorDriverOptions(
                    IncrementalGeneratorOutputKind.None,
                    trackIncrementalGeneratorSteps: true
                )
            )
            .RunGenerators(compilation);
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

    /// <summary>Measures the incremental run after the declarations only moved.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterShift() => _driver.RunGenerators(_shifted);
}
