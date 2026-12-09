namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Compiles the generated core code against the .NET 8 and .NET 9 reference assemblies with only the symbols of that framework defined,
/// so an API newer than the framework (such as <c>Guid.CreateVersion7</c> or the UTF-8 overloads of <see cref="Guid"/>) that is not guarded is reported.
/// The code is not run on these frameworks.
/// </summary>
public class ReferenceAssemblyCompileTests
{
    // The symbols a project targeting net8.0 defines; net9.0 adds two.
    private static readonly string[] _net8Symbols =
    [
        "NET",
        "NET5_0_OR_GREATER",
        "NET6_0_OR_GREATER",
        "NET7_0_OR_GREATER",
        "NET8_0",
        "NET8_0_OR_GREATER",
        "NETCOREAPP",
        "NETCOREAPP1_0_OR_GREATER",
        "NETCOREAPP1_1_OR_GREATER",
        "NETCOREAPP2_0_OR_GREATER",
        "NETCOREAPP2_1_OR_GREATER",
        "NETCOREAPP2_2_OR_GREATER",
        "NETCOREAPP3_0_OR_GREATER",
        "NETCOREAPP3_1_OR_GREATER",
    ];

    // One ID per backing type family: integer, string, Guid and Ulid, against each framework.
    [Test]
    [Arguments("Net8", "int")]
    [Arguments("Net8", "string")]
    [Arguments("Net8", "System.Guid")]
    [Arguments("Net8", "ByteAether.Ulid.Ulid")]
    [Arguments("Net9", "int")]
    [Arguments("Net9", "string")]
    [Arguments("Net9", "System.Guid")]
    [Arguments("Net9", "ByteAether.Ulid.Ulid")]
    public async Task Generated_AgainstOlderReferenceAssemblies_Compiles(
        string framework,
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(
            LanguageVersion.CSharp12,
            preprocessorSymbols: framework == "Net9" ? [.. _net8Symbols, "NET9_0", "NET9_0_OR_GREATER"] : _net8Symbols
        );
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [
                CSharpSyntaxTree.ParseText(
                    $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct OrderId {{ }}",
                    options,
                    cancellationToken: cancellationToken
                ),
            ],
            References(framework),
            GeneratorHarness.CreateOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, options);

        var errors = updated
            .GetDiagnostics(cancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToArray();

        _ = await Assert.That(errors).IsEmpty();
    }

    private static IEnumerable<MetadataReference> References(string framework)
    {
        var metadata = typeof(ReferenceAssemblyCompileTests)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .ToArray();
        var directory = metadata.Single(a => a.Key == framework + "ReferenceDirectory").Value!;
        // The asset of the package version the project references.
        var ulid = metadata.Single(a => a.Key == framework + "UlidAssembly").Value!;

        return Directory.EnumerateFiles(directory, "*.dll").Append(ulid).Select(GeneratorHarness.CreateFileReference);
    }
}
