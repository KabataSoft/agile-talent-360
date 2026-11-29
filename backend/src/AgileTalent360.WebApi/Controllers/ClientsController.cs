using AgileTalent360.WebApi.DTOs.Clients;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ClientsController : ControllerBase
{
    private readonly IClientManagementService _clientService;

    public ClientsController(IClientManagementService clientService)
    {
        _clientService = clientService;
    }

    [HttpGet]
    public async Task<ActionResult<ClientsListResponseDto>> GetClients(
        [FromQuery] string? search,
        [FromQuery] string? industry,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var result = await _clientService.GetClientsAsync(search, industry, isActive, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ClientDetailDto>> GetClientDetail(long id, CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _clientService.GetClientDetailAsync(id, cancellationToken);
            return Ok(detail);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDetailDto>> CreateClient(
        [FromBody] CreateClientRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _clientService.CreateClientAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetClientDetail), new { id = created.Id }, created);
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CLIENT", message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDetailDto>> UpdateClient(
        long id,
        [FromBody] UpdateClientRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _clientService.UpdateClientAsync(id, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CLIENT", message = ex.Message });
        }
    }

    [HttpPatch("{id:long}/status")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientDetailDto>> UpdateClientStatus(
        long id,
        [FromBody] UpdateClientStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _clientService.UpdateClientStatusAsync(id, request.IsActive, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpGet("{clientId:long}/contacts")]
    public async Task<ActionResult<IReadOnlyList<ClientContactDto>>> GetContacts(
        long clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            var contacts = await _clientService.GetClientContactsAsync(clientId, cancellationToken);
            return Ok(contacts);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_NOT_FOUND", message = ex.Message });
        }
    }

    [HttpPost("{clientId:long}/contacts")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientContactDto>> CreateContact(
        long clientId,
        [FromBody] CreateClientContactRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _clientService.CreateClientContactAsync(clientId, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "CLIENT_NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CONTACT", message = ex.Message });
        }
    }

    [HttpPut("{clientId:long}/contacts/{contactId:long}")]
    [RequireDemoWriteAccess]
    public async Task<ActionResult<ClientContactDto>> UpdateContact(
        long clientId,
        long contactId,
        [FromBody] UpdateClientContactRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _clientService.UpdateClientContactAsync(clientId, contactId, request, cancellationToken);
            return Ok(updated);
        }
        catch (DomainNotFoundException ex)
        {
            return NotFound(new { code = "NOT_FOUND", message = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { code = "VALIDATION_ERROR", message = ex.Message });
        }
        catch (DomainConflictException ex)
        {
            return Conflict(new { code = "DUPLICATE_CONTACT", message = ex.Message });
        }
    }
}
