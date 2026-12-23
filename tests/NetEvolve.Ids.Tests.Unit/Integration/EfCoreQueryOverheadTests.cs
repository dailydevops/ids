namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

public class EfCoreQueryOverheadTests
{
    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    [Arguments("int", "50")]
    [Arguments("long", "50")]
    [Arguments("System.Guid", "new System.Guid(50, 0, 0, new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 })")]
    public async Task HoistedIdQuery_SqlEqualsRawSql_ApartFromParameterNames(
        string backing,
        string key,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, key, cancellationToken);

        var sql = (string[])probe.GetMethod("Sql")!.Invoke(null, null)!;

        // [raw, id]
        _ = await Assert.That(NormalizeParameters(sql[1])).IsEqualTo(NormalizeParameters(sql[0]));
    }

    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    [Arguments("int", "50")]
    [Arguments("long", "50")]
    [Arguments("System.Guid", "new System.Guid(50, 0, 0, new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 })")]
    public async Task HoistedIdQuery_Allocation_StaysCloseToTheRawQuery(
        string backing,
        string key,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, key, cancellationToken);

        var bytes = (long[])probe.GetMethod("Allocations")!.Invoke(null, null)!;

        // [raw, id]. Measured about 1.02x. Constructing the ID inside the predicate costs about 1.23x and must fail.
        _ = await Assert.That(bytes[0]).IsGreaterThan(0L);
        _ = await Assert
            .That(bytes[1] * 100)
            .IsLessThanOrEqualTo(bytes[0] * 110)
            .Because($"raw={bytes[0]}, id={bytes[1]}");
    }

    // Parameter names and the table of each entity type may differ, the translated SQL may not.
    private static string NormalizeParameters(string sql) =>
        Regex.Replace(
            Regex.Replace(sql, "@\\w+", "@p", RegexOptions.None, TimeSpan.FromSeconds(1)),
            "FROM \"[^\"]+\"",
            "FROM \"t\"",
            RegexOptions.None,
            TimeSpan.FromSeconds(1)
        );

    private static Type LoadProbe(string backing, string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            $$"""
            using System;
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                public class Entity<T> { public T Id { get; set; } = default!; }
                public class Ctx : DbContext
                {
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        builder.Entity<Entity<OrderId>>().Property(e => e.Id).HasConversion(new OrderId.EfCoreValueConverter());
                        builder.Entity<Entity<OrderId>>().HasKey(e => e.Id);
                        builder.Entity<Entity<{{backing}}>>().HasKey(e => e.Id);
                    }
                }
                public static class Probe
                {
                    private static readonly {{backing}} RawKey = {{key}};
                    private static readonly OrderId IdKey = new({{key}});

                    public static string[] Sql()
                    {
                        using var context = new Ctx();
                        // Locals, so both queries send the key as a parameter and never as a SQL literal.
                        var rawKey = RawKey;
                        var idKey = IdKey;
                        return
                        [
                            context.Set<Entity<{{backing}}>>().AsNoTracking().Where(e => e.Id == rawKey).ToQueryString(),
                            context.Set<Entity<OrderId>>().AsNoTracking().Where(e => e.Id == idKey).ToQueryString(),
                        ];
                    }

                    public static long[] Allocations()
                    {
                        using var context = new Ctx();
                        // An open connection keeps the in-memory database alive.
                        context.Database.OpenConnection();
                        _ = context.Database.EnsureCreated();
                        var rawKey = RawKey;
                        var idKey = IdKey;
                        return
                        [
                            Measure(() => context.Set<Entity<{{backing}}>>().AsNoTracking().SingleOrDefault(e => e.Id == rawKey)),
                            Measure(() => context.Set<Entity<OrderId>>().AsNoTracking().SingleOrDefault(e => e.Id == idKey)),
                        ];
                    }

                    // The test project disables tiered compilation. The warm-up absorbs the query cache and one-time initialization.
                    private static long Measure(Action action)
                    {
                        for (var i = 0; i < 50; i++) { action(); }
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        for (var i = 0; i < 100; i++) { action(); }
                        return GC.GetAllocatedBytesForCurrentThread() - before;
                    }
                }
            }
            """,
            EfCoreReferences(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated).GetType("Shop.Probe", throwOnError: true)!;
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
