namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>
/// An ID of every supported backing type (the Ulid is covered separately, MessagePack has no formatter for it) through the real
/// MessagePack: the bytes equal those of the raw value, the ID survives a round trip as property, top-level value, collection
/// element and dictionary key, and it allocates no more than the raw value. Each case runs through the attribute path and
/// through the registration of <c>Add{Assembly}IdFormatters</c>.
/// </summary>
public class MessagePackRoundTripTests
{
    public static IEnumerable<Func<(MessagePackCase, bool)>> Cases()
    {
        foreach (var registered in new[] { false, true })
        {
            yield return () => (new MessagePackCase<MessagePackByteId, byte>("byte", new(42), 42), registered);
            yield return () => (new MessagePackCase<MessagePackSByteId, sbyte>("sbyte", new(-5), -5), registered);
            yield return () => (new MessagePackCase<MessagePackShortId, short>("short", new(-300), -300), registered);
            yield return () =>
                (new MessagePackCase<MessagePackUShortId, ushort>("ushort", new(60_000), 60_000), registered);
            yield return () => (new MessagePackCase<MessagePackIntId, int>("int", new(42), 42), registered);
            yield return () =>
                (new MessagePackCase<MessagePackUIntId, uint>("uint", new(4_000_000_000), 4_000_000_000), registered);
            yield return () =>
                (
                    new MessagePackCase<MessagePackLongId, long>("long", new(-5_000_000_000L), -5_000_000_000L),
                    registered
                );
            yield return () =>
                (
                    new MessagePackCase<MessagePackULongId, ulong>(
                        "ulong",
                        new(18_000_000_000_000_000_000UL),
                        18_000_000_000_000_000_000UL
                    ),
                    registered
                );
            yield return () =>
                (
                    new MessagePackCase<MessagePackGuidId, Guid>(
                        "Guid",
                        new(new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff")),
                        new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff")
                    ),
                    registered
                );
            yield return () =>
                (new MessagePackCase<MessagePackStringId, string>("string", new("alpha"), "alpha"), registered);
        }
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_WritesTheBytesOfTheRawValue(
        MessagePackCase testCase,
        bool registered,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        var pairs = testCase.Compare(MessagePackCase.Options(registered));

        foreach (var (id, raw) in pairs)
        {
            _ = await Assert.That(id).IsEqualTo(raw);
        }

        // Guard against a vacuous comparison: the ID is the bare value, not nil, an empty map or an array of members.
        _ = await Assert.That(pairs[0].Id).IsNotEqualTo("C0");
        _ = await Assert.That(pairs[0].Id).IsNotEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_RoundTripsAsPropertyTopLevelElementAndKey(
        MessagePackCase testCase,
        bool registered,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.RoundTrips(MessagePackCase.Options(registered))).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_AllocatesNoMoreThanTheRawValue(
        MessagePackCase testCase,
        bool registered,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        var bytes = testCase.Allocations(MessagePackCase.Options(registered));

        _ = await Assert.That(bytes[0]).IsLessThanOrEqualTo(bytes[1]);
        _ = await Assert.That(bytes[2]).IsLessThanOrEqualTo(bytes[3]);
    }

    [Test]
    public async Task Id_WithoutAttributeLookupAndRegistration_IsNotRegistered(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Exactly the options of the registration path, without the registration.
        var options = MessagePackSerializerOptions.Standard.WithResolver(
            MessagePack.Resolvers.CompositeResolver.Create(
                MessagePack.Resolvers.BuiltinResolver.Instance,
                MessagePack.Resolvers.DynamicGenericResolver.Instance,
                MessagePack.Resolvers.DynamicObjectResolver.Instance
            )
        );

        var exception = await Assert
            .That(() => MessagePackSerializer.Serialize(new MessagePackIntId(1), options))
            .Throws<MessagePackSerializationException>();

        _ = await Assert.That(exception!.InnerException).IsTypeOf<FormatterNotRegisteredException>();
    }
}
