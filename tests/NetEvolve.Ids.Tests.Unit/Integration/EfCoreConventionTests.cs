namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class EfCoreConventionTests
{
    private const string HintName = "IdModelConfigurationBuilderExtensions.g.cs";

    [Test]
    public async Task Snapshot_ReachableIds(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sources = Generate(
            """
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                [Id<System.Guid>] internal partial struct CustomerId;
                public partial class Outer { [Id<long>] internal partial struct LineId; }
            }
            [Id<string>] partial struct GlobalId;
            """,
            withEfCore: true,
            cancellationToken
        );

        var generated = sources.Single(s => s.HintName == HintName);
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    [Test]
    public async Task Lookup_IsATable_NotAChainPerId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<System.Guid>] partial struct CustomerId;",
            withEfCore: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("[typeof(global::OrderId)] =");
        _ = await Assert.That(text).Contains("[typeof(global::CustomerId)] =");
        _ = await Assert.That(text).DoesNotContain("(element == typeof(");
        _ = await Assert.That(text).DoesNotContain("(property.ClrType == typeof(");
    }

    [Test]
    public async Task Collections_AreRegisteredByOneGenericHelper_NotSixLinesPerId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<System.Guid>] partial struct CustomerId;",
            withEfCore: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("AddCollections<global::OrderId>(configurationBuilder);");
        _ = await Assert.That(text).Contains("AddCollections<global::CustomerId>(configurationBuilder);");
        _ = await Assert.That(text).DoesNotContain("Properties<global::OrderId[]>");
        _ = await Assert.That(text).DoesNotContain("List<global::OrderId>");
        _ = await Assert.That(text).Contains("private static void AddCollections<T>(");
    }

    [Test]
    public async Task Extension_EfCoreNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withEfCore: false, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withEfCore: true,
            cancellationToken
        );

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_NoValidId_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withEfCore: true, cancellationToken);

        _ = await Assert.That(sources.Any(s => s.HintName == HintName)).IsFalse();
    }

    [Test]
    public async Task Extension_InvalidId_IsExcluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[Id<int>] partial struct OrderId;\n[Id<int>] partial class BrokenId;",
            withEfCore: true,
            cancellationToken
        );

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.EfCoreValueConverter");
        _ = await Assert.That(text).DoesNotContain("BrokenId");
    }

    [Test]
    [Arguments("partial class Outer { [Id<int>] private partial struct HiddenId; }")]
    [Arguments("partial class Outer { [Id<int>] partial struct HiddenId; }")]
    [Arguments("partial class Outer { [Id<int>] protected partial struct HiddenId; }")]
    [Arguments(
        "public partial class Outer { private partial class Middle { [Id<int>] public partial struct HiddenId; } }"
    )]
    public async Task Extension_IdWithInvalidAccessibility_IsExcluded(
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] public partial struct OrderId;\n" + declaration, true, cancellationToken);

        var text = sources.Single(s => s.HintName == HintName).SourceText.ToString();
        _ = await Assert.That(text).Contains("global::OrderId.EfCoreValueConverter");
        _ = await Assert.That(text).DoesNotContain("HiddenId");
    }

    [Test]
    public async Task Context_UserDeclaredConverter_IsUsedByTheExtension(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assemblyName = "Shop.Domain" + Guid.NewGuid().ToString("N");
        var assembly = Load(
            assemblyName,
            """
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>]
                public partial struct OrderId
                {
                    public sealed class EfCoreValueConverter : ValueConverter<OrderId, int>
                    {
                        public EfCoreValueConverter() : base(id => (int)id + 1000, value => (OrderId)(value - 1000)) { }
                    }
                }
                public class Order { public OrderId Id { get; set; } }
                public class Ctx : DbContext
                {
                    public DbSet<Order> Orders => Set<Order>();
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
                        configurationBuilder.ConfigureIds();
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        using var context = new Ctx();
                        var converter = context.Model.FindEntityType(typeof(Order))!.FindProperty("Id")!.GetValueConverter()!;
                        return converter.GetType().FullName + "|" + converter.ConvertToProvider((OrderId)5);
                    }
                }
            }
            """.Replace(
                "ConfigureIds()",
                "ConfigureShopDomain" + assemblyName["Shop.Domain".Length..] + "Ids()",
                StringComparison.Ordinal
            ),
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("Shop.OrderId+EfCoreValueConverter|1005");
    }

    [Test]
    public async Task Context_CallingExtensionOnce_NeedsNoPerPropertyConversion(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assemblyName = "Shop.Domain" + Guid.NewGuid().ToString("N");
        var assembly = Load(
            assemblyName,
            """
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                [Id<System.Guid>] internal partial struct CustomerId;
                public class Customer { internal CustomerId Id { get; set; } public string Name { get; set; } = ""; }
                public class Order
                {
                    public OrderId Id { get; set; }
                    internal CustomerId CustomerId { get; set; }
                    public Customer? Customer { get; set; }
                    public OrderId? Parent { get; set; }
                }
                public class Ctx : DbContext
                {
                    public DbSet<Order> Orders => Set<Order>();
                    public DbSet<Customer> Customers => Set<Customer>();
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
                        configurationBuilder.ConfigureIds();
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        builder.Entity<Order>().Property(o => o.Id).ValueGeneratedNever();
                        builder.Entity<Order>().Property(o => o.CustomerId);
                        builder.Entity<Customer>().Property(c => c.Id).ValueGeneratedNever();
                        builder.Entity<Customer>().HasKey(c => c.Id);
                        builder.Entity<Order>().HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.CustomerId);
                    }
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        using var context = new Ctx();
                        var order = context.Model.FindEntityType(typeof(Order))!;
                        var types = string.Join(",", new[] { "Id", "CustomerId", "Parent" }
                            .Select(n => order.FindProperty(n)!.GetColumnType()));
                        var keyIsConverted = order.FindPrimaryKey()!.Properties[0].GetValueConverter() is not null;
                        var fk = order.GetForeignKeys().Single().Properties[0].GetValueConverter() is not null;
                        context.Database.OpenConnection();
                        context.Database.EnsureCreated();
                        var customer = new Customer { Id = (CustomerId)System.Guid.NewGuid(), Name = "x" };
                        context.Customers.Add(customer);
                        context.Orders.AddRange(
                            new Order { Id = (OrderId)1, CustomerId = customer.Id },
                            new Order { Id = (OrderId)2, CustomerId = customer.Id, Parent = (OrderId)1 });
                        context.SaveChanges();
                        var one = (OrderId)1;
                        var found = context.Orders.Where(o => o.Id == one).Count();
                        var children = context.Orders.Where(o => o.Parent == one).Count();
                        var joined = context.Orders.Where(o => o.Customer!.Name == "x").Count();
                        return $"{types}|{keyIsConverted}|{fk}|{found}|{children}|{joined}";
                    }
                }
            }
            """.Replace(
                "ConfigureIds()",
                "ConfigureShopDomain" + assemblyName["Shop.Domain".Length..] + "Ids()",
                StringComparison.Ordinal
            ),
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("INTEGER,TEXT,INTEGER|True|True|1|1|2");
    }

    [Test]
    public async Task Context_GuidAndUlidKeys_GetAValueOnAddUnlessConfigured(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assemblyName = "Shop.Domain" + Guid.NewGuid().ToString("N");
        var assembly = Load(
            assemblyName,
            """
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<System.Guid>] public partial struct GuidKey;
                [Id<ByteAether.Ulid.Ulid>] public partial struct UlidKey;
                [Id<int>] public partial struct IntKey;
                [Id<string>] public partial struct StringKey;
                public class Guids { public GuidKey Id { get; set; } }
                public class Ulids { public UlidKey Id { get; set; } }
                public class Ints { public IntKey Id { get; set; } }
                public class Strings { public StringKey Id { get; set; } }
                public class Never { public GuidKey Id { get; set; } }
                public class Parent { public GuidKey Id { get; set; } }
                public class Child { public GuidKey Id { get; set; } public GuidKey ParentId { get; set; } public Parent? Parent { get; set; } }
                public class Raw { public System.Guid A { get; set; } public System.Guid B { get; set; } }
                public class Composite { public GuidKey A { get; set; } public UlidKey B { get; set; } }
                public class Ctx : DbContext
                {
                    public DbSet<Guids> Guids => Set<Guids>();
                    public DbSet<Ulids> Ulids => Set<Ulids>();
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
                        configurationBuilder.ConfigureIds();
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        builder.Entity<Ints>().Property(e => e.Id).ValueGeneratedNever();
                        builder.Entity<Strings>().HasKey(e => e.Id);
                        builder.Entity<Never>().Property(e => e.Id).ValueGeneratedNever();
                        builder.Entity<Child>().HasOne(c => c.Parent).WithMany().HasForeignKey(c => c.ParentId);
                        builder.Entity<Composite>().HasKey(e => new { e.A, e.B });
                        builder.Entity<Raw>().HasKey(e => new { e.A, e.B });
                    }
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        using var context = new Ctx();
                        context.Database.OpenConnection();
                        context.Database.EnsureCreated();
                        var g = new[] { new Guids(), new Guids() };
                        var u = new[] { new Ulids(), new Ulids() };
                        context.Guids.AddRange(g);
                        context.Ulids.AddRange(u);
                        context.SaveChanges();
                        var count = context.Guids.Count();
                        string Of<T>(string name) => context.Model.FindEntityType(typeof(T))!.FindProperty(name)!.ValueGenerated.ToString();
                        return string.Join("|",
                            !g[0].Id.IsEmpty && !g[1].Id.IsEmpty && g[0].Id != g[1].Id,
                            !u[0].Id.IsEmpty && !u[1].Id.IsEmpty && u[0].Id != u[1].Id,
                            count,
                            Of<Ints>("Id"), Of<Strings>("Id"), Of<Never>("Id"),
                            Of<Child>("Id"), Of<Child>("ParentId"),
                            Of<Composite>("A"), Of<Composite>("B"), Of<Raw>("A"), Of<Raw>("B"));
                    }
                }
            }
            """.Replace(
                "ConfigureIds()",
                "ConfigureShopDomain" + assemblyName["Shop.Domain".Length..] + "Ids()",
                StringComparison.Ordinal
            ),
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("True|True|2|Never|Never|Never|OnAdd|Never|Never|Never|Never|Never");
    }

    [Test]
    public async Task Context_GuidKeyWithDatabaseDefault_KeepsTheDatabaseValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assemblyName = "Shop.Domain" + Guid.NewGuid().ToString("N");
        var assembly = Load(
            assemblyName,
            """
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<System.Guid>] public partial struct GuidKey
                {
                    public static GuidKey New() => new(System.Guid.Parse("7f9619ff-8b86-d011-b42d-00c04fc964ff"));
                }
                [Id<System.Guid>] public partial struct PlainKey;
                public class WithSql { public GuidKey Id { get; set; } }
                public class WithValue { public GuidKey Id { get; set; } }
                public class Plain { public PlainKey Id { get; set; } }
                public class Declared { public GuidKey Id { get; set; } }
                public class Ctx : DbContext
                {
                    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:");
                    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
                        configurationBuilder.ConfigureIds();
                    protected override void OnModelCreating(ModelBuilder builder)
                    {
                        builder.Entity<WithSql>().Property(e => e.Id).HasDefaultValueSql("lower(hex(randomblob(16)))");
                        builder.Entity<WithValue>().Property(e => e.Id).HasDefaultValue(default(GuidKey));
                        _ = builder.Entity<Plain>();
                        _ = builder.Entity<Declared>();
                    }
                }
                public static class Probe
                {
                    public static string Run()
                    {
                        using var context = new Ctx();
                        string Has<T>() => (context.Model.FindEntityType(typeof(T))!.FindProperty("Id")!.GetValueGeneratorFactory() is not null).ToString();
                        var declared = context.Add(new Declared()).Entity.Id;
                        return string.Join("|", Has<WithSql>(), Has<WithValue>(), Has<Plain>(), declared.Value);
                    }
                }
            }
            """.Replace(
                "ConfigureIds()",
                "ConfigureShopDomain" + assemblyName["Shop.Domain".Length..] + "Ids()",
                StringComparison.Ordinal
            ),
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("False|False|True|7f9619ff-8b86-d011-b42d-00c04fc964ff");
    }

    [Test]
    [Arguments("Shop.Domain", "ConfigureShopDomainIds")]
    [Arguments("Acme-Shop.Core_1", "ConfigureAcmeShopCore_1Ids")]
    [Arguments("Consumer", "ConfigureConsumerIds")]
    [Arguments("---", "ConfigureIds")]
    public async Task Extension_MethodName_CarriesTheReducedAssemblyName(
        string assemblyName,
        string expectedMethod,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            EfCoreReferences(),
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var text = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName == HintName)
            .SourceText.ToString();

        _ = await Assert.That(text).Contains(" " + expectedMethod + "(");
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesExtensionOutputCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            EfCoreReferences(),
            cancellationToken
        );
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;\nclass Unrelated { int Changed; }",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var reasons = result
            .TrackedSteps.Where(s => s.Key == TrackingNames.Conventions)
            .SelectMany(s => s.Value)
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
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

    private static Assembly Load(string assemblyName, string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            assemblyName,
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

    [Test]
    [Arguments("Shop.Orders_2", "ShopOrders_2")]
    [Arguments("", "")]
    [Arguments(null, "")]
    public async Task ToIdentifier_KeepsOnlyIdentifierCharacters(string? assemblyName, string expected) =>
        _ = await Assert.That(EfCoreConventionSourceBuilder.ToIdentifier(assemblyName)).IsEqualTo(expected);
}
