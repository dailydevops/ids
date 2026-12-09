namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Text.Json;

internal static class Cli
{
    private const string Usage =
        "Usage: --results <directory> [--log <file>] --document <file> --packages <Directory.Packages.props> --date <yyyy-MM-dd> --commit <sha> --command <text> [--load-start <text> --load-end <text>]";

    // The packages of the comparison and the framework the benchmarks run on (-f of the benchmark command).
    private const string Framework = "net11.0";
    private static readonly string[] _packages =
    [
        "StronglyTypedId",
        "StronglyTypedId.Templates",
        "Vogen",
        "Microsoft.EntityFrameworkCore.Sqlite",
    ];

    private static readonly string[] _required =
    [
        "--results",
        "--document",
        "--packages",
        "--date",
        "--commit",
        "--command",
    ];

    internal static int Run(string[] args, TextWriter error)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i + 1 < args.Length; i += 2)
        {
            options[args[i]] = args[i + 1];
        }

        var missing = _required.FirstOrDefault(name => !options.ContainsKey(name));
        if (missing is not null)
        {
            error.WriteLine($"Missing {missing}. {Usage}");
            return 1;
        }

        try
        {
            var results = ResultReader.Read(options["--results"], options.GetValueOrDefault("--log"));
            var run = new RunInfo(
                options["--date"],
                options["--commit"],
                options["--command"],
                PackageVersions.Read(File.ReadAllText(options["--packages"]), _packages, Framework),
                options.GetValueOrDefault("--load-start"),
                options.GetValueOrDefault("--load-end")
            );
            var path = options["--document"];
            var document = File.ReadAllText(path);
            var updated = MarkerDocument.Replace(document, ComparisonTables.Build(results, run));
            if (!string.Equals(updated, document, StringComparison.Ordinal))
            {
                File.WriteAllText(path, updated);
            }

            return 0;
        }
        catch (Exception exception)
            when (exception is InvalidDataException or IOException or JsonException or System.Xml.XmlException)
        {
            error.WriteLine(exception.Message);
            return 1;
        }
    }
}
