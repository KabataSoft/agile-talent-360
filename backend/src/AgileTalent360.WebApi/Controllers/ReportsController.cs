using AgileTalent360.WebApi.DTOs.Reports;
using AgileTalent360.WebApi.Services;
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

    public ReportsController(IManagementReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("catalog")]
    [ProducesResponseType(typeof(ReportsCatalogResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportsCatalogResponseDto>> GetCatalog(CancellationToken cancellationToken)
    {
        var catalog = await _reportService.GetCatalogsAsync(cancellationToken);
        return Ok(catalog);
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
    [Produces("text/csv")]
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
            return File(csv.ContentBytes, csv.ContentType, csv.FileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_REPORT_EXPORT_REQUEST", message = ex.Message });
        }
    }
}
