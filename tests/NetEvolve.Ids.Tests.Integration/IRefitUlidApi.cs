namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitUlidApi
{
    [Get("/items/{id}")]
    Task RouteAsync(RefitUlidId id);

    [Get("/items")]
    Task QueryAsync(RefitUlidId id);

    [Get("/items")]
    Task QueryWithFormatAsync([Query(Format = "N")] RefitUlidId id);

    [Get("/items")]
    Task HeaderAsync([Header("X-Item-Id")] RefitUlidId id);

    [Get("/items")]
    Task MultiAsync([Query(CollectionFormat.Multi)] IEnumerable<RefitUlidId> ids);

    [Get("/items")]
    Task CsvAsync([Query(CollectionFormat.Csv)] IEnumerable<RefitUlidId> ids);

    [Get("/items")]
    Task QueryObjectAsync([Query] RefitQuery<RefitUlidId> query);

    [Post("/items")]
    Task<RefitBody<RefitUlidId>> BodyAsync([Body] RefitBody<RefitUlidId> body);
}
