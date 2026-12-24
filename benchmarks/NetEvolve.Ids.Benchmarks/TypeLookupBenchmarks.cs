namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the <c>GetRawType</c> lookup that the generated OpenAPI extensions use. The benchmark runs the generator on
/// synthetic IDs, takes the lookup of the generated source as it is and compiles it, so it measures whatever the
/// generator emits: a hit on the last ID, and a miss for a type that is no ID.
/// </summary>
public class TypeLookupBenchmarks
#pragma warning restore CA1515
{
    private const string OpenApiStub = "namespace Microsoft.AspNetCore.OpenApi { public class OpenApiOptions { } }";

    private Func<Type, Type?> _lookup = null!;
    private Type _last = null!;

    /// <summary>The number of IDs in the assembly.</summary>
    [Params(10, 1000)]
    public int Count { get; set; }

    /// <summary>Generates the sources, compiles the lookup and prints the size of the generated file.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder("using NetEvolve.Ids;\n");
        for (var i = 0; i < Count; i++)
        {
            _ = source
                .Append("[Id<int>] partial struct SyntheticId")
                .Append(i.ToString("D4", System.Globalization.CultureInfo.InvariantCulture))
                .Append(";\n");
        }

        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        using var stubStream = new MemoryStream();
        _ = CSharpCompilation
            .Create("Microsoft.AspNetCore.OpenApi", [CSharpSyntaxTree.ParseText(OpenApiStub)], platform, options)
            .Emit(stubStream);
        platform.Add(MetadataReference.CreateFromImage(stubStream.ToArray()));

        var generator = GeneratorLoader.Create(GeneratorLoader.Candidate);
        _ = CSharpGeneratorDriver
            .Create(generator.AsSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(
                CSharpCompilation.Create(
                    "Synthetic",
                    [CSharpSyntaxTree.ParseText(source.ToString())],
                    platform,
                    options
                ),
                out var updated,
                out _
            );

        var extension = updated.SyntaxTrees.Single(tree =>
            tree.FilePath.EndsWith("IdOpenApiOptionsExtensions.g.cs", StringComparison.Ordinal)
        );
        var text = extension.GetText().ToString();
        Console.WriteLine($"Count: {Count}");
        Console.WriteLine($"GeneratedSourceLines: {extension.GetText().Lines.Count}");

        var start = text.IndexOf("// The raw type of an ID", StringComparison.Ordinal);
        var end = text.IndexOf("internal sealed class IdSchemaTransformer", StringComparison.Ordinal);
        // The lookup relies on the using directives of the file it is cut out of.
        // Only the System ones: the others name libraries that the probe does not reference.
        var usings = string.Concat(
            extension
                .GetRoot()
                .DescendantNodes()
                .OfType<UsingDirectiveSyntax>()
                .Where(node => node.Name!.ToString().Contains("System", StringComparison.Ordinal))
                .Select(node => node.ToFullString())
        );
        var probe = CSharpSyntaxTree.ParseText(
            usings
                + "static class Probe {\n"
                + text[start..end]
                + "\npublic static System.Type? Get(System.Type type) => GetRawType(type);\n}"
        );
        var ids = updated.SyntaxTrees.Where(tree =>
            !tree.FilePath.EndsWith("Extensions.g.cs", StringComparison.Ordinal)
        );
        using var stream = new MemoryStream();
        var result = CSharpCompilation.Create("Probe", [.. ids, probe], platform, options).Emit(stream);
        if (!result.Success)
        {
            throw new InvalidOperationException(string.Join('\n', result.Diagnostics.Take(5)));
        }

        var assembly = Assembly.Load(stream.ToArray());
        _lookup = assembly.GetType("Probe")!.GetMethod("Get")!.CreateDelegate<Func<Type, Type?>>();
        _last = assembly.GetType(
            "SyntheticId" + (Count - 1).ToString("D4", System.Globalization.CultureInfo.InvariantCulture)
        )!;
    }

    /// <summary>Looks up the ID that sorts last in the generated chain.</summary>
    [Benchmark]
    public Type? HitLastId() => _lookup(_last);

    /// <summary>Looks up a type that is no ID, so a chain compares against every ID.</summary>
    [Benchmark]
    public Type? Miss() => _lookup(typeof(Guid));
}
