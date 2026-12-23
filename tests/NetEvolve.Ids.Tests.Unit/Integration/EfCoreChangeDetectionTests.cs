namespace NetEvolve.Ids.Tests.Unit.Integration;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

public class EfCoreChangeDetectionTests
{
    // EF Core reads every property of a value type as a boxed object during DetectChanges, with or without a converter.
    // An ID is a struct, so it costs what a raw int costs, 48 bytes per entity more than a string property. That is accepted.
    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    [Arguments(1)]
    [Arguments(3)]
    public async Task DetectChanges_Id_AllocatesAsMuchAsTheRawValueType(int index, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // [raw string, string id, raw int, int id]. Both IDs are compared with the raw int, which EF Core boxes as well.
        var bytes = LoadProbe(cancellationToken);

        _ = await Assert.That(bytes[2]).IsGreaterThan(bytes[0]).Because(string.Join(", ", bytes));
        // Within 1 %: the measurement carries a few bytes of noise.
        _ = await Assert
            .That(Math.Abs(bytes[index] - bytes[2]) * 100)
            .IsLessThanOrEqualTo(bytes[2])
            .Because(string.Join(", ", bytes));
    }

    private static long[] LoadProbe(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            """
            using System;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<string>] public partial struct NameId;
                [Id<int>] public partial struct CountId;
                public class Named<T> { public int Id { get; set; } public T Value { get; set; } = default!; }
                public class Ctx<T> : DbContext
                {
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        _ = builder.Entity<Named<T>>();
                        if (typeof(T) == typeof(NameId)) { builder.Entity<Named<T>>().Property(e => e.Value).HasConversion(new NameId.EfCoreValueConverter()); }
                        if (typeof(T) == typeof(CountId)) { builder.Entity<Named<T>>().Property(e => e.Value).HasConversion(new CountId.EfCoreValueConverter()); }
                    }
                }
                public static class Probe
                {
                    public static long[] Allocations() =>
                    [
                        Measure<string>(i => "name" + i),
                        Measure<NameId>(i => new NameId("name" + i)),
                        Measure<int>(i => i),
                        Measure<CountId>(i => new CountId(i)),
                    ];

                    private static long Measure<T>(Func<int, T> value)
                    {
                        using var context = new Ctx<T>();
                        // An open connection keeps the in-memory database alive.
                        context.Database.OpenConnection();
                        _ = context.Database.EnsureCreated();
                        for (var i = 1; i <= 1000; i++) { context.Add(new Named<T> { Id = i, Value = value(i) }); }
                        context.SaveChanges();
                        var tracker = context.ChangeTracker;
                        // The test project disables tiered compilation. The warm-up absorbs one-time initialization.
                        for (var i = 0; i < 10; i++) { tracker.DetectChanges(); }
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        for (var i = 0; i < 20; i++) { tracker.DetectChanges(); }
                        return (GC.GetAllocatedBytesForCurrentThread() - before) / 20;
                    }
                }
            }
            """,
            EfCoreReferences(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var probe = GeneratorHarness.Load(updated).GetType("Shop.Probe", throwOnError: true)!;
        return (long[])probe.GetMethod("Allocations")!.Invoke(null, null)!;
    }

    private static IEnumerable<MetadataReference> EfCoreReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
            {
                var name = Path.GetFileName(path);
                return name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)
                    || name
                        is "System.Linq.Expressions.dll"
                            or "System.Linq.dll"
                            or "System.Linq.Queryable.dll"
                            or "System.Collections.dll"
                            or "System.ComponentModel.dll"
                            or "System.ComponentModel.Primitives.dll"
                            or "System.ComponentModel.TypeConverter.dll"
                            or "System.ObjectModel.dll"
                            or "System.Data.Common.dll"
                            or "System.Console.dll"
                            or "System.Threading.Tasks.dll";
            })
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
