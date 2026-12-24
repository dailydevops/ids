namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class ValidatedQueryEndpoint : Endpoint<ValidatedQueryRequest>
{
    public override void Configure()
    {
        Get("/validated");
        AllowAnonymous();
    }

    public override Task HandleAsync(ValidatedQueryRequest req, CancellationToken ct) =>
        Send.OkAsync(req.Id.ToString(), ct);
}
