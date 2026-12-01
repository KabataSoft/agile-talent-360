using AgileTalent360.WebApi.DTOs.ClientDecisions;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/client-decisions")]
[Produces("application/json")]
public class ClientDecisionsController : ControllerBase
{
    private readonly IClientDecisionManagementService _clientDecisionService;

    public ClientDecisionsController(IClientDecisionManagementService clientDecisionService)
    {
        _clientDecisionService = clientDecisionService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<ClientDecisionFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _clientDecisionService.GetCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<ClientDecisionsListResponseDto>> GetClientDecisions(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] long? jobPositionId,
        [FromQuery] long? candidateId,
        [FromQuery] long? jobApplicationId,
        [FromQuery] string? responsible,
        [FromQuery] string? status,
        [FromQuery] string? quickView,
        [FromQuery] DateTime? presentedFrom,
        [FromQuery] DateTime? presentedTo,
        [FromQuery] string? sortBy,
        [FromQuery] int? dueSoonHours,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var response = await _clientDecisionService.GetClientDecisionsAsync(
            search,
            clientId,
            jobPositionId,
            candidateId,
            jobApplicationId,
            responsible,
            status,
            quickView,
            presentedFrom,
            presentedTo,
            sortBy,
            dueSoonHours,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("bpm-summary")]
    public async Task<ActionResult<object>> GetBpmSummary(
        [FromQuery] int? dueSoonHours,
        CancellationToken cancellationToken = default)
    {
        var listResponse = await _clientDecisionService.GetClientDecisionsAsync(
            dueSoonHours: dueSoonHours,
            page: 1,
            pageSize: 1,
            cancellationToken: cancellationToken);

        return Ok(new
        {
            summary = listResponse.Summary,
            bpmComparison = listResponse.BpmComparison
        });
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ClientDecisionDetailDto>> GetClientDecisionDetail(
        long id,
        [FromQuery] int? dueSoonHours,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var detail = await _clientDecisionService.GetClientDecisionDetailAsync(id, dueSoonHours, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_DECISION_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDecisionDetailDto>> PresentFinalist(
        [FromBody] PresentFinalistRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var created = await _clientDecisionService.PresentFinalistAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetClientDecisionDetail), new { id = created.Decision.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_APPLICATION_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "CLIENT_DECISION_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/decision")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDecisionDetailDto>> RecordClientDecision(
        long id,
        [FromBody] RecordClientDecisionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _clientDecisionService.RecordClientDecisionAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_DECISION_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DEFINITIVE_DECISION_LOCKED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/deadline")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDecisionDetailDto>> UpdateDecisionDeadline(
        long id,
        [FromBody] UpdateClientDecisionDeadlineRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _clientDecisionService.UpdateDecisionDeadlineAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_DECISION_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "CLIENT_DECISION_CLOSED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/follow-up")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDecisionDetailDto>> RecordFollowUpAction(
        long id,
        [FromBody] RecordClientFollowUpRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _clientDecisionService.RecordFollowUpActionAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_DECISION_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "CLIENT_DECISION_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }
}
