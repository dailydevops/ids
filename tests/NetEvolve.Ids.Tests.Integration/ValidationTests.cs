namespace NetEvolve.Ids.Tests.Integration;

using System.Data.Common;
using ByteAether.Ulid;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids.Xample.Domain;

/// <summary>
/// IDs with a <c>Validate</c> method: every serializer rejects with the exception of its library, a database read accepts
/// what is stored.
/// </summary>
public class ValidationTests
{
    static ValidationTests() => IdDapperTypeHandlerRegistration.AddNetEvolveIdsTestsIntegrationIdTypeHandlers();

    public static IEnumerable<Func<ValidationCase>> Cases()
    {
        yield return () =>
            new ValidationCase<ValidatedIds.IntValidatedId, int>(
                "int",
                new ValidatedIds.IntValidatedId.EfCoreValueConverter(),
                0,
                0,
                ValidatedIds.IntValidatedId.Unknown
            );
        yield return () =>
            new ValidationCase<ValidatedIds.StringValidatedId, string>(
                "string",
                new ValidatedIds.StringValidatedId.EfCoreValueConverter(),
                "ab",
                "ab",
                ValidatedIds.StringValidatedId.Unknown
            );
        yield return () =>
            new ValidationCase<ValidatedIds.GuidValidatedId, Guid>(
                "Guid",
                new ValidatedIds.GuidValidatedId.EfCoreValueConverter(),
                Guid.Empty,
                Guid.Empty,
                ValidatedIds.GuidValidatedId.Unknown
            );
        yield return () =>
            new ValidationCase<ValidatedIds.UlidValidatedId, Ulid>(
                "Ulid",
                new ValidatedIds.UlidValidatedId.EfCoreValueConverter(),
                default,
                new byte[16],
                ValidatedIds.UlidValidatedId.Unknown
            );
        yield return () =>
            new ValidationCase<ForeignValidatedId, int>(
                "foreign",
                new global::NetEvolve.Ids.ForeignIds.NetEvolve_Ids_Xample_Domain_ForeignValidatedId.EfCoreValueConverter(),
                0,
                0,
                ForeignValidatedId.Unknown,
                local: false
            );
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Serializers_RejectWithTheExceptionOfTheirLibrary(ValidationCase testCase)
    {
        ArgumentNullException.ThrowIfNull(testCase);

        foreach (var (reader, expected, thrown) in testCase.CheckedReads())
        {
            _ = await Assert.That(thrown).IsNotNull().Because(reader);
            _ = await Assert.That(thrown!.GetType().IsAssignableTo(expected)).IsTrue().Because($"{reader}: {thrown}");
            _ = await Assert.That(thrown.ToString()).Contains(ValidatedIds.Message).Because(reader);
        }
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task PresetInstance_WhichValidateRejects_RoundTrips(ValidationCase testCase)
    {
        ArgumentNullException.ThrowIfNull(testCase);

        foreach (var (reader, expected, read) in testCase.PresetRoundTrips())
        {
            _ = await Assert.That(read).IsEqualTo(expected).Because(reader);
        }
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task EfCoreConverter_AcceptsTheStoredValue(ValidationCase testCase)
    {
        ArgumentNullException.ThrowIfNull(testCase);

        var (read, stored) = testCase.DatabaseRead();

        _ = await Assert.That(read).IsEqualTo(stored);
    }

    [Test]
    public async Task Dapper_AcceptsTheStoredValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);

        _ = await Assert
            .That((await connection.QuerySingleAsync<ValidatedIds.IntValidatedId>("SELECT 0")).Value)
            .IsEqualTo(0);
        _ = await Assert.That((await connection.QuerySingleAsync<ForeignValidatedId>("SELECT 0")).Value).IsEqualTo(0);

        // A pre-set instance as parameter and result.
        var local = ValidatedIds.IntValidatedId.Unknown;
        _ = await Assert
            .That(await connection.QuerySingleAsync<ValidatedIds.IntValidatedId>("SELECT @local", new { local }))
            .IsEqualTo(local);
        var foreign = ForeignValidatedId.Unknown;
        _ = await Assert
            .That(await connection.QuerySingleAsync<ForeignValidatedId>("SELECT @foreign", new { foreign }))
            .IsEqualTo(foreign);
    }

    // The TryCreate of the user replaces the generated one; the referencing project still has to see the hook.
    [Test]
    public async Task ForeignIdWithOwnTryCreate_AcceptsTheStoredValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        var converter =
            new global::NetEvolve.Ids.ForeignIds.NetEvolve_Ids_Xample_Domain_ForeignTryCreateId.EfCoreValueConverter();

        var read = (ForeignTryCreateId)converter.ConvertFromProvider(0)!;
        var queried = await connection.QuerySingleAsync<ForeignTryCreateId>("SELECT 0");

        _ = await Assert.That(read.Value).IsEqualTo(0);
        _ = await Assert.That(queried.Value).IsEqualTo(0);
    }

    // EF Core creates temporary negative keys through the converter; they must pass Validate by.
    [Test]
    public async Task IdentityKey_IsAddedSavedAndReadBack(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        var options = new DbContextOptionsBuilder<ValidationContext>().UseSqlite(connection).Options;

        await RoundTrip(options, cancellationToken);
    }

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public async Task ServerDatabase_IdentityKey_IsAddedSavedAndReadBack(
        Provider provider,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // A database of its own, so the table does not meet the ones of the other tests.
        var connectionString = new DbConnectionStringBuilder
        {
            ConnectionString = await ProviderDatabases.ConnectionStringAsync(provider, cancellationToken),
            ["Database"] = "validation",
        }.ConnectionString;
        var builder = new DbContextOptionsBuilder<ValidationContext>();
        _ =
            provider == Provider.SqlServer
                ? builder.UseSqlServer(connectionString)
                : builder.UseNpgsql(connectionString);

        await RoundTrip(builder.Options, cancellationToken);
    }

    private static async Task RoundTrip(
        DbContextOptions<ValidationContext> options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var context = new ValidationContext(options);
        _ = await context.Database.EnsureCreatedAsync(cancellationToken);
        var row = new ValidationRow { Code = new("abc"), Foreign_ = new(1) };

        _ = context.ValidatedRows.Add(row);
        _ = await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
        var stored = await context.ValidatedRows.SingleAsync(cancellationToken);

        _ = await Assert.That(row.Id.Value).IsGreaterThanOrEqualTo(1);
        _ = await Assert.That(stored.Id).IsEqualTo(row.Id);
    }
}
