namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Compiles the generated core code against the .NET 8 reference assemblies with only the .NET 8 symbols defined,
/// so an API newer than .NET 8 (such as <c>Guid.CreateVersion7</c>) that is not guarded is reported. The code is not run on .NET 8.
/// </summary>
public class Net8CompileTests
{
    // The symbols a project targeting net8.0 defines.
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

    // One ID per backing type family: integer, string, Guid and Ulid.
    [Test]
    [Arguments("int")]
    [Arguments("string")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task Generated_AgainstNet8ReferenceAssemblies_Compiles(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new CSharpParseOptions(LanguageVersion.CSharp12, preprocessorSymbols: _net8Symbols);
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [
                CSharpSyntaxTree.ParseText(
                    $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct OrderId {{ }}",
                    options,
                    cancellationToken: cancellationToken
                ),
            ],
            Net8References(),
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

    private static IEnumerable<MetadataReference> Net8References()
    {
        var metadata = typeof(Net8CompileTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().ToArray();
        var directory = metadata.Single(a => a.Key == "Net8ReferenceDirectory").Value!;
        // The net8.0 asset of the package version the project references.
        var ulid = metadata.Single(a => a.Key == "Net8UlidAssembly").Value!;

        return Directory.EnumerateFiles(directory, "*.dll").Append(ulid).Select(GeneratorHarness.CreateFileReference);
    }
}
