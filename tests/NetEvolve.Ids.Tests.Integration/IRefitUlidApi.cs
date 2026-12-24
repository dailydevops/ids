namespace NetEvolve.Ids.Tests.Integration;

using Refit;

// The query methods below pin what Refit drops; that is what NEID0017 reports.
#pragma warning disable NEID0017

public interface IRefitUlidApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitUlidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryAsync(RefitUlidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitUlidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitUlidId id, CancellationToken cancellationToken = default);

    [Get("/items")]
    Task MultiAsync(
        [Query(CollectionFormat.Multi)] IEnumerable<RefitUlidId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task CsvAsync(
        [Query(CollectionFormat.Csv)] IEnumerable<RefitUlidId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitUlidId> query, CancellationToken cancellationToken = default);

    [Post("/items")]
    Task<RefitBody<RefitUlidId>> BodyAsync(
        [Body] RefitBody<RefitUlidId> body,
        CancellationToken cancellationToken = default
    );
}
