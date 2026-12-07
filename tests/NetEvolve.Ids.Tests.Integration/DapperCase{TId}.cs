namespace NetEvolve.Ids.Tests.Integration;

using Dapper;
using Microsoft.Data.Sqlite;

/// <summary>
/// Stores two IDs in a SQLite table and reads them back: as parameters, as scalar results, as nullable results
/// and as the properties of a row.
/// </summary>
public sealed class DapperCase<TId>(string name, string sqlType, TId first, TId second) : DapperCase(name)
    where TId : struct
{
    public override async Task RunAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(connection);
        _ = await connection.ExecuteAsync(
            new CommandDefinition(
                $"CREATE TABLE items (id {sqlType} PRIMARY KEY, other {sqlType} NULL)",
                cancellationToken: cancellationToken
            )
        );
        const string insert = "INSERT INTO items (id, other) VALUES (@id, @other)";
        _ = await connection.ExecuteAsync(
            new CommandDefinition(insert, new { id = first, other = (TId?)null }, cancellationToken: cancellationToken)
        );
        _ = await connection.ExecuteAsync(
            new CommandDefinition(
                insert,
                new { id = second, other = (TId?)first },
                cancellationToken: cancellationToken
            )
        );

        // The ID as a parameter and as a result column.
        var scalar = await connection.QuerySingleAsync<TId>(
            new CommandDefinition(
                "SELECT id FROM items WHERE id = @id",
                new { id = second },
                cancellationToken: cancellationToken
            )
        );
        _ = await Assert.That(scalar).IsEqualTo(second);

        // The nullable ID as a result column with a value.
        var withValue = await connection.QuerySingleAsync<TId?>(
            new CommandDefinition(
                "SELECT other FROM items WHERE id = @id",
                new { id = second },
                cancellationToken: cancellationToken
            )
        );
        _ = await Assert.That(withValue).IsEqualTo(first);

        // The properties of a row, a nullable one with a value and as NULL (the NULL parameter was written above).
        var row = await connection.QuerySingleAsync<DapperRow<TId>>(
            new CommandDefinition(
                "SELECT id AS Id, other AS Other FROM items WHERE id = @id",
                new { id = second },
                cancellationToken: cancellationToken
            )
        );
        var rowWithNull = await connection.QuerySingleAsync<DapperRow<TId>>(
            new CommandDefinition(
                "SELECT id AS Id, other AS Other FROM items WHERE id = @id",
                new { id = first },
                cancellationToken: cancellationToken
            )
        );
        _ = await Assert.That(row.Id).IsEqualTo(second);
        _ = await Assert.That(row.Other).IsEqualTo(first);
        _ = await Assert.That(rowWithNull.Id).IsEqualTo(first);
        _ = await Assert.That(rowWithNull.Other).IsNull();
    }
}
