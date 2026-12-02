using System.Diagnostics;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<HealthController> _logger;

    public HealthController(
        ApplicationDbContext dbContext,
        IWebHostEnvironment env,
        ILogger<HealthController> logger)
    {
        _dbContext = dbContext;
        _env = env;
        _logger = logger;
    }

    /// <summary>
    /// Comprueba el estado de salud de la API y la conexión con la base de datos PostgreSQL.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(HealthCheckResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthCheckResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetHealth()
    {
        var response = new HealthCheckResponse
        {
            Status = "Healthy",
            Service = "Agile Talent 360 Core API",
            Client = "Agile Talent Partner S.A.",
            Country = "Costa Rica",
            Environment = _env.EnvironmentName,
            Timestamp = DateTime.UtcNow.ToString("o"),
            Modules = new Dictionary<string, string>
            {
                { "Core / Health", "Activo (Fase 1)" },
                { "Dashboard Gerencial de Inicio", "Activo (Bloque 6A)" },
                { "Auditoría Transaccional", "Activo (Inmutable)" },
                { "CRM (Clientes, Oportunidades y Contratos)", "Activo (Bloques 2A, 2B y 3A)" },
                { "Servicios Contratados y Activación Operativa", "Activo (Bloque 3B)" },
                { "Reclutamiento y Selección (Vacantes, Candidatos, Entrevistas y Decisiones BPM)", "Activo (Bloques 4A, 4B, 4C.1 y 4C.2)" },
                { "BPM (Referencias Académicas y Seguimiento)", "Activo (Bloque 4C.2)" },
                { "Operación ERP (Ingresos, Costos y Rentabilidad)", "Activo (Bloque 5)" },
                { "Reportes Gerenciales Integrados y Exportación CSV", "Activo (Bloque 6B)" }
            }
        };

        var stopwatch = Stopwatch.StartNew();
        try
        {
            // Verificación activa de consulta a PostgreSQL
            var canConnect = await _dbContext.Database.CanConnectAsync();
            stopwatch.Stop();

            response.Database.Connected = canConnect;
            response.Database.LatencyMs = $"{stopwatch.ElapsedMilliseconds} ms";

            if (!canConnect)
            {
                response.Status = "Degraded";
                response.Database.ErrorMessage = "No fue posible establecer conexión con PostgreSQL.";
                return StatusCode(StatusCodes.Status503ServiceUnavailable, response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error al comprobar la salud de la base de datos.");
            
            response.Status = "Unhealthy";
            response.Database.Connected = false;
            response.Database.LatencyMs = $"{stopwatch.ElapsedMilliseconds} ms";
            response.Database.ErrorMessage = ex.Message;

            return StatusCode(StatusCodes.Status503ServiceUnavailable, response);
        }
    }
}
