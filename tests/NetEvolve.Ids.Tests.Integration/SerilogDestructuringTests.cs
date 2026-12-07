namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;
using Serilog;

/// <summary>
/// The destructuring helper through the real Serilog: the destructured output of a type that uses IDs equals the output of
/// the same type with raw values. The last two tests record what the helper cannot change.
/// </summary>
public class SerilogDestructuringTests
{
    private static readonly Guid _guid = new("7f9619ff-8b86-d011-b42d-00c04fc964ff");
    private static readonly Ulid _ulid = Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);

    [Test]
    public async Task Destructure_TypeWithIds_EqualsTheTypeWithRawValues(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var order = new SerilogOrder(
            new(_guid),
            new(7),
            new(8),
            new("alpha"),
            new(_ulid),
            [new(1), new(2)],
            [new(3), null],
            new Dictionary<string, SerilogLineId> { ["a"] = new(4) }
        );
        var raw = new SerilogRawOrder(
            _guid,
            7,
            8,
            "alpha",
            _ulid,
            [1, 2],
            [3, null],
            new Dictionary<string, int> { ["a"] = 4 }
        );

        _ = await Assert.That(Log("{@Order}", order)).IsEqualTo(Log("{@Order}", raw));
    }

    [Test]
    public async Task Destructure_NullableIdWithoutValue_EqualsNullableRaw(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var order = new SerilogOrder(
            new(_guid),
            new(7),
            null,
            new("alpha"),
            new(_ulid),
            [],
            [],
            new Dictionary<string, SerilogLineId>()
        );
        var raw = new SerilogRawOrder(_guid, 7, null, "alpha", _ulid, [], [], new Dictionary<string, int>());

        _ = await Assert.That(Log("{@Order}", order)).IsEqualTo(Log("{@Order}", raw));
    }

    [Test]
    public async Task Destructure_IdAsTopLevelValue_EqualsRaw(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(Log("{@Id}", new SerilogLineId(7))).IsEqualTo(Log("{@Id}", 7));
        _ = await Assert.That(Log("{@Id}", (SerilogLineId?)new SerilogLineId(7))).IsEqualTo(Log("{@Id}", 7));
        _ = await Assert.That(Log("{@Id}", new SerilogOrderId(_guid))).IsEqualTo(Log("{@Id}", _guid));
        _ = await Assert.That(Log("{@Id}", new SerilogCodeId("alpha"))).IsEqualTo(Log("{@Id}", "alpha"));
        _ = await Assert.That(Log("{@Id}", new SerilogTraceId(_ulid))).IsEqualTo(Log("{@Id}", _ulid));
    }

    [Test]
    public async Task Destructure_CollectionOfIds_EqualsRaw(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert
            .That(Log("{@Ids}", new List<SerilogLineId> { new(1), new(2) }))
            .IsEqualTo(Log("{@Ids}", new List<int> { 1, 2 }));
        _ = await Assert
            .That(Log("{@Ids}", new SerilogLineId?[] { new SerilogLineId(1), null }))
            .IsEqualTo(Log("{@Ids}", new int?[] { 1, null }));
        _ = await Assert
            .That(Log("{@Ids}", new Dictionary<string, SerilogLineId> { ["a"] = new(1) }))
            .IsEqualTo(Log("{@Ids}", new Dictionary<string, int> { ["a"] = 1 }));
    }

    // Serilog hands a value without @ to no destructuring policy: an ID is written as its text, a raw int as a number.
    [Test]
    public async Task Scalar_IdWithoutDestructuringOperator_IsStillWrittenAsText(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(Log("{LineId}", new SerilogLineId(7))).IsEqualTo("LineId=\"7\"");
        _ = await Assert.That(Log("{LineId}", 7)).IsEqualTo("LineId=7");
    }

    // Serilog writes a dictionary as an object only when the key type is one of its own scalar types; an ID is not.
    [Test]
    public async Task Destructure_DictionaryWithIdKey_DiffersFromRawKey(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var withIds = Log("{@Map}", new Dictionary<SerilogLineId, string> { [new(1)] = "a" });
        var raw = Log("{@Map}", new Dictionary<int, string> { [1] = "a" });

        _ = await Assert.That(raw).IsEqualTo("Map={\"1\":\"a\"}");
        _ = await Assert.That(withIds).IsEqualTo("Map=[{\"Key\":1,\"Value\":\"a\"}]");
    }

    private static string Log(string template, object value)
    {
        var sink = new SerilogCapturingSink();
        using var logger = new LoggerConfiguration()
            .Destructure.DestructureNetEvolveIdsTestsIntegrationIds()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information(template, value);

        return sink.Rendered.Single();
    }
}
