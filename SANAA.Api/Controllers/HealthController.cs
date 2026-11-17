using Microsoft.AspNetCore.Mvc;

namespace SANAA.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class HealthController : ControllerBase
{
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetHealth() =>
        Ok(new
        {
            status = "healthy",
            service = "SANAA.Api",
            apiVersion = "1.0.0"
        });
}
