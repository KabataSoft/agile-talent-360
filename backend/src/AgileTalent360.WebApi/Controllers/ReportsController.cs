using System.Text.Json;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Reports;
using AgileTalent360.WebApi.Services;
using AgileTalent360.WebApi.Security;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

/// <summary>
/// Módulo de Reportes Gerenciales Integrados (Bloque 6B).
/// Endpoints estrictamente de lectura sobre PostgreSQL con filtros tipados, paginación y exportación CSV protegida.
/// </summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public sealed class ReportsController : ControllerBase
{
    private readonly IManagementReportService _reportService;
    private readonly IAuditService _auditService;
    private readonly ApplicationDbContext _dbContext;

    public ReportsController(
        IManagementReportService reportService,
        IAuditService auditService,
        ApplicationDbContext dbContext)
    {
        _reportService = reportService;
        _auditService = auditService;
        _dbContext = dbContext;
    }

    [HttpGet("catalog")]
    [ProducesResponseType(typeof(ReportsCatalogResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportsCatalogResponseDto>> GetCatalog(CancellationToken cancellationToken)
    {
        var catalog = await _reportService.GetCatalogsAsync(cancellationToken);
        return Ok(new ReportsCatalogResponseDto
        {
            GeneratedAtNaturalCr = catalog.GeneratedAtNaturalCr,
            AuthenticationLimitationNotice = "Bloque 6C: acceso autenticado y autorizado por familia de reporte.",
            PrivacyAndPiiNotice = catalog.PrivacyAndPiiNotice,
            MetabaseComplementaryNotice = catalog.MetabaseComplementaryNotice,
            MaxCsvExportRows = catalog.MaxCsvExportRows,
            Families = catalog.Families.Where(f => PermissionCatalog.ReportPermission(f.Key) is { } p && PermissionCatalog.Has(User, p)).ToArray(),
            Clients = catalog.Clients,
            Contracts = PermissionCatalog.Has(User, "Commercial.Read") ? catalog.Contracts : [],
            Services = catalog.Services,
            Vacancies = PermissionCatalog.Has(User, "Reports.Recruitment") ? catalog.Vacancies : [],
            Responsibles = catalog.Responsibles,
            Currencies = catalog.Currencies,
            Priorities = catalog.Priorities,
            StatusesByFamily = catalog.StatusesByFamily.Where(f => PermissionCatalog.ReportPermission(f.Key) is { } p && PermissionCatalog.Has(User, p))
                .ToDictionary(f => f.Key, f => f.Value)
        });
    }

    [HttpGet("comercial")]
    [ProducesResponseType(typeof(CommercialReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CommercialReportResponseDto>> GetCommercialReport(
        [FromQuery] ReportQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _reportService.GetCommercialReportAsync(query, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_REPORT_FILTERS", message = ex.Message });
        }
    }

    [HttpGet("vacantes-reclutamiento")]
    [ProducesResponseType(typeof(VacanciesRecruitmentReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<VacanciesRecruitmentReportResponseDto>> GetVacanciesRecruitmentReport(
        [FromQuery] ReportQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _reportService.GetVacanciesRecruitmentReportAsync(query, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_REPORT_FILTERS", message = ex.Message });
        }
    }

    [HttpGet("entrevistas-seleccion")]
    [ProducesResponseType(typeof(InterviewsSelectionReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InterviewsSelectionReportResponseDto>> GetInterviewsSelectionReport(
        [FromQuery] ReportQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _reportService.GetInterviewsSelectionReportAsync(query, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_REPORT_FILTERS", message = ex.Message });
        }
    }

    [HttpGet("decisiones-bpm")]
    [ProducesResponseType(typeof(ClientDecisionsBpmReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ClientDecisionsBpmReportResponseDto>> GetClientDecisionsBpmReport(
        [FromQuery] ReportQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _reportService.GetClientDecisionsBpmReportAsync(query, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_REPORT_FILTERS", message = ex.Message });
        }
    }

    [HttpGet("economico-erp")]
    [ProducesResponseType(typeof(EconomicErpReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EconomicErpReportResponseDto>> GetEconomicErpReport(
        [FromQuery] ReportQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _reportService.GetEconomicErpReportAsync(query, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_REPORT_FILTERS", message = ex.Message });
        }
    }

    [HttpGet("{reportKey}/export.csv")]
    [Produces("text/csv", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReportCsv(
        [FromRoute] string reportKey,
        [FromQuery] ReportQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        try
        {
            var csv = await _reportService.ExportReportCsvAsync(reportKey, query, cancellationToken);
            Response.Headers["X-Export-Row-Count"] = csv.ExportedRowsCount.ToString();
            Response.Headers["X-Export-Truncated"] = csv.IsTruncatedByLimit ? "true" : "false";

            // Auditoría de la exportación: quién, cuándo, qué reporte y qué filtros utilizó.
            // No se copia el contenido exportado (filas/columnas) al registro de auditoría.
            _auditService.StageEvent(
                module: "Reportes",
                entityName: "CsvExport",
                entityId: PermissionCatalog.ReportPermission(reportKey) is null ? "unknown" : reportKey,
                action: "Export",
                details: BuildExportAuditDetails(query, csv.ExportedRowsCount, csv.IsTruncatedByLimit),
                result: "Success");
            await _dbContext.SaveChangesAsync(cancellationToken);

            return File(csv.ContentBytes, csv.ContentType, csv.FileName);
        }
        catch (ArgumentException)
        {
            _auditService.StageEvent(
                module: "Reportes",
                entityName: "CsvExport",
                entityId: PermissionCatalog.ReportPermission(reportKey) is null ? "unknown" : reportKey,
                action: "Export",
                details: BuildExportAuditDetails(query, 0, false),
                result: "Failed");
            await _dbContext.SaveChangesAsync(cancellationToken);

            return BadRequest(new { code = "INVALID_REPORT_EXPORT_REQUEST", message = "La solicitud de exportación contiene filtros no válidos." });
        }
    }

    private static string BuildExportAuditDetails(ReportQueryParametersDto query, int exportedRowsCount, bool isTruncated)
    {
        var filters = new
        {
            clientId = query.ClientId,
            serviceId = query.ServiceId,
            contractId = query.ContractId,
            jobPositionId = query.JobPositionId,
            dateFrom = query.DateFrom,
            dateTo = query.DateTo,
            exportedRowsCount,
            isTruncated
        };

        return JsonSerializer.Serialize(filters);
    }
}
