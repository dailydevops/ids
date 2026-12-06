namespace NetEvolve.Ids.Tests.Integration.OpenApiParity.Ids;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[ApiExplorerSettings(GroupName = "ids")]
[Route("parity/mvc")]
public sealed class MvcController : ControllerBase
{
    [HttpGet("route/{id}")]
    public ParityIntId Route(ParityIntId id) => id;

    [HttpGet("long/{id}")]
    public ParityLongId LongRoute(ParityLongId id) => id;

    [HttpGet("guid/{id}")]
    public ParityGuidId GuidRoute(ParityGuidId id) => id;

    [HttpGet("string/{id}")]
    public int StringRoute(ParityStringId id) => id.Value.Length;

    [HttpGet("query")]
    public string Query(
        [FromQuery] ParityLongId id,
        [FromQuery] ParityGuidId[] many,
        [FromQuery] ParityStringId? optional
    ) => $"{id}{many?.Length}{optional}";

    [HttpGet("header")]
    public string Header(
        [FromHeader(Name = "X-Id")] ParityGuidId id,
        [FromHeader(Name = "X-Opt")] ParityIntId? optional
    ) => $"{id}{optional}";

    [HttpPost("body")]
    public Body Post(Body body) => body;

    [HttpPost("list")]
    public IReadOnlyList<ParityIntId> List(IReadOnlyList<ParityIntId> body) => body;
}
