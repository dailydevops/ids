namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

/// <summary>Starts each database once per test run. Ryuk removes the containers when the run ends.</summary>
internal static class ProviderDatabases
{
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

    private static readonly AsyncOnce<bool> SqlServerSeed = new(ct => SeedAsync(Provider.SqlServer, ct));
    private static readonly AsyncOnce<bool> PostgreSqlSeed = new(ct => SeedAsync(Provider.PostgreSql, ct));

    public static async Task EnsureSeededAsync(Provider provider, CancellationToken cancellationToken) =>
        _ = await (provider == Provider.SqlServer ? SqlServerSeed : PostgreSqlSeed).GetAsync(cancellationToken);

    public static async Task<ProviderContext> CreateAsync(
        Provider provider,
        CancellationToken cancellationToken,
        CommandRecorder? recorder = null
    ) =>
        Create(
            provider,
            await (provider == Provider.SqlServer ? SqlServerConnection : PostgreSqlConnection).GetAsync(
                cancellationToken
            ),
            recorder
        );

    /// <summary>The connection string of the shared server, for tests that need a database of their own.</summary>
    public static async Task<string> ConnectionStringAsync(Provider provider, CancellationToken cancellationToken) =>
        await (provider == Provider.SqlServer ? SqlServerConnection : PostgreSqlConnection).GetAsync(cancellationToken);

    /// <summary>No database needed: <c>ToQueryString</c> only translates.</summary>
    public static ProviderContext CreateOffline(Provider provider) =>
        Create(
            provider,
            provider == Provider.SqlServer
                ? "Server=offline;Database=ids;User Id=sa;Password=unused;TrustServerCertificate=true"
                : "Host=offline;Database=ids;Username=ids;Password=unused",
            null
        );

    private static ProviderContext Create(Provider provider, string connectionString, CommandRecorder? recorder)
    {
        var builder = new DbContextOptionsBuilder<ProviderContext>();
        _ =
            provider == Provider.SqlServer
                ? builder.UseSqlServer(connectionString)
                : builder.UseNpgsql(connectionString);
        if (recorder is not null)
        {
            _ = builder.AddInterceptors(recorder);
        }

        return new ProviderContext(builder.Options);
    }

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
