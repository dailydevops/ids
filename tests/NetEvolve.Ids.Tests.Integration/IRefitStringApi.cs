namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitStringApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitStringId id);

    [Get("/items")]
    Task QueryAsync(RefitStringId id);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitStringId id);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitStringId id);

    [Get("/items")]
    Task MultiAsync([Query(CollectionFormat.Multi)] IEnumerable<RefitStringId> ids);

    [Get("/items")]
    Task CsvAsync([Query(CollectionFormat.Csv)] IEnumerable<RefitStringId> ids);

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitStringId> query);

    [Post("/items")]
    Task<RefitBody<RefitStringId>> BodyAsync([Body] RefitBody<RefitStringId> body);
}
