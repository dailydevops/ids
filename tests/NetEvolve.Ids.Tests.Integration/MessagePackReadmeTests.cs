namespace NetEvolve.Ids.Tests.Integration;

using System.Text.RegularExpressions;

/// <summary>
/// Builds every MessagePack block of the package README as a project against the real package and the generator, with warnings as
/// errors. The README test of the unit project cannot compile them: the real package does not load into its in-memory compilations
/// without CS1701.
/// </summary>
public partial class MessagePackReadmeTests
{
    [Test]
    [Timeout(600_000)]
    public async Task Readme_MessagePackBlocks_BuildAgainstTheRealPackage(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var readme = Path.Combine(Path.GetDirectoryName(NativeAotTests.Metadata("GeneratorProject"))!, "README.md");
        var blocks = CodeBlock()
            .Matches(await File.ReadAllTextAsync(readme, cancellationToken))
            .Select(match => match.Groups["code"].Value)
            .Where(code => code.Contains("using MessagePack;", StringComparison.Ordinal))
            .ToList();

        // Guard against a vacuous test: the README shows the attribute path and the registration.
        _ = await Assert.That(blocks.Count).IsGreaterThanOrEqualTo(2);
        foreach (var block in blocks)
        {
            // The assembly is named MyShop like the one of the samples, which is the name in Add{Assembly}IdFormatters.
            var root = Directory.CreateTempSubdirectory("NetEvolve.Ids.MessagePackReadme").FullName;
            var consumer = Path.Combine(root, "MyShop");
            _ = Directory.CreateDirectory(consumer);
            try
            {
                await File.WriteAllTextAsync(
                    Path.Combine(consumer, "MyShop.csproj"),
                    $"""
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <OutputType>Exe</OutputType>
                        <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                        <Nullable>enable</Nullable>
                        <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                      </PropertyGroup>
                      <ItemGroup>
                        <PackageReference Include="MessagePack" Version="{NativeAotTests.Metadata(
                        "MessagePackVersion"
                    )}" />
                        <Analyzer Include="{NativeAotTests.Metadata("GeneratorVariantAssembly")}" />
                      </ItemGroup>
                    </Project>
                    """,
                    cancellationToken
                );
                await File.WriteAllTextAsync(Path.Combine(consumer, "Program.cs"), block, cancellationToken);

                var (exitCode, log) = await NativeAotTests.RunAsync(
                    "dotnet",
                    ["build", consumer, "--configuration", NativeAotTests.Metadata("Configuration")],
                    cancellationToken
                );

                _ = await Assert.That(exitCode).IsEqualTo(0).Because(log);
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [GeneratedRegex(@"^```csharp\r?\n(?<code>.*?)^```", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex CodeBlock();
}
