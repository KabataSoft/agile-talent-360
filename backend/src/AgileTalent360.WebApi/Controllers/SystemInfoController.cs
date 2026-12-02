using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SystemInfoController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDemoDataSeeder _demoSeeder;
    private readonly IConfiguration _config;

    public SystemInfoController(
        ApplicationDbContext dbContext,
        IDemoDataSeeder demoSeeder,
        IConfiguration config)
    {
        _dbContext = dbContext;
        _demoSeeder = demoSeeder;
        _config = config;
    }

    [HttpGet]
    public IActionResult GetInfo()
    {
        var nowUtc = DateTime.UtcNow;
        var info = new
        {
            Project = "Agile Talent 360",
            Client = _config["SystemInfo:Client"] ?? "Agile Talent Partner S.A.",
            Country = _config["SystemInfo:Country"] ?? "Costa Rica",
            Version = _config["SystemInfo:Version"] ?? "1.1.0-fase2-bloque1",
            Environment = _config["SystemInfo:Environment"] ?? "Development",
            Phase = "Bloque 6C: Autenticación individual, permisos del servidor y auditoría transversal (sobre Bloque 6B: Reportes y Bloque 6A: Dashboard de Inicio)",
            DefaultCurrency = CurrencyCodes.Default,
            SupportedCurrencies = CurrencyCodes.Supported,
            ServerTimeUtc = nowUtc.ToString("o"),
            ServerTimeCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(nowUtc),
            AuthenticationStatus = "ASP.NET Core Identity: sesión individual HTTPS, cookies seguras, CSRF y permisos del servidor.",
            Modules = new[]
            {
                new { Id = "dashboard", Name = "Dashboard Gerencial de Inicio", Status = "Activo (Bloque 6A)", Description = "Resumen ejecutivo conectado en vivo a PostgreSQL (Comercial, Servicios, Talento, BPM, Economía ERP y Atención Requerida)." },
                new { Id = "reports", Name = "Reportes Gerenciales Integrados", Status = "Activo (Bloque 6B)", Description = "Catálogo de 5 familias de reportes gerenciales conectados a PostgreSQL con filtros dinámicos, minimización de PII y exportación CSV UTF-8 protegida." },
                new { Id = "crm", Name = "CRM (Clientes, Oportunidades y Contratos)", Status = "Activo (Bloques 2A, 2B y 3A)", Description = "Gestión real de clientes, contactos, embudo Kanban y formalización contractual." },
                new { Id = "services", Name = "Servicios Contratados y Activación Operativa", Status = "Activo (Bloque 3B)", Description = "Activación controlada desde contratos aceptados, seguimiento de estados y responsable operativo." },
                new { Id = "recruitment", Name = "Reclutamiento, Entrevistas y Decisiones Cliente", Status = "Activo (Bloques 4A, 4B, 4C.1 y 4C.2)", Description = "Vacantes, candidatos, postulaciones multi-vacante, entrevistas, presentación de finalistas, decisiones formales del cliente y seguimiento BPM." },
                new { Id = "bpm", Name = "BPM (Comparación Académica Bizagi vs. Operación Real)", Status = "Activo (Referencia Aislada + Tiempos Observados)", Description = "Referencia académica Taller 2 (As-Is 4.985 min / To-Be 3.315 min / -33,5 %) estrictamente separada de métricas observadas reales." },
                new { Id = "erp", Name = "Operación ERP (Ingresos, Costos y Rentabilidad)", Status = "Activo (Bloque 5)", Description = "Control económico multimoneda (CRC/USD), ingresos reconocidos/facturados/cobrados, costos estimados vs. reales, rentabilidad por servicio/cliente e indicadores gerenciales." },
                new { Id = "audit", Name = "Auditoría y Trazabilidad", Status = "Activo (Transaccional e Inmutable)", Description = "Registro atómico e inmutable de operaciones y actores." }
            }
        };

        return Ok(info);
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<IEnumerable<AuditLog>>> GetAuditLogs()
    {
        var logs = await _dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(50)
            .ToListAsync();

        return Ok(logs);
    }

    [HttpGet("foundation-summary")]
    public async Task<IActionResult> GetFoundationSummary()
    {
        var appliedMigrations = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.GetAppliedMigrationsAsync()
            : Enumerable.Empty<string>();

        var academicBenchmarks = await _dbContext.BpmBenchmarkReferences
            .AsNoTracking()
            .Select(b => new
            {
                b.BenchmarkCode,
                b.ProcessName,
                b.AsIsMinutes,
                b.ToBeEstimatedMinutes,
                b.ExpectedReductionPercentage,
                b.IsAcademicReferenceOnly,
                b.MethodologyNotes
            })
            .ToListAsync();

        var opportunities = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .ToListAsync();

        var weightedForecastByCurrency = MonetaryAmount.SumByCurrency(
            opportunities
                .Where(o => o.Status == OpportunityStatuses.Abierta)
                .Select(o => o.GetWeightedForecast()));

        var wonTotalsByCurrency = MonetaryAmount.SumByCurrency(
            opportunities
                .Where(o => o.Status == OpportunityStatuses.Ganada)
                .Select(o => new MonetaryAmount(o.EstimatedAmount, o.Currency)));

        var summary = new
        {
            TimestampUtc = DateTime.UtcNow.ToString("o"),
            TimestampCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(DateTime.UtcNow),
            DefaultCurrency = CurrencyCodes.Default,
            SupportedCurrencies = CurrencyCodes.Supported,
            AppliedMigrations = appliedMigrations,
            AcademicBpmReferences = academicBenchmarks,
            OperationalCounts = new
            {
                ServiceCatalogItems = await _dbContext.ServiceCatalogItems.CountAsync(),
                SelectionStages = await _dbContext.SelectionStages.CountAsync(),
                TeamMembers = await _dbContext.TeamMembers.CountAsync(),
                Clients = await _dbContext.Clients.CountAsync(),
                ClientContacts = await _dbContext.ClientContacts.CountAsync(),
                CommercialOpportunities = opportunities.Count,
                OpportunityStageHistories = await _dbContext.OpportunityStageHistories.CountAsync(),
                CommercialActivities = await _dbContext.CommercialActivities.CountAsync(),
                Contracts = await _dbContext.Contracts.CountAsync(),
                Services = await _dbContext.Services.CountAsync(),
                JobPositions = await _dbContext.JobPositions.CountAsync(),
                Candidates = await _dbContext.Candidates.CountAsync(),
                JobApplications = await _dbContext.JobApplications.CountAsync(),
                JobApplicationHistories = await _dbContext.JobApplicationHistories.CountAsync(),
                Interviews = await _dbContext.Interviews.CountAsync(),
                ClientDecisions = await _dbContext.ClientDecisions.CountAsync(),
                ServiceRevenueEntries = await _dbContext.ServiceRevenueEntries.CountAsync(),
                ServiceCostEntries = await _dbContext.ServiceCostEntries.CountAsync(),
                AuditLogs = await _dbContext.AuditLogs.CountAsync()
            },
            OpenWeightedForecastByCurrency = weightedForecastByCurrency,
            ClosedWonByCurrency = wonTotalsByCurrency
        };

        return Ok(summary);
    }

    [HttpPost("seed-demo")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<DemoSeedResult>> SeedControlledDemo(CancellationToken cancellationToken)
    {
        var result = await _demoSeeder.SeedControlledDemoScenarioAsync(cancellationToken);
        return Ok(result);
    }
}
