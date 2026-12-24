namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Testcontainers.MySql;
using Testcontainers.PostgreSql;

/// <summary>Starts each database once per test run. Ryuk removes the containers when the run ends.</summary>
internal static class ProviderDatabases
{
    // The image tag of the container; EF Core needs the server version to translate, also without a connection.
    private const string MySqlVersion = "9.7.4";

    private static readonly AsyncOnce<string> SqlServerConnection = new(async ct =>
    {
        string? connection = null;
        await ContainerStart.StartAsync(
            async token =>
            {
                var container = new MsSqlBuilder( /* dockerimage */
                    "mcr.microsoft.com/mssql/server:2025-CU11-GDR1-ubuntu-22.04"
                ).Build();
                try
                {
                    await container.StartAsync(token);
                    connection = container.GetConnectionString();
                }
                catch
                {
                    // The container that exited is not needed anymore; its log is in the exception.
                    await container.DisposeAsync();
                    throw;
                }
            },
            ct
        );
        return connection!;
    });

    private static readonly AsyncOnce<string> PostgreSqlConnection = new(async ct =>
    {
        var container = new PostgreSqlBuilder( /* dockerimage */
            "postgres:19.0"
        ).Build();
        await container.StartAsync(ct);
        return container.GetConnectionString();
    });

    private static readonly AsyncOnce<string> MySqlConnection = new(async ct =>
    {
        // root, because some tests create databases of their own, which the default user must not.
        var container = new MySqlBuilder( /* dockerimage */
            "mysql:" + MySqlVersion
        )
            .WithUsername("root")
            .Build();
        await container.StartAsync(ct);
        return container.GetConnectionString();
    });

    private static readonly AsyncOnce<bool> SqlServerSeed = new(ct => SeedAsync(Provider.SqlServer, ct));
    private static readonly AsyncOnce<bool> PostgreSqlSeed = new(ct => SeedAsync(Provider.PostgreSql, ct));
    private static readonly AsyncOnce<bool> MySqlSeed = new(ct => SeedAsync(Provider.MySql, ct));

    private static AsyncOnce<string> Connection(Provider provider) =>
        provider switch
        {
            Provider.SqlServer => SqlServerConnection,
            Provider.PostgreSql => PostgreSqlConnection,
            _ => MySqlConnection,
        };

    public static async Task EnsureSeededAsync(Provider provider, CancellationToken cancellationToken) =>
        _ = await (
            provider switch
            {
                Provider.SqlServer => SqlServerSeed,
                Provider.PostgreSql => PostgreSqlSeed,
                _ => MySqlSeed,
            }
        ).GetAsync(cancellationToken);

    public static async Task<ProviderContext> CreateAsync(
        Provider provider,
        CancellationToken cancellationToken,
        CommandRecorder? recorder = null
    ) => Create(provider, await Connection(provider).GetAsync(cancellationToken), recorder);

    /// <summary>The connection string of the shared server, for tests that need a database of their own.</summary>
    public static async Task<string> ConnectionStringAsync(Provider provider, CancellationToken cancellationToken) =>
        await Connection(provider).GetAsync(cancellationToken);

    /// <summary>No database needed: <c>ToQueryString</c> only translates.</summary>
    public static ProviderContext CreateOffline(Provider provider) =>
        Create(
            provider,
            provider switch
            {
                Provider.SqlServer =>
                    "Server=offline;Database=ids;User Id=sa;Password=unused;TrustServerCertificate=true",
                Provider.PostgreSql => "Host=offline;Database=ids;Username=ids;Password=unused",
                _ => "Server=offline;Database=ids;User Id=ids;Password=unused",
            },
            null
        );

    private static ProviderContext Create(Provider provider, string connectionString, CommandRecorder? recorder)
    {
        var builder = new DbContextOptionsBuilder<ProviderContext>();
        _ = builder.UseProvider(provider, connectionString);
        if (recorder is not null)
        {
            _ = builder.AddInterceptors(recorder);
        }

        return new ProviderContext(builder.Options);
    }

    /// <summary>The one place that knows which EF Core method configures a provider.</summary>
    public static DbContextOptionsBuilder UseProvider(
        this DbContextOptionsBuilder builder,
        Provider provider,
        string connectionString
    ) =>
        provider switch
        {
            Provider.SqlServer => builder.UseSqlServer(connectionString),
            Provider.PostgreSql => builder.UseNpgsql(connectionString),
            Provider.MySql => builder.UseMySql(connectionString, new MySqlServerVersion(MySqlVersion)),
            _ => throw new ArgumentOutOfRangeException(nameof(provider)),
        };

    private static async Task<bool> SeedAsync(Provider provider, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var context = await CreateAsync(provider, cancellationToken);
        _ = await context.Database.EnsureCreatedAsync(cancellationToken);
        foreach (var backing in Backing.All)
        {
            backing.Seed(context);
        }

        _ = await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
