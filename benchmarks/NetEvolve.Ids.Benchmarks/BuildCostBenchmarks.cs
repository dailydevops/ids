namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures what the generated code costs at build time: the generator run and the emit of a compilation that
/// contains the generated sources, with and without the opt-in TypeConverter integration. The size of the generated
/// source is printed once in the setup.
/// </summary>
public class BuildCostBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;
    private static readonly string[] _backingTypes = ["int", "long", "System.Guid", "string"];

    private GeneratorDriver _cold = null!;
    private CSharpCompilation _compilation = null!;
    private SyntaxTree[] _trees = null!;
    private List<MetadataReference> _references = null!;

    /// <summary>Whether the assembly requests the TypeConverter integration with <c>[assembly: IdSupportTypeConverter]</c>.</summary>
    [Params(false, true)]
    public bool TypeConverter { get; set; }

    /// <summary>Generates once to print the size of the output and to keep the trees that the emit benchmark compiles.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder("using NetEvolve.Ids;\n");
        if (TypeConverter)
        {
            _ = source.Append("[assembly: IdSupportTypeConverter]\n");
        }

        for (var i = 0; i < DeclarationCount; i++)
        {
            _ = source
                .Append("[Id<")
                .Append(_backingTypes[i % _backingTypes.Length])
                .Append(">] partial struct SyntheticId")
                .Append(i)
                .Append(";\n");
        }

        _references =
        [
            .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)),
        ];
        _compilation = CSharpCompilation.Create(
            "Synthetic",
            [CSharpSyntaxTree.ParseText(source.ToString())],
            _references,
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
        _cold = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());
        _ = _cold.RunGeneratorsAndUpdateCompilation(_compilation, out var updated, out var diagnostics);
        _trees = [.. updated.SyntaxTrees];

        var generated = _trees.Skip(1).ToArray();
        Console.WriteLine($"TypeConverter: {TypeConverter}");
        Console.WriteLine($"Diagnostics: {diagnostics.Length}");
        Console.WriteLine($"GeneratedTrees: {generated.Length}");
        Console.WriteLine($"GeneratedSourceChars: {generated.Sum(tree => tree.Length)}");
        Console.WriteLine(
            $"TypeConverterSourceChars: {generated.Where(tree => tree.FilePath.EndsWith(".TypeConverter.g.cs", StringComparison.Ordinal)).Sum(tree => tree.Length)}"
        );
    }

    /// <summary>Measures the first run on a fresh driver.</summary>
    [Benchmark]
    public GeneratorDriver GeneratorRun() => _cold.RunGenerators(_compilation);

    /// <summary>Measures the emit of a fresh compilation with the sources the generator produced.</summary>
    [Benchmark]
    public bool EmitGeneratedSources()
    {
        var compilation = CSharpCompilation.Create(
            "Synthetic",
            _trees,
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        return compilation.Emit(Stream.Null).Success;
    }
}
