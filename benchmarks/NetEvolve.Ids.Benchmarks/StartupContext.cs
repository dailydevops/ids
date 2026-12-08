namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// A context whose model has <see cref="EntityTypes"/> entity types with <see cref="PropertiesPerEntityType"/> ID properties each.
/// It has its own internal service provider, so every instance builds the model and the type mappings from scratch.
/// </summary>
internal sealed class StartupContext(SqliteConnection connection) : DbContext
{
    internal const int EntityTypes = 20;
    internal const int PropertiesPerEntityType = 10;

    internal static string EntityName(int entityType) => "Entity" + entityType;

    internal static string PropertyName(int property) => "P" + property;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder
            .UseSqlite(connection)
            // One provider per context is the point: the model and the type mappings are not reused from an earlier one.
            .EnableServiceProviderCaching(false)
            .ConfigureWarnings(w => w.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning));

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureNetEvolveIdsBenchmarksIds();

    // Property bag entity types, so 200 ID properties need no 200 members. The IDs cycle through all backing types.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        for (var entityType = 0; entityType < EntityTypes; entityType++)
        {
            _ = modelBuilder.SharedTypeEntity<Dictionary<string, object>>(EntityName(entityType), builder =>
            {
                _ = builder.IndexerProperty<int>("Id");
                _ = builder.HasKey("Id");
                for (var property = 0; property < PropertiesPerEntityType; property++)
                {
                    var name = PropertyName(property);
                    switch (property % 5)
                    {
                        case 0:
                            _ = builder.IndexerProperty<IntId>(name);
                            break;
                        case 1:
                            _ = builder.IndexerProperty<LongId>(name);
                            break;
                        case 2:
                            _ = builder.IndexerProperty<GuidId>(name);
                            break;
                        case 3:
                            _ = builder.IndexerProperty<StringId>(name);
                            break;
                        default:
                            _ = builder.IndexerProperty<UlidId>(name);
                            break;
                    }
                }
            });
        }
    }
}
