namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using Microsoft.Data.Sqlite;

/// <summary>What the generated handlers accept from a database and what they write to a parameter.</summary>
public class DapperHandlerConversionTests
{
    // Databases return widened values for integer columns: SQLite and PostgreSQL give long or int, MSSQL gives
    // decimal for SCOPE_IDENTITY().
    [Test]
    [Arguments(5)]
    [Arguments(5L)]
    [Arguments((short)5)]
    [Arguments((byte)5)]
    [Arguments(5.0)]
    [Arguments("5")]
    public async Task Parse_IntId_AcceptsTheValuesADatabaseReturns(object value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = new DapperIntId.DapperTypeHandler().Parse(value);

        _ = await Assert.That(id).IsEqualTo(new DapperIntId(5));
    }

    [Test]
    public async Task Parse_IntId_AcceptsDecimalFromScopeIdentity(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var id = new DapperIntId.DapperTypeHandler().Parse(42m);

        _ = await Assert.That(id).IsEqualTo(new DapperIntId(42));
    }

    [Test]
    public async Task Parse_LongId_AcceptsIntAndDecimal(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var handler = new DapperLongId.DapperTypeHandler();

        _ = await Assert.That(handler.Parse(7)).IsEqualTo(new DapperLongId(7));
        _ = await Assert.That(handler.Parse(7m)).IsEqualTo(new DapperLongId(7));
    }

    [Test]
    public async Task Parse_ValueOutOfRange_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var handler = new DapperByteId.DapperTypeHandler();

        _ = await Assert.That(() => handler.Parse(300L)).Throws<OverflowException>();
    }

    [Test]
    public async Task Parse_IntId_UnsupportedType_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var handler = new DapperIntId.DapperTypeHandler();

        _ = await Assert.That(() => handler.Parse(Guid.Empty)).Throws<InvalidCastException>();
    }

    // Dapper passes DBNull for a NULL column that is read as a nullable ID on its own; the handler of a struct cannot
    // return null, so it fails loudly instead of inventing an ID (documented in the README).
    [Test]
    public async Task Parse_DBNull_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert
            .That(() => new DapperIntId.DapperTypeHandler().Parse(DBNull.Value))
            .Throws<InvalidCastException>();
        _ = await Assert
            .That(() => new DapperStringId.DapperTypeHandler().Parse(DBNull.Value))
            .Throws<InvalidCastException>();
        _ = await Assert
            .That(() => new DapperGuidId.DapperTypeHandler().Parse(DBNull.Value))
            .Throws<InvalidCastException>();
    }

    [Test]
    public async Task Parse_StringId_ConvertsTheValueToText(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var handler = new DapperStringId.DapperTypeHandler();

        _ = await Assert.That(handler.Parse("abc")).IsEqualTo(new DapperStringId("abc"));
        _ = await Assert.That(handler.Parse(12)).IsEqualTo(new DapperStringId("12"));
    }

    [Test]
    public async Task Parse_GuidId_AcceptsGuidTextAndBytes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guid = new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff");
        var handler = new DapperGuidId.DapperTypeHandler();

        _ = await Assert.That(handler.Parse(guid)).IsEqualTo(new DapperGuidId(guid));
        _ = await Assert.That(handler.Parse(guid.ToString())).IsEqualTo(new DapperGuidId(guid));
        _ = await Assert.That(handler.Parse(guid.ToByteArray())).IsEqualTo(new DapperGuidId(guid));
        _ = await Assert.That(() => handler.Parse(5)).Throws<InvalidCastException>();
    }

    [Test]
    public async Task Parse_UlidId_AcceptsUlidBytesAndText(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ulid = Ulid.New(1_700_000_000_000L, new byte[10]);
        var handler = new DapperUlidId.DapperTypeHandler();

        _ = await Assert.That(handler.Parse(ulid)).IsEqualTo(new DapperUlidId(ulid));
        _ = await Assert.That(handler.Parse(ulid.ToByteArray())).IsEqualTo(new DapperUlidId(ulid));
        _ = await Assert.That(handler.Parse(ulid.ToString())).IsEqualTo(new DapperUlidId(ulid));
        _ = await Assert.That(() => handler.Parse(5)).Throws<InvalidCastException>();
    }

    [Test]
    public async Task SetValue_Ulid_WritesTheSixteenBigEndianBytes(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ulid = Ulid.New(1_700_000_000_000L, new byte[10]);
        var parameter = new SqliteParameter();

        new DapperUlidId.DapperTypeHandler().SetValue(parameter, new DapperUlidId(ulid));

        _ = await Assert.That(parameter.DbType).IsEqualTo(System.Data.DbType.Binary);
        _ = await Assert.That((byte[])parameter.Value!).IsEquivalentTo(ulid.ToByteArray());
        _ = await Assert.That(((byte[])parameter.Value!).Length).IsEqualTo(16);
    }

    [Test]
    public async Task SetValue_Int_WritesTheRawValueAndItsDbType(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var parameter = new SqliteParameter();

        new DapperIntId.DapperTypeHandler().SetValue(parameter, new DapperIntId(9));

        _ = await Assert.That(parameter.DbType).IsEqualTo(System.Data.DbType.Int32);
        _ = await Assert.That(parameter.Value).IsEqualTo(9);
    }

    [Test]
    public async Task SetValue_DefaultStringId_WritesDbNull(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var parameter = new SqliteParameter();

        new DapperStringId.DapperTypeHandler().SetValue(parameter, DapperStringId.Empty);

        _ = await Assert.That(parameter.DbType).IsEqualTo(System.Data.DbType.String);
        _ = await Assert.That(parameter.Value).IsEqualTo(DBNull.Value);
    }
}
