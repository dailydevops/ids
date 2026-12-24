namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the cold run of the generator, the incremental re-run after an edit that only shifts the position of the
/// ID declarations (a comment line inserted above them), the re-run after an edit that only shifts an assembly-level
/// <c>[IdSupport…]</c> attribute and the re-run after an edit in an unrelated file, on one file with 50 IDs and on a
/// layout of one ID per file. The incremental runs use a driver without step tracking, like a
/// build; a second, tracking driver only prints the tracked steps once in the setup.
/// </summary>
public class GeneratorBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;

    private static readonly string[] _backingTypes = ["int", "long", "System.Guid", "string"];

    private GeneratorDriver _attributesDriver = null!;
    private CSharpCompilation _attributesShifted = null!;
    private GeneratorDriver _layoutDriver = null!;
    private CSharpCompilation _layoutUnrelated = null!;
    private GeneratorDriver _driver = null!;
    private GeneratorDriver _cold = null!;
    private CSharpCompilation _compilation = null!;
    private CSharpCompilation _shifted = null!;
    private CSharpCompilation _unrelated = null!;

    /// <summary>The generator under test, see <see cref="GeneratorLoader"/>.</summary>
    [ParamsSource(nameof(Generators))]
    public string Generator { get; set; } = GeneratorLoader.Candidate;

    /// <summary>The generators to measure.</summary>
    public static IEnumerable<string> Generators() => GeneratorLoader.Names;

    /// <summary>
    /// The metadata references: the runtime of the benchmark process, or additionally the ASP.NET Core shared framework
    /// (about 350 references together, like an ASP.NET Core and EF Core application).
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

    /// <summary>
    /// Whether every ID declares <c>NormalizeInput</c>, <c>Validate</c> and one pre-set instance. <see langword="false"/>
    /// are the declarations without any feature; a baseline generator that knows none of them ignores them.
    /// </summary>
    [Params(false, true)]
    public bool Features { get; set; }

    private string Declaration(string type, string name)
    {
        if (!Features)
        {
            return $"[Id<{type}>] partial struct {name};\n";
        }

        var instance = type switch
        {
            "string" => "\"system\"",
            "System.Guid" => "\"01234567-89ab-cdef-8123-456789abcdef\"",
            _ => "1",
        };
        return $"[Id<{type}>]\n[IdInstance(\"System\", {instance})]\npartial struct {name}\n{{\n    private static {type} NormalizeInput({type} value) => value;\n    private static string? Validate({type} value) => null;\n}}\n";
    }

    /// <summary>Runs the generator once, so the benchmark starts from a populated cache.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder("using NetEvolve.Ids;\n");
        for (var i = 0; i < DeclarationCount; i++)
        {
            _ = source.Append(Declaration("int", $"SyntheticId{i}"));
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
        var generator = GeneratorLoader.Create(Generator);
        _compilation = compilation;
        _cold = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());
        _driver = _cold.RunGenerators(compilation);
        _unrelated = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees[1],
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }")
        );
        _shifted = compilation.ReplaceSyntaxTree(
            tree,
            CSharpSyntaxTree.ParseText("// shifts every span below\n" + source)
        );

        // One ID per file in a namespace, with mixed backing types, and one file without IDs that gets edited.
        var layoutTrees = Enumerable
            .Range(0, DeclarationCount)
            .Select(i =>
                CSharpSyntaxTree.ParseText(
                    "namespace Synthetic.Ids;\nusing NetEvolve.Ids;\n"
                        + Declaration(_backingTypes[i % _backingTypes.Length], $"PerFileId{i}")
                )
            )
            .Append(CSharpSyntaxTree.ParseText("class Unrelated { }"))
            .ToArray();
        var layout = CSharpCompilation.Create(
            "SyntheticLayout",
            layoutTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        _layoutDriver = _cold.RunGenerators(layout);
        _layoutUnrelated = layout.ReplaceSyntaxTree(
            layoutTrees[^1],
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }")
        );

        // The same IDs with an assembly-level attribute in the second file; the edit only moves the attribute.
        const string AssemblyAttribute = "using NetEvolve.Ids;\n[assembly: IdSupportTypeConverter]\n";
        var attributeTree = CSharpSyntaxTree.ParseText(AssemblyAttribute);
        var attributes = compilation.ReplaceSyntaxTree(compilation.SyntaxTrees[1], attributeTree);
        _attributesDriver = _cold.RunGenerators(attributes);
        _attributesShifted = attributes.ReplaceSyntaxTree(
            attributeTree,
            CSharpSyntaxTree.ParseText("// shifts every span below\n" + AssemblyAttribute)
        );

        // The driver of the benchmarks tracks no steps, as a build does. Tracking is on a separate driver that only prints
        // the tracked step results of the incremental re-runs once next to the timings.
        var trackingCold = CSharpGeneratorDriver.Create(
            [generator.AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true
            )
        );
        var tracking = trackingCold.RunGenerators(compilation);
        PrintTrackedSteps("shift", tracking.RunGenerators(_shifted));
        PrintTrackedSteps("unrelated edit", tracking.RunGenerators(_unrelated));
        PrintTrackedSteps(
            "assembly attribute shift",
            trackingCold.RunGenerators(attributes).RunGenerators(_attributesShifted)
        );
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

    internal static List<string> GetAspNetCoreAssemblies()
    {
        var runtimeDirectory = new DirectoryInfo(
            System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory()
        );
        return GetAssemblies(
            Path.Combine(runtimeDirectory.Parent!.Parent!.FullName, "Microsoft.AspNetCore.App", runtimeDirectory.Name)
        );
    }

    /// <summary>The managed assemblies in <paramref name="directory"/>, one per assembly name.</summary>
    internal static List<string> GetAssemblies(string directory)
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var path in Directory.GetFiles(directory, "*.dll"))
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

    /// <summary>Measures the incremental run after the assembly-level attribute only moved.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterAssemblyAttributeShift() =>
        _attributesDriver.RunGenerators(_attributesShifted);

    /// <summary>Measures the incremental run after an edit in a file without IDs, with one ID per file.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterUnrelatedEditPerFileLayout() =>
        _layoutDriver.RunGenerators(_layoutUnrelated);
}
