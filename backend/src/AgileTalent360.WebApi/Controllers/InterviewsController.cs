using AgileTalent360.WebApi.DTOs.Interviews;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class InterviewsController : ControllerBase
{
    private readonly IInterviewManagementService _interviewService;

    public InterviewsController(IInterviewManagementService interviewService)
    {
        _interviewService = interviewService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<InterviewFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _interviewService.GetCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<InterviewsListResponseDto>> GetInterviews(
        [FromQuery] string? search,
        [FromQuery] long? candidateId,
        [FromQuery] long? jobPositionId,
        [FromQuery] long? clientId,
        [FromQuery] long? jobApplicationId,
        [FromQuery] string? interviewer,
        [FromQuery] string? modality,
        [FromQuery] string? status,
        [FromQuery] DateTime? scheduledFrom,
        [FromQuery] DateTime? scheduledTo,
        [FromQuery] string? timeView,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var response = await _interviewService.GetInterviewsAsync(
            search,
            candidateId,
            jobPositionId,
            clientId,
            jobApplicationId,
            interviewer,
            modality,
            status,
            scheduledFrom,
            scheduledTo,
            timeView,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<InterviewDetailDto>> GetInterviewDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _interviewService.GetInterviewDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "INTERVIEW_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<InterviewDetailDto>> ScheduleInterview(
        [FromBody] ScheduleInterviewRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _interviewService.ScheduleInterviewAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetInterviewDetail), new { id = created.Interview.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "INTERVIEW_SCHEDULE_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<InterviewDetailDto>> UpdateInterview(
        long id,
        [FromBody] UpdateInterviewRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _interviewService.UpdateInterviewAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "INTERVIEW_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "INTERVIEW_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/reschedule")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<InterviewDetailDto>> RescheduleInterview(
        long id,
        [FromBody] RescheduleInterviewRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var rescheduled = await _interviewService.RescheduleInterviewAsync(id, request, cancellationToken);
            return Ok(rescheduled);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "INTERVIEW_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "INTERVIEW_SCHEDULE_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/cancel")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<InterviewDetailDto>> CancelInterview(
        long id,
        [FromBody] CancelInterviewRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var cancelled = await _interviewService.CancelInterviewAsync(id, request, cancellationToken);
            return Ok(cancelled);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "INTERVIEW_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "INTERVIEW_IMMUTABLE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/result")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<InterviewDetailDto>> RecordInterviewResult(
        long id,
        [FromBody] RecordInterviewResultRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var completed = await _interviewService.RecordInterviewResultAsync(id, request, cancellationToken);
            return Ok(completed);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "INTERVIEW_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "INTERVIEW_ALREADY_CLOSED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }
}
