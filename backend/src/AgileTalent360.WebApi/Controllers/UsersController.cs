using System.Security.Claims;
using AgileTalent360.WebApi.DTOs.Auth;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Services;
using AgileTalent360.WebApi.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(UserManager<ApplicationUser> users, IdentityAdministration administration,
    ApplicationDbContext db, IAuditService audit) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> List()
    {
        var result = new List<UserDto>();
        foreach (var user in await users.Users.OrderBy(u => u.Id).ToListAsync())
            result.Add(await administration.SafeUserAsync(user));
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request)
    {
        try { return Ok(await administration.CreateAsync(request, actorId: long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))); }
        catch (IdentityOperationException ex)
        {
            await RecordDeniedChangeAsync("AccountCreationDenied", null);
            return BadRequest(new { code = "ACCOUNT_CHANGE_REJECTED", message = ex.Message });
        }
    }

    [HttpPut("{id:long}/role")]
    public Task<ActionResult<UserDto>> ChangeRole(long id, ChangeRoleRequest request) =>
        Change(id, request.Role, null);

    [HttpPut("{id:long}/active")]
    public Task<ActionResult<UserDto>> ChangeActive(long id, ChangeActiveRequest request) =>
        Change(id, null, request.IsActive);

    private async Task<ActionResult<UserDto>> Change(long id, string? role, bool? active)
    {
        try
        {
            var result = await administration.ChangeAsync(id,
                long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), role, active);
            return result is null ? NotFound() : Ok(result);
        }
        catch (IdentityOperationException ex)
        {
            await RecordDeniedChangeAsync(role is null ? "AccountActivityChangeDenied" : "AccountRoleChangeDenied", id);
            return BadRequest(new { code = "ACCOUNT_CHANGE_REJECTED", message = ex.Message });
        }
    }

    private async Task RecordDeniedChangeAsync(string action, long? id)
    {
        // The rejected transaction has rolled back; never re-save its tracked changes.
        db.ChangeTracker.Clear();
        audit.StageEvent("Seguridad", "Account", id?.ToString(), action, result: "Denied");
        await db.SaveChangesAsync();
    }
}
