using System.Security.Claims;
using System.Security.Cryptography;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Data.Migrations;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AgileTalent360.Tests;

public class Block6CIdentityPreflightTests
{
    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddAgileIdentity();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Migration_OnlyCreatesSevenIdentityTablesAndIndexes_WithNoUserOrBusinessData()
    {
        var migration = new Block6CIdentity();
        var tables = migration.UpOperations.OfType<CreateTableOperation>().ToList();
        var expected = new[]
        {
            "AspNetRoleClaims", "AspNetRoles", "AspNetUserClaims", "AspNetUserLogins",
            "AspNetUserRoles", "AspNetUserTokens", "AspNetUsers"
        };
        Assert.Equal(expected, tables.Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.All(migration.UpOperations, operation =>
            Assert.True(operation is CreateTableOperation or CreateIndexOperation or SqlOperation));
        Assert.All(migration.UpOperations.OfType<CreateIndexOperation>(), index =>
            Assert.Contains(index.Table, expected));
        Assert.All(tables.SelectMany(t => t.ForeignKeys), key =>
            Assert.Contains(key.PrincipalTable, expected));
        var acl = Assert.Single(migration.UpOperations.OfType<SqlOperation>());
        Assert.Contains("REVOKE ALL ON TABLE", acl.Sql);
        Assert.DoesNotContain("GRANT ", acl.Sql);
    }

    [Fact]
    public void PreparedConfiguration_RequiresSecureCookies_Csrf_LockoutAndAuthenticationByDefault()
    {
        using var provider = CreateServices();
        var cookie = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Strict, cookie.Cookie.SameSite);
        Assert.StartsWith("__Host-", cookie.Cookie.Name);
        Assert.Null(cookie.Cookie.Domain);
        Assert.Equal("/", cookie.Cookie.Path);
        Assert.Equal(TimeSpan.FromMinutes(30), cookie.ExpireTimeSpan);
        Assert.False(cookie.SlidingExpiration);

        var csrf = provider.GetRequiredService<IOptions<AntiforgeryOptions>>().Value;
        Assert.Equal("X-CSRF-TOKEN", csrf.HeaderName);
        Assert.True(csrf.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, csrf.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Strict, csrf.Cookie.SameSite);
        Assert.Contains(provider.GetRequiredService<IOptions<MvcOptions>>().Value.Filters,
            filter => filter is AutoValidateAntiforgeryTokenAttribute);

        var identity = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        Assert.Equal(14, identity.Password.RequiredLength);
        Assert.Equal(5, identity.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), identity.Lockout.DefaultLockoutTimeSpan);
        Assert.Equal(5, IdentitySecurityConfiguration.Roles.Count);
    }

    [Theory]
    [InlineData("Users.Manage", "Administrador", true)]
    [InlineData("Users.Manage", "Gerencia", false)]
    [InlineData("Users.Manage", "Reclutamiento", false)]
    [InlineData("Users.Manage", "Comercial", false)]
    [InlineData("Users.Manage", "Auditor", false)]
    [InlineData("Audit.Read", "Auditor", true)]
    [InlineData("Audit.Read", "Comercial", false)]
    [InlineData("Candidates.ReadSensitive", "Reclutamiento", true)]
    [InlineData("Candidates.ReadSensitive", "Gerencia", false)]
    [InlineData("Candidates.ReadSensitive", "Auditor", false)]
    [InlineData("Finance.Read", "Gerencia", true)]
    [InlineData("Finance.Read", "Reclutamiento", false)]
    [InlineData("Finance.Write", "Gerencia", false)]
    [InlineData("Commercial.Write", "Comercial", true)]
    [InlineData("Commercial.Write", "Auditor", false)]
    [InlineData("Recruitment.Write", "Reclutamiento", true)]
    [InlineData("Recruitment.Write", "Auditor", false)]
    public async Task PreparedBackendPolicies_EnforceRoleAndSensitiveDataBoundaries(
        string policy, string role, bool allowed)
    {
        using var provider = CreateServices();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "preflight-only"),
            new Claim(ClaimTypes.Role, role)
        }, IdentityConstants.ApplicationScheme));
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy)).Succeeded);
    }

    [Fact]
    public async Task PreparedFallbackPolicy_DeniesAnonymousUsers()
    {
        using var provider = CreateServices();
        var policy = await provider.GetRequiredService<IAuthorizationPolicyProvider>()
            .GetFallbackPolicyAsync();
        Assert.NotNull(policy);
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        Assert.False((await authorization.AuthorizeAsync(
            new ClaimsPrincipal(new ClaimsIdentity()), null, policy!)).Succeeded);
    }

    [Fact]
    public async Task Antiforgery_RejectsMissingToken_AndAcceptsMatchingCookieAndHeader()
    {
        using var provider = CreateServices();
        var antiforgery = provider.GetRequiredService<IAntiforgery>();
        var issueContext = new DefaultHttpContext { RequestServices = provider };
        issueContext.Request.Scheme = "https";
        var tokens = antiforgery.GetAndStoreTokens(issueContext);
        Assert.NotNull(tokens.RequestToken);
        var setCookie = issueContext.Response.Headers.SetCookie.ToString();
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);

        var request = new DefaultHttpContext { RequestServices = provider };
        request.Request.Scheme = "https";
        request.Request.Method = "POST";
        await Assert.ThrowsAsync<AntiforgeryValidationException>(() =>
            antiforgery.ValidateRequestAsync(request));

        request.Request.Headers.Cookie = setCookie.Split(';')[0];
        request.Request.Headers["X-CSRF-TOKEN"] = tokens.RequestToken;
        await antiforgery.ValidateRequestAsync(request);
    }

    [Fact]
    public void Passwords_UseIdentityHasher_AndRejectInvalidInput()
    {
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var hasher = new PasswordHasher<ApplicationUser>();
        var user = new ApplicationUser();
        var hash = hasher.HashPassword(user, password);
        Assert.NotEqual(password, hash);
        Assert.Equal(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(user, hash, password));
        Assert.Equal(PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, hash, password + "-invalid"));
    }
}
