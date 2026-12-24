namespace NetEvolve.Ids.Tests.Integration;

using System.Globalization;
using System.Text.Json;
using ByteAether.Ulid;
using Refit;

/// <summary>
/// Refit formats route, query and header parameters through the ID and serializes bodies with System.Text.Json.
/// The client talks to an in-memory handler that keeps the request.
/// A query parameter, a query object member and a form body member of an ID type are not sent: the Refit source generator
/// cannot see the members that this generator adds to the ID, so it builds no entry for it. These tests pin that observed behavior,
/// and that a hand-written <c>: IFormattable</c> on the ID, which the analyzer rule NEID0017 asks for, sends it.
/// </summary>
public class RefitTests
{
    private const string GuidText = "7f9619ff-8b86-d011-b42d-00c04fc964ff";
    private const string UlidText = "01ARZ3NDEKTSV4RRFFQ69G5FAV";

    private static readonly RefitIntId IntId = new(42);
    private static readonly RefitLongId LongId = new(10_000_000_000L);
    private static readonly RefitGuidId GuidId = new(Guid.Parse(GuidText));
    private static readonly RefitUlidId UlidId = new(Ulid.Parse(UlidText, CultureInfo.InvariantCulture));
    private static readonly RefitStringId StringId = new("abc-1");

    private static HttpClient Http(RecordingHandler handler) =>
        new(handler) { BaseAddress = new Uri("http://localhost") };

    private static async Task AssertSentAsync<TApi>(
        Func<TApi, Task> call,
        Func<RecordingHandler, string?> observe,
        string expected
    )
        where TApi : class
    {
        using var handler = new RecordingHandler();
        using var http = Http(handler);
        await call(RestService.For<TApi>(http));
        _ = await Assert.That(observe(handler)).IsEqualTo(expected);
    }

    private static string? PathAndQuery(RecordingHandler handler) => handler.Request?.RequestUri?.PathAndQuery;

    private static string? Header(RecordingHandler handler) =>
        handler.Request?.Headers.GetValues("X-Item-Id").SingleOrDefault();

    [Test]
    public async Task RouteParameter_IsFormattedAsRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitIntApi>(a => a.RouteAsync(IntId), PathAndQuery, "/items/42");
        await AssertSentAsync<IRefitLongApi>(a => a.RouteAsync(LongId), PathAndQuery, "/items/10000000000");
        await AssertSentAsync<IRefitGuidApi>(a => a.RouteAsync(GuidId), PathAndQuery, $"/items/{GuidText}");
        await AssertSentAsync<IRefitUlidApi>(a => a.RouteAsync(UlidId), PathAndQuery, $"/items/{UlidText}");
        await AssertSentAsync<IRefitStringApi>(a => a.RouteAsync(StringId), PathAndQuery, "/items/abc-1");
    }

    [Test]
    public async Task QueryParameter_IsNotSent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitIntApi>(a => a.QueryAsync(IntId), PathAndQuery, "/items");
        await AssertSentAsync<IRefitLongApi>(a => a.QueryAsync(LongId), PathAndQuery, "/items");
        await AssertSentAsync<IRefitGuidApi>(a => a.QueryAsync(GuidId), PathAndQuery, "/items");
        await AssertSentAsync<IRefitUlidApi>(a => a.QueryAsync(UlidId), PathAndQuery, "/items");
        await AssertSentAsync<IRefitStringApi>(a => a.QueryAsync(StringId), PathAndQuery, "/items");
    }

    [Test]
    public async Task QueryParameter_WithFormat_IsNotSent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitGuidApi>(a => a.QueryWithFormatAsync(GuidId), PathAndQuery, "/items");
    }

    [Test]
    public async Task QueryParameter_WithFormat_OnStringId_IsNotSent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitStringApi>(a => a.QueryWithFormatAsync(StringId), PathAndQuery, "/items");
    }

    // The generated client uses no reflection, so it shows what the Refit generator itself writes.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task QueryParameter_OnDeclaredFormattableId_IsSentAsRawValue(
        bool generatedOnly,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var intId = new RefitDeclaredIntId(42);
        var longId = new RefitDeclaredLongId(10_000_000_000L);
        var guidId = new RefitDeclaredGuidId(Guid.Parse(GuidText));
        var ulidId = new RefitDeclaredUlidId(Ulid.Parse(UlidText, CultureInfo.InvariantCulture));
        var stringId = new RefitDeclaredStringId("abc-1");

        await Sent(a => a.IntAsync(intId), "/items?id=42");
        await Sent(a => a.NullableIntAsync(intId), "/items?id=42");
        await Sent(a => a.NullableIntAsync(null), "/items");
        await Sent(a => a.LongAsync(longId), "/items?id=10000000000");
        await Sent(a => a.NullableLongAsync(longId), "/items?id=10000000000");
        await Sent(a => a.GuidAsync(guidId), $"/items?id={GuidText}");
        await Sent(a => a.NullableGuidAsync(guidId), $"/items?id={GuidText}");
        await Sent(a => a.UlidAsync(ulidId), $"/items?id={UlidText}");
        await Sent(a => a.NullableUlidAsync(ulidId), $"/items?id={UlidText}");
        await Sent(a => a.StringAsync(stringId), "/items?id=abc-1");
        await Sent(a => a.NullableStringAsync(stringId), "/items?id=abc-1");
        await Sent(a => a.FormatAsync(intId), "/items?id=0042");
        await Sent(a => a.AliasAsync(intId), "/items?item=42");
        await Sent(a => a.PostAsync(intId), "/items?id=42");
        await Sent(
            a => a.QueryObjectAsync(new RefitQuery<RefitDeclaredIntId> { Id = intId, Name = "n" }),
            "/items?Id=42&Name=n"
        );
        await Sent(
            a => a.DictionaryAsync(new Dictionary<string, RefitDeclaredIntId> { ["id"] = intId }),
            "/items?id=42"
        );
        await Sent(a => a.CollectionAsync([intId, new RefitDeclaredIntId(43)]), "/items?ids=42&ids=43");

        async Task Sent(Func<IRefitDeclaredApi, Task> call, string expected)
        {
            using var handler = new RecordingHandler();
            using var http = Http(handler);
            await call(
                generatedOnly
                    ? RestService.ForGenerated<IRefitDeclaredApi>(http)
                    : RestService.For<IRefitDeclaredApi>(http)
            );
            _ = await Assert.That(PathAndQuery(handler)).IsEqualTo(expected);
        }
    }

    // What NEID0017 does not report has to be sent.
    [Test]
    public async Task QueryParameter_NextToACollectionOrAsString_IsSent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitMixedApi>(
            a => a.QueryAsync(IntId, [new RefitIntId(43)]),
            PathAndQuery,
            "/items?id=42&ids=43"
        );
        await AssertSentAsync<IRefitMixedApi>(a => a.AsStringAsync(IntId), PathAndQuery, "/items?id=42");
    }

    [Test]
    public async Task HeaderValue_IsFormattedAsRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitIntApi>(a => a.HeaderAsync(IntId), Header, "42");
        await AssertSentAsync<IRefitLongApi>(a => a.HeaderAsync(LongId), Header, "10000000000");
        await AssertSentAsync<IRefitGuidApi>(a => a.HeaderAsync(GuidId), Header, GuidText);
        await AssertSentAsync<IRefitUlidApi>(a => a.HeaderAsync(UlidId), Header, UlidText);
        await AssertSentAsync<IRefitStringApi>(a => a.HeaderAsync(StringId), Header, "abc-1");
    }

    [Test]
    public async Task QueryCollection_Multi_RepeatsTheKey(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitIntApi>(
            a => a.MultiAsync([IntId, new RefitIntId(43)]),
            PathAndQuery,
            "/items?ids=42&ids=43"
        );
        await AssertSentAsync<IRefitLongApi>(
            a => a.MultiAsync([LongId, new RefitLongId(1)]),
            PathAndQuery,
            "/items?ids=10000000000&ids=1"
        );
        await AssertSentAsync<IRefitGuidApi>(
            a => a.MultiAsync([GuidId, new RefitGuidId(Guid.Empty)]),
            PathAndQuery,
            $"/items?ids={GuidText}&ids={Guid.Empty}"
        );
        await AssertSentAsync<IRefitUlidApi>(
            a => a.MultiAsync([UlidId, new RefitUlidId(Ulid.Empty)]),
            PathAndQuery,
            $"/items?ids={UlidText}&ids={Ulid.Empty}"
        );
        await AssertSentAsync<IRefitStringApi>(
            a => a.MultiAsync([StringId, new RefitStringId("def")]),
            PathAndQuery,
            "/items?ids=abc-1&ids=def"
        );
    }

    [Test]
    public async Task QueryCollection_Csv_JoinsTheValues(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitIntApi>(
            a => a.CsvAsync([IntId, new RefitIntId(43)]),
            PathAndQuery,
            "/items?ids=42%2C43"
        );
        await AssertSentAsync<IRefitLongApi>(
            a => a.CsvAsync([LongId, new RefitLongId(1)]),
            PathAndQuery,
            "/items?ids=10000000000%2C1"
        );
        await AssertSentAsync<IRefitGuidApi>(
            a => a.CsvAsync([GuidId, new RefitGuidId(Guid.Empty)]),
            PathAndQuery,
            $"/items?ids={GuidText}%2C{Guid.Empty}"
        );
        await AssertSentAsync<IRefitUlidApi>(
            a => a.CsvAsync([UlidId, new RefitUlidId(Ulid.Empty)]),
            PathAndQuery,
            $"/items?ids={UlidText}%2C{Ulid.Empty}"
        );
        await AssertSentAsync<IRefitStringApi>(
            a => a.CsvAsync([StringId, new RefitStringId("def")]),
            PathAndQuery,
            "/items?ids=abc-1%2Cdef"
        );
    }

    [Test]
    public async Task QueryObject_IdProperty_IsNotSent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertSentAsync<IRefitIntApi>(
            a => a.QueryObjectAsync(new RefitQuery<RefitIntId> { Id = IntId, Name = "n" }),
            PathAndQuery,
            "/items?Name=n"
        );
        await AssertSentAsync<IRefitLongApi>(
            a => a.QueryObjectAsync(new RefitQuery<RefitLongId> { Id = LongId, Name = "n" }),
            PathAndQuery,
            "/items?Name=n"
        );
        await AssertSentAsync<IRefitGuidApi>(
            a => a.QueryObjectAsync(new RefitQuery<RefitGuidId> { Id = GuidId, Name = "n" }),
            PathAndQuery,
            "/items?Name=n"
        );
        await AssertSentAsync<IRefitUlidApi>(
            a => a.QueryObjectAsync(new RefitQuery<RefitUlidId> { Id = UlidId, Name = "n" }),
            PathAndQuery,
            "/items?Name=n"
        );
        await AssertSentAsync<IRefitStringApi>(
            a => a.QueryObjectAsync(new RefitQuery<RefitStringId> { Id = StringId, Name = "n" }),
            PathAndQuery,
            "/items?Name=n"
        );
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FormBody_IdProperties_AreNotSent(bool generatedOnly, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var handler = new RecordingHandler();
        using var http = Http(handler);
        var api = generatedOnly ? RestService.ForGenerated<IRefitIntApi>(http) : RestService.For<IRefitIntApi>(http);

        await api.FormAsync(Form(IntId), cancellationToken);

        _ = await Assert.That(handler.RequestBody).IsEqualTo("Name=n&Inner.Name=i");

        // Next to an explicit [Body], the other object is a query object.
        await api.NextToBodyAsync(new RefitQuery<RefitIntId> { Id = IntId, Name = "n" }, "b", cancellationToken);

        _ = await Assert.That(PathAndQuery(handler)).IsEqualTo("/items?Name=n");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FormBody_OnDeclaredFormattableId_IsSentAsRawValue(
        bool generatedOnly,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var handler = new RecordingHandler();
        using var http = Http(handler);
        var api = generatedOnly
            ? RestService.ForGenerated<IRefitDeclaredApi>(http)
            : RestService.For<IRefitDeclaredApi>(http);
        var id = new RefitDeclaredIntId(42);

        await api.FormAsync(Form(id), cancellationToken);

        _ = await Assert.That(handler.RequestBody).IsEqualTo("Id=42&Name=n&Inner.Id=42&Inner.Name=i&Map.k=42");

        await api.NextToBodyAsync(new RefitQuery<RefitDeclaredIntId> { Id = id, Name = "n" }, "b", cancellationToken);

        _ = await Assert.That(PathAndQuery(handler)).IsEqualTo("/items?Id=42&Name=n");
    }

    private static RefitForm<TId> Form<TId>(TId id)
        where TId : struct =>
        new()
        {
            Id = id,
            Name = "n",
            Inner = new() { Id = id, Name = "i" },
            Map = new() { ["k"] = id },
        };

    [Test]
    public async Task Body_IsWrittenAndReadAsRawValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertBodyAsync(IntId, "42", (h, b) => RestService.For<IRefitIntApi>(h).BodyAsync(b));
        await AssertBodyAsync(LongId, "10000000000", (h, b) => RestService.For<IRefitLongApi>(h).BodyAsync(b));
        await AssertBodyAsync(GuidId, $"\"{GuidText}\"", (h, b) => RestService.For<IRefitGuidApi>(h).BodyAsync(b));
        await AssertBodyAsync(UlidId, $"\"{UlidText}\"", (h, b) => RestService.For<IRefitUlidApi>(h).BodyAsync(b));
        await AssertBodyAsync(StringId, "\"abc-1\"", (h, b) => RestService.For<IRefitStringApi>(h).BodyAsync(b));
    }

    // Refit.Reflection is referenced here, so ForGenerated behaves like For. Without it, both ID and int parts throw.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultipartPart_Id_IsSentAsJson(bool generatedOnly, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertPartAsync(generatedOnly, a => a.IntAsync(IntId), "application/json", "42");
        await AssertPartAsync(generatedOnly, a => a.LongAsync(LongId), "application/json", "10000000000");
        await AssertPartAsync(generatedOnly, a => a.GuidAsync(GuidId), "application/json", $"\"{GuidText}\"");
        await AssertPartAsync(generatedOnly, a => a.UlidAsync(UlidId), "application/json", $"\"{UlidText}\"");
        await AssertPartAsync(generatedOnly, a => a.StringAsync(StringId), "application/json", "\"abc-1\"");
        await AssertPartAsync(
            generatedOnly,
            a => a.DeclaredAsync(new RefitDeclaredGuidId(Guid.Parse(GuidText))),
            "application/json",
            $"\"{GuidText}\""
        );
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultipartPart_ValueOrToString_IsSentAsPlainText(
        bool generatedOnly,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertPartAsync(generatedOnly, a => a.RawGuidAsync(GuidId.Value), "text/plain", GuidText);
        await AssertPartAsync(generatedOnly, a => a.TextAsync(UlidId.ToString()), "text/plain", UlidText);
    }

    // A JsonSerializerContext does not see the converter that this generator adds to the ID, so it has to be registered.
    [Test]
    public async Task MultipartPart_WithSerializerContext_NeedsTheIdConverters(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AssertPartAsync(
            true,
            a => a.GuidAsync(GuidId),
            "application/json",
            "{}",
            new JsonSerializerOptions { TypeInfoResolver = RefitJsonContext.Default }
        );
        await AssertPartAsync(
            true,
            a => a.GuidAsync(GuidId),
            "application/json",
            $"\"{GuidText}\"",
            new JsonSerializerOptions
            {
                TypeInfoResolver = RefitJsonContext.Default,
            }.AddNetEvolveIdsTestsIntegrationIdConverters()
        );
    }

    private static async Task AssertPartAsync(
        bool generatedOnly,
        Func<IRefitMultipartApi, Task> call,
        string mediaType,
        string content,
        JsonSerializerOptions? options = null
    )
    {
        using var handler = new RecordingHandler();
        using var http = Http(handler);
        var settings = options is null
            ? new RefitSettings()
            : new RefitSettings(new SystemTextJsonContentSerializer(options));

        await call(
            generatedOnly
                ? RestService.ForGenerated<IRefitMultipartApi>(http, settings)
                : RestService.For<IRefitMultipartApi>(http, settings)
        );

        _ = await Assert
            .That(handler.RequestBody)
            .Contains(
                $"Content-Type: {mediaType}; charset=utf-8\r\nContent-Disposition: form-data; name=part\r\n\r\n{content}\r\n--"
            );
    }

    // The request carries the raw JSON value, and the same JSON read back yields equal IDs.
    private static async Task AssertBodyAsync<TId>(
        TId id,
        string json,
        Func<HttpClient, RefitBody<TId>, Task<RefitBody<TId>>> send
    )
        where TId : struct
    {
        var payload = $$"""{"id":{{json}},"ids":[{{json}}],"name":"n"}""";
        using var handler = new RecordingHandler(payload);
        using var http = Http(handler);

        var response = await send(http, new RefitBody<TId>(id, [id], "n"));

        _ = await Assert.That(handler.RequestBody).IsEqualTo(payload);
        _ = await Assert.That(response.Id).IsEqualTo(id);
        _ = await Assert.That(response.Ids).IsEquivalentTo([id]);
    }
}
