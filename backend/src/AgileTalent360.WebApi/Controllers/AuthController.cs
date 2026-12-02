using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Auth;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(
    UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    IdentityAdministration administration, IAntiforgery antiforgery,
    ApplicationDbContext db, IAuditService audit) : ControllerBase
{
    private static readonly ApplicationUser DummyUser = new();
    private static readonly PasswordHasher<ApplicationUser> DummyHasher = new();
    private static readonly string DummyHash = DummyHasher.HashPassword(DummyUser, Guid.NewGuid().ToString());

    [HttpGet("csrf")]
    public IActionResult Csrf() =>
        Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken! });

    [HttpGet("session")]
    public async Task<ActionResult<SessionDto>> Session() =>
        Ok(await administration.SessionAsync((await users.GetUserAsync(User))!));

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<SessionDto>> Login(LoginRequest request)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await IdentityAdministration.LockAsync(db);
        var user = await users.FindByNameAsync(request.UserName);
        var valid = false;
        if (user is not null && user.IsActive && !await users.IsLockedOutAsync(user))
            valid = (await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded;
        else
            DummyHasher.VerifyHashedPassword(DummyUser, DummyHash, request.Password);
        audit.StageEvent("Seguridad", "Session", valid ? user!.Id.ToString() : null,
            valid ? "LoginSucceeded" : "LoginFailed", result: valid ? "Success" : "Failed",
            explicitActor: new(valid ? "AuthenticatedUser" : "Authentication",
                valid ? $"user:{user!.Id}" : "Anonymous", "NotCollected", valid));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (!valid)
            return Unauthorized(new { code = "INVALID_CREDENTIALS", message = "Credenciales no válidas o acceso no disponible." });
        await signIn.SignInAsync(user!, isPersistent: false);
        return Ok(await administration.SessionAsync(user!));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await IdentityAdministration.LockAsync(db);
        var user = (await users.GetUserAsync(User))!;
        // Logout revokes ALL sessions of this account, including copied cookies.
        IdentityAdministration.RequireSuccess(await users.UpdateSecurityStampAsync(user));
        audit.StageEvent("Seguridad", "Session", user.Id.ToString(), "Logout");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await signIn.SignOutAsync();
        return NoContent();
    }
}
