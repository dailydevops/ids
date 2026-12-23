namespace NetEvolve.Ids.Tests.Integration;

using Refit;

public interface IRefitMixedApi
{
    // The collection makes Refit build the whole request by reflection, so NEID0017 has nothing to report.
    [Get("/items")]
    Task QueryAsync(
        RefitIntId id,
        [Query(CollectionFormat.Multi)] IEnumerable<RefitIntId> ids,
        CancellationToken cancellationToken = default
    );

    [Get("/items")]
    Task AsStringAsync([Query(TreatAsString = true)] RefitIntId id, CancellationToken cancellationToken = default);
}
