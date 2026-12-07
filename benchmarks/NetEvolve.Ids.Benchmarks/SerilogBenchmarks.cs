namespace NetEvolve.Ids.Benchmarks;

using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Serilog;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Measures what the generated <c>Destructure{Assembly}Ids</c> registration costs a log call. The benchmark runs the
/// generator on synthetic IDs, compiles the registration of the generated source as it is and logs to a no-op sink, so
/// it measures whatever the generator emits: an object without any ID, an object with two ID properties, and the same
/// plain object through a logger without the registration.
/// </summary>
public class SerilogBenchmarks
#pragma warning restore CA1515
{
    private const string Probe = """
        using NetEvolve.Ids;
        public sealed class Plain { public int Count { get; set; } = 3; public string Name { get; set; } = "alpha"; }
        public sealed class Order
        {
            public SyntheticId0000 First { get; set; } = new(1);
            public SyntheticId0000 Second { get; set; } = new(2);
            public string Name { get; set; } = "alpha";
        }
        public sealed class NopSink : Serilog.Core.ILogEventSink { public void Emit(Serilog.Events.LogEvent logEvent) { } }
        public static class Probe
        {
            public static Serilog.ILogger Registered() =>
                new Serilog.LoggerConfiguration().Destructure.DestructureSyntheticIds().WriteTo.Sink(new NopSink()).CreateLogger();
            public static Serilog.ILogger Unregistered() =>
                new Serilog.LoggerConfiguration().WriteTo.Sink(new NopSink()).CreateLogger();
            public static object NewPlain() => new Plain();
            public static object NewOrder() => new Order();
        }
        """;

    private ILogger _registered = null!;
    private ILogger _unregistered = null!;
    private object _plain = null!;
    private object _order = null!;

    /// <summary>The number of IDs the registration covers.</summary>
    [Params(1, 10, 50)]
    public int Count { get; set; }

    /// <summary>Generates the sources, compiles the registration and prints the size of the generated file.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder("using NetEvolve.Ids;\n");
        for (var i = 0; i < Count; i++)
        {
            _ = source
                .Append("[Id<int>] public partial struct SyntheticId")
                .Append(i.ToString("D4", System.Globalization.CultureInfo.InvariantCulture))
                .Append(";\n");
        }

        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var generator = (IIncrementalGenerator)
            Activator.CreateInstance(
                Assembly
                    .Load("NetEvolve.Ids")
                    .GetTypes()
                    .Single(type => typeof(IIncrementalGenerator).IsAssignableFrom(type)),
                nonPublic: true
            )!;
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

        var registration = updated.SyntaxTrees.Single(tree =>
            tree.FilePath.EndsWith("IdSerilogDestructuringRegistration.g.cs", StringComparison.Ordinal)
        );
        Console.WriteLine($"Count: {Count}");
        Console.WriteLine($"GeneratedSourceLines: {registration.GetText().Lines.Count}");

        using var stream = new MemoryStream();
        var result = updated.AddSyntaxTrees(CSharpSyntaxTree.ParseText(Probe)).Emit(stream);
        if (!result.Success)
        {
            throw new InvalidOperationException(string.Join('\n', result.Diagnostics.Take(5)));
        }

        var probe = Assembly.Load(stream.ToArray()).GetType("Probe")!;
        _registered = (ILogger)probe.GetMethod("Registered")!.Invoke(null, null)!;
        _unregistered = (ILogger)probe.GetMethod("Unregistered")!.Invoke(null, null)!;
        _plain = probe.GetMethod("NewPlain")!.Invoke(null, null)!;
        _order = probe.GetMethod("NewOrder")!.Invoke(null, null)!;
    }

    /// <summary>Logs an object without any ID through a logger with the registration.</summary>
    [Benchmark]
    public void Plain() => _registered.Information("{@Plain}", _plain);

    /// <summary>Logs the same object through a logger without the registration, the reference for <see cref="Plain"/>.</summary>
    [Benchmark]
    public void PlainUnregistered() => _unregistered.Information("{@Plain}", _plain);

    /// <summary>Logs an object with two ID properties through a logger with the registration.</summary>
    [Benchmark]
    public void Order() => _registered.Information("{@Order}", _order);
}
