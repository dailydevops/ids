namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Text.Json;

internal static class Cli
{
    private const string Usage =
        "Usage: --results <directory> [--log <file>] --document <file> --date <yyyy-MM-dd> --commit <sha> --command <text>";

    private static readonly string[] _required = ["--results", "--document", "--date", "--commit", "--command"];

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
            var run = new RunInfo(options["--date"], options["--commit"], options["--command"]);
            var path = options["--document"];
            var document = File.ReadAllText(path);
            var updated = MarkerDocument.Replace(document, ComparisonTables.Build(results, run));
            if (!string.Equals(updated, document, StringComparison.Ordinal))
            {
                File.WriteAllText(path, updated);
            }

            return 0;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or JsonException)
        {
            error.WriteLine(exception.Message);
            return 1;
        }
    }
}
