namespace NetEvolve.Ids.Benchmarks;

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the generator for IDs of a referenced assembly: an assembly that requests three integrations for each of 100
/// IDs of a domain assembly (300 <c>[assembly: IdSupport...&lt;T&gt;]</c> requests). The domain reference comes last of
/// all references, so the accessibility checks of the generator have to look through every other reference first.
/// </summary>
public class ForeignGeneratorBenchmarks
#pragma warning restore CA1515
{
    private const int IdCount = 100;

    private GeneratorDriver _driver = null!;
    private GeneratorDriver _cold = null!;
    private CSharpCompilation _compilation = null!;
    private CSharpCompilation _unrelated = null!;
    private CSharpCompilation _shifted = null!;

    /// <summary>The generator under test, see <see cref="GeneratorLoader"/>.</summary>
    [ParamsSource(nameof(Generators))]
    public string Generator { get; set; } = GeneratorLoader.Candidate;

    /// <summary>The generators to measure.</summary>
    public static IEnumerable<string> Generators() => GeneratorLoader.Names;

    /// <summary>Builds the domain assembly, then runs the generator once so the benchmark starts from a populated cache.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var generator = GeneratorLoader.Create(Generator);
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var references = paths.Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToList();

        var domainSource = new StringBuilder("using NetEvolve.Ids;\nnamespace Domain;\n");
        for (var i = 0; i < IdCount; i++)
        {
            _ = domainSource.Append("[Id<int>] public partial struct DomainId").Append(i).Append(";\n");
        }

        var domain = CSharpCompilation.Create(
            "Domain",
            [CSharpSyntaxTree.ParseText(domainSource.ToString())],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        _ = CSharpGeneratorDriver
            .Create(generator.AsSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(domain, out var generated, out _);
        using var image = new MemoryStream();
        var emitted = generated.Emit(image);
        if (!emitted.Success)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, emitted.Diagnostics));
        }

        // The domain reference is placed last.
        references.Add(MetadataReference.CreateFromImage(image.ToArray()));

        var requests = new StringBuilder("using NetEvolve.Ids;\n");
        for (var i = 0; i < IdCount; i++)
        {
            foreach (var integration in new[] { "EntityFramework", "SystemTextJson", "Dapper" })
            {
                _ = requests
                    .Append("[assembly: IdSupport")
                    .Append(integration)
                    .Append("<Domain.DomainId")
                    .Append(i)
                    .Append(">]\n");
            }
        }

        _compilation = CSharpCompilation.Create(
            "Infra",
            [CSharpSyntaxTree.ParseText(requests.ToString()), CSharpSyntaxTree.ParseText("class Unrelated { }")],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        _cold = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());
        _driver = _cold.RunGenerators(_compilation);
        _unrelated = _compilation.ReplaceSyntaxTree(
            _compilation.SyntaxTrees[1],
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }")
        );
        _shifted = _compilation.ReplaceSyntaxTree(
            _compilation.SyntaxTrees[0],
            CSharpSyntaxTree.ParseText("// shifts every span below\n" + requests)
        );
        Console.WriteLine($"References: {references.Count}");
    }

    /// <summary>Measures the first run on a fresh driver, so every step is computed.</summary>
    [Benchmark]
    public GeneratorDriver ColdRun() => _cold.RunGenerators(_compilation);

    /// <summary>Measures the incremental run after an edit in a file without requests.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterUnrelatedEdit() => _driver.RunGenerators(_unrelated);

    /// <summary>Measures the incremental run after the requests only moved.</summary>
    [Benchmark]
    public GeneratorDriver IncrementalRerunAfterRequestShift() => _driver.RunGenerators(_shifted);
}
