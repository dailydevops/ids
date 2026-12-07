namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using Microsoft.Data.Sqlite;

/// <summary>An ID of every supported backing type through Dapper, with the generated handlers, against SQLite.</summary>
public class DapperRoundTripTests
{
    static DapperRoundTripTests() => IdDapperTypeHandlerRegistration.AddNetEvolveIdsTestsIntegrationIdTypeHandlers();

    public static IEnumerable<Func<DapperCase>> Cases()
    {
        yield return () => new DapperCase<DapperByteId>("byte", "INTEGER", new(1), new(200));
        yield return () => new DapperCase<DapperSByteId>("sbyte", "INTEGER", new(-5), new(100));
        yield return () => new DapperCase<DapperShortId>("short", "INTEGER", new(-300), new(30_000));
        yield return () => new DapperCase<DapperUShortId>("ushort", "INTEGER", new(7), new(60_000));
        yield return () => new DapperCase<DapperIntId>("int", "INTEGER", new(-7), new(2_000_000_000));
        yield return () => new DapperCase<DapperUIntId>("uint", "INTEGER", new(7), new(4_000_000_000));
        yield return () => new DapperCase<DapperLongId>("long", "INTEGER", new(-7), new(10_000_000_000L));
        yield return () => new DapperCase<DapperULongId>("ulong", "INTEGER", new(7), new(10_000_000_000UL));
        yield return () =>
            new DapperCase<DapperGuidId>(
                "Guid",
                "TEXT",
                new(new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff")),
                new(new Guid("00000000-0000-0000-0000-000000000001"))
            );
        yield return () => new DapperCase<DapperStringId>("string", "TEXT", new("alpha"), new("beta"));
        yield return () =>
            new DapperCase<DapperUlidId>(
                "Ulid",
                "BLOB",
                new(Ulid.New(1_700_000_000_000L, new byte[10])),
                new(Ulid.New(1_700_000_001_000L, new byte[10]))
            );
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_RoundTripsThroughDapperAsParameterAndResultColumn(
        DapperCase testCase,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);

        await testCase.RunAsync(connection, cancellationToken);
    }
}
