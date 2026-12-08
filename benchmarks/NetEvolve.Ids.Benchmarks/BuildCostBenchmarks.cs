namespace NetEvolve.Ids.Benchmarks;

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures what the generated code costs at build time. <c>GeneratorRun*</c> is the first generator run on a fresh
/// driver. <c>Emit*</c> parses the generated source text again, as the compiler does in a build, and emits the compilation
/// single-threaded, so the times add up on a loaded machine. Every <c>Emit*</c> method is one named configuration of the
/// same 50 IDs: no generated code (<c>None</c>), the core only (<c>CoreOnly</c>, the baseline of the ratios), one opt-in
/// integration each (only those whose library the benchmark process references) and the default (<c>Auto</c>). The size
/// of the generated source of every configuration is printed once in the setup.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class BuildCostBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;
    private const string GeneratorCategory = "Generator";
    private const string EmitCategory = "Emit";
    private static readonly string[] _backingTypes = ["int", "long", "System.Guid", "string"];

    private GeneratorDriver _cold = null!;
    private CSharpCompilation _coreOnlyCompilation = null!;
    private CSharpCompilation _autoCompilation = null!;
    private List<MetadataReference> _references = null!;
    private (string Path, string Text)[] _none = null!;
    private (string Path, string Text)[] _coreOnly = null!;
    private (string Path, string Text)[] _entityFramework = null!;
    private (string Path, string Text)[] _systemTextJson = null!;
    private (string Path, string Text)[] _typeConverter = null!;
    private (string Path, string Text)[] _auto = null!;

    /// <summary>The generator under test, see <see cref="GeneratorLoader"/>.</summary>
    [ParamsSource(nameof(Generators))]
    public string Generator { get; set; } = GeneratorLoader.Candidate;

    /// <summary>The generators to measure.</summary>
    public static IEnumerable<string> Generators() => GeneratorLoader.Names;

    /// <summary>Generates every configuration once to print the size of the output and to keep the sources that the emit benchmarks compile.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _references =
        [
            .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)),
        ];
        var generator = GeneratorLoader.Create(Generator);
        _cold = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());

        _none = Generate("None", Source(withAttributes: false, null), generate: false);
        _coreOnly = Generate("CoreOnly", Source(true, "[assembly: IdAutoGeneration(false)]"));
        _entityFramework = Generate(
            "EntityFramework",
            Source(true, "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportEntityFramework]")
        );
        _systemTextJson = Generate(
            "SystemTextJson",
            Source(true, "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportSystemTextJson]")
        );
        _typeConverter = Generate(
            "TypeConverter",
            Source(true, "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportTypeConverter]")
        );
        _auto = Generate("Auto", Source(true, null));
        _coreOnlyCompilation = Compile(Source(true, "[assembly: IdAutoGeneration(false)]"));
        _autoCompilation = Compile(Source(true, null));
        WarmUp();
    }

    private static bool _warmedUp;

    // The JIT state is shared by all generators in the process. Without this warm-up the case that runs first (the baseline, which
    // sorts before the candidate) runs Roslyn at a lower JIT tier and measures about 2.5 times the time and up to 25 % more allocation.
    private void WarmUp()
    {
        if (_warmedUp)
        {
            return;
        }

        _warmedUp = true;
        for (var i = 0; i < 60; i++)
        {
            _ = Emit(_auto);
            _ = Emit(_coreOnly);
            Thread.Sleep(200);
        }
    }

    private static string Source(bool withAttributes, string? assemblyAttributes)
    {
        var source = new StringBuilder("using NetEvolve.Ids;\n");
        if (assemblyAttributes is not null)
        {
            _ = source.Append(assemblyAttributes).Append('\n');
        }

        for (var i = 0; i < DeclarationCount; i++)
        {
            _ = source
                .Append(withAttributes ? $"[Id<{_backingTypes[i % _backingTypes.Length]}>] " : string.Empty)
                .Append("partial struct SyntheticId")
                .Append(i)
                .Append(";\n");
        }

        return source.ToString();
    }

    private CSharpCompilation Compile(string source) =>
        CSharpCompilation.Create(
            "Synthetic",
            [CSharpSyntaxTree.ParseText(source)],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );

    private (string Path, string Text)[] Generate(string name, string source, bool generate = true)
    {
        Compilation compilation = Compile(source);
        var sourceTree = compilation.SyntaxTrees.First();
        var diagnostics = System.Collections.Immutable.ImmutableArray<Diagnostic>.Empty;
        var trees = generate
            ? CSharpGeneratorDriver
                .Create(GeneratorLoader.Create(Generator).AsSourceGenerator())
                .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out diagnostics)
                .GetRunResult()
                .GeneratedTrees.Prepend(sourceTree)
                .ToArray()
            : [.. compilation.SyntaxTrees];
        var texts = trees.Select(tree => (Path: tree.FilePath, Text: tree.GetText().ToString())).ToArray();
        var generated = texts.Skip(1).ToArray();

        // A configuration that does not compile would measure the error path, not the build.
        var errors = CSharpCompilation
            .Create(
                "Synthetic",
                texts.Select(text => CSharpSyntaxTree.ParseText(text.Text, path: text.Path)),
                _references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            )
            .GetDiagnostics()
            .Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Console.WriteLine(
            $"Configuration {name}: GeneratorDiagnostics={diagnostics.Length} CompileErrors={errors} GeneratedTrees={generated.Length} GeneratedSourceChars={generated.Sum(text => text.Text.Length)}"
        );
        if (errors > 0)
        {
            throw new InvalidOperationException($"Configuration {name} has {errors} compile errors.");
        }

        return texts;
    }

    /// <summary>Measures the first run on a fresh driver, with the core only.</summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory(GeneratorCategory)]
    public GeneratorDriver GeneratorRunCoreOnly() => _cold.RunGenerators(_coreOnlyCompilation);

    /// <summary>Measures the first run on a fresh driver, with the integrations detected from the references.</summary>
    [Benchmark]
    [BenchmarkCategory(GeneratorCategory)]
    public GeneratorDriver GeneratorRunAuto() => _cold.RunGenerators(_autoCompilation);

    /// <summary>Measures parse and emit of the IDs without generated code, the floor of the build.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitNone() => Emit(_none);

    /// <summary>Measures parse and emit of the generated sources of the core only, the baseline of the emit ratios.</summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitCoreOnly() => Emit(_coreOnly);

    /// <summary>Measures parse and emit of the core plus the Entity Framework Core integration.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitEntityFramework() => Emit(_entityFramework);

    /// <summary>Measures parse and emit of the core plus the System.Text.Json integration.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitSystemTextJson() => Emit(_systemTextJson);

    /// <summary>Measures parse and emit of the core plus the opt-in TypeConverter integration.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitTypeConverter() => Emit(_typeConverter);

    /// <summary>Measures parse and emit of the default configuration, the detected integrations.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitAuto() => Emit(_auto);

    // Parses the text again, as the compiler does with generated sources, and emits without the parallel build.
    private bool Emit((string Path, string Text)[] sources) =>
        CSharpCompilation
            .Create(
                "Synthetic",
                sources.Select(source => CSharpSyntaxTree.ParseText(source.Text, path: source.Path)),
                _references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, concurrentBuild: false)
            )
            .Emit(Stream.Null)
            .Success;
}
