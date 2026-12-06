namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Raw;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

/// <summary>The same API as <c>Ids.IdApi</c>, written with raw types.</summary>
internal static class RawApi
{
    internal static void Map(IEndpointRouteBuilder app)
    {
        _ = app.MapPost(
                "/minimal/{id}",
                (
                    int id,
                    [FromQuery] long query,
                    [FromQuery] Guid[] many,
                    [FromQuery] string? optional,
                    [FromHeader(Name = "X-Id")] string header,
                    Body body
                ) => body
            )
            .WithGroupName("raw");
        _ = app.MapGet("/minimal/guid/{id}", (Guid id) => id).WithGroupName("raw");
        _ = app.MapGet("/minimal/string/{id}", (string id) => id.Length).WithGroupName("raw");
        _ = app.MapPost("/minimal/version", (Versioned body) => body).WithGroupName("raw");
        _ = app.MapGet("/minimal/long/{id}", (long id) => id).WithGroupName("raw");
    }
}
