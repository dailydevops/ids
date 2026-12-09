namespace NetEvolve.Ids.Tests.Unit.Documentation;

using NetEvolve.Ids.Benchmarks.Docs;

public class BenchmarkRowTests
{
    [Test]
    [Arguments("100.00 ns", "10.001 ns", true)]
    [Arguments("100.00 ns", "10.000 ns", false)]
    [Arguments("100.00 ns", "9.999 ns", false)]
    [Arguments("1.000 us", "0.101 us", true)]
    [Arguments("1.000 us", "99 ns", false)]
    [Arguments("2.000 ms", "250.0 us", true)]
    [Arguments("1,358.27 ns", "74.451 ns", false)]
    [Arguments("81.35 ns", "17.897 ns", true)]
    public async Task IsNoisy_StandardDeviationAboveTenPercentOfTheMean(
        string mean,
        string standardDeviation,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var row = new BenchmarkRow("M", mean, standardDeviation, "1.00", "0 B");

        _ = await Assert.That(row.IsNoisy).IsEqualTo(expected);
    }

    [Test]
    [Arguments("3.218 ns", 3.218)]
    [Arguments("48.11 us", 48_110.0)]
    [Arguments("375.131 ms", 375_131_000.0)]
    [Arguments("1.5 s", 1_500_000_000.0)]
    [Arguments("1,234.5 ns", 1234.5)]
    public async Task MeanNanoseconds_ConvertsTheUnit(string mean, double expected, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var row = new BenchmarkRow("M", mean, "0 ns", "1.00", "0 B");

        _ = await Assert.That(row.MeanNanoseconds).IsEqualTo(expected).Within(1e-6);
    }

    [Test]
    [Arguments("0 B", 0.0)]
    [Arguments("80 B", 80.0)]
    [Arguments("8.03 KB", 8.03 * 1024)]
    [Arguments("1.5 MB", 1.5 * 1024 * 1024)]
    [Arguments("40,500.31 KB", 40_500.31 * 1024)]
    public async Task AllocatedBytes_ConvertsTheUnit(
        string allocated,
        double expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var row = new BenchmarkRow("M", "1 ns", "0 ns", "1.00", allocated);

        _ = await Assert.That(row.AllocatedBytes).IsEqualTo(expected).Within(1e-6);
    }

    [Test]
    public async Task MeanNanoseconds_UnknownUnit_Fails(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var row = new BenchmarkRow("M", "1 parsec", "0 ns", "1.00", "0 B");

        var exception = Assert.Throws<InvalidDataException>(() => _ = row.MeanNanoseconds);

        _ = await Assert.That(exception.Message).Contains("parsec");
    }
}
