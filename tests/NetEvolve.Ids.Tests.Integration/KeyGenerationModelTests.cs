namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

/// <summary>Needs no database: what EF Core decides for a HiLo or sequence key of an ID type is visible in the model.</summary>
public class KeyGenerationModelTests
{
    private static KeyGenerationContext CreateOffline(Provider provider) =>
        provider == Provider.SqlServer
            ? new SqlServerKeyGenerationContext(
                new DbContextOptionsBuilder<SqlServerKeyGenerationContext>()
                    .UseSqlServer("Server=offline;Database=ids;User Id=sa;Password=unused")
                    .Options
            )
            : new PostgreSqlKeyGenerationContext(
                new DbContextOptionsBuilder<PostgreSqlKeyGenerationContext>()
                    .UseNpgsql("Host=offline;Database=ids;Username=ids;Password=unused")
                    .Options
            );

    private static IProperty KeyOf<TEntity>(KeyGenerationContext context) =>
        context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(TEntity))!.FindProperty("Id")!;

    private static bool IsSequenceHiLo(Provider provider, IProperty property) =>
        provider == Provider.SqlServer
            ? SqlServerPropertyExtensions.GetValueGenerationStrategy(property)
                == SqlServerValueGenerationStrategy.SequenceHiLo
            : NpgsqlPropertyExtensions.GetValueGenerationStrategy(property)
                == NpgsqlValueGenerationStrategy.SequenceHiLo;

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public async Task HiLo_KeyIsGeneratedOnAddByTheHiLoGenerator(Provider provider)
    {
        await using var context = CreateOffline(provider);

        foreach (
            var property in new[] { KeyOf<HiLoKey<ProviderIntId>>(context), KeyOf<HiLoKey<ProviderLongId>>(context) }
        )
        {
            _ = await Assert.That(property.ValueGenerated).IsEqualTo(ValueGenerated.OnAdd);
            // Set by UseHiLo: EF Core takes blocks of values from the sequence and generates the ID on the client.
            _ = await Assert.That(IsSequenceHiLo(provider, property)).IsTrue();
        }
    }

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public async Task Sequence_KeyIsGeneratedOnAddByTheDatabase(Provider provider)
    {
        await using var context = CreateOffline(provider);

        foreach (
            var property in new[]
            {
                KeyOf<SequenceKey<ProviderIntId>>(context),
                KeyOf<SequenceKey<ProviderLongId>>(context),
            }
        )
        {
            _ = await Assert.That(property.ValueGenerated).IsEqualTo(ValueGenerated.OnAdd);
            _ = await Assert.That(property.GetDefaultValueSql()).IsNotNull();
        }
    }
}
