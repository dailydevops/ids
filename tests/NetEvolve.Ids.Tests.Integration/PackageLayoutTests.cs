namespace NetEvolve.Ids.Tests.Integration;

using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Xml.Linq;

public class PackageLayoutTests
{
    private const string PackageId = "NetEvolve.Ids";

    private static string[] _entries = [];
    private static string _nuspec = string.Empty;
    private static Dictionary<string, (string Roslyn, Version? Memory)> _references = [];
    private static string[] _consumerAnalyzers = [];
    private static string[] _olderCompilerConsumerAnalyzers = [];

    [Before(Class)]
    public static async Task PackAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var output = Directory.CreateTempSubdirectory("NetEvolve.Ids.Pack").FullName;
        try
        {
            // Every target framework of this project packs at the same time: the nuspec must not land in the shared obj folder.
            _ = await RunDotnetAsync(
                [
                    "pack",
                    Metadata("GeneratorProject"),
                    "--configuration",
                    Metadata("Configuration"),
                    "--no-build",
                    "--output",
                    output,
                    $"-p:NuspecOutputPath={output}/",
                ],
                cancellationToken
            );

            var packagePath = Directory.GetFiles(output, "*.nupkg").Single();
            var package = await ZipFile.OpenReadAsync(packagePath, cancellationToken);
            await using (package)
            {
                _entries = [.. package.Entries.Select(entry => entry.FullName)];
                var nuspec = package.Entries.Single(entry =>
                    entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)
                );
                using var reader = new StreamReader(await nuspec.OpenAsync(cancellationToken));
                _nuspec = await reader.ReadToEndAsync(cancellationToken);

                var references = new Dictionary<string, (string Roslyn, Version? Memory)>(StringComparer.Ordinal);
                foreach (
                    var assembly in package.Entries.Where(entry =>
                        entry.FullName.EndsWith($"/{PackageId}.dll", StringComparison.Ordinal)
                    )
                )
                {
                    references[assembly.FullName] = await ReadReferencesAsync(assembly, cancellationToken);
                }

                _references = references;
            }

            var packageVersion = Path.GetFileNameWithoutExtension(packagePath)[(PackageId.Length + 1)..];
            _consumerAnalyzers = await BuildConsumerAsync(
                output,
                packageVersion,
                compilerApiVersion: null,
                cancellationToken
            );

            // The SDK picks the highest roslynX.Y folder at or below its CompilerApiVersion. Overriding that property
            // makes the SDK select as if its compiler were Roslyn 5.3, which is what SDK 10.0.100 (Roslyn 5.0) does for 5.0 to 5.5.
            _olderCompilerConsumerAnalyzers = await BuildConsumerAsync(
                output,
                packageVersion,
                compilerApiVersion: "roslyn5.3",
                cancellationToken
            );
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }

    [Test]
    [Arguments("4.4")]
    [Arguments("4.6")]
    [Arguments("4.8")]
    [Arguments("4.11")]
    [Arguments("4.12")]
    [Arguments("5.0")]
    [Arguments("5.6")]
    public async Task Package_ContainsGeneratorAssembly_BuiltAgainstRoslynVersionOfItsFolder(string roslynVersion)
    {
        var found = _references.TryGetValue(
            $"analyzers/dotnet/roslyn{roslynVersion}/cs/{PackageId}.dll",
            out var reference
        );

        _ = await Assert.That(found).IsTrue();
        _ = await Assert.That(reference.Roslyn).IsEqualTo(roslynVersion);
        // The compiler finds the dependency of the generator only next to it.
        _ = await Assert
            .That(_entries)
            .Contains($"analyzers/dotnet/roslyn{roslynVersion}/cs/NetEvolve.CodeBuilder.dll");
    }

    [Test]
    public async Task Package_ContainsOnlyRoslynVersionedGeneratorAssemblies()
    {
        _ = await Assert.That(_references).Count().IsEqualTo(7);
        // Two assemblies per folder, nothing else: no Roslyn and no framework assembly.
        _ = await Assert
            .That(_entries.Where(entry => entry.EndsWith(".dll", StringComparison.Ordinal)))
            .Count()
            .IsEqualTo(14);
    }

    [Test]
    public async Task Consumer_BuiltWithCurrentSdk_LoadsExactlyOneRoslynVersionedGenerator() =>
        await Assert.That(_consumerAnalyzers).Count().IsEqualTo(1);

    [Test]
    public async Task Consumer_BuiltWithCompilerOlderThanRoslyn5_6_LoadsRoslyn5_0Generator() =>
        await Assert.That(_olderCompilerConsumerAnalyzers.Single()).Contains("/analyzers/dotnet/roslyn5.0/cs/");

    [Test]
    public async Task Package_Roslyn4Generators_ReferenceTheSystemMemoryOfTheirCompiler()
    {
        // The compilers of the .NET Framework before Roslyn 5.0 supply System.Memory 4.0.1.2; a generator that references a
        // newer one does not load there.
        foreach (var (path, reference) in _references.Where(entry => entry.Value.Roslyn[0] == '4'))
        {
            _ = await Assert.That(reference.Memory).IsEqualTo(new Version(4, 0, 1, 2)).Because(path);
        }
    }

    [Test]
    public async Task Package_ContainsNoLibFolder() =>
        await Assert.That(_entries.Where(entry => entry.StartsWith("lib/", StringComparison.Ordinal))).IsEmpty();

    [Test]
    public async Task Package_DeclaresNoDependencies() => await Assert.That(_nuspec).DoesNotContain("<dependenc");

    [Test]
    public async Task Package_IsMarkedAsDevelopmentDependency() =>
        await Assert.That(NuspecValue("developmentDependency")).IsEqualTo("true");

    [Test]
    [Arguments("authors")]
    [Arguments("description")]
    [Arguments("projectUrl")]
    [Arguments("releaseNotes")]
    [Arguments("copyright")]
    [Arguments("tags")]
    [Arguments("license")]
    [Arguments("readme")]
    [Arguments("icon")]
    public async Task Package_DeclaresMetadataField(string field) =>
        await Assert.That(NuspecValue(field)).IsNotNullOrWhiteSpace();

    [Test]
    public async Task Package_DeclaresRepositoryUrl() =>
        await Assert
            .That(
                XDocument
                    .Parse(_nuspec)
                    .Descendants()
                    .Single(element => element.Name.LocalName == "repository")
                    .Attribute("url")
                    ?.Value
            )
            .IsEqualTo("https://github.com/dailydevops/ids.git");

    [Test]
    [Arguments("readme")]
    [Arguments("icon")]
    public async Task Package_ContainsFileDeclaredInNuspec(string field) =>
        await Assert.That(_entries).Contains(NuspecValue(field)!);

    private static string? NuspecValue(string name) =>
        XDocument.Parse(_nuspec).Descendants().SingleOrDefault(element => element.Name.LocalName == name)?.Value;

    // Major.Minor of the Microsoft.CodeAnalysis assembly the packed generator was compiled against.
    private static async Task<(string Roslyn, Version? Memory)> ReadReferencesAsync(
        ZipArchiveEntry assembly,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var buffer = new MemoryStream();
        var stream = await assembly.OpenAsync(cancellationToken);
        await using (stream)
        {
            await stream.CopyToAsync(buffer, cancellationToken);
        }

        buffer.Position = 0;
        using var portableExecutable = new PEReader(buffer);
        var metadata = portableExecutable.GetMetadataReader();
        var references = metadata
            .AssemblyReferences.Select(metadata.GetAssemblyReference)
            .ToDictionary(reference => metadata.GetString(reference.Name), reference => reference.Version);
        return (references["Microsoft.CodeAnalysis"].ToString(2), references.GetValueOrDefault("System.Memory"));
    }

    // Builds a synthetic consumer of the packed package with the SDK that runs the tests, warnings as errors,
    // and returns the generator assemblies the SDK handed to the compiler from a Roslyn versioned folder.
    private static async Task<string[]> BuildConsumerAsync(
        string feed,
        string packageVersion,
        string? compilerApiVersion,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Own folder per build: the restore result depends on the compiler version.
        var consumer = Directory
            .CreateDirectory(Path.Combine(feed, $"consumer-{compilerApiVersion ?? "current"}"))
            .FullName;
        await File.WriteAllTextAsync(
            Path.Combine(consumer, "nuget.config"),
            $"""
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="{feed}" />
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
            </configuration>
            """,
            cancellationToken
        );
        await File.WriteAllTextAsync(
            Path.Combine(consumer, "Consumer.csproj"),
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="{PackageId}" Version="{packageVersion}" />
              </ItemGroup>
            </Project>
            """,
            cancellationToken
        );
        await File.WriteAllTextAsync(
            Path.Combine(consumer, "OrderId.cs"),
            "public partial struct OrderId;",
            cancellationToken
        );

        // A private packages folder keeps the freshly packed version out of the global package cache.
        // Without an explicit target, -getItem only evaluates the project instead of building it.
        var result = await RunDotnetAsync(
            [
                "build",
                Path.Combine(consumer, "Consumer.csproj"),
                "--packages",
                Path.Combine(feed, "packages"),
                "-t:Build",
                "-getItem:Analyzer",
                .. compilerApiVersion is null ? [] : new[] { $"-p:CompilerApiVersion={compilerApiVersion}" },
            ],
            cancellationToken
        );

        using var items = JsonDocument.Parse(result);
        return
        [
            .. items
                .RootElement.GetProperty("Items")
                .GetProperty("Analyzer")
                .EnumerateArray()
                .Select(analyzer => analyzer.GetProperty("FullPath").GetString()!.Replace('\\', '/'))
                .Where(path =>
                    path.Contains("/analyzers/dotnet/roslyn", StringComparison.Ordinal)
                    && path.EndsWith($"/cs/{PackageId}.dll", StringComparison.Ordinal)
                ),
        ];
    }

    private static async Task<string> RunDotnetAsync(string[] arguments, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var process = Process.Start(
            new ProcessStartInfo("dotnet", arguments) { RedirectStandardOutput = true, UseShellExecute = false }
        )!;
        var log = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode == 0
            ? log
            : throw new InvalidOperationException(
                $"dotnet {arguments[0]} failed with exit code {process.ExitCode}:{Environment.NewLine}{log}"
            );
    }

    private static string Metadata(string key) =>
        typeof(PackageLayoutTests)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == key)
            .Value!;
}
