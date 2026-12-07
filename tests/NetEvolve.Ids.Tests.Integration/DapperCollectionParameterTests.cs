namespace NetEvolve.Ids.Tests.Integration;

using Dapper;
using Microsoft.Data.Sqlite;

/// <summary>
/// Dapper expands a collection parameter (<c>WHERE Id IN @ids</c>) element by element and does not consult type handlers
/// for the elements, so a collection of IDs cannot be passed. These tests pin that limit, which the README documents, and
/// the workaround of passing the raw values.
/// </summary>
public class DapperCollectionParameterTests
{
    static DapperCollectionParameterTests() =>
        IdDapperTypeHandlerRegistration.AddNetEvolveIdsTestsIntegrationIdTypeHandlers();

    [Test]
    public async Task CollectionParameter_OfIds_IsNotSupportedByDapper(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await OpenAsync(cancellationToken);
        var ids = new[] { new DapperIntId(1), new DapperIntId(3) };

        _ = await Assert
            .That(async () =>
                await connection.QueryAsync<DapperIntId>("SELECT id FROM items WHERE id IN @ids", new { ids })
            )
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task CollectionParameter_OfRawValues_ReturnsTheIds(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await OpenAsync(cancellationToken);
        var ids = new[] { new DapperIntId(1), new DapperIntId(3) };

        var found = await connection.QueryAsync<DapperIntId>(
            "SELECT id FROM items WHERE id IN @ids ORDER BY id",
            new { ids = ids.Select(id => id.Value) }
        );

        _ = await Assert.That(found.ToArray()).IsEquivalentTo(ids);
    }

    private static async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        _ = await connection.ExecuteAsync(
            "CREATE TABLE items (id INTEGER PRIMARY KEY); INSERT INTO items VALUES (1), (2), (3)"
        );
        return connection;
    }
}
