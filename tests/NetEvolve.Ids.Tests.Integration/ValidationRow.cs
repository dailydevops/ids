namespace NetEvolve.Ids.Tests.Integration;

using NetEvolve.Ids.Xample.Domain;

internal sealed class ValidationRow
{
    public ValidatedIds.IntValidatedId Id { get; set; }

    public ValidatedIds.StringValidatedId Code { get; set; }

    public ForeignValidatedId Foreign_ { get; set; }
}
