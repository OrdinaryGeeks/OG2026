using Microsoft.AspNetCore.Mvc;

namespace OrdinaryGeeks.Api.Controllers.Shared;

[ApiController]
[Route("api/health")]
[Tags("Shared · Health")]
public class HealthController : ControllerBase
{
    [HttpGet("live")]
    public IActionResult Live() => Ok(new { status = "ok" });

    [HttpGet("ready")]
    public IActionResult Ready() => Ok(new { status = "ok" });
}
