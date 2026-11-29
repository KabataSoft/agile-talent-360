using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OpportunitiesController : ControllerBase
{
    private readonly IOpportunityManagementService _opportunityService;

    public OpportunitiesController(IOpportunityManagementService opportunityService)
    {
        _opportunityService = opportunityService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<OpportunityFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _opportunityService.GetFormCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<OpportunitiesBoardResponseDto>> GetOpportunities(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] string? stage,
        [FromQuery] string? status,
        [FromQuery] string? currency,
        [FromQuery] string? responsible,
        [FromQuery] bool onlyOverdueActivities = false,
        CancellationToken cancellationToken = default)
    {
        var response = await _opportunityService.GetOpportunitiesAsync(
            search,
            clientId,
            stage,
            status,
            currency,
            responsible,
            onlyOverdueActivities,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<OpportunityDetailDto>> GetOpportunityDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _opportunityService.GetOpportunityDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "OPPORTUNITY_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<OpportunityDetailDto>> CreateOpportunity(
        [FromBody] CreateOpportunityRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _opportunityService.CreateOpportunityAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetOpportunityDetail), new { id = created.Opportunity.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainContractFormalizationRequiredException ex)
        {
            return Conflict(new { code = "CONTRACT_ACCEPTANCE_REQUIRED", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_OPPORTUNITY", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<OpportunityDetailDto>> UpdateOpportunity(
        long id,
        [FromBody] UpdateOpportunityRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opportunityService.UpdateOpportunityAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "OPPORTUNITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_OPPORTUNITY", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPatch("{id:long}/stage")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<OpportunityDetailDto>> TransitionStage(
        long id,
        [FromBody] TransitionOpportunityStageRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opportunityService.TransitionStageAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "OPPORTUNITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainContractFormalizationRequiredException ex)
        {
            return Conflict(new { code = "CONTRACT_ACCEPTANCE_REQUIRED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPatch("{id:long}/close-lost")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<OpportunityDetailDto>> CloseLost(
        long id,
        [FromBody] CloseOpportunityLostRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opportunityService.CloseOpportunityLostAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "OPPORTUNITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpGet("{opportunityId:long}/activities")]
    public async Task<ActionResult<IReadOnlyList<CommercialActivityDto>>> GetActivities(
        long opportunityId,
        CancellationToken cancellationToken)
    {
        try
        {
            var activities = await _opportunityService.GetActivitiesAsync(opportunityId, cancellationToken);
            return Ok(activities);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "OPPORTUNITY_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost("{opportunityId:long}/activities")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<CommercialActivityDto>> CreateActivity(
        long opportunityId,
        [FromBody] CreateCommercialActivityRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _opportunityService.CreateActivityAsync(opportunityId, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "OPPORTUNITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{opportunityId:long}/activities/{activityId:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<CommercialActivityDto>> UpdateActivity(
        long opportunityId,
        long activityId,
        [FromBody] UpdateCommercialActivityRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _opportunityService.UpdateActivityAsync(opportunityId, activityId, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ACTIVITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }
}
