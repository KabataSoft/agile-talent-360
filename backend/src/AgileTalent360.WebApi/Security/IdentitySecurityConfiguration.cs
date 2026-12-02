using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Security;

public static class IdentitySecurityConfiguration
{
    public const string Administrator = "Administrador";
    public const string Management = "Gerencia";
    public const string Recruitment = "Reclutamiento";
    public const string Commercial = "Comercial";
    public const string Auditor = "Auditor";

    public static readonly IReadOnlyList<string> Roles =
        Array.AsReadOnly(new[] { Administrator, Management, Recruitment, Commercial, Auditor });

    public static IServiceCollection AddAgileIdentity(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, IdentityRole<long>>(options =>
        {
            options.Password.RequiredLength = 14;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;
            options.User.RequireUniqueEmail = true;
        })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-AgileTalent360";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);
        services.ConfigureApplicationCookie(options =>
            options.Events.OnValidatePrincipal = async context =>
            {
                var manager = context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
                var user = await manager.ValidateSecurityStampAsync(context.Principal);
                if (user is null || !user.IsActive ||
                    await manager.UserManager.IsLockedOutAsync(user))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                }
            });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "__Host-AgileTalent360-Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });
        services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            options.Conventions.Add(new EndpointPermissionConvention());
        });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser().Build();
            foreach (var (permission, roles) in PermissionCatalog.RoleGrants)
                options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().RequireRole(roles));
            options.AddPolicy("Deny.Unknown", policy => policy.RequireAssertion(_ => false));
            options.AddPolicy("Reports.Export", policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.Resource is HttpContext http &&
                    PermissionCatalog.ReportPermission(http.Request.RouteValues["reportKey"]?.ToString()) is { } family &&
                    PermissionCatalog.Has(context.User, family)));
        });

        return services;
    }
}
