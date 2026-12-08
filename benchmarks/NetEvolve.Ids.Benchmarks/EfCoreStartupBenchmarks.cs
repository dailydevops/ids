namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Builds a fresh EF Core model with 200 ID properties (20 entity types, 10 IDs each) and runs one insert and one query per
/// entity type. Measures what a process pays once at startup, mostly the type mappings and comparers EF Core creates per property.
/// </summary>
public class EfCoreStartupBenchmarks
#pragma warning restore CA1515
{
    // A field, not a constant: both the inserted key and the queried key are sent as parameters.
    private readonly int _key = 1;

    /// <summary>Creates the context, the schema, inserts one row per entity type and queries it back.</summary>
    [Benchmark]
    public int ModelInsertAndQuery()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new StartupContext(connection);
        _ = context.Database.EnsureCreated();

        for (var entityType = 0; entityType < StartupContext.EntityTypes; entityType++)
        {
            var row = new Dictionary<string, object> { ["Id"] = _key };
            for (var property = 0; property < StartupContext.PropertiesPerEntityType; property++)
            {
                row[StartupContext.PropertyName(property)] = NewValue(property);
            }

            _ = context.Set<Dictionary<string, object>>(StartupContext.EntityName(entityType)).Add(row);
        }

        _ = context.SaveChanges();

        var found = 0;
        for (var entityType = 0; entityType < StartupContext.EntityTypes; entityType++)
        {
            found += context
                .Set<Dictionary<string, object>>(StartupContext.EntityName(entityType))
                .Where(e => EF.Property<int>(e, "Id") == _key)
                .AsNoTracking()
                .ToList()
                .Count;
        }

        return found;
    }

    private static object NewValue(int property) =>
        (property % 5) switch
        {
            0 => new IntId(1),
            1 => new LongId(1),
            2 => new GuidId(new Guid(1, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1])),
            3 => new StringId("order-2024-0000001-eu-west-1"),
            _ => new UlidId(ByteAether.Ulid.Ulid.New()),
        };
}
