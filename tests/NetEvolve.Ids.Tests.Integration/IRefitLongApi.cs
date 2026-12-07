namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitLongApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitLongId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryAsync(RefitLongId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitLongId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitLongId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task MultiAsync(
        [Query(CollectionFormat.Multi)] IEnumerable<RefitLongId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task CsvAsync(
        [Query(CollectionFormat.Csv)] IEnumerable<RefitLongId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitLongId> query, CancellationToken cancellationToken = default);

    [Post("/items")]
    Task<RefitBody<RefitLongId>> BodyAsync(
        [Body] RefitBody<RefitLongId> body,
        CancellationToken cancellationToken = default
    );
}
