namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the build cost of 50 synthetic IDs (int, System.Guid and string in turn) for NetEvolve.Ids, StronglyTypedId and Vogen.
/// Every library generates what it generates by default for its recommended declaration: the TypeConverter and a System.Text.Json converter.
/// NetEvolve.Ids is set to exactly these two integrations, because it would otherwise generate every integration whose library the benchmark process references.
/// <c>GeneratorRun*</c> is the first generator run on a fresh driver. <c>Emit*</c> parses the generated source text again, as the compiler does in a build,
/// and emits single-threaded. <c>EmitNone</c> is the same 50 declarations without any generator, the floor of the build.
/// The generators are loaded from the NuGet package folders, see the <c>AssemblyMetadata</c> items of the project file.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonBuildCostBenchmarks
#pragma warning restore CA1515
{
    private const int DeclarationCount = 50;
    private const string GeneratorCategory = "Generator";
    private const string EmitCategory = "Emit";
    private static readonly string[] _backingTypes = ["int", "System.Guid", "string"];

    private List<MetadataReference> _references = null!;
    private GeneratorDriver _idsDriver = null!;
    private GeneratorDriver _stronglyTypedDriver = null!;
    private GeneratorDriver _vogenDriver = null!;
    private CSharpCompilation _idsCompilation = null!;
    private CSharpCompilation _stronglyTypedCompilation = null!;
    private CSharpCompilation _vogenCompilation = null!;
    private (string Path, string Text)[] _none = null!;
    private (string Path, string Text)[] _ids = null!;
    private (string Path, string Text)[] _stronglyTyped = null!;
    private (string Path, string Text)[] _vogen = null!;

    /// <summary>Generates every library once to check that its output compiles and to print the size of the output.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var packages = Assembly
            .GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .ToDictionary(a => a.Key, a => a.Value!, StringComparer.Ordinal);
        var stronglyTypedPackage = packages["StronglyTypedIdPackage"];
        var vogenPackage = packages["VogenPackage"];
        _references =
        [
            .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Append(Path.Combine(stronglyTypedPackage, "lib", "netstandard2.0", "StronglyTypedIds.Attributes.dll"))
                .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)),
        ];

        // The generator uses the marker attributes of the package at run time, so they must be loadable.
        _ = AssemblyLoadContext.Default.LoadFromAssemblyPath(
            Path.Combine(stronglyTypedPackage, "lib", "netstandard2.0", "StronglyTypedIds.Attributes.dll")
        );
        var ids = GeneratorLoader.Create(GeneratorLoader.Candidate);
        var stronglyTyped = Load(
            Path.Combine(stronglyTypedPackage, "analyzers", "dotnet", "cs", "StronglyTypedIds.dll")
        );
        // The highest Roslyn variant of the package that the Roslyn 5 of this project can host.
        var vogen = Load(Path.Combine(vogenPackage, "analyzers", "dotnet", "roslyn4.12", "cs", "Vogen.dll"));
        _idsDriver = CSharpGeneratorDriver.Create(ids.AsSourceGenerator());
        _stronglyTypedDriver = CSharpGeneratorDriver.Create(stronglyTyped.AsSourceGenerator());
        _vogenDriver = CSharpGeneratorDriver.Create(vogen.AsSourceGenerator());

        var idsSource = Source(
            "using NetEvolve.Ids;\n[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportSystemTextJson]\n[assembly: IdSupportTypeConverter]\n",
            type => $"[Id<{type}>] "
        );
        var stronglyTypedSource = Source("using StronglyTypedIds;\n", type =>
            type switch
            {
                "int" => "[StronglyTypedId(Template.Int)] ",
                "string" => "[StronglyTypedId(Template.String)] ",
                _ => "[StronglyTypedId] ",
            }
        );
        var vogenSource = Source("using Vogen;\n", type => $"[ValueObject<{type}>] ");
        _idsCompilation = Compile(idsSource);
        _stronglyTypedCompilation = Compile(stronglyTypedSource);
        _vogenCompilation = Compile(vogenSource);

        _none = Generate("None", Compile(Source(string.Empty, static _ => string.Empty)), null);
        _ids = Generate("NetEvolve.Ids", _idsCompilation, _idsDriver);
        _stronglyTyped = Generate("StronglyTypedId", _stronglyTypedCompilation, _stronglyTypedDriver);
        _vogen = Generate("Vogen", _vogenCompilation, _vogenDriver);
    }

    private static IIncrementalGenerator Load(string path)
    {
        // The package also holds a code fix provider that needs Roslyn workspaces, so not every type of the assembly loads.
        Type[] types;
        try
        {
            types = AssemblyLoadContext.Default.LoadFromAssemblyPath(path).GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            types = [.. exception.Types.OfType<Type>()];
        }

        return (IIncrementalGenerator)
            Activator.CreateInstance(
                types.Single(type => typeof(IIncrementalGenerator).IsAssignableFrom(type)),
                nonPublic: true
            )!;
    }

    private static string Source(string header, Func<string, string> attribute)
    {
        var source = new StringBuilder(header);
        for (var i = 0; i < DeclarationCount; i++)
        {
            _ = source
                .Append(attribute(_backingTypes[i % _backingTypes.Length]))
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

    private static (string Path, string Text)[] Generate(string name, Compilation compilation, GeneratorDriver? driver)
    {
        var generated = Array.Empty<SyntaxTree>();
        var diagnostics = 0;
        if (driver is not null)
        {
            var result = driver.RunGeneratorsAndUpdateCompilation(compilation, out compilation, out var found);
            generated = [.. result.GetRunResult().GeneratedTrees];
            diagnostics = found.Length;
        }

        // A configuration that does not compile would measure the error path, not the build.
        var errors = compilation.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Console.WriteLine(
            $"Configuration {name}: GeneratorDiagnostics={diagnostics} CompileErrors={errors} GeneratedTrees={generated.Length} GeneratedSourceChars={generated.Sum(tree => tree.GetText().Length)}"
        );
        if (errors > 0)
        {
            throw new InvalidOperationException($"Configuration {name} has {errors} compile errors.");
        }

        return [.. compilation.SyntaxTrees.Select(tree => (Path: tree.FilePath, Text: tree.GetText().ToString()))];
    }

    /// <summary>Measures the first generator run on a fresh driver for NetEvolve.Ids, the baseline of the generator ratios.</summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory(GeneratorCategory)]
    public GeneratorDriver GeneratorRunIds() => _idsDriver.RunGenerators(_idsCompilation);

    /// <summary>Measures the first generator run on a fresh driver for StronglyTypedId.</summary>
    [Benchmark]
    [BenchmarkCategory(GeneratorCategory)]
    public GeneratorDriver GeneratorRunStronglyTyped() => _stronglyTypedDriver.RunGenerators(_stronglyTypedCompilation);

    /// <summary>Measures the first generator run on a fresh driver for Vogen.</summary>
    [Benchmark]
    [BenchmarkCategory(GeneratorCategory)]
    public GeneratorDriver GeneratorRunVogen() => _vogenDriver.RunGenerators(_vogenCompilation);

    /// <summary>Measures parse and emit of the declarations without generated code, the floor of the build and the baseline of the emit ratios.</summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitNone() => Emit(_none);

    /// <summary>Measures parse and emit of the declarations and the code generated by NetEvolve.Ids.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitIds() => Emit(_ids);

    /// <summary>Measures parse and emit of the declarations and the code generated by StronglyTypedId.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitStronglyTyped() => Emit(_stronglyTyped);

    /// <summary>Measures parse and emit of the declarations and the code generated by Vogen.</summary>
    [Benchmark]
    [BenchmarkCategory(EmitCategory)]
    public bool EmitVogen() => Emit(_vogen);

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
