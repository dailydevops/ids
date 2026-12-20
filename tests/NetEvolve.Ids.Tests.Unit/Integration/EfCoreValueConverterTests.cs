namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class EfCoreValueConverterTests
{
    // The file of the ID, and a declaration that only the section of the integration in that file contains.
    private const string HintSuffix = ".Id.g.cs";
    private const string Section = "class EfCoreValueConverter";

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<int>] public partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<System.Guid>] internal partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<long>] internal partial struct OrderId; } }",
            cancellationToken
        );

    [Test]
    public async Task Converter_EfCoreNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withEfCore: false, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Converter_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withEfCore: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Converter_InvalidDeclaration_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withEfCore: true, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    public async Task Converter_UserDeclaredNestedType_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] public partial struct OrderId { public sealed class EfCoreValueConverter { } }",
            withEfCore: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    [Arguments("int", "INTEGER", typeof(int))]
    [Arguments("long", "INTEGER", typeof(long))]
    [Arguments("System.Guid", "TEXT", typeof(Guid))]
    public async Task Model_WithConverter_MapsColumnToRawType(
        string backing,
        string expectedColumnType,
        Type expectedProviderType,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                public class Order { public OrderId Id { get; set; } public OrderId? Parent { get; set; } }
                public class Ctx : DbContext
                {
                    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
                        options.UseSqlite("Data Source=:memory:");
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        builder.Entity<Order>().Property(o => o.Id).HasConversion(new OrderId.EfCoreValueConverter());
                        builder.Entity<Order>().Property(o => o.Parent).HasConversion(new OrderId.EfCoreValueConverter());
                    }
                }
            }
            """,
            cancellationToken
        );
        var order = assembly.GetType("Shop.Order", throwOnError: true)!;
        using var context = (DbContext)Activator.CreateInstance(assembly.GetType("Shop.Ctx", throwOnError: true)!)!;

        var property = context.Model.FindEntityType(order)!.FindProperty("Id")!;

        _ = await Assert.That(property.GetValueConverter()!.ProviderClrType).IsEqualTo(expectedProviderType);
        _ = await Assert.That(property.GetColumnType()).IsEqualTo(expectedColumnType);
    }

    [Test]
    public async Task Converter_InQueries_TranslatesLikeTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                public class Order { public OrderId Id { get; set; } }
                public class Ctx : DbContext
                {
                    public DbSet<Order> Orders => Set<Order>();
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void OnModelCreating(ModelBuilder builder) =>
                        builder.Entity<Order>().Property(o => o.Id).ValueGeneratedNever()
                            .HasConversion(new OrderId.EfCoreValueConverter());
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        using var context = new Ctx();
                        context.Database.OpenConnection();
                        context.Database.EnsureCreated();
                        context.Orders.AddRange(new Order { Id = (OrderId)3 }, new Order { Id = (OrderId)1 }, new Order { Id = (OrderId)2 });
                        context.SaveChanges();
                        var one = (OrderId)1;
                        var ids = new[] { (OrderId)1, (OrderId)3 };
                        var equal = context.Orders.Where(o => o.Id == one).Count();
                        var contains = context.Orders.Where(o => ids.Contains(o.Id)).Count();
                        var ordered = string.Join(",", context.Orders.OrderBy(o => o.Id).AsEnumerable().Select(o => (int)o.Id));
                        return $"{equal}|{contains}|{ordered}";
                    }
                }
            }
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("1|2|1,2,3");
    }

    [Test]
    [Arguments("int", ".ValueGeneratedOnAdd()")]
    [Arguments("long", ".ValueGeneratedOnAdd()")]
    [Arguments("short", ".ValueGeneratedOnAdd()")]
    public async Task Converter_GeneratedKeys_AreAssignedAndResolveForeignKeys(
        string backing,
        string onAdd,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using System.Linq;
            using System.Collections.Generic;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                [Id<{{backing}}>] public partial struct LineId;
                public class Order { public OrderId Id { get; set; } public List<Line> Lines { get; set; } = new(); }
                public class Line { public LineId Id { get; set; } public OrderId OrderId { get; set; } public Order? Order { get; set; } }
                public class Ctx : DbContext
                {
                    public DbSet<Order> Orders => Set<Order>();
                    public DbSet<Line> Lines => Set<Line>();
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        builder.Entity<Order>().Property(o => o.Id){{onAdd}}.HasConversion(new OrderId.EfCoreValueConverter());
                        builder.Entity<Line>().Property(l => l.Id){{onAdd}}.HasConversion(new LineId.EfCoreValueConverter());
                        builder.Entity<Line>().Property(l => l.OrderId).HasConversion(new OrderId.EfCoreValueConverter());
                        builder.Entity<Line>().HasOne(l => l.Order).WithMany(o => o.Lines).HasForeignKey(l => l.OrderId);
                    }
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        using var context = new Ctx();
                        context.Database.OpenConnection();
                        context.Database.EnsureCreated();
                        var first = new Order();
                        first.Lines.Add(new Line());
                        first.Lines.Add(new Line());
                        var second = new Order();
                        second.Lines.Add(new Line());
                        context.Orders.AddRange(first, second);
                        context.SaveChanges();
                        var stored = context.Lines.AsNoTracking().AsEnumerable()
                            .Select(l => $"{l.Id}>{l.OrderId}").OrderBy(x => x, System.StringComparer.Ordinal);
                        return $"{first.Id}|{second.Id}|{string.Join(",", first.Lines.Select(l => $"{l.Id}>{l.OrderId}"))}|{string.Join(",", stored)}";
                    }
                }
            }
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("1|2|1>1,2>1|1>1,2>1,3>2");
    }

    [Test]
    public async Task Converter_Ulid_MapsToSixteenByteBlob(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            UlidContext + "namespace Shop { public static class Probe { public static string Run() => \"\"; } }",
            cancellationToken
        );
        using var context = (DbContext)Activator.CreateInstance(assembly.GetType("Shop.Ctx", throwOnError: true)!)!;

        var property = context
            .Model.FindEntityType(assembly.GetType("Shop.Order", throwOnError: true)!)!
            .FindProperty("Id")!;

        _ = await Assert.That(property.GetValueConverter()!.ProviderClrType).IsEqualTo(typeof(byte[]));
        _ = await Assert.That(property.GetColumnType()).IsEqualTo("BLOB");
    }

    [Test]
    public async Task Converter_Ulid_RoundTripsAndStoresSixteenBytes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            UlidContext
                + """
                namespace Shop
                {
                    public static class Probe
                    {
                        public static string Run()
                        {
                            using var context = new Ctx();
                            context.Database.OpenConnection();
                            context.Database.EnsureCreated();
                            var id = OrderId.New();
                            context.Orders.Add(new Order { Id = id });
                            context.SaveChanges();
                            var loaded = context.Orders.AsNoTracking().Single(o => o.Id == id).Id;
                            using var command = context.Database.GetDbConnection().CreateCommand();
                            command.CommandText = "SELECT length(Id) FROM Orders";
                            return $"{loaded == id}|{command.ExecuteScalar()}";
                        }
                    }
                }
                """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("True|16");
    }

    [Test]
    public async Task Converter_Ulid_OrderByFollowsTheTimestamp(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // 255 and 256 differ in two timestamp bytes: a little-endian layout would sort them the wrong way round.
        var assembly = Load(
            UlidContext
                + """
                namespace Shop
                {
                    public static class Probe
                    {
                        public static string Run()
                        {
                            using var context = new Ctx();
                            context.Database.OpenConnection();
                            context.Database.EnsureCreated();
                            var times = new long[] { 70_000, 255, 1_700_000_000_000, 256, 65_536, 1 };
                            foreach (var time in times)
                            {
                                context.Orders.Add(new Order { Id = new OrderId(ByteAether.Ulid.Ulid.New(time, new byte[10])) });
                            }

                            context.SaveChanges();
                            return string.Join(
                                ",",
                                context.Orders.OrderBy(o => o.Id).AsEnumerable().Select(o => ((ByteAether.Ulid.Ulid)o.Id).Time.ToUnixTimeMilliseconds())
                            );
                        }
                    }
                }
                """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("1,255,256,65536,70000,1700000000000");
    }

    private const string UlidContext = """
        using System.Linq;
        using Microsoft.EntityFrameworkCore;
        using NetEvolve.Ids;
        namespace Shop
        {
            [Id<ByteAether.Ulid.Ulid>] public partial struct OrderId;
            public class Order { public OrderId Id { get; set; } }
            public class Ctx : DbContext
            {
                public DbSet<Order> Orders => Set<Order>();
                protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                protected override void OnModelCreating(ModelBuilder builder) =>
                    builder.Entity<Order>().Property(o => o.Id).ValueGeneratedNever()
                        .HasConversion(new OrderId.EfCoreValueConverter());
            }
        }

        """;

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(declaration, withEfCore: true, cancellationToken);

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withEfCore,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            withEfCore ? EfCoreReferences() : [],
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return
        [
            .. driver
                .GetRunResult()
                .Results.Single()
                .GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName),
        ];
    }

    private static Assembly Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            [
                .. EfCoreReferences(),
                GeneratorHarness.CreateFileReference(typeof(ByteAether.Ulid.Ulid).Assembly.Location),
            ],
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated);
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
