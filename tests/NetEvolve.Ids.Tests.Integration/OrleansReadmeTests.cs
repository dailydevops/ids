namespace NetEvolve.Ids.Tests.Integration;

using System.Text.RegularExpressions;

/// <summary>
/// Builds every Orleans block of the package README as a project against the real packages and the generator, with warnings as
/// errors. The README test of the unit project skips them: Orleans is not referenced there.
/// </summary>
public partial class OrleansReadmeTests
{
    [Test]
    [Timeout(600_000)]
    public async Task Readme_OrleansBlocks_BuildAgainstTheRealPackages(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var readme = Path.Combine(Path.GetDirectoryName(NativeAotTests.Metadata("GeneratorProject"))!, "README.md");
        var blocks = CodeBlock()
            .Matches(await File.ReadAllTextAsync(readme, cancellationToken))
            .Select(match => match.Groups["code"].Value)
            .Where(code => code.Contains("using Orleans", StringComparison.Ordinal))
            .ToList();

        // Guard against a vacuous test: the README shows the types and the plain serializer.
        _ = await Assert.That(blocks.Count).IsGreaterThanOrEqualTo(2);
        foreach (var block in blocks)
        {
            // The assembly is named MyShop like the one of the samples.
            var root = Directory.CreateTempSubdirectory("NetEvolve.Ids.OrleansReadme").FullName;
            var consumer = Path.Combine(root, "MyShop");
            _ = Directory.CreateDirectory(consumer);
            try
            {
                await File.WriteAllTextAsync(
                    Path.Combine(consumer, "MyShop.csproj"),
                    $"""
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <OutputType>Library</OutputType>
                        <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                        <Nullable>enable</Nullable>
                        <ImplicitUsings>enable</ImplicitUsings>
                        <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                      </PropertyGroup>
                      <ItemGroup>
                        <PackageReference Include="Microsoft.Orleans.Server" Version="{NativeAotTests.Metadata(
                        "OrleansVersion"
                    )}" />
                        <Analyzer Include="{NativeAotTests.Metadata("GeneratorVariantAssemblies")}" />
                      </ItemGroup>
                    </Project>
                    """,
                    cancellationToken
                );
                await File.WriteAllTextAsync(Path.Combine(consumer, "Block.cs"), block, cancellationToken);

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
