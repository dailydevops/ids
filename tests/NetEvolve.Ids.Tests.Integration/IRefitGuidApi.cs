namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitGuidApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitGuidId id);

    [Get("/items")]
    Task QueryAsync(RefitGuidId id);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitGuidId id);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitGuidId id);

    [Get("/items")]
    Task MultiAsync([Query(CollectionFormat.Multi)] IEnumerable<RefitGuidId> ids);

    [Get("/items")]
    Task CsvAsync([Query(CollectionFormat.Csv)] IEnumerable<RefitGuidId> ids);

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitGuidId> query);

    [Post("/items")]
    Task<RefitBody<RefitGuidId>> BodyAsync([Body] RefitBody<RefitGuidId> body);
}
