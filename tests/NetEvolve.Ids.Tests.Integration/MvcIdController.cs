namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.AspNetCore.Mvc;

[ApiController]
public sealed class MvcIdController : ControllerBase
{
    [HttpGet("/mvc/int/{id}")]
    public string IntRoute(MvcIntId id) => id.ToString();

    [HttpGet("/mvc/int")]
    public string IntQuery([FromQuery] MvcIntId id) => id.ToString();

    [HttpGet("/mvc/guid/{id}")]
    public string GuidRoute(MvcGuidId id) => id.ToString();

    [HttpGet("/mvc/guid")]
    public string GuidQuery([FromQuery] MvcGuidId id) => id.ToString();
}
