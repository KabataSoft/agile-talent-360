using AgileTalent360.WebApi.DTOs.Contracts;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ContractsController : ControllerBase
{
    private readonly IContractManagementService _contractService;

    public ContractsController(IContractManagementService contractService)
    {
        _contractService = contractService;
    }

    [HttpGet("catalogs")]
    public async Task<ActionResult<ContractFormCatalogsDto>> GetCatalogs(CancellationToken cancellationToken)
    {
        var catalogs = await _contractService.GetFormCatalogsAsync(cancellationToken);
        return Ok(catalogs);
    }

    [HttpGet]
    public async Task<ActionResult<ContractsListResponseDto>> GetContracts(
        [FromQuery] string? search,
        [FromQuery] long? clientId,
        [FromQuery] long? opportunityId,
        [FromQuery] string? status,
        [FromQuery] string? currency,
        CancellationToken cancellationToken = default)
    {
        var response = await _contractService.GetContractsAsync(
            search,
            clientId,
            opportunityId,
            status,
            currency,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ContractDetailDto>> GetContractDetail(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _contractService.GetContractDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CONTRACT_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ContractDetailDto>> CreateContract(
        [FromBody] CreateContractRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _contractService.CreateContractAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetContractDetail), new { id = created.Contract.Id }, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "RELATED_ENTITY_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CONTRACT", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ContractDetailDto>> UpdateContract(
        long id,
        [FromBody] UpdateContractRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _contractService.UpdateContractAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CONTRACT_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "CONTRACT_LOCKED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }

    [HttpPost("{id:long}/accept")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ContractDetailDto>> AcceptContract(
        long id,
        [FromBody] AcceptContractRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var accepted = await _contractService.AcceptContractAsync(id, request, cancellationToken);
            return Ok(accepted);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CONTRACT_NOT_FOUND", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "ALREADY_ACCEPTED", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
    }
}
