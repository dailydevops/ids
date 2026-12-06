namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Ids;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

/// <summary>The API under test, written with IDs. <c>Raw.RawApi</c> is the same API with raw types.</summary>
internal static class IdApi
{
    internal static void Map(IEndpointRouteBuilder app)
    {
        _ = app.MapPost(
                "/minimal/{id}",
                (
                    ParityIntId id,
                    [FromQuery] ParityLongId query,
                    [FromQuery] ParityGuidId[] many,
                    [FromQuery] ParityStringId? optional,
                    [FromHeader(Name = "X-Id")] ParityStringId header,
                    Body body
                ) => body
            )
            .WithGroupName("ids");
        _ = app.MapGet("/minimal/guid/{id}", (ParityGuidId id) => id).WithGroupName("ids");
        _ = app.MapGet("/minimal/string/{id}", (ParityStringId id) => id.Value.Length).WithGroupName("ids");
        _ = app.MapPost("/minimal/version", (Versioned body) => body).WithGroupName("ids");
        _ = app.MapGet("/minimal/long/{id}", (ParityLongId id) => id).WithGroupName("ids");
    }
}
