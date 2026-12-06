namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Raw;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[ApiExplorerSettings(GroupName = "raw")]
[Route("parity/mvc")]
public sealed class MvcController : ControllerBase
{
    [HttpGet("route/{id}")]
    public int Route(int id) => id;

    [HttpGet("long/{id}")]
    public long LongRoute(long id) => id;

    [HttpGet("guid/{id}")]
    public Guid GuidRoute(Guid id) => id;

    [HttpGet("string/{id}")]
    public int StringRoute(string id) => id?.Length ?? 0;

    [HttpGet("query")]
    public string Query([FromQuery] long id, [FromQuery] Guid[] many, [FromQuery] string? optional) =>
        $"{id}{many?.Length}{optional}";

    [HttpGet("header")]
    public string Header([FromHeader(Name = "X-Id")] Guid id, [FromHeader(Name = "X-Opt")] int? optional) =>
        $"{id}{optional}";

    [HttpPost("body")]
    public Body Post(Body body) => body;

    [HttpPost("list")]
    public IReadOnlyList<int> List(IReadOnlyList<int> body) => body;
}
