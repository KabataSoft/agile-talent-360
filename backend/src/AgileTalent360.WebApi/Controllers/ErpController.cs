using AgileTalent360.WebApi.DTOs.Erp;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/erp")]
[Produces("application/json")]
public class ErpController : ControllerBase
{
    private readonly IErpManagementService _erpService;

    public ErpController(IErpManagementService erpService)
    {
        _erpService = erpService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<ErpCatalogsResponseDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _erpService.GetCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet("overview")]
    public async Task<ActionResult<ErpOverviewResponseDto>> GetOverview(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] long? contractId,
        [FromQuery] long? serviceId,
        [FromQuery] string? responsible,
        [FromQuery] string? currency,
        [FromQuery] string? serviceStatus,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        CancellationToken cancellationToken = default)
    {
        var overview = await _erpService.GetOverviewAsync(
            search,
            clientId,
            contractId,
            serviceId,
            responsible,
            currency,
            serviceStatus,
            dateFrom,
            dateTo,
            cancellationToken);

        return Ok(overview);
    }

    [HttpGet("executive-indicators")]
    public async Task<ActionResult<ErpExecutiveIndicatorsDto>> GetExecutiveIndicators(
        CancellationToken cancellationToken = default)
    {
        var indicators = await _erpService.GetExecutiveIndicatorsAsync(cancellationToken);
        return Ok(indicators);
    }

    [HttpGet("revenues")]
    public async Task<ActionResult<ErpRevenuesListResponseDto>> GetRevenues(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] long? contractId,
        [FromQuery] long? serviceId,
        [FromQuery] string? currency,
        [FromQuery] string? economicStatus,
        [FromQuery] string? responsible,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        CancellationToken cancellationToken = default)
    {
        var response = await _erpService.GetRevenuesAsync(
            search,
            clientId,
            contractId,
            serviceId,
            currency,
            economicStatus,
            responsible,
            dateFrom,
            dateTo,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("costs")]
    public async Task<ActionResult<ErpCostsListResponseDto>> GetCosts(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] long? contractId,
        [FromQuery] long? serviceId,
        [FromQuery] string? currency,
        [FromQuery] string? costNature,
        [FromQuery] string? costCategory,
        [FromQuery] string? responsible,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        CancellationToken cancellationToken = default)
    {
        var response = await _erpService.GetCostsAsync(
            search,
            clientId,
            contractId,
            serviceId,
            currency,
            costNature,
            costCategory,
            responsible,
            dateFrom,
            dateTo,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("services/{serviceId:long}")]
    public async Task<ActionResult<ErpServiceEconomicDetailDto>> GetServiceEconomicDetail(
        long serviceId,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _erpService.GetServiceEconomicDetailAsync(serviceId, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ERP_SERVICE_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost("revenues")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ErpRevenueEntryDto>> RegisterRevenue(
        [FromBody] CreateServiceRevenueRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _erpService.RegisterRevenueAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ERP_RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "ERP_DUPLICATE_REVENUE", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "ERP_REVENUE_VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("revenues/{id:long}/status")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ErpRevenueEntryDto>> UpdateRevenueStatus(
        long id,
        [FromBody] UpdateRevenueCollectionStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _erpService.UpdateRevenueCollectionStatusAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ERP_REVENUE_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "ERP_REVENUE_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "ERP_REVENUE_VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("revenues/{id:long}/rectify")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ErpRevenueEntryDto>> RectifyRevenue(
        long id,
        [FromBody] RectifyServiceRevenueRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var createdAdj = await _erpService.RectifyRevenueAsync(id, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, createdAdj);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ERP_REVENUE_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "ERP_REVENUE_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "ERP_REVENUE_VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("costs")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ErpCostEntryDto>> RegisterCost(
        [FromBody] CreateServiceCostRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _erpService.RegisterCostAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ERP_RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "ERP_DUPLICATE_COST", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "ERP_COST_VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("costs/{id:long}/rectify")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ErpCostEntryDto>> RectifyCost(
        long id,
        [FromBody] RectifyServiceCostRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var createdAdj = await _erpService.RectifyCostAsync(id, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, createdAdj);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "ERP_COST_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "ERP_COST_CONFLICT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "ERP_COST_VALIDATION_ERROR", message = ex.Message });
        }
    }
}
