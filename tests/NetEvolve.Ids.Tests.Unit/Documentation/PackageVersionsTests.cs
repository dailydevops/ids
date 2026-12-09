namespace NetEvolve.Ids.Tests.Unit.Documentation;

using NetEvolve.Ids.Benchmarks.Docs;

public class PackageVersionsTests
{
    private const string Props = """
        <Project>
          <ItemGroup>
            <PackageVersion Include="Framework.Bound" Version="10.0.1" Condition=" '$(TargetFramework)' == 'net10.0' " />
            <PackageVersion Include="Framework.Bound" Version="11.0.2" Condition=" '$(TargetFramework)' == 'net11.0' " />
            <PackageVersion Include="Plain" Version="3.0.0-beta01" />
          </ItemGroup>
        </Project>
        """;

    [Test]
    public async Task Read_NamedPackages_ReturnsTheVersionsInTheGivenOrder(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var versions = PackageVersions.Read(Props, ["Plain", "Framework.Bound"], "net11.0");

        _ = await Assert.That(versions).IsEquivalentTo([("Plain", "3.0.0-beta01"), ("Framework.Bound", "11.0.2")]);
        _ = await Assert.That(versions[0].Name).IsEqualTo("Plain");
    }

    [Test]
    public async Task Read_UnknownPackage_FailsWithTheName(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var exception = Assert.Throws<InvalidDataException>(() => PackageVersions.Read(Props, ["Missing"], "net11.0"));

        _ = await Assert.That(exception.Message).Contains("Missing");
    }

    [Test]
    public async Task Read_PackageWithoutAVersionForTheFramework_FailsWithTheName(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var exception = Assert.Throws<InvalidDataException>(() =>
            PackageVersions.Read(Props, ["Framework.Bound"], "net12.0")
        );

        _ = await Assert.That(exception.Message).Contains("Framework.Bound").And.Contains("net12.0");
    }
}
