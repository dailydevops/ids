namespace NetEvolve.Ids.Tests.Integration;

internal sealed class SharedMappingRow
{
    public int Id { get; set; }

    public ProviderIntId FirstInt { get; set; }

    public ProviderIntId SecondInt { get; set; }

    public ProviderGuidId FirstGuid { get; set; }

    public ProviderGuidId SecondGuid { get; set; }

    public ProviderStringId FirstString { get; set; }

    public ProviderStringId SecondString { get; set; }

    public ProviderUlidId FirstUlid { get; set; }

    public ProviderUlidId SecondUlid { get; set; }
}
