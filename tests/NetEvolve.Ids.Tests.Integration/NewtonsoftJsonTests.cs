namespace NetEvolve.Ids.Tests.Integration;

using System.ComponentModel;
using ByteAether.Ulid;
using Newtonsoft.Json;

/// <summary>
/// An ID with <c>[IdSupportNewtonsoftJson]</c> through the real Newtonsoft.Json: it is written and read as its raw value as
/// top-level value, property and collection element, and a JSON null is refused for a non-nullable ID and kept for a nullable one.
/// </summary>
public class NewtonsoftJsonTests
{
    private const string GuidText = "7f9619ff-8b86-d011-b42d-00c04fc964ff";

    public static IEnumerable<Func<NewtonsoftJsonCase>> Cases()
    {
        var ulid = Ulid.Parse("01ARZ3NDEKTSV4RRFFQ69G5FAV", null);
        yield return () => new NewtonsoftJsonCase<NewtonsoftJsonByteId, byte>("byte", new(42), 42);
        yield return () => new NewtonsoftJsonCase<NewtonsoftJsonSByteId, sbyte>("sbyte", new(-5), -5);
        yield return () => new NewtonsoftJsonCase<NewtonsoftJsonShortId, short>("short", new(-300), -300);
        yield return () => new NewtonsoftJsonCase<NewtonsoftJsonUShortId, ushort>("ushort", new(60_000), 60_000);
        yield return () => new NewtonsoftJsonCase<NewtonsoftJsonIntId, int>("int", new(42), 42);
        yield return () =>
            new NewtonsoftJsonCase<NewtonsoftJsonUIntId, uint>("uint", new(4_000_000_000), 4_000_000_000);
        yield return () =>
            new NewtonsoftJsonCase<NewtonsoftJsonLongId, long>("long", new(-5_000_000_000L), -5_000_000_000L);
        yield return () =>
            new NewtonsoftJsonCase<NewtonsoftJsonULongId, ulong>(
                "ulong",
                new(18_000_000_000_000_000_000UL),
                18_000_000_000_000_000_000UL
            );
        yield return () =>
            new NewtonsoftJsonCase<NewtonsoftJsonGuidId, Guid>("Guid", new(new Guid(GuidText)), new Guid(GuidText));
        yield return () => new NewtonsoftJsonCase<NewtonsoftJsonStringId, string>("string", new("alpha"), "alpha");
        // Newtonsoft.Json knows no Ulid: it is written as its text.
        yield return () =>
            new NewtonsoftJsonCase<NewtonsoftJsonUlidId, string>("Ulid", new(ulid), "01ARZ3NDEKTSV4RRFFQ69G5FAV");
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_IsWrittenAsItsRawValue(NewtonsoftJsonCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        foreach (var (id, raw) in testCase.Compare())
        {
            _ = await Assert.That(id).IsEqualTo(raw);
        }
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Id_SurvivesARoundTrip(NewtonsoftJsonCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.RoundTrips()).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Null_IsRefusedForNonNullableAndKeptForNullable(
        NewtonsoftJsonCase testCase,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.HandlesNull()).IsTrue();
    }

    [Test]
    public async Task Id_ReadsTheRawValueFromText(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(JsonConvert.DeserializeObject<NewtonsoftJsonIntId>("7")).IsEqualTo(new(7));
        _ = await Assert.That(JsonConvert.DeserializeObject<NewtonsoftJsonIntId>("\"7\"")).IsEqualTo(new(7));
        _ = await Assert
            .That(JsonConvert.DeserializeObject<NewtonsoftJsonGuidId>($"\"{GuidText}\""))
            .IsEqualTo(new(new Guid(GuidText)));
        _ = await Assert.That(() => JsonConvert.DeserializeObject<NewtonsoftJsonIntId>("\"abc\"")).Throws<Exception>();
    }

    [Test]
    public async Task Id_WithoutTheAttribute_GetsNoConverter(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(typeof(NewtonsoftJsonPlainId).GetNestedType("NewtonsoftJsonConverter")).IsNull();
        _ = await Assert
            .That(
                typeof(NewtonsoftJsonPlainId).GetCustomAttributes(typeof(JsonConverterAttribute), inherit: false).Length
            )
            .IsEqualTo(0);
        _ = await Assert.That(typeof(NewtonsoftJsonIntId).GetNestedType("NewtonsoftJsonConverter")).IsNotNull();
    }

    // Newtonsoft.Json asks no JsonConverter for the key of a dictionary: it writes the key as text and reads it through a
    // TypeConverter, which [IdSupportNewtonsoftJson] generates as well.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task DictionaryKey_SurvivesARoundTrip(NewtonsoftJsonCase testCase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(testCase);

        _ = await Assert.That(testCase.DictionaryKeyRoundTrips()).IsTrue();
    }

    [Test]
    public async Task DictionaryKey_IsWrittenAsTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert
            .That(JsonConvert.SerializeObject(new Dictionary<NewtonsoftJsonIntId, int> { [new(42)] = 1 }))
            .IsEqualTo(JsonConvert.SerializeObject(new Dictionary<int, int> { [42] = 1 }));
        _ = await Assert
            .That(
                JsonConvert.SerializeObject(new Dictionary<NewtonsoftJsonGuidId, int> { [new(new Guid(GuidText))] = 1 })
            )
            .IsEqualTo(JsonConvert.SerializeObject(new Dictionary<Guid, int> { [new Guid(GuidText)] = 1 }));
    }

    [Test]
    public async Task DictionaryKey_WithBothAttributes_Works(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var map = JsonConvert.DeserializeObject<Dictionary<NewtonsoftJsonTypeConverterId, int>>("{\"42\":1}")!;

        _ = await Assert.That(map[new(42)]).IsEqualTo(1);
    }

    // Both converters exist, the JsonConverter wins for values: the TypeConverter would write a string.
    [Test]
    public async Task Value_WithTypeConverter_IsStillWrittenAsTheRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(JsonConvert.SerializeObject(new NewtonsoftJsonIntId(7))).IsEqualTo("7");
        _ = await Assert.That(JsonConvert.SerializeObject(new[] { new NewtonsoftJsonIntId(7) })).IsEqualTo("[7]");
        _ = await Assert
            .That(
                JsonConvert.SerializeObject(
                    new NewtonsoftJsonHolder<NewtonsoftJsonIntId> { Id = new(7), Other = new(8) }
                )
            )
            .IsEqualTo("{\"Id\":7,\"Other\":8}");
        _ = await Assert
            .That(JsonConvert.SerializeObject(new[] { new NewtonsoftJsonGuidId(new Guid(GuidText)) }))
            .IsEqualTo($"[\"{GuidText}\"]");
        _ = await Assert
            .That(TypeDescriptor.GetConverter(typeof(NewtonsoftJsonIntId)).GetType().Name)
            .IsEqualTo("TypeConverter");
        _ = await Assert
            .That(TypeDescriptor.GetConverter(typeof(NewtonsoftJsonGuidId)).GetType().Name)
            .IsEqualTo("TypeConverter");
    }
}
