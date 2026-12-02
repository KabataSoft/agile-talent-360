using AgileTalent360.WebApi.DTOs.Audit;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

/// <summary>
/// Consola de Auditoría (Bloque 6C). Expone exclusivamente operaciones de lectura sobre audit_logs.
/// No existe, ni debe existir, un endpoint de edición o eliminación de registros de auditoría:
/// el historial es inmutable por diseño.
/// </summary>
[ApiController]
[Route("api/audit")]
[Produces("application/json")]
public sealed class AuditController : ControllerBase
{
    private readonly IAuditQueryService _auditQueryService;

    public AuditController(IAuditQueryService auditQueryService)
    {
        _auditQueryService = auditQueryService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AuditLogListResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuditLogListResponseDto>> GetAuditLogs(
        [FromQuery] AuditQueryParametersDto query,
        CancellationToken cancellationToken)
    {
        var result = await _auditQueryService.QueryAsync(query, cancellationToken);
        return Ok(result);
    }
}
