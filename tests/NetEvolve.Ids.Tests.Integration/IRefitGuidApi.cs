namespace NetEvolve.Ids.Tests.Integration;

using Refit;

// The query methods below pin what Refit drops; that is what NEID0017 reports.
#pragma warning disable NEID0017

public interface IRefitGuidApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitGuidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryAsync(RefitGuidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitGuidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitGuidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task MultiAsync(
        [Query(CollectionFormat.Multi)] IEnumerable<RefitGuidId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task CsvAsync(
        [Query(CollectionFormat.Csv)] IEnumerable<RefitGuidId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitGuidId> query, CancellationToken cancellationToken = default);

    [Post("/items")]
    Task<RefitBody<RefitGuidId>> BodyAsync(
        [Body] RefitBody<RefitGuidId> body,
        CancellationToken cancellationToken = default
    );
}
