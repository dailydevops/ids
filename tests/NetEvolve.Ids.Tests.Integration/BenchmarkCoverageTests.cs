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

    [Test]
    [Arguments("Equality")]
    [Arguments("HashCode")]
    [Arguments("DictionaryLookup")]
    public async Task Operation_RepeatsOverAnArray_SoTheJitCannotFoldIt(
        string operation,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var type = Assembly.Load("NetEvolve.Ids.Benchmarks").GetType($"NetEvolve.Ids.Benchmarks.{operation}Benchmarks");

        _ = await Assert.That(type).IsNotNull();
        foreach (
            var method in type!
                .GetMethods()
                .Where(m => m.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>() is not null)
        )
        {
            var attribute = method.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>()!;
            _ = await Assert.That(attribute.OperationsPerInvoke).IsGreaterThan(1);
        }
    }

    [Test]
    [Arguments("Int", "Chars")]
    [Arguments("Int", "Bytes")]
    [Arguments("Long", "Chars")]
    [Arguments("Long", "Bytes")]
    [Arguments("Guid", "Chars")]
    [Arguments("Guid", "Bytes")]
    [Arguments("Ulid", "Chars")]
    [Arguments("Ulid", "Bytes")]
    public async Task SpanFormat_HasAnArrayBasedIdAndRawBenchmarkPerBackingTypeAndSpanType(
        string backing,
        string span,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var type = Assembly.Load("NetEvolve.Ids.Benchmarks").GetType("NetEvolve.Ids.Benchmarks.SpanFormatBenchmarks");

        _ = await Assert.That(type).IsNotNull();
        var raw = type!
            .GetMethod($"{backing}Raw{span}")
            ?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>();
        var id = type.GetMethod($"{backing}Id{span}")
            ?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>();

        _ = await Assert.That(raw).IsNotNull();
        _ = await Assert.That(id).IsNotNull();
        _ = await Assert.That(raw!.Baseline).IsTrue();
        _ = await Assert.That(raw.OperationsPerInvoke).IsGreaterThan(1);
        _ = await Assert.That(id!.OperationsPerInvoke).IsGreaterThan(1);
    }

    [Test]
    [Arguments("Int")]
    [Arguments("Long")]
    [Arguments("Guid")]
    [Arguments("String")]
    [Arguments("Ulid")]
    public async Task Json_ReportsWriteSeparatelyFromRead(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var type = Assembly.Load("NetEvolve.Ids.Benchmarks").GetType("NetEvolve.Ids.Benchmarks.JsonBenchmarks");

        _ = await Assert.That(type).IsNotNull();
        var raw = type!
            .GetMethod($"{backing}RawWrite")
            ?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>();
        var id = type.GetMethod($"{backing}IdWrite")
            ?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>();

        _ = await Assert.That(raw).IsNotNull();
        _ = await Assert.That(id).IsNotNull();
        _ = await Assert.That(raw!.Baseline).IsTrue();
    }

    [Test]
    [Arguments("Int")]
    [Arguments("Guid")]
    public async Task Serilog_HasARawBaselineNextToTheIdRow(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var type = Assembly.Load("NetEvolve.Ids.Benchmarks").GetType("NetEvolve.Ids.Benchmarks.SerilogBenchmarks");

        _ = await Assert.That(type).IsNotNull();
        var raw = type!.GetMethod($"{backing}Raw");
        var id = type.GetMethod($"{backing}Id");

        _ = await Assert.That(raw?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>()).IsNotNull();
        _ = await Assert.That(id?.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>()).IsNotNull();
        _ = await Assert
            .That(raw!.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>()!.Baseline)
            .IsTrue();
        // The baseline applies per category, so the ID row is reported as a ratio to the raw row of its own type.
        _ = await Assert
            .That(id!.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkCategoryAttribute>()?.Categories)
            .IsEquivalentTo(
                raw.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkCategoryAttribute>()!.Categories
            );
        // Without grouping by category, or with one category for both, BenchmarkDotNet rejects two baselines in one group.
        var info = BenchmarkDotNet.Running.BenchmarkConverter.TypeToBenchmarks(type);
        _ = await Assert
            .That(
                BenchmarkDotNet.Validators.BaselineValidator.FailOnError.Validate(
                    new BenchmarkDotNet.Validators.ValidationParameters(info.BenchmarksCases, info.Config)
                )
            )
            .IsEmpty();
    }

    [Test]
    public async Task EfCoreStartup_BuildsAModelWithAtLeast200IdProperties(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Assembly.Load("NetEvolve.Ids.Benchmarks");
        var type = assembly.GetType("NetEvolve.Ids.Benchmarks.EfCoreStartupBenchmarks");
        var context = assembly.GetType("NetEvolve.Ids.Benchmarks.StartupContext");

        _ = await Assert.That(type).IsNotNull();
        _ = await Assert.That(context).IsNotNull();
        var benchmark = type!
            .GetMethods()
            .Where(m => m.GetCustomAttribute<BenchmarkDotNet.Attributes.BenchmarkAttribute>() is not null);
        var entityTypes = (int)
            context!.GetField("EntityTypes", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
        var properties = (int)
            context
                .GetField("PropertiesPerEntityType", BindingFlags.NonPublic | BindingFlags.Static)!
                .GetRawConstantValue()!;

        _ = await Assert.That(benchmark).HasSingleItem();
        _ = await Assert.That(entityTypes * properties).IsGreaterThanOrEqualTo(200);
        // One row is found per entity type, so the benchmark measures a working insert and query.
        _ = await Assert
            .That(new NetEvolve.Ids.Benchmarks.EfCoreStartupBenchmarks().ModelInsertAndQuery())
            .IsEqualTo(entityTypes);
    }
}
