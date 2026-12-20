namespace NetEvolve.Ids.Benchmarks;

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures parse and emit of the generated code of 100 IDs (<see cref="int"/>, <see cref="long"/>, <see cref="Guid"/>,
/// <see cref="string"/> in turn, in a namespace) with every integration: all integration libraries referenced and
/// <c>[assembly: IdSupportTypeConverter]</c>. The benchmark process references only some of the libraries, so they are read
/// from the folder that the environment variable <c>IDS_INTEGRATION_LIBRARIES</c> names, for example the output of
/// <c>NetEvolve.Ids.Tests.Integration</c> for the same target framework. The ASP.NET Core shared framework is added for the
/// OpenAPI libraries. Compare <c>Candidate</c> with <c>Baseline</c> (see <see cref="GeneratorLoader"/>) to see what a change
/// of the generated code costs the compiler.
/// </summary>
public class AllIntegrationsEmitBenchmarks
#pragma warning restore CA1515
{
    private const string LibrariesVariable = "IDS_INTEGRATION_LIBRARIES";
    private const int DeclarationCount = 100;
    private static readonly string[] _backingTypes = ["int", "long", "System.Guid", "string"];
    private static bool _warmedUp;

    private MetadataReference[] _references = null!;
    private (string Path, string Text)[] _sources = null!;

    /// <summary>The generator under test, see <see cref="GeneratorLoader"/>.</summary>
    [ParamsSource(nameof(Generators))]
    public string Generator { get; set; } = GeneratorLoader.Candidate;

    /// <summary>The generators to measure.</summary>
    public static IEnumerable<string> Generators() => GeneratorLoader.Names;

    /// <summary>Generates the sources once and warms the JIT up, see <see cref="BuildCostBenchmarks"/>.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var libraries = Environment.GetEnvironmentVariable(LibrariesVariable);
        if (string.IsNullOrEmpty(libraries))
        {
            throw new InvalidOperationException(
                $"{LibrariesVariable} must name a folder with the integration libraries, for example tests/NetEvolve.Ids.Tests.Integration/bin/Release/net11.0."
            );
        }

        (_references, _sources) = Prepare(Generator, libraries);
        Console.WriteLine(
            $"References={_references.Length} GeneratedTrees={_sources.Length - 1} GeneratedSourceChars={_sources.Skip(1).Sum(source => source.Text.Length)}"
        );

        if (_warmedUp)
        {
            return;
        }

        _warmedUp = true;
        for (var i = 0; i < 30; i++)
        {
            _ = Emit();
            Thread.Sleep(200);
        }
    }

    /// <summary>
    /// The references (the runtime of the process, the ASP.NET Core shared framework and the libraries in
    /// <paramref name="libraries"/>) and the sources to compile: the IDs and what <paramref name="generator"/> generates for
    /// them. Throws if the generated code does not compile, since the benchmark would then measure the error path.
    /// </summary>
    public static (MetadataReference[] References, (string Path, string Text)[] Sources) Prepare(
        string generator,
        string libraries
    )
    {
        // The first assembly of a name wins, so the runtime of the process is used, not a copy in the folder. The assemblies of
        // this repository are left out: they are not what a consumer references.
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (
            var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Concat(GeneratorBenchmarks.GetAspNetCoreAssemblies())
                .Concat(
                    GeneratorBenchmarks
                        .GetAssemblies(libraries)
                        .Where(path => !Path.GetFileName(path).StartsWith("NetEvolve.", StringComparison.Ordinal))
                )
        )
        {
            _ = paths.TryAdd(Path.GetFileName(path), path);
        }

        MetadataReference[] references = [.. paths.Values.Select(path => MetadataReference.CreateFromFile(path))];

        var source = new StringBuilder("using NetEvolve.Ids;\n[assembly: IdSupportTypeConverter]\nnamespace Shop;\n");
        for (var i = 0; i < DeclarationCount; i++)
        {
            _ = source
                .Append("[Id<")
                .Append(_backingTypes[i % _backingTypes.Length])
                .Append(">] public partial struct SyntheticId")
                .Append(i)
                .Append(";\n");
        }

        var tree = CSharpSyntaxTree.ParseText(source.ToString(), path: "Ids.cs");
        _ = CSharpGeneratorDriver
            .Create(GeneratorLoader.Create(generator).AsSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(
                CSharpCompilation.Create(
                    "Synthetic",
                    [tree],
                    references,
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                ),
                out var compilation,
                out _
            );
        var errors = compilation
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Take(5)
            .ToList();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"The generated code does not compile:\n{string.Join("\n", errors)}");
        }

        return (
            references,
            [.. compilation.SyntaxTrees.Select(syntax => (syntax.FilePath, syntax.GetText().ToString()))]
        );
    }

    /// <summary>Measures parse and emit of the IDs and their generated sources, single-threaded like <see cref="BuildCostBenchmarks"/>.</summary>
    [Benchmark]
    public bool Emit() =>
        CSharpCompilation
            .Create(
                "Synthetic",
                _sources.Select(source => CSharpSyntaxTree.ParseText(source.Text, path: source.Path)),
                _references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, concurrentBuild: false)
            )
            .Emit(Stream.Null)
            .Success;
}
