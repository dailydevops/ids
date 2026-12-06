namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

public class ProviderQueryTests
{
    private static bool IsScalarComparison(ProviderQuery query) =>
        query is ProviderQuery.WhereEqual or ProviderQuery.WhereGreaterThan or ProviderQuery.WhereLessThanOrEqual;

    private static string Clause(ProviderQuery query) =>
        query switch
        {
            ProviderQuery.Join => "JOIN",
            ProviderQuery.NavigationFilterOnParentProperty => "JOIN",
            ProviderQuery.GroupBy => "GROUP BY",
            ProviderQuery.OrderByDescending => "ORDER BY",
            _ => "WHERE",
        };

    // Needs no database. A query that EF could not translate throws here, and the SQL must carry the operation itself.
    [Test]
    [MethodDataSource(typeof(Backing), nameof(Backing.Cases))]
    public async Task Query_TranslatesToSqlOnTheServer(
        Provider provider,
        Backing backing,
        ProviderQuery query,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(backing);
        await using var context = ProviderDatabases.CreateOffline(provider);

        var sql = backing.Build(context, query).ToQueryString();

        _ = await Assert.That(sql).Contains(Clause(query), StringComparison.OrdinalIgnoreCase);
    }

    [Test]
    [MethodDataSource(typeof(Backing), nameof(Backing.Cases))]
    public async Task Query_RunsOnTheDatabaseWithRawProviderParameters(
        Provider provider,
        Backing backing,
        ProviderQuery query,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(backing);
        await ProviderDatabases.EnsureSeededAsync(provider, cancellationToken);
        var recorder = new CommandRecorder();
        await using var context = await ProviderDatabases.CreateAsync(provider, cancellationToken, recorder);

        var result = await backing.RunAsync(context, query, cancellationToken);

        var (expected, ordered) = Backing.Expectation(query);
        var expectedIds = backing.Ids(expected);
        _ = await Assert
            .That(ordered ? result : [.. result.Order(StringComparer.Ordinal)])
            .IsEquivalentTo(ordered ? expectedIds : [.. expectedIds.Order(StringComparer.Ordinal)]);

        // One statement that already carries the filter, join, grouping or ordering: nothing is evaluated on the client.
        var command = await Assert.That(recorder.Commands).HasSingleItem();
        _ = await Assert.That(command!.Text).Contains(Clause(query), StringComparison.OrdinalIgnoreCase);

        // Parameters hold the raw value, never the ID struct.
        var values = command.ParameterValues.Where(v => v is not null).Select(v => v!.GetType()).ToArray();
        if (IsScalarComparison(query))
        {
            _ = await Assert.That(values).IsNotEmpty();
            _ = await Assert
                .That(values.All(t => t != backing.RawType))
                .IsTrue()
                .Because(string.Join(", ", values.Select(t => t.Name)));
        }
        else
        {
            _ = await Assert.That(values.Any(t => t.Name.StartsWith("Provider", StringComparison.Ordinal))).IsFalse();
        }
    }
}
