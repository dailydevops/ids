namespace NetEvolve.Ids.Tests.Unit.Documentation;

using System.Text;
using NetEvolve.Ids.Benchmarks.Docs;

/// <summary>Synthetic BenchmarkDotNet results for the tests of the comparison document updater; no figure here was measured.</summary>
internal static class BenchmarkFixtures
{
    internal static readonly HostInfo Host = new(
        "0.0.1",
        "Synthetic OS 1",
        "Synthetic CPU 3.00GHz",
        1,
        2,
        4,
        ".NET 11.0.0 (1.2.3)",
        "X64",
        "11.0.100"
    );

    internal static readonly RunInfo Run = new(
        "2030-01-02",
        "0123456789abcdef0123456789abcdef01234567",
        "synthetic command",
        [("PackageA", "1.0.0-beta01"), ("PackageB", "2.3.4")],
        "0.10 0.20 0.30",
        "0.40 0.50 0.60"
    );

    private static readonly string[] _libraries = ["Raw", "Ids", "StronglyTyped", "Vogen", "VogenNoValidation"];
    private static readonly string[] _ratios = ["1.00", "1.10", "1.20", "1.30", "1.40"];
    private static readonly int[] _hookLibraries = [0, 1, 3];

    private static readonly Dictionary<string, (string[] Types, string[] Suffixes)> _classes = new(
        StringComparer.Ordinal
    )
    {
        ["ComparisonEqualityBenchmarks"] = (["Int", "Guid", "String"], [""]),
        ["ComparisonHashCodeBenchmarks"] = (["Int", "Guid", "String"], [""]),
        ["ComparisonDictionaryLookupBenchmarks"] = (["Int", "Guid", "String"], [""]),
        ["ComparisonSpanFormatBenchmarks"] = (["Int", "Guid"], ["Bytes", "Chars"]),
        ["ComparisonParseBenchmarks"] = (["Int", "Guid"], [""]),
        ["ComparisonJsonBenchmarks"] = (["Int", "Guid", "String"], ["", "Write"]),
        ["ComparisonEfCoreBenchmarks"] = (["Int", "Guid", "String"], [""]),
    };

    // The classes of the IDs with hooks compare the raw value, NetEvolve.Ids and Vogen only.
    private static readonly Dictionary<string, (string[] Types, string[] Suffixes)> _hookClasses = new(
        StringComparer.Ordinal
    )
    {
        ["ComparisonHookBenchmarks"] = (["Int", "Guid", "String"], ["Create", "TryCreate", "Parse", "Json"]),
        ["ComparisonHookEfCoreBenchmarks"] = (["Int", "Guid", "String"], [""]),
    };

    internal static BenchmarkRow Row(
        string method,
        string mean = "10.00 ns",
        string ratio = "1.00",
        string standardDeviation = "0.100 ns",
        string allocated = "0 B"
    ) => new(method, mean, standardDeviation, ratio, allocated);

    /// <summary>All comparison classes; <paramref name="replace"/> swaps single rows, keyed <c>Class.Method</c>.</summary>
    internal static BenchmarkResults Results(IReadOnlyDictionary<string, BenchmarkRow>? replace = null)
    {
        var classes = new Dictionary<string, IReadOnlyList<BenchmarkRow>>(StringComparer.Ordinal);
        foreach (var (name, (types, suffixes)) in _classes)
        {
            classes[name] =
            [
                .. from suffix in suffixes
                from type in types
                from library in Enumerable.Range(0, _libraries.Length)
                let method = type + _libraries[library] + suffix
                select replace is not null && replace.TryGetValue($"{name}.{method}", out var row)
                    ? row
                    : Row(method, ratio: _ratios[library]),
            ];
        }

        foreach (var (name, (types, suffixes)) in _hookClasses)
        {
            classes[name] =
            [
                .. from suffix in suffixes
                from type in types
                from library in _hookLibraries
                let method = type + _libraries[library] + suffix
                select replace is not null && replace.TryGetValue($"{name}.{method}", out var row)
                    ? row
                    : Row(method, ratio: _ratios[library]),
            ];
        }

        classes["ComparisonBuildCostBenchmarks"] =
        [
            Row("EmitNone", "1.294 ms", "1.00", allocated: "681.03 KB"),
            Row("EmitIds", "375.131 ms", "290.50", allocated: "40,500.31 KB"),
            Row("EmitStronglyTyped", "265.023 ms", "205.23", allocated: "30,807.96 KB"),
            Row("EmitVogen", "749.603 ms", "580.48", allocated: "86,583.08 KB"),
            Row("GeneratorRunIds", "5.055 ms", "1.00", allocated: "4,655.67 KB"),
            Row("GeneratorRunStronglyTyped", "3.259 ms", "0.64", allocated: "4,421.54 KB"),
            Row("GeneratorRunVogen", "530.102 ms", "104.90", allocated: "120,524.36 KB"),
        ];

        return new BenchmarkResults(
            classes,
            Host,
            "InProcessEmitToolchain",
            new Dictionary<string, (int, long)>(StringComparer.Ordinal)
            {
                ["NetEvolve.Ids"] = (153, 499_163),
                ["StronglyTypedId"] = (53, 518_735),
                ["Vogen"] = (51, 1_435_881),
            }
        );
    }

    /// <summary>A BenchmarkDotNet CSV report with the columns the updater reads and a few it ignores.</summary>
    internal static string Csv(string toolchain, params BenchmarkRow[] rows)
    {
        var csv = new StringBuilder("Method,Job,Toolchain,Mean,Error,StdDev,Ratio,RatioSD,Allocated,Alloc Ratio\n");
        foreach (var row in rows)
        {
            _ = csv.Append(
                    string.Join(
                        ',',
                        row.Method,
                        "Job",
                        toolchain,
                        Quote(row.Mean),
                        Quote("0 ns"),
                        Quote(row.StdDev),
                        row.Ratio,
                        "0.01",
                        Quote(row.Allocated),
                        "NA"
                    )
                )
                .Append('\n');
        }

        return csv.ToString();
    }

    internal static string HostJson() => """
        {
          "Title": "synthetic",
          "HostEnvironmentInfo": {
            "BenchmarkDotNetCaption": "BenchmarkDotNet",
            "BenchmarkDotNetVersion": "0.0.1",
            "OsVersion": "Synthetic OS 1",
            "ProcessorName": "Synthetic CPU 3.00GHz",
            "PhysicalProcessorCount": 1,
            "PhysicalCoreCount": 2,
            "LogicalCoreCount": 4,
            "RuntimeVersion": ".NET 11.0.0 (1.2.3)",
            "Architecture": "X64",
            "DotNetCliVersion": "11.0.100"
          },
          "Benchmarks": []
        }
        """;

    /// <summary>Writes the results as BenchmarkDotNet names its files, into one directory.</summary>
    internal static void Write(string directory, BenchmarkResults results)
    {
        foreach (var (name, rows) in results.Classes)
        {
            File.WriteAllText(
                Path.Combine(directory, $"NetEvolve.Ids.Benchmarks.{name}-report.csv"),
                Csv(results.Toolchain, [.. rows])
            );
        }

        File.WriteAllText(
            Path.Combine(directory, "NetEvolve.Ids.Benchmarks.ComparisonParseBenchmarks-report-full-compressed.json"),
            HostJson()
        );
    }

    internal static string GeneratedLog() => """
        Configuration None: GeneratorDiagnostics=0 CompileErrors=0 GeneratedTrees=0 GeneratedSourceChars=0
        Configuration NetEvolve.Ids: GeneratorDiagnostics=0 CompileErrors=0 GeneratedTrees=153 GeneratedSourceChars=499163
        Configuration StronglyTypedId: GeneratorDiagnostics=0 CompileErrors=0 GeneratedTrees=53 GeneratedSourceChars=518735
        Configuration Vogen: GeneratorDiagnostics=0 CompileErrors=0 GeneratedTrees=51 GeneratedSourceChars=1435881
        """;

    private static string Quote(string value) => value.Contains(',', StringComparison.Ordinal) ? $"\"{value}\"" : value;
}
