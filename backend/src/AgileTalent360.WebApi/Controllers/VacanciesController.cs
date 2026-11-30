using AgileTalent360.WebApi.DTOs.Vacancies;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class VacanciesController : ControllerBase
{
    private readonly IVacancyManagementService _vacancyService;

    public VacanciesController(IVacancyManagementService vacancyService)
    {
        _vacancyService = vacancyService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<VacancyFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _vacancyService.GetFormCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<VacanciesListResponseDto>> GetVacancies(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] long? serviceId,
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] long? responsibleTeamMemberId,
        [FromQuery] DateTime? openedFrom,
        [FromQuery] DateTime? openedTo,
        [FromQuery] DateTime? targetFrom,
        [FromQuery] DateTime? targetTo,
        [FromQuery] string? scheduleAlert,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var response = await _vacancyService.GetVacanciesAsync(
            search,
            clientId,
            serviceId,
            status,
            priority,
            responsibleTeamMemberId,
            openedFrom,
            openedTo,
            targetFrom,
            targetTo,
            scheduleAlert,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<VacancyDetailDto>> GetVacancyDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _vacancyService.GetVacancyDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "VACANCY_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<VacancyDetailDto>> CreateVacancy(
        [FromBody] CreateVacancyRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _vacancyService.CreateVacancyAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetVacancyDetail), new { id = created.Vacancy.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "VACANCY_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<VacancyDetailDto>> UpdateVacancy(
        long id,
        [FromBody] UpdateVacancyRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _vacancyService.UpdateVacancyAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "VACANCY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "VACANCY_IMMUTABLE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/status")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<VacancyDetailDto>> TransitionVacancyStatus(
        long id,
        [FromBody] TransitionVacancyStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _vacancyService.TransitionVacancyStatusAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "VACANCY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "VACANCY_REOPEN_REQUIRED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "INVALID_VACANCY_TRANSITION", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/reopen")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<VacancyDetailDto>> ReopenVacancy(
        long id,
        [FromBody] ReopenVacancyRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var reopened = await _vacancyService.ReopenVacancyAsync(id, request, cancellationToken);
            return Ok(reopened);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "VACANCY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "INVALID_REOPEN_REQUEST", message = ex.Message });
        }
    }
}
