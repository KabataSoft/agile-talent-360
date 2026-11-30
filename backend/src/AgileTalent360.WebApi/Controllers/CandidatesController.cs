using AgileTalent360.WebApi.DTOs.Candidates;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CandidatesController : ControllerBase
{
    private readonly ICandidateAndApplicationService _candidateService;

    public CandidatesController(ICandidateAndApplicationService candidateService)
    {
        _candidateService = candidateService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<CandidateFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _candidateService.GetCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<CandidatesListResponseDto>> GetCandidates(
        [FromQuery] string? search,
        [FromQuery] bool? isAvailable,
        [FromQuery] string? location,
        [FromQuery] string? stageCode,
        [FromQuery] string? currency,
        [FromQuery] bool? onlyWithActiveProcesses,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var response = await _candidateService.GetCandidatesAsync(
            search,
            isAvailable,
            location,
            stageCode,
            currency,
            onlyWithActiveProcesses,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<CandidateDetailDto>> GetCandidateDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _candidateService.GetCandidateDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CANDIDATE_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<CandidateDetailDto>> CreateCandidate(
        [FromBody] CreateCandidateRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _candidateService.CreateCandidateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetCandidateDetail), new { id = created.Candidate.Id }, created);
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CANDIDATE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<CandidateDetailDto>> UpdateCandidate(
        long id,
        [FromBody] UpdateCandidateRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _candidateService.UpdateCandidateAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CANDIDATE_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CANDIDATE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }
}
