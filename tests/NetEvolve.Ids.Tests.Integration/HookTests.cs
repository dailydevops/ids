namespace NetEvolve.Ids.Tests.Integration;

using System.Data.Common;
using System.Text.Json;
using ByteAether.Ulid;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids.Xample.Domain;

/// <summary>
/// IDs with a <c>NormalizeInput</c> method: every serializer goes through it, a database read returns the stored value.
/// </summary>
public class HookTests
{
    static HookTests() => IdDapperTypeHandlerRegistration.AddNetEvolveIdsTestsIntegrationIdTypeHandlers();

    public static IEnumerable<Func<HookCase>> Cases()
    {
        yield return () =>
            new HookCase<HookIds.ByteHookId, byte>(
                "byte",
                new HookIds.ByteHookId.EfCoreValueConverter(),
                1,
                (byte)1,
                2
            );
        yield return () =>
            new HookCase<HookIds.SByteHookId, sbyte>(
                "sbyte",
                new HookIds.SByteHookId.EfCoreValueConverter(),
                1,
                (sbyte)1,
                2
            );
        yield return () =>
            new HookCase<HookIds.ShortHookId, short>(
                "short",
                new HookIds.ShortHookId.EfCoreValueConverter(),
                1,
                (short)1,
                2
            );
        yield return () =>
            new HookCase<HookIds.UShortHookId, ushort>(
                "ushort",
                new HookIds.UShortHookId.EfCoreValueConverter(),
                1,
                (ushort)1,
                2
            );
        yield return () =>
            new HookCase<HookIds.IntHookId, int>("int", new HookIds.IntHookId.EfCoreValueConverter(), 1, 1, 2);
        yield return () =>
            new HookCase<HookIds.UIntHookId, uint>("uint", new HookIds.UIntHookId.EfCoreValueConverter(), 1, 1U, 2);
        yield return () =>
            new HookCase<HookIds.LongHookId, long>("long", new HookIds.LongHookId.EfCoreValueConverter(), 1, 1L, 2);
        yield return () =>
            new HookCase<HookIds.ULongHookId, ulong>(
                "ulong",
                new HookIds.ULongHookId.EfCoreValueConverter(),
                1,
                1UL,
                2
            );
        yield return () =>
            new HookCase<HookIds.GuidHookId, Guid>(
                "Guid",
                new HookIds.GuidHookId.EfCoreValueConverter(),
                Guid.Empty,
                Guid.Empty,
                Guid.AllBitsSet
            );
        yield return () =>
            new HookCase<HookIds.StringHookId, string>(
                "string",
                new HookIds.StringHookId.EfCoreValueConverter(),
                "abc",
                "abc",
                "ABC"
            );
        yield return () =>
            new HookCase<HookIds.UlidHookId, Ulid>(
                "Ulid",
                new HookIds.UlidHookId.EfCoreValueConverter(),
                default,
                new byte[16],
                Ulid.New(1_700_000_000_000L, new byte[10])
            );
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task EfCoreConverter_ReadsTheStoredValueAsItIs(HookCase testCase)
    {
        ArgumentNullException.ThrowIfNull(testCase);

        var (stored, raw) = testCase.DatabaseRead();

        _ = await Assert.That(stored).IsEqualTo(raw);
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task SerializersAndTypeConverter_Normalize(HookCase testCase)
    {
        ArgumentNullException.ThrowIfNull(testCase);

        foreach (var (reader, value) in testCase.CheckedReads())
        {
            _ = await Assert.That(value).IsEqualTo(testCase.Expected).Because(reader);
        }
    }

    [Test]
    public async Task Dapper_ReadsTheStoredValueAsItIs(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        var guid = "00000000-0000-0000-0000-000000000000";

        _ = await Assert.That((await connection.QuerySingleAsync<HookIds.IntHookId>("SELECT 1")).Value).IsEqualTo(1);
        _ = await Assert
            .That((await connection.QuerySingleAsync<HookIds.StringHookId>("SELECT 'abc'")).Value)
            .IsEqualTo("abc");
        _ = await Assert
            .That((await connection.QuerySingleAsync<HookIds.GuidHookId>($"SELECT '{guid}'")).Value)
            .IsEqualTo(Guid.Empty);
        _ = await Assert
            .That((await connection.QuerySingleAsync<HookIds.UlidHookId>("SELECT zeroblob(16)")).Value)
            .IsEqualTo(default(Ulid));
        // The domain project references no Dapper: the handler of this project reaches the private constructor.
        _ = await Assert
            .That((await connection.QuerySingleAsync<ForeignNormalizedId>("SELECT 'abc'")).Value)
            .IsEqualTo("abc");
    }

    [Test]
    public async Task ForeignEfCoreConverter_ReadsTheStoredValueAsItIs(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        var options = new DbContextOptionsBuilder<HookContext>().UseSqlite(connection).Options;
        await using var context = new HookContext(options);
        _ = await context.Database.EnsureCreatedAsync(cancellationToken);
        _ = await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Rows (Id, Code, Foreign_) VALUES (1, 'abc', 'def')",
            cancellationToken
        );

        var row = await context.Rows.SingleAsync(cancellationToken);

        _ = await Assert.That(row.Id.Value).IsEqualTo(1);
        _ = await Assert.That(row.Code.Value).IsEqualTo("abc");
        _ = await Assert.That(row.Foreign_.Value).IsEqualTo("def");
    }

    // EF Core creates temporary negative keys through the converter; they must pass the hook by.
    [Test]
    public async Task IdentityKey_IsSavedAndReadBack(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        var options = new DbContextOptionsBuilder<HookContext>().UseSqlite(connection).Options;
        await using var context = new HookContext(options);
        _ = await context.Database.EnsureCreatedAsync(cancellationToken);
        var row = new HookRow { Code = new("abc"), Foreign_ = new("def") };

        _ = context.Rows.Add(row);
        _ = await context.SaveChangesAsync(cancellationToken);

        _ = await Assert.That(row.Id.Value).IsEqualTo(1);
    }

    [Test]
    [Arguments(Provider.SqlServer)]
    [Arguments(Provider.PostgreSql)]
    public async Task ServerDatabase_SavesIdentityKeysAndReadsStoredValuesAsTheyAre(
        Provider provider,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // A database of its own, so the table does not meet the ones of the other tests.
        var connectionString = new DbConnectionStringBuilder
        {
            ConnectionString = await ProviderDatabases.ConnectionStringAsync(provider, cancellationToken),
            ["Database"] = "hooks",
        }.ConnectionString;
        var builder = new DbContextOptionsBuilder<HookContext>();
        _ =
            provider == Provider.SqlServer
                ? builder.UseSqlServer(connectionString)
                : builder.UseNpgsql(connectionString);
        await using var context = new HookContext(builder.Options);
        _ = await context.Database.EnsureCreatedAsync(cancellationToken);
        var row = new HookRow { Code = new("abc"), Foreign_ = new("def") };
        _ = context.Rows.Add(row);
        _ = await context.SaveChangesAsync(cancellationToken);
        _ = await context.Rows.ExecuteUpdateAsync(
            set =>
                set.SetProperty(
                        r => r.Code,
                        new HookIds.StringHookId.EfCoreValueConverter().ConvertFromProviderTyped("abc")
                    )
                    .SetProperty(r => r.Foreign_, row.Foreign_),
            cancellationToken
        );
        context.ChangeTracker.Clear();

        var stored = await context.Rows.SingleAsync(cancellationToken);

        _ = await Assert.That(stored.Id.Value).IsEqualTo(row.Id.Value);
        _ = await Assert.That(stored.Code.Value).IsEqualTo("abc");
        _ = await Assert.That(stored.Foreign_.Value).IsEqualTo("DEF");
    }

    [Test]
    public async Task ReadingWithAHook_AllocatesAsMuchAsWithout()
    {
        var hooked = new HookIds.IntHookId.EfCoreValueConverter().ConvertFromProviderTyped;
        var plain = new ProviderIntId.EfCoreValueConverter().ConvertFromProviderTyped;
        var hookedHandler = new HookIds.IntHookId.DapperTypeHandler();
        var plainHandler = new ProviderIntId.DapperTypeHandler();
        object boxed = 5;

        _ = await Assert.That(Allocated(() => _ = hooked(5))).IsEqualTo(Allocated(() => _ = plain(5)));
        _ = await Assert
            .That(Allocated(() => _ = hookedHandler.Parse(boxed)))
            .IsEqualTo(Allocated(() => _ = plainHandler.Parse(boxed)));
        _ = await Assert
            .That(Allocated(() => _ = JsonSerializer.Deserialize<HookIds.IntHookId>("5")))
            .IsEqualTo(Allocated(() => _ = JsonSerializer.Deserialize<ProviderIntId>("5")));
    }

    private static long Allocated(Action action)
    {
        for (var i = 0; i < 100; i++)
        {
            action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            action();
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
