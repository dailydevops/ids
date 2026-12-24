namespace NetEvolve.Ids.Tests.Integration;

using Refit;

// The query methods below pin what Refit drops; that is what NEID0017 reports.
#pragma warning disable NEID0017

public interface IRefitIntApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryAsync(RefitIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitIntId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task MultiAsync(
        [Query(CollectionFormat.Multi)] IEnumerable<RefitIntId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task CsvAsync(
        [Query(CollectionFormat.Csv)] IEnumerable<RefitIntId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitIntId> query, CancellationToken cancellationToken = default);

    [Post("/items")]
    Task<RefitBody<RefitIntId>> BodyAsync(
        [Body] RefitBody<RefitIntId> body,
        CancellationToken cancellationToken = default
    );

    [Post("/items")]
    Task FormAsync(
        [Body(BodySerializationMethod.UrlEncoded)] RefitForm<RefitIntId> form,
        CancellationToken cancellationToken = default
    );

    [Post("/items")]
    Task NextToBodyAsync(
        RefitQuery<RefitIntId> query,
        [Body] string body,
        CancellationToken cancellationToken = default
    );
}
