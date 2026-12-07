namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.Data.Sqlite;

/// <summary>One ID type that round-trips through Dapper.</summary>
public abstract class DapperCase(string name)
{
    public override string ToString() => name;

    public abstract Task RunAsync(SqliteConnection connection, CancellationToken cancellationToken);
}
