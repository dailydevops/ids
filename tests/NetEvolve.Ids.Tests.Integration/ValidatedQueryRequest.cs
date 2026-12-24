namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class ValidatedQueryRequest
{
    [QueryParam]
    public BoundValidatedId Id { get; set; }
}
