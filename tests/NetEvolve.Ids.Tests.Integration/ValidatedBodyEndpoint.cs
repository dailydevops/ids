namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class ValidatedBodyEndpoint : Endpoint<ValidatedRequest>
{
    public override void Configure()
    {
        Post("/validated");
        AllowAnonymous();
    }

    public override Task HandleAsync(ValidatedRequest req, CancellationToken ct) => Send.OkAsync(req.Id.ToString(), ct);
}
