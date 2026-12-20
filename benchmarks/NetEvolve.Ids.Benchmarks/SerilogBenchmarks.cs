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
/// it measures whatever the generator emits: an object without any ID, the same plain object through a logger without
/// the registration, and an object with two <see cref="int"/> or two <see cref="Guid"/> ID properties next to the same
/// object with raw values, the baseline of its category.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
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
        public sealed class OrderRaw
        {
            public int First { get; set; } = 1;
            public int Second { get; set; } = 2;
            public string Name { get; set; } = "alpha";
        }
        public sealed class GuidOrder
        {
            public SyntheticGuidId First { get; set; } = new(new System.Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff"));
            public SyntheticGuidId Second { get; set; } = new(new System.Guid("0f8fad5b-d9cb-469f-a165-70867728950e"));
            public string Name { get; set; } = "alpha";
        }
        public sealed class GuidOrderRaw
        {
            public System.Guid First { get; set; } = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");
            public System.Guid Second { get; set; } = new("0f8fad5b-d9cb-469f-a165-70867728950e");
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
            public static object NewOrderRaw() => new OrderRaw();
            public static object NewGuidOrder() => new GuidOrder();
            public static object NewGuidOrderRaw() => new GuidOrderRaw();
        }
        """;

    private ILogger _registered = null!;
    private ILogger _unregistered = null!;
    private object _plain = null!;
    private object _order = null!;
    private object _orderRaw = null!;
    private object _guidOrder = null!;
    private object _guidOrderRaw = null!;

    /// <summary>The number of <see cref="int"/> IDs the registration covers, besides the one <see cref="Guid"/> ID.</summary>
    [Params(1, 10, 50)]
    public int Count { get; set; }

    /// <summary>Generates the sources, compiles the registration and prints the size of the generated file.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var source = new StringBuilder(
            "using NetEvolve.Ids;\n[Id<System.Guid>] public partial struct SyntheticGuidId;\n"
        );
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
        _orderRaw = probe.GetMethod("NewOrderRaw")!.Invoke(null, null)!;
        _guidOrder = probe.GetMethod("NewGuidOrder")!.Invoke(null, null)!;
        _guidOrderRaw = probe.GetMethod("NewGuidOrderRaw")!.Invoke(null, null)!;
    }

    /// <summary>Logs an object without any ID through a logger with the registration.</summary>
    [Benchmark]
    public void Plain() => _registered.Information("{@Plain}", _plain);

    /// <summary>Logs the same object through a logger without the registration, the reference for <see cref="Plain"/>.</summary>
    [Benchmark]
    public void PlainUnregistered() => _unregistered.Information("{@Plain}", _plain);

    /// <summary>Logs an object with two raw <see cref="int"/> properties, the reference for <see cref="IntId"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public void IntRaw() => _registered.Information("{@Order}", _orderRaw);

    /// <summary>Logs an object with two <see cref="int"/> ID properties through a logger with the registration.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public void IntId() => _registered.Information("{@Order}", _order);

    /// <summary>Logs an object with two raw <see cref="Guid"/> properties, the reference for <see cref="GuidId"/>.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public void GuidRaw() => _registered.Information("{@Order}", _guidOrderRaw);

    /// <summary>Logs an object with two <see cref="Guid"/> ID properties through a logger with the registration.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public void GuidId() => _registered.Information("{@Order}", _guidOrder);
}
