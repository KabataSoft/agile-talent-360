using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Auth;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Security;

public sealed class IdentityAdministration(
    ApplicationDbContext db, UserManager<ApplicationUser> users,
    RoleManager<IdentityRole<long>> roles, IAuditService audit)
{
    // Shared PostgreSQL transaction lock serializes bootstrap, role seeding and account changes.
    // No new table or migration is needed, and multiple API replicas obey the same lock.
    public static async Task LockAsync(ApplicationDbContext db, CancellationToken ct = default)
    {
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(62136020261202)", ct);
        // Authentication may have tracked a user before waiting for a competing
        // account mutation. Never authorize a transaction using that stale entity.
        db.ChangeTracker.Clear();
    }

    public static void RequireSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new IdentityOperationException();
    }

    public async Task EnsureRolesAsync()
    {
        if (!(await db.Database.GetAppliedMigrationsAsync()).Contains("20261202182756_Block6CIdentity"))
            throw new InvalidOperationException("El esquema Identity autorizado no está aplicado.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockAsync(db);
        await CreateRolesAsync();
        await tx.CommitAsync();
    }

    private async Task CreateRolesAsync()
    {
        foreach (var name in IdentitySecurityConfiguration.Roles)
            if (!await roles.RoleExistsAsync(name))
            {
                RequireSuccess(await roles.CreateAsync(new IdentityRole<long>(name)));
                audit.StageEvent("Seguridad", "Role", null, "RoleCreated", $"role={name}",
                    explicitActor: new("SystemConfiguration", "SystemConfiguration", "NotCollected", false));
            }
        await db.SaveChangesAsync();
    }

    public async Task<SessionDto> SessionAsync(ApplicationUser user)
    {
        var names = (await users.GetRolesAsync(user)).Order().ToArray();
        return new(user.Id, user.UserName!, user.FullName, names, PermissionCatalog.ForRoles(names));
    }

    public async Task<UserDto> SafeUserAsync(ApplicationUser user) =>
        new(user.Id, user.UserName!, user.Email, user.FullName, user.IsActive,
            (await users.GetRolesAsync(user)).Order().ToArray());

    public async Task<UserDto> CreateAsync(CreateUserRequest request, bool bootstrap = false, long? actorId = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockAsync(db);
        if (bootstrap)
        {
            if (!(await db.Database.GetAppliedMigrationsAsync()).Contains("20261202182756_Block6CIdentity"))
                throw new IdentityOperationException();
            if (await users.Users.AnyAsync())
                throw new IdentityOperationException();
            await CreateRolesAsync();
        }
        else
            await RequireAdministratorAsync(actorId);
        if (!IdentitySecurityConfiguration.Roles.Contains(request.Role))
            throw new IdentityOperationException();
        var user = new ApplicationUser
        {
            UserName = request.UserName.Trim(), Email = request.Email.Trim(),
            FullName = request.FullName.Trim(), IsActive = true, LockoutEnabled = true
        };
        RequireSuccess(await users.CreateAsync(user, request.Password));
        RequireSuccess(await users.AddToRoleAsync(user, request.Role));
        audit.StageEvent("Seguridad", "Account", user.Id.ToString(),
            bootstrap ? "BootstrapAdmin" : "AccountCreated", $"role={request.Role}",
            explicitActor: bootstrap ? new("OfflineBootstrap", "OfflineBootstrap", "NotCollected", false) : null);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await SafeUserAsync(user);
    }

    public async Task<UserDto?> ChangeAsync(long id, long actorId, string? role, bool? active)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockAsync(db);
        // Recheck the actor under the same lock: authorization may have raced a revocation.
        await RequireAdministratorAsync(actorId);
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return null;
        if (id == actorId || (role is not null && !IdentitySecurityConfiguration.Roles.Contains(role)))
            throw new IdentityOperationException();
        if (await users.IsInRoleAsync(user, IdentitySecurityConfiguration.Administrator) &&
            (active == false || (role is not null && role != IdentitySecurityConfiguration.Administrator)))
        {
            var admins = await users.GetUsersInRoleAsync(IdentitySecurityConfiguration.Administrator);
            if (admins.Count(a => a.IsActive) <= 1)
                throw new IdentityOperationException();
        }
        if (role is not null)
        {
            RequireSuccess(await users.RemoveFromRolesAsync(user, await users.GetRolesAsync(user)));
            RequireSuccess(await users.AddToRoleAsync(user, role));
        }
        if (active.HasValue) user.IsActive = active.Value;
        RequireSuccess(await users.UpdateSecurityStampAsync(user));
        audit.StageEvent("Seguridad", "Account", id.ToString(),
            role is null ? "AccountActivityChanged" : "AccountRoleChanged",
            role is null ? $"active={active}" : $"role={role}");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await SafeUserAsync(user);
    }

    private async Task RequireAdministratorAsync(long? actorId)
    {
        var actor = actorId.HasValue ? await users.FindByIdAsync(actorId.Value.ToString()) : null;
        if (actor is null || !actor.IsActive || !await users.IsInRoleAsync(actor, IdentitySecurityConfiguration.Administrator))
            throw new IdentityOperationException();
    }
}

public sealed class IdentityOperationException : Exception
{
    public IdentityOperationException() : base("No fue posible realizar el cambio de cuenta solicitado.") { }
}
