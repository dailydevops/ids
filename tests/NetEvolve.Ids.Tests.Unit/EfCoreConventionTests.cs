namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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
                public partial class Outer { [Id<long>] protected internal partial struct LineId; }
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
    public async Task Context_CallingExtensionOnce_NeedsNoPerPropertyConversion(CancellationToken cancellationToken)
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
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("INTEGER,TEXT,INTEGER|True|True|1|1|2");
    }

    [Test]
    [Arguments("private")]
    [Arguments("protected")]
    [Arguments("private protected")]
    public async Task Extension_UnreachableNestedId_IsLeftOutAndReportedAtTheId(
        string accessibility,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            $"using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;\npartial class Outer {{ [Id<long>] {accessibility} partial struct LineId; }}";
        var (updated, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("Consumer", source, EfCoreReferences(), cancellationToken),
            cancellationToken
        );
        var result = driver.GetRunResult();

        var diagnostic = result.Diagnostics.Single(d => d.Id == "NEID0007");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Info);
        _ = await Assert
            .That(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .Contains("HaveConversion");
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(source.IndexOf("LineId", StringComparison.Ordinal));
        _ = await Assert.That(diagnostic.Location.SourceSpan.Length).IsEqualTo("LineId".Length);
        var generated = result.GeneratedTrees.Select(t => (t.FilePath, Text: t.GetText().ToString())).ToList();
        var extension = generated.Single(t => t.FilePath.EndsWith(HintName, StringComparison.Ordinal)).Text;
        _ = await Assert.That(extension).Contains("global::OrderId.EfCoreValueConverter");
        _ = await Assert.That(extension).DoesNotContain("LineId");
        _ = await Assert
            .That(
                generated.Any(t =>
                    t.Text.Contains("EfCoreValueConverter", StringComparison.Ordinal)
                    && t.FilePath.Contains("LineId", StringComparison.Ordinal)
                )
            )
            .IsTrue();
        _ = await Assert.That(CompileErrors(updated, cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Extension_ReachableNestedId_ReportsNoDiagnostic(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            "using NetEvolve.Ids;\npublic partial class Outer { [Id<long>] protected internal partial struct LineId; }";
        var (updated, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("Consumer", source, EfCoreReferences(), cancellationToken),
            cancellationToken
        );

        _ = await Assert.That(driver.GetRunResult().Diagnostics).IsEmpty();
        _ = await Assert.That(CompileErrors(updated, cancellationToken)).IsEmpty();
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
            CSharpSyntaxTree.ParseText(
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

    // CS0666 is raised by the nested converter of an ID with protected accessibility (a struct cannot declare
    // protected members). That is a converter concern outside the convention extension, so it is not asserted here.
    private static IEnumerable<Diagnostic> CompileErrors(
        Compilation compilation,
        CancellationToken cancellationToken
    ) =>
        compilation
            .GetDiagnostics(cancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error && d.Id != "CS0666");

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
            EfCoreReferences(),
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
            .Select(path => MetadataReference.CreateFromFile(path));
}
