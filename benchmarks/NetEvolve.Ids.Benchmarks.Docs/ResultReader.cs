namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// Reads what BenchmarkDotNet writes by default (<c>*-report.csv</c>, the values as printed) and with <c>--exporters json</c>
/// (<c>*-report-full*.json</c>, the host), plus the console output of the build cost benchmark for the generated counts.
/// </summary>
internal static partial class ResultReader
{
    private static readonly string[] _requiredColumns = ["Method", "Mean", "StdDev", "Allocated"];

    [GeneratedRegex(
        @"Configuration (?<name>.+?): .*GeneratedTrees=(?<files>\d+) GeneratedSourceChars=(?<characters>\d+)"
    )]
    private static partial Regex GeneratedLine();

    internal static BenchmarkResults Read(string directory, string? logFile)
    {
        var csvFiles = Directory.GetFiles(directory, "*-report.csv", SearchOption.AllDirectories);
        if (csvFiles.Length == 0)
        {
            throw new InvalidDataException($"No '*-report.csv' file in '{directory}'.");
        }

        var jsonFile = Directory
            .GetFiles(directory, "*-report-full*.json", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .FirstOrDefault()
            ?? throw new InvalidDataException(
                $"No '*-report-full*.json' file in '{directory}', run with '--exporters json'."
            );

        var classes = new Dictionary<string, IReadOnlyList<BenchmarkRow>>(StringComparer.Ordinal);
        var toolchain = string.Empty;
        foreach (var file in csvFiles.Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(file)[..^"-report.csv".Length];
            name = Path.GetExtension(name)[1..];
            var lines = File.ReadAllLines(file, Encoding.UTF8)
                .Where(line => line.Length > 0)
                .Select(SplitCsv)
                .ToArray();
            var header = lines[0]
                .Select((column, index) => (column, index))
                .ToDictionary(pair => pair.column, pair => pair.index, StringComparer.Ordinal);
            foreach (var required in _requiredColumns.Where(column => !header.ContainsKey(column)))
            {
                throw new InvalidDataException($"'{file}' has no column '{required}'.");
            }

            string Cell(string[] line, string column) =>
                header.TryGetValue(column, out var index) && index < line.Length ? line[index] : string.Empty;

            classes[name] =
            [
                .. lines
                    .Skip(1)
                    .Select(line => new BenchmarkRow(
                        Cell(line, "Method"),
                        Cell(line, "Mean"),
                        Cell(line, "StdDev"),
                        Cell(line, "Ratio"),
                        Cell(line, "Allocated")
                    )),
            ];
            if (toolchain.Length == 0 && lines.Length > 1)
            {
                toolchain = Cell(lines[1], "Toolchain");
            }
        }

        return new BenchmarkResults(classes, ReadHost(jsonFile), toolchain, ReadGenerated(logFile));
    }

    private static HostInfo ReadHost(string jsonFile)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(jsonFile));
        var host = Property(json.RootElement, "HostEnvironmentInfo", jsonFile);
        string Text(string name) => Property(host, name, jsonFile).GetString() ?? string.Empty;
        int Number(string name) => Property(host, name, jsonFile).GetInt32();
        return new HostInfo(
            Text("BenchmarkDotNetVersion"),
            Text("OsVersion"),
            Text("ProcessorName"),
            Number("PhysicalProcessorCount"),
            Number("PhysicalCoreCount"),
            Number("LogicalCoreCount"),
            Text("RuntimeVersion"),
            Text("Architecture"),
            Text("DotNetCliVersion")
        );
    }

    private static JsonElement Property(JsonElement element, string name, string file) =>
        element.TryGetProperty(name, out var value)
            ? value
            : throw new InvalidDataException($"'{file}' has no '{name}'.");

    private static Dictionary<string, (int Files, long Characters)> ReadGenerated(string? logFile)
    {
        var generated = new Dictionary<string, (int, long)>(StringComparer.Ordinal);
        if (logFile is null)
        {
            return generated;
        }

        foreach (Match match in GeneratedLine().Matches(File.ReadAllText(logFile)))
        {
            generated[match.Groups["name"].Value] = (
                int.Parse(match.Groups["files"].Value, CultureInfo.InvariantCulture),
                long.Parse(match.Groups["characters"].Value, CultureInfo.InvariantCulture)
            );
        }

        return generated;
    }

    // A CSV line with optional double quotes around a field; BenchmarkDotNet quotes values that contain a comma.
    private static string[] SplitCsv(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        foreach (var character in line.TrimEnd('\r'))
        {
            if (character == '"')
            {
                quoted = !quoted;
            }
            else if (character == ',' && !quoted)
            {
                fields.Add(field.ToString());
                _ = field.Clear();
            }
            else
            {
                _ = field.Append(character);
            }
        }

        fields.Add(field.ToString());
        return [.. fields];
    }
}
