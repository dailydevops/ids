namespace NetEvolve.Ids.Benchmarks.Docs;

using System.Xml.Linq;

/// <summary>Reads the versions of the compared packages from <c>Directory.Packages.props</c>.</summary>
internal static class PackageVersions
{
    /// <summary>A <c>PackageVersion</c> without condition applies to every framework; one with a condition must name the framework.</summary>
    internal static IReadOnlyList<(string Name, string Version)> Read(
        string propsXml,
        IReadOnlyList<string> names,
        string framework
    )
    {
        var entries = XDocument.Parse(propsXml).Descendants("PackageVersion").ToArray();
        return
        [
            .. names.Select(name =>
            {
                var candidates = entries.Where(entry => (string?)entry.Attribute("Include") == name).ToArray();
                var version = candidates
                    .Where(entry =>
                        ((string?)entry.Attribute("Condition")) is null
                        || ((string?)entry.Attribute("Condition"))!.Contains($"'{framework}'", StringComparison.Ordinal)
                    )
                    .Select(entry => (string?)entry.Attribute("Version"))
                    .FirstOrDefault();
                return (
                    name,
                    version
                        ?? throw new InvalidDataException(
                            candidates.Length == 0
                                ? $"Directory.Packages.props has no version of '{name}'."
                                : $"Directory.Packages.props has no version of '{name}' for {framework}."
                        )
                );
            }),
        ];
    }
}
