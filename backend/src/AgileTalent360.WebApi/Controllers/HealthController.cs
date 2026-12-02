using AgileTalent360.WebApi.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetHealth()
    {
        var connected = await db.Database.CanConnectAsync();
        return StatusCode(connected ? 200 : 503, new { status = connected ? "Healthy" : "Unhealthy" });
    }
}
