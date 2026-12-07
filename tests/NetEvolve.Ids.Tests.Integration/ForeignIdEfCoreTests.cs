namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids.Tests.Integration.Domain;

/// <summary>
/// The EF Core integration for IDs of a project that does not reference EF Core: the model maps them like the raw value, and
/// queries and the round trip work.
/// </summary>
public class ForeignIdEfCoreTests
{
    [Test]
    public async Task DomainProject_ReferencesNoEntityFrameworkCoreAndGeneratesNoConverter()
    {
        var domain = typeof(ForeignOrderId).Assembly;

        _ = await Assert
            .That(
                domain
                    .GetReferencedAssemblies()
                    .Where(a => a.Name!.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal))
            )
            .IsEmpty();
        _ = await Assert.That(typeof(ForeignOrderId).GetNestedType("EfCoreValueConverter")).IsNull();
    }

    [Test]
    [Arguments(nameof(ForeignIdRow.Id), nameof(ForeignRawRow.Id))]
    [Arguments(nameof(ForeignIdRow.Parent), nameof(ForeignRawRow.Parent))]
    [Arguments(nameof(ForeignIdRow.Customer), nameof(ForeignRawRow.Customer))]
    [Arguments(nameof(ForeignIdRow.Code), nameof(ForeignRawRow.Code))]
    [Arguments(nameof(ForeignIdRow.Related), nameof(ForeignRawRow.Related))]
    public async Task Model_MapsTheIdLikeTheRawValue(
        string idProperty,
        string rawProperty,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await OpenAsync(cancellationToken);
        await using var context = Create(connection);

        var id = context.Model.FindEntityType(typeof(ForeignIdRow))!.FindProperty(idProperty)!;
        var raw = context.Model.FindEntityType(typeof(ForeignRawRow))!.FindProperty(rawProperty)!;

        _ = await Assert.That(id.GetColumnType()).IsEqualTo(raw.GetColumnType());
        _ = await Assert.That(id.IsNullable).IsEqualTo(raw.IsNullable);
        _ = await Assert.That(id.IsPrimitiveCollection).IsEqualTo(raw.IsPrimitiveCollection);
    }

    [Test]
    public async Task Model_MapsTheUlidAsItsBytes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await OpenAsync(cancellationToken);
        await using var context = Create(connection);

        var trace = context.Model.FindEntityType(typeof(ForeignIdRow))!.FindProperty(nameof(ForeignIdRow.Trace))!;

        _ = await Assert.That(trace.GetValueConverter()!.ProviderClrType).IsEqualTo(typeof(byte[]));
        _ = await Assert.That(trace.GetColumnType()).IsEqualTo("BLOB");
    }

    [Test]
    public async Task Row_RoundTripsAndIsFoundByTheId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var customer = new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff");
        var trace = Ulid.New(1_700_000_000_000L, new byte[10]);
        await using var connection = await OpenAsync(cancellationToken);
        await using (var context = Create(connection))
        {
            _ = await context.Database.EnsureCreatedAsync(cancellationToken);
            _ = context.Rows.Add(
                new ForeignIdRow
                {
                    Id = new(7),
                    Customer = new(customer),
                    Code = new("alpha"),
                    Trace = new(trace),
                    Related = [new(1), new(2)],
                }
            );
            // The same row with raw values: both tables hold the same stored values.
            _ = context.RawRows.Add(
                new ForeignRawRow
                {
                    Id = 7,
                    Customer = customer,
                    Code = "alpha",
                    Related = [1, 2],
                }
            );
            _ = await context.SaveChangesAsync(cancellationToken);
        }

        await using var query = Create(connection);
        var id = new ForeignOrderId(7);
        var row = await query.Rows.SingleAsync(r => r.Id == id, cancellationToken);

        _ = await Assert.That(row.Customer.Value).IsEqualTo(customer);
        _ = await Assert.That(row.Code.Value).IsEqualTo("alpha");
        _ = await Assert.That(row.Trace.Value).IsEqualTo(trace);
        _ = await Assert.That(row.Parent).IsNull();
        _ = await Assert.That(row.Related.Select(r => r.Value)).IsEquivalentTo([1, 2]);
        var stored = await query
            .Database.SqlQueryRaw<string>("SELECT Customer || Code || Related AS Value FROM Rows")
            .SingleAsync(cancellationToken);
        var rawStored = await query
            .Database.SqlQueryRaw<string>("SELECT Customer || Code || Related AS Value FROM RawRows")
            .SingleAsync(cancellationToken);
        _ = await Assert.That(stored).IsEqualTo(rawStored);
    }

    private static async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static ForeignIdContext Create(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<ForeignIdContext>().UseSqlite(connection).Options);
}
