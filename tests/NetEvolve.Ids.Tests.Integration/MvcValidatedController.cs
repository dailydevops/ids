namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.AspNetCore.Mvc;

[ApiController]
public sealed class MvcValidatedController : ControllerBase
{
    [HttpGet("/mvc/validated/{id}")]
    public string Route(BoundValidatedId id) => id.ToString();

    [HttpGet("/mvc/validated")]
    public string Query([FromQuery] BoundValidatedId id) => id.ToString();

    [HttpPost("/mvc/validated")]
    public string Body(ValidatedRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Id.ToString();
    }
}
