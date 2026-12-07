namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// An ID of every supported backing type (the Ulid is covered separately, Orleans has no codec for it) through the real Orleans
/// serializer: the bytes equal those of the raw value, the ID survives a round trip as top-level value, member of a
/// <c>[GenerateSerializer]</c> type, collection element and dictionary key, and the copier returns the value.
/// </summary>
public class OrleansRoundTripTests
{
    private static readonly IServiceProvider Services = OrleansSerializers.Create();

    public static IEnumerable<Func<OrleansCase>> Cases()
    {
        yield return () => new OrleansCase<OrleansByteId, byte>("byte", new(42), 42);
        yield return () => new OrleansCase<OrleansSByteId, sbyte>("sbyte", new(-5), -5);
        yield return () => new OrleansCase<OrleansShortId, short>("short", new(-300), -300);
        yield return () => new OrleansCase<OrleansUShortId, ushort>("ushort", new(60_000), 60_000);
        yield return () => new OrleansCase<OrleansIntId, int>("int", new(42), 42);
        yield return () => new OrleansCase<OrleansUIntId, uint>("uint", new(4_000_000_000), 4_000_000_000);
        yield return () => new OrleansCase<OrleansLongId, long>("long", new(-5_000_000_000L), -5_000_000_000L);
        yield return () =>
            new OrleansCase<OrleansULongId, ulong>(
                "ulong",
                new(18_000_000_000_000_000_000UL),
                18_000_000_000_000_000_000UL
            );
        yield return () =>
            new OrleansCase<OrleansGuidId, Guid>(
                "Guid",
                new(new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff")),
                new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff")
            );
        yield return () => new OrleansCase<OrleansStringId, string>("string", new("alpha"), "alpha");
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_WritesTheBytesOfTheRawValue(OrleansCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        var pairs = testCase.Compare(Services);

        foreach (var (id, raw) in pairs)
        {
            _ = await Assert.That(id).IsEqualTo(raw);
        }

        // Guard against a vacuous comparison: the ID is written, not nothing.
        _ = await Assert.That(pairs[0].Id).IsNotEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_RoundTripsAsTopLevelMemberElementAndKey(
        OrleansCase testCase,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.RoundTrips(Services)).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_IsCopiedByTheCopier(OrleansCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.Copies(Services)).IsTrue();
    }

    // Measured: the ID is written as the raw value, also where the declared type is not the ID. The type of the ID is not part of
    // the bytes then, so an object that holds an ID comes back as the raw value. Orleans would write the type for any other struct.
    [Test]
    public async Task Id_InMemberOfTypeObject_ComesBackAsTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var back = OrleansSerializers.Back<object>(Services, new OrleansIntId(7));

        _ = await Assert.That(back).IsTypeOf<int>();
        _ = await Assert.That(back).IsEqualTo(7);
    }

    [Test]
    public async Task Id_RawStringNull_IsRefusedByTheNonNullableId(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = OrleansSerializers.Bytes<string?>(Services, null);

        _ = await Assert
            .That(() =>
                Services.GetRequiredService<Orleans.Serialization.Serializer<OrleansStringId>>().Deserialize(bytes)
            )
            .Throws<ArgumentNullException>();
    }
}
