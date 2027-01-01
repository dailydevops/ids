namespace NetEvolve.Ids.Tests.Integration;

using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

public partial class EfCoreCompiledModelTests
{
    private const string Program = """
        using System;
        using System.Linq;
        using Microsoft.Data.Sqlite;
        using Microsoft.EntityFrameworkCore;
        using NetEvolve.Ids;

        [assembly: IdSupportEntityFramework<Domain.NumberId>]

        [Id<int>] public partial struct OrderId;
        [Id<Guid>] public partial struct CustomerId;

        // EF Core cannot scaffold the sentinel default(TId) of a string ID, so its properties set their own (see the README).
        [Id<string>] public partial struct ProductId;

        // The hooks reject "", so the sentinel has to be a valid value.
        [Id<string>]
        public partial struct SkuId
        {
            private static string NormalizeInput(string value) => value.ToUpperInvariant();

            private static string? Validate(string value) => value.Length == 0 ? "A SKU must not be empty." : null;
        }

        // With a hook, the converter reads through the private constructor.
        [Id<int>]
        public partial struct CodeId
        {
            private static int NormalizeInput(int value) => value == 1 ? 2 : value;
        }

        public sealed class Order
        {
            public OrderId Id { get; set; }
            public CustomerId Customer { get; set; }
            public CodeId Code { get; set; }
            public Domain.NumberId Number { get; set; }
        }

        public sealed class Account
        {
            public CustomerId Id { get; set; }
        }

        public sealed class Product
        {
            public ProductId Id { get; set; }
            public SkuId Sku { get; set; }
        }

        public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
        {
            protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
                builder.ConfigureConsumerIds();

            protected override void OnModelCreating(ModelBuilder builder)
            {
                _ = builder.Entity<Product>().Property(p => p.Id).HasSentinel(new ProductId(""));
                _ = builder.Entity<Product>().Property(p => p.Sku).HasSentinel(new SkuId("unset"));
            }

            public DbSet<Order> Orders => Set<Order>();

            public DbSet<Account> Accounts => Set<Account>();

            public DbSet<Product> Products => Set<Product>();
        }

        // Design time only: the design-time services create the context through this factory.
        public sealed class ShopContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<ShopContext>
        {
            public ShopContext CreateDbContext(string[] args) =>
                new(new DbContextOptionsBuilder<ShopContext>().UseSqlite("Data Source=:memory:").Options);
        }

        public static class Entry
        {
            public static int Main()
            {
                using var connection = new SqliteConnection("Data Source=:memory:");
                connection.Open();

                // The compiled model is registered through an assembly attribute, so it is discovered without UseModel.
                using var context = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options);
                var compiled = context.Model.GetType().Name == "ShopContextModel";

                _ = context.Database.ExecuteSqlRaw("CREATE TABLE Orders (Id INTEGER PRIMARY KEY, Customer TEXT NOT NULL, Code INTEGER NOT NULL, Number INTEGER NOT NULL)");
                _ = context.Database.ExecuteSqlRaw("CREATE TABLE Accounts (Id TEXT PRIMARY KEY)");
                var first = new Account();
                var second = new Account();
                context.Accounts.AddRange(first, second);
                _ = context.SaveChanges();
                var generated = !first.Id.IsEmpty && !second.Id.IsEmpty && first.Id != second.Id;

                var customer = new CustomerId(Guid.Parse("7f9619ff-8b86-d011-b42d-00c04fc964ff"));
                var id = new OrderId(5);
                _ = context.Orders.Add(new Order { Id = id, Customer = customer, Code = new CodeId(3), Number = new Domain.NumberId(3) });
                _ = context.SaveChanges();
                var found = context.Orders.Where(o => o.Id == id && o.Customer == customer).Single();

                _ = context.Database.ExecuteSqlRaw("CREATE TABLE Products (Id TEXT PRIMARY KEY, Sku TEXT NOT NULL)");
                var productId = new ProductId("p-1");
                _ = context.Products.Add(new Product { Id = productId, Sku = new SkuId("abc") });
                _ = context.SaveChanges();
                context.ChangeTracker.Clear();
                var product = context.Products.Single(p => p.Id == productId);
                var strings = product.Id == productId && product.Sku.Value == "ABC";

                // Stored values are read as they are: neither hook runs.
                _ = context.Database.ExecuteSqlRaw("UPDATE Orders SET Code = 1, Number = 1");
                context.ChangeTracker.Clear();
                var stored = context.Orders.Single();
                var asStored = stored.Code.Value == 1 && stored.Number.Value == 1;

                Console.WriteLine(context.Model.GetType().FullName);
                return compiled && asStored && strings && generated && found.Id == id && found.Customer == customer ? 0 : 1;
            }
        }
        """;

    // A referenced project without EF Core, so the consumer emits the converter of its ID.
    private const string Domain = """
        namespace Domain;

        [NetEvolve.Ids.Id<int>]
        public partial struct NumberId
        {
            private static int NormalizeInput(int value) => value == 1 ? 2 : value;
        }
        """;

    // The design-time tool and the restore of the package versions take a while.
    [Test]
    [Timeout(600_000)]
    public async Task Converter_DbContextOptimize_SucceedsAndTheCompiledModelRoundTripsIds(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = Directory.CreateTempSubdirectory("NetEvolve.Ids.EfCompiled").FullName;
        try
        {
            // The version of EF Core that this test project is pinned to per target framework.
            var efVersion = typeof(DbContext)
                .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
                .InformationalVersion.Split('+')[0];
            var domain = Path.Combine(root, "domain");
            _ = Directory.CreateDirectory(domain);
            await File.WriteAllTextAsync(
                Path.Combine(domain, "Domain.csproj"),
                $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                    <IsTrimmable>true</IsTrimmable>
                  </PropertyGroup>
                  <ItemGroup>
                    <Analyzer Include="{NativeAotTests.Metadata("GeneratorVariantAssemblies")}" />
                  </ItemGroup>
                </Project>
                """,
                cancellationToken
            );
            await File.WriteAllTextAsync(Path.Combine(domain, "NumberId.cs"), Domain, cancellationToken);
            var consumer = Path.Combine(root, "consumer");
            _ = Directory.CreateDirectory(consumer);
            await File.WriteAllTextAsync(
                Path.Combine(consumer, "Consumer.csproj"),
                $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                    <IsTrimmable>true</IsTrimmable>
                    <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
                    <EnableAotAnalyzer>true</EnableAotAnalyzer>
                  </PropertyGroup>
                  <ItemGroup>
                    <Analyzer Include="{NativeAotTests.Metadata("GeneratorVariantAssemblies")}" />
                    <ProjectReference Include="../domain/Domain.csproj" />
                    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="{efVersion}" />
                    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="{efVersion}" PrivateAssets="all" />
                  </ItemGroup>
                </Project>
                """,
                cancellationToken
            );
            await File.WriteAllTextAsync(Path.Combine(consumer, "Program.cs"), Program, cancellationToken);

            var tools = Path.Combine(root, "tools");
            var (installExitCode, installLog) = await NativeAotTests.RunAsync(
                "dotnet",
                ["tool", "install", "dotnet-ef", "--version", efVersion, "--tool-path", tools],
                cancellationToken
            );
            _ = await Assert.That(installExitCode).IsEqualTo(0).Because(installLog);

            var (restoreExitCode, restoreLog) = await NativeAotTests.RunAsync(
                "dotnet",
                ["restore", consumer],
                cancellationToken
            );
            _ = await Assert.That(restoreExitCode).IsEqualTo(0).Because(restoreLog);

            // The tool would build the project itself and only print "Build failed". Building here keeps the errors.
            var (prepareExitCode, prepareLog) = await NativeAotTests.RunAsync(
                "dotnet",
                ["build", consumer, "--no-restore", "--configuration", NativeAotTests.Metadata("Configuration")],
                cancellationToken
            );
            _ = await Assert.That(prepareExitCode).IsEqualTo(0).Because(prepareLog);

            var (optimizeExitCode, optimizeLog) = await NativeAotTests.RunAsync(
                Path.Combine(tools, "dotnet-ef"),
                [
                    "dbcontext",
                    "optimize",
                    "--no-build",
                    "--configuration",
                    NativeAotTests.Metadata("Configuration"),
                    "--project",
                    consumer,
                    "--output-dir",
                    "CompiledModels",
                    "--namespace",
                    "Compiled",
                ],
                cancellationToken
            );
            _ = await Assert.That(optimizeExitCode).IsEqualTo(0).Because(optimizeLog);

            var (buildExitCode, buildLog) = await NativeAotTests.RunAsync(
                "dotnet",
                ["build", consumer, "--no-restore", "--configuration", NativeAotTests.Metadata("Configuration")],
                cancellationToken
            );
            _ = await Assert.That(buildExitCode).IsEqualTo(0).Because(buildLog);

            // EF Core itself is neither trim nor AOT safe and warns where the user creates a context (Program.cs).
            // Nothing generated by the IDs or by the compiled model may add to that.
            var foreignWarnings = buildLog
                .Split('\n')
                .Where(line =>
                    TrimOrAotWarning().IsMatch(line) && !line.Contains("Program.cs", StringComparison.Ordinal)
                )
                .ToArray();
            _ = await Assert.That(foreignWarnings).IsEmpty();

            var (runExitCode, runLog) = await NativeAotTests.RunAsync(
                "dotnet",
                [
                    "run",
                    "--no-build",
                    "--project",
                    consumer,
                    "--configuration",
                    NativeAotTests.Metadata("Configuration"),
                ],
                cancellationToken
            );
            _ = await Assert.That(runExitCode).IsEqualTo(0).Because(runLog);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [GeneratedRegex(@"\bIL[23]\d{3}\b")]
    private static partial Regex TrimOrAotWarning();
}
