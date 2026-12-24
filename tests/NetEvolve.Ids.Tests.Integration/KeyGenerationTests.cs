namespace NetEvolve.Ids.Tests.Integration;

using System.Data.Common;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// An <see cref="int"/> or <see cref="long"/> ID key that the database generates through a HiLo sequence or a sequence default.
/// Each provider gets its own database on the shared server, so the tables of these tests do not meet the seeded ones.
/// SQL Server and PostgreSQL only: MySQL has no sequences, so neither HiLo nor a sequence default exists there.
/// </summary>
public class KeyGenerationTests
{
    private static readonly AsyncOnce<string> SqlServerDatabase = new(ct =>
        CreateDatabaseAsync(Provider.SqlServer, ct)
    );
    private static readonly AsyncOnce<string> PostgreSqlDatabase = new(ct =>
        CreateDatabaseAsync(Provider.PostgreSql, ct)
    );

    private static async Task<string> CreateDatabaseAsync(Provider provider, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connectionString = new DbConnectionStringBuilder
        {
            ConnectionString = await ProviderDatabases.ConnectionStringAsync(provider, cancellationToken),
            ["Database"] = "keygeneration",
        }.ConnectionString;
        await using var context = Create(provider, connectionString);
        _ = await context.Database.EnsureCreatedAsync(cancellationToken);
        return connectionString;
    }

    private static KeyGenerationContext Create(Provider provider, string connectionString)
    {
        if (provider == Provider.SqlServer)
        {
            return new SqlServerKeyGenerationContext(
                new DbContextOptionsBuilder<SqlServerKeyGenerationContext>().UseSqlServer(connectionString).Options
            );
        }

        return new PostgreSqlKeyGenerationContext(
            new DbContextOptionsBuilder<PostgreSqlKeyGenerationContext>().UseNpgsql(connectionString).Options
        );
    }

    private static async Task<KeyGenerationContext> OpenAsync(Provider provider, CancellationToken cancellationToken) =>
        Create(
            provider,
            await (provider == Provider.SqlServer ? SqlServerDatabase : PostgreSqlDatabase).GetAsync(cancellationToken)
        );

    private static async Task AssertGeneratedAsync<TEntity, TId>(
        Provider provider,
        Func<string, TEntity> create,
        Func<TEntity, TId> id,
        Func<TId, long> raw,
        CancellationToken cancellationToken
    )
        where TEntity : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        TEntity[] entities = [create("a"), create("b"), create("c")];
        await using (var context = await OpenAsync(provider, cancellationToken))
        {
            context.AddRange(entities);
            _ = await context.SaveChangesAsync(cancellationToken);
        }

        var generated = entities.Select(e => raw(id(e))).ToArray();
        _ = await Assert.That(generated.All(v => v > 0)).IsTrue().Because(string.Join(", ", generated));
        _ = await Assert.That(generated.Distinct().Count()).IsEqualTo(entities.Length);

        await using var reader = await OpenAsync(provider, cancellationToken);
        var stored = (await reader.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken))
            .Select(e => raw(id(e)))
            .ToArray();
        _ = await Assert.That(stored).IsEquivalentTo(generated);
    }

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public Task HiLo_GeneratesIntKey(Provider provider, CancellationToken cancellationToken) =>
        AssertGeneratedAsync(
            provider,
            n => new HiLoKey<ProviderIntId> { Name = n },
            e => e.Id,
            i => i.Value,
            cancellationToken
        );

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public Task HiLo_GeneratesLongKey(Provider provider, CancellationToken cancellationToken) =>
        AssertGeneratedAsync(
            provider,
            n => new HiLoKey<ProviderLongId> { Name = n },
            e => e.Id,
            i => i.Value,
            cancellationToken
        );

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public Task Sequence_GeneratesIntKey(Provider provider, CancellationToken cancellationToken) =>
        AssertGeneratedAsync(
            provider,
            n => new SequenceKey<ProviderIntId> { Name = n },
            e => e.Id,
            i => i.Value,
            cancellationToken
        );

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public Task Sequence_GeneratesLongKey(Provider provider, CancellationToken cancellationToken) =>
        AssertGeneratedAsync(
            provider,
            n => new SequenceKey<ProviderLongId> { Name = n },
            e => e.Id,
            i => i.Value,
            cancellationToken
        );
}
