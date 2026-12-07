namespace NetEvolve.Ids.Tests.Integration;

using FastEndpoints;

internal abstract class QueryEndpoint<TRequest>(string route) : Endpoint<TRequest>
    where TRequest : notnull
{
    public sealed override void Configure()
    {
        Get(route);
        AllowAnonymous();
    }

    protected abstract IEnumerable<object> Ids(TRequest request);

    public sealed override Task HandleAsync(TRequest request, CancellationToken ct) =>
        Send.OkAsync(Ids(request).Select(id => id.ToString()).ToArray(), ct);
}
