namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Replaces the content between the marker pairs <c>&lt;!-- benchmarks:KEY:start --&gt;</c> and <c>&lt;!-- benchmarks:KEY:end --&gt;</c>.
/// A marker is a line of its own; everything outside the pairs stays byte-identical.
/// </summary>
internal static partial class MarkerDocument
{
    [GeneratedRegex(
        @"^<!-- benchmarks:(?<key>[a-z0-9]+(?:-[a-z0-9]+)*):(?<kind>start|end) -->[ \t]*\r?$",
        RegexOptions.Multiline
    )]
    private static partial Regex Marker();

    internal static string Replace(string document, IReadOnlyDictionary<string, string> tables)
    {
        var pairs = new List<(string Key, Match Start, Match End)>();
        Match? open = null;
        foreach (Match marker in Marker().Matches(document))
        {
            var key = marker.Groups["key"].Value;
            var isStart = marker.Groups["kind"].Value == "start";
            if (isStart)
            {
                if (open is not null)
                {
                    throw Invalid(
                        $"The pair '{open.Groups["key"].Value}' has no end marker before the start marker of '{key}'."
                    );
                }

                if (pairs.Any(pair => pair.Key == key))
                {
                    throw Invalid($"The key '{key}' is used more than once.");
                }

                open = marker;
            }
            else if (open is null || open.Groups["key"].Value != key)
            {
                throw Invalid($"The end marker of '{key}' has no start marker.");
            }
            else
            {
                pairs.Add((key, open, marker));
                open = null;
            }
        }

        if (open is not null)
        {
            throw Invalid($"The start marker of '{open.Groups["key"].Value}' has no end marker.");
        }

        var keys = pairs.ConvertAll(pair => pair.Key);
        foreach (var key in tables.Keys.Where(key => !keys.Contains(key)).Order(StringComparer.Ordinal))
        {
            throw Invalid($"The table '{key}' has no marker pair in the document.");
        }

        foreach (var key in keys.Where(key => !tables.ContainsKey(key)))
        {
            throw Invalid($"The marker pair '{key}' has no data in the results.");
        }

        var result = new StringBuilder();
        var position = 0;
        foreach (var (key, start, end) in pairs)
        {
            var newLine = start.Value[^1] == '\r' ? "\r\n" : "\n";
            _ = result
                .Append(document, position, start.Index + start.Length - position)
                .Append('\n')
                .Append(newLine)
                .Append(tables[key].Replace("\n", newLine, StringComparison.Ordinal))
                .Append(newLine)
                .Append(newLine);
            position = end.Index;
        }

        return result.Append(document, position, document.Length - position).ToString();
    }

    private static InvalidDataException Invalid(string message) => new(message);
}
