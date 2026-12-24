namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Globalization;

/// <summary>The generated tables of docs/comparison.md, one per marker key, in the formats of the page.</summary>
internal static class ComparisonTables
{
    private const string Dagger = " †";
    private static readonly string[] _types = ["Int", "Guid", "String"];
    private static readonly string[] _rawHeader =
    [
        "| Method | Ratio | Mean | Allocated |",
        "|--------|------:|-----:|----------:|",
    ];
    private static readonly string[] _generators = ["Ids", "StronglyTyped", "Vogen"];
    private static readonly string[] _libraries = ["Ids", "StronglyTyped", "Vogen", "VogenNoValidation"];

    // The IDs with hooks are compared with Vogen only, which has the same features.
    private static readonly string[] _hookLibraries = ["Ids", "Vogen"];

    // Label, class (without the Benchmarks suffix, which is added), type, method suffix; the row order of the page.
    private static readonly Dictionary<
        string,
        (string Label, string Class, string Type, string Suffix)[]
    > _ratioTables = new(StringComparer.Ordinal)
    {
        ["ratio-equality"] =
        [
            .. from operation in new[]
            {
                ("Equals", "ComparisonEquality"),
                ("GetHashCode", "ComparisonHashCode"),
                ("Dictionary lookup", "ComparisonDictionaryLookup"),
            }
            from type in _types
            select ($"{operation.Item1}, `{TypeName(type)}`", operation.Item2, type, string.Empty),
        ],
        ["ratio-format-parse"] =
        [
            .. from operation in new[]
            {
                ("TryFormat to UTF-8", "ComparisonSpanFormat", "Bytes"),
                ("TryFormat to chars", "ComparisonSpanFormat", "Chars"),
                ("Parse", "ComparisonParse", string.Empty),
            }
            from type in new[] { "Int", "Guid" }
            select ($"{operation.Item1}, `{TypeName(type)}`", operation.Item2, type, operation.Item3),
        ],
        ["ratio-json-efcore"] =
        [
            .. from type in _types
            from operation in new[] { ("JSON read", string.Empty), ("JSON write", "Write") }
            select ($"{operation.Item1}, `{TypeName(type)}`", "ComparisonJson", type, operation.Item2),
            .. from type in _types
            select ($"EF Core query, `{TypeName(type)}`", "ComparisonEfCore", type, string.Empty),
        ],
        ["ratio-hooks"] =
        [
            .. from operation in new[]
            {
                ("Create", "Create"),
                ("TryCreate", "TryCreate"),
                ("Parse", "Parse"),
                ("JSON read", "Json"),
            }
            from type in _types
            select ($"{operation.Item1}, `{TypeName(type)}`", "ComparisonHook", type, operation.Item2),
            .. from type in _types
            select ($"EF Core query, `{TypeName(type)}`", "ComparisonHookEfCore", type, string.Empty),
        ],
    };

    internal static IReadOnlyDictionary<string, string> Build(BenchmarkResults results, RunInfo run)
    {
        var tables = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var key in _ratioTables.Keys)
        {
            tables[key] = Ratio(key, results);
        }

        tables["build-cost"] = BuildCost(results);
        tables["environment"] = Environment(results, run);
        foreach (
            var (name, rows) in results.Classes.Where(pair =>
                pair.Key.StartsWith("Comparison", StringComparison.Ordinal)
            )
        )
        {
            tables["raw-" + Kebab(name.Replace("Benchmarks", string.Empty, StringComparison.Ordinal))] = Raw(rows);
        }

        return tables;
    }

    /// <summary>The table as BenchmarkDotNet printed it; † marks a standard deviation above 10 % of the mean.</summary>
    internal static string Raw(IReadOnlyList<BenchmarkRow> rows) =>
        string.Join(
            '\n',
            _rawHeader.Concat(
                rows.Select(row =>
                    $"| {row.Method}{(row.IsNoisy ? Dagger : string.Empty)} | {row.Ratio} | {row.Mean} | {row.Allocated} |"
                )
            )
        );

    /// <summary>
    /// The ratios to the raw value. A cell carries † when its row is noisy; a group is left out when its raw row is noisy,
    /// because a ratio to a baseline that spread that much says nothing.
    /// </summary>
    internal static string Ratio(string key, BenchmarkResults results)
    {
        if (!_ratioTables.TryGetValue(key, out var specs))
        {
            throw new InvalidDataException($"'{key}' is not a ratio table.");
        }

        var hooks = key == "ratio-hooks";
        var libraries = hooks ? _hookLibraries : _libraries;
        var lines = new List<string>
        {
            hooks
                ? "| Operation, type | NetEvolve.Ids | Vogen |"
                : "| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |",
            hooks ? "|---|---:|---:|" : "|---|---:|---:|---:|---:|",
        };
        foreach (var (label, className, type, suffix) in specs)
        {
            var name = className + "Benchmarks";
            if (!results.Classes.TryGetValue(name, out var rows))
            {
                throw new InvalidDataException($"The results have no rows of '{name}', needed for '{key}'.");
            }

            BenchmarkRow Find(string library) =>
                rows.FirstOrDefault(row => row.Method == type + library + suffix)
                ?? throw new InvalidDataException(
                    $"'{name}' has no row '{type + library + suffix}', needed for '{key}'."
                );

            if (Find("Raw").IsNoisy)
            {
                continue;
            }

            lines.Add(
                Line([
                    label,
                    .. libraries
                        .Select(library => Find(library))
                        .Select(row => row.Ratio + (row.IsNoisy ? Dagger : string.Empty)),
                ])
            );
        }

        return string.Join('\n', lines);
    }

    internal static string BuildCost(BenchmarkResults results)
    {
        const string name = "ComparisonBuildCostBenchmarks";
        if (!results.Classes.TryGetValue(name, out var rows))
        {
            throw new InvalidDataException($"The results have no rows of '{name}', needed for 'build-cost'.");
        }

        BenchmarkRow Find(string method) =>
            rows.FirstOrDefault(row => row.Method == method)
            ?? throw new InvalidDataException($"'{name}' has no row '{method}', needed for 'build-cost'.");

        string[] Cells(string prefix, Func<BenchmarkRow, string> format) =>
            [.. _generators.Select(library => format(Find(prefix + library)))];

        var milliseconds = (BenchmarkRow row) =>
            (row.MeanNanoseconds / 1e6).ToString("F3", CultureInfo.InvariantCulture);
        var megabytes = (BenchmarkRow row) =>
            (row.AllocatedBytes / (1024 * 1024)).ToString("F2", CultureInfo.InvariantCulture);
        (int Files, long Characters) Generated(string configuration) =>
            results.Generated.TryGetValue(configuration, out var value)
                ? value
                : throw new InvalidDataException(
                    $"The log has no 'Configuration {configuration}' line, needed for 'build-cost'."
                );
        var configurations = new[] { "NetEvolve.Ids", "StronglyTypedId", "Vogen" };

        return string.Join(
            '\n',
            [
                "| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |",
                "|---|---:|---:|---:|---:|",
                Line(["Generator run, ms", .. Cells("GeneratorRun", milliseconds), string.Empty]),
                Line(["Generator run, MB allocated", .. Cells("GeneratorRun", megabytes), string.Empty]),
                Line(["Emit, ms", .. Cells("Emit", milliseconds), milliseconds(Find("EmitNone"))]),
                Line(["Emit, MB allocated", .. Cells("Emit", megabytes), megabytes(Find("EmitNone"))]),
                Line([
                    "Generated files",
                    .. configurations.Select(c => Generated(c).Files.ToString(CultureInfo.InvariantCulture)),
                    string.Empty,
                ]),
                Line([
                    "Generated characters",
                    .. configurations.Select(c => Generated(c).Characters.ToString("N0", CultureInfo.InvariantCulture)),
                    string.Empty,
                ]),
            ]
        );
    }

    internal static string Environment(BenchmarkResults results, RunInfo run)
    {
        var host = results.Host;
        var commit = run.Commit[..Math.Min(7, run.Commit.Length)];
        var rows = new List<string>
        {
            "| | |",
            "|---|---|",
            $"| Date | {run.Date} |",
            $"| Benchmark sources | commit `{commit}` |",
            $"| Command | `{run.Command}`, the full default job, in-process |",
            $"| BenchmarkDotNet | {host.BenchmarkDotNetVersion}, `{results.Toolchain}` |",
            $"| Runtime | {host.RuntimeVersion}, {host.Architecture} RyuJIT; SDK {host.DotNetCliVersion} |",
            $"| Machine | {host.ProcessorName}, {host.PhysicalProcessorCount} CPU, {host.LogicalCoreCount} logical and {host.PhysicalCoreCount} physical cores, {host.OsVersion} |",
        };
        if (run.LoadStart is not null && run.LoadEnd is not null)
        {
            rows.Add($"| Load average (1, 5, 15 minutes) | {run.LoadStart} at the start, {run.LoadEnd} at the end |");
        }

        rows.Add(
            $"| Packages | NetEvolve.Ids from commit `{commit}`, {string.Join(", ", run.Packages.Select(package => $"{package.Name} {package.Version}"))} |"
        );
        rows.Add(
            "| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |"
        );
        return string.Join('\n', rows);
    }

    private static string Kebab(string pascal) =>
        string.Concat(
            pascal.Select(
                (c, i) => char.IsUpper(c) ? (i > 0 ? "-" : string.Empty) + char.ToLowerInvariant(c) : c.ToString()
            )
        );

    private static string TypeName(string type) =>
        type == "String" ? "string"
        : type == "Int" ? "int"
        : type;

    // An empty cell is printed as "| |", the form of the page.
    private static string Line(string[] cells) =>
        "|" + string.Concat(cells.Select(cell => cell.Length == 0 ? " |" : $" {cell} |"));
}
