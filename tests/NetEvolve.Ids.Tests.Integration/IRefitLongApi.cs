namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitLongApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitLongId id);

    [Get("/items")]
    Task QueryAsync(RefitLongId id);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitLongId id);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitLongId id);

    [Get("/items")]
    Task MultiAsync([Query(CollectionFormat.Multi)] IEnumerable<RefitLongId> ids);

    [Get("/items")]
    Task CsvAsync([Query(CollectionFormat.Csv)] IEnumerable<RefitLongId> ids);

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitLongId> query);

    [Post("/items")]
    Task<RefitBody<RefitLongId>> BodyAsync([Body] RefitBody<RefitLongId> body);
}
