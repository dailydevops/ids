namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitIntApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitIntId id);

    [Get("/items")]
    Task QueryAsync(RefitIntId id);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitIntId id);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitIntId id);

    [Get("/items")]
    Task MultiAsync([Query(CollectionFormat.Multi)] IEnumerable<RefitIntId> ids);

    [Get("/items")]
    Task CsvAsync([Query(CollectionFormat.Csv)] IEnumerable<RefitIntId> ids);

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitIntId> query);

    [Post("/items")]
    Task<RefitBody<RefitIntId>> BodyAsync([Body] RefitBody<RefitIntId> body);
}
