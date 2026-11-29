using AgileTalent360.WebApi.DTOs.Services;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ServicesController : ControllerBase
{
    private readonly IServiceManagementService _serviceManagement;

    public ServicesController(IServiceManagementService serviceManagement)
    {
        _serviceManagement = serviceManagement;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<ServiceFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _serviceManagement.GetFormCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<ServicesListResponseDto>> GetServices(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? responsible,
        [FromQuery] long? contractId,
        [FromQuery] long? clientId,
        CancellationToken cancellationToken = default)
    {
        var response = await _serviceManagement.GetServicesAsync(
            search,
            status,
            responsible,
            contractId,
            clientId,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ServiceDetailDto>> GetServiceDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _serviceManagement.GetServiceDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "SERVICE_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ServiceDetailDto>> RegisterOrActivateService(
        [FromBody] ActivateOrRegisterServiceRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _serviceManagement.RegisterOrActivateServiceAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetServiceDetail), new { id = created.Service.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CONTRACT_SERVICE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ServiceDetailDto>> UpdateServiceOperationalInfo(
        long id,
        [FromBody] UpdateServiceOperationalInfoRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _serviceManagement.UpdateServiceOperationalInfoAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "SERVICE_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "SERVICE_IMMUTABLE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/status")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ServiceDetailDto>> TransitionServiceStatus(
        long id,
        [FromBody] TransitionServiceStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _serviceManagement.TransitionServiceStatusAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "SERVICE_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "SERVICE_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "INVALID_SERVICE_TRANSITION", message = ex.Message });
        }
    }
}
