namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitDeclaredApi
{
    [Get("/items")]
    Task IntAsync(RefitDeclaredIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task NullableIntAsync(RefitDeclaredIntId? id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task LongAsync(RefitDeclaredLongId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task NullableLongAsync(RefitDeclaredLongId? id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task GuidAsync(RefitDeclaredGuidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task NullableGuidAsync(RefitDeclaredGuidId? id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task UlidAsync(RefitDeclaredUlidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task NullableUlidAsync(RefitDeclaredUlidId? id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task StringAsync(RefitDeclaredStringId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task NullableStringAsync(RefitDeclaredStringId? id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task FormatAsync([Query(Format = "D4")] RefitDeclaredIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task AliasAsync([AliasAs("item")] RefitDeclaredIntId id, CancellationToken cancellationToken = default);

    [Post("/items")]
    Task PostAsync(RefitDeclaredIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitDeclaredIntId> query, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task DictionaryAsync(IDictionary<string, RefitDeclaredIntId> values, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task CollectionAsync(
        [Query(CollectionFormat.Multi)] IEnumerable<RefitDeclaredIntId> ids,
        CancellationToken cancellationToken = default
    );

    [Post("/items")]
    Task FormAsync(
        [Body(BodySerializationMethod.UrlEncoded)] RefitForm<RefitDeclaredIntId> form,
        CancellationToken cancellationToken = default
    );

    [Post("/items")]
    Task NextToBodyAsync(
        RefitQuery<RefitDeclaredIntId> query,
        [Body] string body,
        CancellationToken cancellationToken = default
    );
}
