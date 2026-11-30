using AgileTalent360.WebApi.DTOs.Candidates;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ApplicationsController : ControllerBase
{
    private readonly ICandidateAndApplicationService _applicationService;

    public ApplicationsController(ICandidateAndApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ApplicationItemDto>>> GetApplications(
        [FromQuery] long? jobPositionId,
        [FromQuery] long? candidateId,
        [FromQuery] string? stageCode,
        [FromQuery] string? alignmentDecision,
        CancellationToken cancellationToken = default)
    {
        var items = await _applicationService.GetApplicationsAsync(
            jobPositionId,
            candidateId,
            stageCode,
            alignmentDecision,
            cancellationToken);

        return Ok(items);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApplicationItemDto>> GetApplicationDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _applicationService.GetApplicationDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "APPLICATION_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ApplicationItemDto>> CreateApplication(
        [FromBody] CreateApplicationRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _applicationService.CreateApplicationAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetApplicationDetail), new { id = created.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_APPLICATION", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/stage")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ApplicationItemDto>> TransitionApplicationStage(
        long id,
        [FromBody] TransitionApplicationStageRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _applicationService.TransitionApplicationStageAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "APPLICATION_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "VACANCY_CLOSED_OR_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "INVALID_STAGE_TRANSITION", message = ex.Message });
        }
    }

    [HttpPut("{id:long}/evaluation")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ApplicationItemDto>> EvaluateApplicationProfile(
        long id,
        [FromBody] EvaluateApplicationProfileRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var evaluated = await _applicationService.EvaluateApplicationProfileAsync(id, request, cancellationToken);
            return Ok(evaluated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "APPLICATION_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }
}
