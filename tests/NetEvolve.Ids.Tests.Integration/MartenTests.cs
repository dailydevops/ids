namespace NetEvolve.Ids.Tests.Integration;

using System.Linq.Expressions;
using System.Security.Cryptography;
using JasperFx;
using Marten;
using Npgsql;

/// <summary>Marten accepts a generated ID as document identity without generated code.</summary>
public class MartenTests
{
    // Own database on the shared server: EF Core's EnsureCreated in the seed skips a database that already holds
    // tables, so Marten must not create its tables next to the EF tables. One store, with its schema applied once,
    // so parallel tests do not race on the schema DDL.
    private static readonly AsyncOnce<IDocumentStore> SharedStore = new(async ct =>
    {
        var server = await ProviderDatabases.ConnectionStringAsync(Provider.PostgreSql, ct);
        await using (var admin = new NpgsqlConnection(server))
        {
            await admin.OpenAsync(ct);
            await using var create = new NpgsqlCommand("CREATE DATABASE marten_ids", admin);
            _ = await create.ExecuteNonQueryAsync(ct);
        }

        var store = DocumentStore.For(options =>
        {
            options.Connection(new NpgsqlConnectionStringBuilder(server) { Database = "marten_ids" }.ConnectionString);
            options.DatabaseSchemaName = "marten_ids";
            options.AutoCreateSchemaObjects = AutoCreate.All;
        });
        await store.Storage.ApplyAllConfiguredChangesToDatabaseAsync();
        return store;
    });

    private static Task<IDocumentStore> StoreAsync(CancellationToken cancellationToken) =>
        SharedStore.GetAsync(cancellationToken);

    // Store, then load and query by ID in a second session, so nothing comes from the identity map.
    private static async Task RoundTripAsync<TDocument, TId>(
        TDocument document,
        TId id,
        Expression<Func<TDocument, bool>> byId,
        CancellationToken cancellationToken
    )
        where TDocument : class
        where TId : notnull
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = await StoreAsync(cancellationToken);
        await using (var session = store.LightweightSession())
        {
            session.Store(document);
            await session.SaveChangesAsync(cancellationToken);
        }

        await using var query = store.QuerySession();
        var loaded = await query.LoadAsync<TDocument>(id, cancellationToken);
        var queried = await query.Query<TDocument>().SingleAsync(byId, cancellationToken);

        _ = await Assert.That(loaded).IsNotNull();
        _ = await Assert.That(queried).IsNotNull();
    }

    [Test]
    public async Task Int_StoreLoadAndQueryById(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = new MartenIntId(RandomNumberGenerator.GetInt32(1, int.MaxValue));
        await RoundTripAsync(new MartenIntDocument { Id = id, Name = "int" }, id, d => d.Id == id, cancellationToken);
    }

    [Test]
    public async Task Long_StoreLoadAndQueryById(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = new MartenLongId((long)RandomNumberGenerator.GetInt32(1, int.MaxValue) << 20);
        await RoundTripAsync(new MartenLongDocument { Id = id, Name = "long" }, id, d => d.Id == id, cancellationToken);
    }

    [Test]
    public async Task Guid_StoreLoadAndQueryById(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = new MartenGuidId(Guid.NewGuid());
        await RoundTripAsync(new MartenGuidDocument { Id = id, Name = "guid" }, id, d => d.Id == id, cancellationToken);
    }

    [Test]
    public async Task String_StoreLoadAndQueryById(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = new MartenStringId($"marten-{Guid.NewGuid():N}");
        await RoundTripAsync(
            new MartenStringDocument { Id = id, Name = "string" },
            id,
            d => d.Id == id,
            cancellationToken
        );
    }

    [Test]
    public async Task Int_UnsetId_IsAssignedByHiLo(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = await StoreAsync(cancellationToken);
        await using var session = store.LightweightSession();
        var document = new MartenIntDocument { Name = "unset" };

        session.Store(document);
        await session.SaveChangesAsync(cancellationToken);

        _ = await Assert.That(document.Id.Value).IsGreaterThan(0);
    }

    [Test]
    public async Task Long_UnsetId_IsAssignedByHiLo(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = await StoreAsync(cancellationToken);
        await using var session = store.LightweightSession();
        var document = new MartenLongDocument { Name = "unset" };

        session.Store(document);
        await session.SaveChangesAsync(cancellationToken);

        _ = await Assert.That(document.Id.Value).IsGreaterThan(0L);
    }

    [Test]
    public async Task Guid_UnsetId_IsAssignedByMarten(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = await StoreAsync(cancellationToken);
        await using var session = store.LightweightSession();
        var document = new MartenGuidDocument { Name = "unset" };

        session.Store(document);
        await session.SaveChangesAsync(cancellationToken);

        _ = await Assert.That(document.Id.Value).IsNotEqualTo(Guid.Empty);
    }

    // Marten never invents a string identity, the same as for a raw string.
    [Test]
    public async Task String_UnsetId_IsRejected(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = await StoreAsync(cancellationToken);
        await using var session = store.LightweightSession();
        Exception? failure = null;

        try
        {
            session.Store(new MartenStringDocument { Name = "unset" });
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            failure = ex;
        }

        _ = await Assert.That(failure).IsNotNull();
    }
}
