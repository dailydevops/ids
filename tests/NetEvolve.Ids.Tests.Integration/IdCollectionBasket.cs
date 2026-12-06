namespace NetEvolve.Ids.Tests.Integration;

internal sealed class IdCollectionBasket
{
    public int Id { get; set; }

    public List<ProviderGuidId> Listed { get; set; } = [];

    public ProviderGuidId[] Array { get; set; } = [];

    public IList<ProviderGuidId> Abstract { get; set; } = [];

    public IReadOnlyList<ProviderGuidId> ReadOnly { get; set; } = [];

    public List<ProviderUlidId> Ulids { get; set; } = [];

    public List<ProviderIntId> Ints { get; set; } = [];
}
