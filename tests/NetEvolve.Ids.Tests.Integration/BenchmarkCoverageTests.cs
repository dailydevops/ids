namespace NetEvolve.Ids.Tests.Integration;

using System.Reflection;

public class BenchmarkCoverageTests
{
    [Test]
    [Arguments("Equality")]
    [Arguments("HashCode")]
    [Arguments("DictionaryLookup")]
    [Arguments("Parse")]
    [Arguments("Format")]
    [Arguments("Json")]
    [Arguments("EfCore")]
    public async Task Operation_HasAnIdAndRawBenchmarkPerBackingType(
        string operation,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var type = Assembly.Load("NetEvolve.Ids.Benchmarks").GetType($"NetEvolve.Ids.Benchmarks.{operation}Benchmarks");

        _ = await Assert.That(type).IsNotNull();
        foreach (var backing in new[] { "Int", "Long", "Guid", "String", "Ulid" })
        {
            var raw = type!
                .GetMethod($"{backing}Raw")
                ?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>();
            var id = type.GetMethod($"{backing}Id")
                ?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>();

            _ = await Assert.That(raw).IsNotNull();
            _ = await Assert.That(id).IsNotNull();
            // The raw type is the baseline, so the report shows the ID as a ratio to it.
            _ = await Assert.That(raw!.Baseline).IsTrue();
        }
    }
}
