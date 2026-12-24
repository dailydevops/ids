namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal sealed class ValidatedRouteEndpoint : Endpoint<ValidatedRequest>
{
    public override void Configure()
    {
        Get("/validated/{id}");
        AllowAnonymous();
    }

    public override Task HandleAsync(ValidatedRequest req, CancellationToken ct) => Send.OkAsync(req.Id.ToString(), ct);
}
