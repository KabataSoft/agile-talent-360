using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SystemInfoController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IConfiguration _config;

    public SystemInfoController(ApplicationDbContext dbContext, IConfiguration config)
    {
        _dbContext = dbContext;
        _config = config;
    }

    [HttpGet]
    public IActionResult GetInfo()
    {
        var info = new
        {
            Project = "Agile Talent 360",
            Client = _config["SystemInfo:Client"] ?? "Agile Talent Partner S.A.",
            Country = _config["SystemInfo:Country"] ?? "Costa Rica",
            Version = _config["SystemInfo:Version"] ?? "1.0.0-fase1",
            Environment = _config["SystemInfo:Environment"] ?? "Development",
            Phase = "Fase 1: Base de Arquitectura, Layout Corporativo y Health Check",
            Modules = new[]
            {
                new { Id = "dashboard", Name = "Dashboard Corporativo", Status = "Activo", Description = "Métricas y KPIs iniciales para gerencia y reclutamiento." },
                new { Id = "crm", Name = "CRM (Clientes y Contratos)", Status = "Pendiente (Fase 2)", Description = "Gestión de cuentas cliente, vacantes solicitadas y facturación." },
                new { Id = "recruitment", Name = "Reclutamiento y Selección", Status = "Pendiente (Fase 2)", Description = "Pipeline de candidatos, postulaciones, CVs y entrevistas." },
                new { Id = "bpm", Name = "BPM (Procesos y Tiempos)", Status = "Pendiente (Fase 3)", Description = "Seguimiento de SLAs, embudos de contratación y tiempos de respuesta." },
                new { Id = "erp", Name = "ERP Ligero (Ingresos y Gastos)", Status = "Pendiente (Fase 3)", Description = "Control de rentabilidad por colocación y servicios de consultoría." },
                new { Id = "audit", Name = "Auditoría y Trazabilidad", Status = "Activo (Base)", Description = "Registro inmutable de acciones, usuarios y eventos del sistema." }
            }
        };

        return Ok(info);
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<IEnumerable<AuditLog>>> GetAuditLogs()
    {
        try
        {
            var logs = await _dbContext.AuditLogs
                .OrderByDescending(l => l.Timestamp)
                .Take(20)
                .ToListAsync();

            return Ok(logs);
        }
        catch (Exception)
        {
            // Retorna datos sintéticos seguros en caso de que la DB aún se esté levantando
            return Ok(new List<AuditLog>
            {
                new()
                {
                    Id = 1,
                    Module = "Sistema",
                    Action = "Arranque Local",
                    PerformedBy = "admin@agiletalentpartner.cr",
                    Timestamp = DateTime.UtcNow,
                    IpAddress = "127.0.0.1",
                    Details = "Datos demostrativos sintéticos - Conexión DB pendiente.",
                    IsSyntheticData = true
                }
            });
        }
    }
}
