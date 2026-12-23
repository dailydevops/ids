namespace NetEvolve.Ids.Tests.Integration;

using Refit;

// The query methods below pin what Refit drops; that is what NEID0017 reports.
#pragma warning disable NEID0017

public interface IRefitStringApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitStringId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryAsync(RefitStringId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitStringId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitStringId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task MultiAsync(
        [Query(CollectionFormat.Multi)] IEnumerable<RefitStringId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task CsvAsync(
        [Query(CollectionFormat.Csv)] IEnumerable<RefitStringId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitStringId> query, CancellationToken cancellationToken = default);

    [Post("/items")]
    Task<RefitBody<RefitStringId>> BodyAsync(
        [Body] RefitBody<RefitStringId> body,
        CancellationToken cancellationToken = default
    );
}
