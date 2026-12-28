namespace NetEvolve.Ids.Benchmarks;

using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures the action of the NEID0011 analyzer, one call per invocation of a source with 30 classes of 10 methods each
/// (LINQ to Objects, string and <c>Math</c> calls and one EF Core query per method). The operations are bound once in the
/// setup, so binding is not part of the measurement.
/// </summary>
public class EfCoreQueryAnalyzerBenchmarks
#pragma warning restore CA1515
{
    private readonly List<OperationAnalysisContext> _contexts = [];
    private Action<OperationAnalysisContext, INamedTypeSymbol, INamedTypeSymbol> _analyze = null!;
    private INamedTypeSymbol _dbSet = null!;
    private INamedTypeSymbol _expression = null!;

    /// <summary>The build of the analyzer under test, see <see cref="GeneratorLoader"/>.</summary>
    [ParamsSource(nameof(Analyzers))]
    public string Analyzer { get; set; } = GeneratorLoader.Candidate;

    /// <summary>The builds to measure.</summary>
    public static IEnumerable<string> Analyzers() => GeneratorLoader.Names;

    /// <summary>Binds every invocation of the source once.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder(
            "using System;\nusing System.Linq;\nusing Microsoft.EntityFrameworkCore;\n"
                + "class Order { public int Id { get; set; } }\n"
                + "class Ctx : DbContext { public DbSet<Order> Orders => Set<Order>(); }\n"
        );
        for (var i = 0; i < 30; i++)
        {
            _ = source.Append("class Service").Append(i).Append("\n{\n");
            for (var j = 0; j < 10; j++)
            {
                _ = source
                    .Append("    void Method")
                    .Append(j)
                    .Append("(Ctx c, int[] values, string text)\n    {\n")
                    .Append("        _ = values.Where(v => v > 0).Select(v => Math.Abs(v)).OrderBy(v => v).ToList();\n")
                    .Append(
                        "        _ = text.Trim().ToUpperInvariant().Replace(\"a\", \"b\").Substring(Math.Max(0, 1));\n"
                    )
                    .Append("        _ = c.Orders.AsNoTracking().Where(o => o.Id > Math.Min(1, 2)).ToList();\n")
                    .Append("    }\n");
            }

            _ = source.Append("}\n");
        }

        var tree = CSharpSyntaxTree.ParseText(source.ToString());
        var compilation = CSharpCompilation.Create(
            "Synthetic",
            [tree],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }

        _dbSet = compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.DbSet`1")!;
        _expression = compilation.GetTypeByMetadataName("System.Linq.Expressions.Expression`1")!;
        var model = compilation.GetSemanticModel(tree);
        var options = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty);
        foreach (var syntax in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var operation = (IInvocationOperation)model.GetOperation(syntax)!;
            // Obsolete for hosts; the benchmark has no other way to call the action without the driver.
#pragma warning disable CS0618
            _contexts.Add(
                new OperationAnalysisContext(
                    operation,
                    compilation.Assembly,
                    compilation,
                    options,
                    _ => { },
                    _ => true,
                    default
                )
            );
#pragma warning restore CS0618
        }

        _analyze = GeneratorLoader
            .Load(Analyzer)
            .GetType("NetEvolve.Ids.Analyzers.EfCoreQueryIdCreationAnalyzer", throwOnError: true)!
            .GetMethod("Analyze", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Action<OperationAnalysisContext, INamedTypeSymbol, INamedTypeSymbol>>();
        Console.WriteLine($"Invocations: {_contexts.Count}");
    }

    /// <summary>Calls the analyzer action for every invocation.</summary>
    [Benchmark]
    public void AnalyzeInvocations()
    {
        foreach (var context in _contexts)
        {
            _analyze(context, _dbSet, _expression);
        }
    }
}
