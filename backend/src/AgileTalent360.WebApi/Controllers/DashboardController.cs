using AgileTalent360.WebApi.DTOs.Dashboard;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
public sealed class DashboardController : ControllerBase
{
    private readonly IHomeDashboardService _dashboardService;

    public DashboardController(IHomeDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>
    /// Retorna el resumen gerencial consolidado para la pantalla Inicio (Bloque 6A),
    /// calculado íntegramente desde PostgreSQL reutilizando los servicios existentes.
    /// </summary>
    [HttpGet("home")]
    [ProducesResponseType(typeof(HomeDashboardResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HomeDashboardResponseDto>> GetHomeDashboard(
        [FromQuery] int? dueSoonHours = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _dashboardService.GetHomeDashboardAsync(dueSoonHours, cancellationToken);
        return Ok(result);
    }
}
