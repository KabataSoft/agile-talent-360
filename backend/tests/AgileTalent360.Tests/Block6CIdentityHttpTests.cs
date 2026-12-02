using System.Net;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Auth;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace AgileTalent360.Tests;

public sealed class Block6CIdentityHttpTests
{
    [Fact]
    public async Task RealPostgres_InitializerRevokesIdentityAccess_EvenWithoutReaderPassword()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        await app.WithScope(async scope =>
        {
            var db = scope.GetRequiredService<ApplicationDbContext>();
            await db.Database.ExecuteSqlRawAsync("""
                DO $test$ BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'metabase_reader') THEN
                        CREATE ROLE metabase_reader NOLOGIN;
                    END IF;
                END $test$;
                GRANT SELECT ON TABLE "AspNetUsers" TO metabase_reader;
                """);
            var oldPassword = Environment.GetEnvironmentVariable("METABASE_READONLY_PASSWORD");
            var oldUser = Environment.GetEnvironmentVariable("METABASE_READONLY_USER");
            try
            {
                Environment.SetEnvironmentVariable("METABASE_READONLY_PASSWORD", null);
                Environment.SetEnvironmentVariable("METABASE_READONLY_USER", "metabase_reader");
                await DbInitializer.EnsureMetabaseReadOnlyRoleAsync(db,
                    Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
            }
            finally
            {
                Environment.SetEnvironmentVariable("METABASE_READONLY_PASSWORD", oldPassword);
                Environment.SetEnvironmentVariable("METABASE_READONLY_USER", oldUser);
            }
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = """
                SELECT bool_or(has_table_privilege('metabase_reader',
                    format('%I.%I', schemaname, tablename),
                    'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER'))
                FROM pg_tables WHERE schemaname = 'public' AND tablename LIKE 'AspNet%'
                """;
            Assert.False(Assert.IsType<bool>(await command.ExecuteScalarAsync()));
        });
    }

    [Fact]
    public async Task RealHttp_CookieCsrf_LoginLogoutReplay_AbsoluteExpiration_AndAudit()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        using var browser = app.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/session")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/clients")).StatusCode);
        var health = await browser.GetAsync("/api/health");
        Assert.Equal("{\"status\":\"Healthy\"}", await health.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = app.Password })).StatusCode);
        await Csrf(browser);
        var invalid = await browser.PostAsJsonAsync("/api/auth/login", new { userName = "not-a-user", password = app.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        var incorrect = await browser.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = app.Password + "wrong" });
        Assert.Equal(await invalid.Content.ReadAsStringAsync(), await incorrect.Content.ReadAsStringAsync());
        var login = await Login(browser, "admin", app.Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookieHeader = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-AgileTalent360="));
        Assert.Contains("secure", cookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.True(login.Headers.CacheControl!.NoStore);
        var session = (await login.Content.ReadFromJsonAsync<SessionDto>())!;
        Assert.Contains("Users.Manage", session.Permissions);
        Assert.DoesNotContain("password", await login.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        var status = await browser.GetFromJsonAsync<JsonElement>("/api/security/status");
        Assert.True(status.GetProperty("authenticationImplemented").GetBoolean());
        var stolen = cookieHeader.Split(';')[0];

        // Anonymous tokens are identity-bound and must be refreshed after login.
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/api/auth/logout", null)).StatusCode);
        await Csrf(browser);
        browser.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", "invalid");
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/api/auth/logout", null)).StatusCode);
        await Csrf(browser);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/auth/logout", null)).StatusCode);
        using var replay = app.Browser(handleCookies: false);
        replay.DefaultRequestHeaders.Add("Cookie", stolen);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.GetAsync("/api/auth/session")).StatusCode);

        var again = await Login(browser, "admin", app.Password);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        app.Clock.Advance(TimeSpan.FromMinutes(29));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/session")).StatusCode);
        app.Clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/session")).StatusCode);

        await app.WithScope(async scope =>
        {
            var logs = await scope.GetRequiredService<ApplicationDbContext>().AuditLogs.Where(a => a.Module == "Seguridad").ToListAsync();
            Assert.Equal(2, logs.Count(l => l.Action == "LoginFailed"));
            Assert.Equal(2, logs.Count(l => l.Action == "LoginSucceeded"));
            Assert.All(logs.Where(l => l.Action == "LoginSucceeded"),
                l => Assert.Equal("AuthenticatedUser", l.ActorType));
            Assert.Contains(logs, l => l.Action == "Logout");
            var serialized = JsonSerializer.Serialize(logs);
            Assert.DoesNotContain(app.Password, serialized);
            Assert.DoesNotContain("not-a-user", serialized);
            Assert.All(logs.Where(l => l.Action == "LoginFailed"), l =>
            {
                Assert.Equal("Anonymous", l.PerformedBy);
                Assert.Equal("NotCollected", l.IpAddress);
                Assert.Null(l.EntityId);
            });
        });
    }

    [Fact]
    public async Task RealHttp_RestartPreservesSessionAccountAndKeys_ThenAllowsProtectedLogout()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        using var browser = app.Browser();
        var login = await Login(browser, "admin", app.Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var originalSession = (await login.Content.ReadFromJsonAsync<SessionDto>())!;
        var cookie = login.Headers.GetValues("Set-Cookie")
            .Single(c => c.StartsWith("__Host-AgileTalent360=")).Split(';')[0];
        string? passwordHash = null, securityStamp = null;
        await app.WithScope(async scope =>
        {
            var user = await scope.GetRequiredService<ApplicationDbContext>().Users.SingleAsync();
            passwordHash = user.PasswordHash;
            securityStamp = user.SecurityStamp;
        });
        Assert.NotNull(passwordHash);
        await app.RestartAsync();
        using var resumed = app.Browser(handleCookies: false);
        resumed.DefaultRequestHeaders.Add("Cookie", cookie);
        var sessionResponse = await resumed.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        var restoredSession = (await sessionResponse.Content.ReadFromJsonAsync<SessionDto>())!;
        Assert.Equal(originalSession.Id, restoredSession.Id);
        Assert.Equal(originalSession.Roles, restoredSession.Roles);
        Assert.Contains("Users.Manage", restoredSession.Permissions);
        await app.WithScope(async scope =>
        {
            var user = await scope.GetRequiredService<ApplicationDbContext>().Users.SingleAsync();
            Assert.True(passwordHash == user.PasswordHash, "El reinicio debe conservar el hash.");
            Assert.True(securityStamp == user.SecurityStamp, "El reinicio no debe revocar la cuenta.");
            Assert.Equal(5, await scope.GetRequiredService<ApplicationDbContext>().Roles.CountAsync());
        });
        Assert.Equal(HttpStatusCode.BadRequest, (await resumed.PostAsync("/api/auth/logout", null)).StatusCode);
        var csrf = await resumed.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, csrf.StatusCode);
        var csrfCookie = csrf.Headers.GetValues("Set-Cookie")
            .Single(c => c.StartsWith("__Host-") && !c.StartsWith("__Host-AgileTalent360=")).Split(';')[0];
        var token = (await csrf.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requestToken").GetString();
        resumed.DefaultRequestHeaders.Remove("Cookie");
        resumed.DefaultRequestHeaders.Add("Cookie", $"{cookie}; {csrfCookie}");
        resumed.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
        Assert.Equal(HttpStatusCode.NoContent, (await resumed.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Fact]
    public async Task RealHttp_AllRoles_PrivateEndpointMatrix_Privacy_AndAuthorizedWrites()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        foreach (var role in IdentitySecurityConfiguration.Roles.Where(r => r != "Administrador"))
            await app.CreateUser(role, role);
        var endpoints = new (string Path, string[] Roles)[]
        {
            ("/api/dashboard/home", ["Administrador", "Gerencia"]),
            ("/api/clients", ["Administrador", "Gerencia", "Comercial"]),
            ("/api/opportunities/catalogs", ["Administrador", "Gerencia", "Comercial"]),
            ("/api/contracts/catalogs", ["Administrador", "Gerencia", "Comercial"]),
            ("/api/services/catalogs", ["Administrador", "Gerencia", "Comercial"]),
            ("/api/vacancies/catalogs", ["Administrador", "Reclutamiento"]),
            ("/api/candidates", ["Administrador", "Reclutamiento"]),
            ("/api/candidates/catalogs", ["Administrador", "Reclutamiento"]),
            ("/api/applications", ["Administrador", "Reclutamiento"]),
            ("/api/interviews/catalogs", ["Administrador", "Reclutamiento"]),
            ("/api/client-decisions/catalogs", ["Administrador", "Reclutamiento"]),
            ("/api/erp/catalogs", ["Administrador", "Gerencia"]),
            ("/api/reports/comercial", ["Administrador", "Gerencia", "Comercial"]),
            ("/api/reports/entrevistas-seleccion", ["Administrador", "Gerencia", "Reclutamiento"]),
            ("/api/reports/economico-erp", ["Administrador", "Gerencia"]),
            ("/api/reports/comercial/export.csv", ["Administrador", "Gerencia", "Comercial"]),
            ("/api/reports/decisiones-bpm/export.csv", ["Administrador", "Gerencia", "Reclutamiento"]),
            ("/api/reports/economico-erp/export.csv", ["Administrador", "Gerencia"]),
            ("/api/audit", ["Administrador", "Auditor"]),
            ("/api/systeminfo/audit-logs", ["Administrador"]),
            ("/api/systeminfo/foundation-summary", ["Administrador"]),
            ("/api/users", ["Administrador"])
        };
        foreach (var role in IdentitySecurityConfiguration.Roles)
        {
            using var browser = app.Browser();
            Assert.Equal(HttpStatusCode.OK, (await Login(browser, role == "Administrador" ? "admin" : role, app.Password)).StatusCode);
            await Csrf(browser);
            foreach (var (path, roles) in endpoints)
            {
                var response = await browser.GetAsync(path);
                Assert.True(response.StatusCode == (roles.Contains(role) ? HttpStatusCode.OK : HttpStatusCode.Forbidden),
                    $"{role} {path}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
                Assert.True(response.Headers.CacheControl!.NoStore);
            }
            Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync("/api/reports/unknown/export.csv")).StatusCode);
            if (role != "Auditor")
            {
                var catalog = await browser.GetFromJsonAsync<JsonElement>("/api/reports/catalog");
                var expected = role switch { "Comercial" => 1, "Reclutamiento" => 3, _ => 5 };
                Assert.Equal(expected, catalog.GetProperty("families").GetArrayLength());
                if (role == "Reclutamiento") Assert.Equal(0, catalog.GetProperty("contracts").GetArrayLength());
            }
            var create = await browser.PostAsJsonAsync("/api/clients", new
            {
                name = $"Cliente {role}", taxId = $"3-{Guid.NewGuid():N}"[..20],
                industry = "Tecnología", city = "San José", country = "Costa Rica", isActive = true
            });
            Assert.Equal(role is "Administrador" or "Comercial" ? HttpStatusCode.Created : HttpStatusCode.Forbidden, create.StatusCode);
        }

        // Persisted historical details can contain finance/PII; auditor sees trace metadata only.
        await app.WithScope(async scope =>
        {
            var audit = scope.GetRequiredService<IAuditService>();
            audit.StageEvent("ERP", "Candidate", "1", "Update", "SECRET CANDIDATE + salary=999999");
            await scope.GetRequiredService<ApplicationDbContext>().SaveChangesAsync();
        });
        using var auditor = app.Browser();
        await Login(auditor, "Auditor", app.Password);
        var auditText = await (await auditor.GetAsync("/api/audit")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("SECRET CANDIDATE", auditText);
        Assert.DoesNotContain("999999", auditText);
    }

    [Fact]
    public async Task RealHttp_AdminLifecycle_SelfChangeAndLastAdminProtection_StampAndActivityRevocation()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        using var admin = app.Browser();
        await Login(admin, "admin", app.Password);
        await Csrf(admin);
        var session = (await admin.GetFromJsonAsync<SessionDto>("/api/auth/session"))!;
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/users/{session.Id}/role", new { role = "Gerencia" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/users/{session.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/users", new
        {
            userName = "weak", email = "weak@example.invalid", fullName = "Weak", password = "short", role = "Auditor"
        })).StatusCode);
        var created = await admin.PostAsJsonAsync("/api/users", new
        {
            userName = "employee", email = "employee@example.invalid", fullName = "Employee",
            password = app.Password, role = "Reclutamiento"
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var employee = (await created.Content.ReadFromJsonAsync<UserDto>())!;
        using var worker = app.Browser();
        await Login(worker, "employee", app.Password);
        await Csrf(worker);
        Assert.Equal(HttpStatusCode.Forbidden, (await worker.PutAsJsonAsync($"/api/users/{employee.Id}/role", new { role = "Administrador" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/users/{employee.Id}/role", new { role = "Comercial" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await worker.GetAsync("/api/auth/session")).StatusCode);
        await Login(worker, "employee", app.Password);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/users/{employee.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await worker.GetAsync("/api/auth/session")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(worker, "employee", app.Password)).StatusCode);

        // An existing cookie is also rejected if activity is revoked without updating a stamp.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/users/{employee.Id}/active", new { isActive = true })).StatusCode);
        await Login(worker, "employee", app.Password);
        await app.WithScope(async scope =>
        {
            var db = scope.GetRequiredService<ApplicationDbContext>();
            var user = await db.Users.SingleAsync(u => u.Id == employee.Id);
            user.IsActive = false;
            await db.SaveChangesAsync();
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await worker.GetAsync("/api/auth/session")).StatusCode);
        var safeList = await (await admin.GetAsync("/api/users")).Content.ReadAsStringAsync();
        foreach (var forbidden in new[] { "password", "hash", "stamp", "token" })
            Assert.DoesNotContain(forbidden, safeList, StringComparison.OrdinalIgnoreCase);
        await app.WithScope(async scope =>
        {
            var db = scope.GetRequiredService<ApplicationDbContext>();
            Assert.Contains(await db.AuditLogs.ToListAsync(), a => a.Action == "AccountRoleChanged");
            Assert.Contains(await db.AuditLogs.ToListAsync(),
                a => a.Action == "AccountRoleChangeDenied" && a.Result == "Denied");
            Assert.Contains(await db.AuditLogs.ToListAsync(), a => a.Action == "AccountActivityChanged");
            Assert.Contains(await db.AuditLogs.ToListAsync(), a => a.Action == "AccountCreated");
            await Assert.ThrowsAsync<IdentityOperationException>(() =>
                scope.GetRequiredService<IdentityAdministration>().ChangeAsync(session.Id, session.Id, "Comercial", null));
            Assert.Single(await scope.GetRequiredService<UserManager<ApplicationUser>>().GetUsersInRoleAsync("Administrador"));
        });
    }

    [Fact]
    public async Task RealHttp_NativeLockout_RateLimit_AndSanitizedCsvAudit()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        await app.CreateUser("locked", "Comercial");
        using var locked = app.Browser();
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(locked, "locked", app.Password + "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(locked, "locked", app.Password)).StatusCode);
        await app.WithScope(async scope =>
        {
            var users = scope.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True(await users.IsLockedOutAsync((await users.FindByNameAsync("locked"))!));
        });
        using var admin = app.Browser();
        await Login(admin, "admin", app.Password);
        var marker = "SECRET_PII_AND_PASSWORD_123";
        var success = await admin.GetAsync($"/api/reports/comercial/export.csv?search={marker}&responsible={marker}");
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        var failure = await admin.GetAsync($"/api/reports/comercial/export.csv?currency={marker}");
        Assert.Equal(HttpStatusCode.BadRequest, failure.StatusCode);
        var logs = await app.ReadAudit();
        var exports = logs.Where(l => l.Action == "Export").ToArray();
        Assert.Contains(exports, l => l.Result == "Success");
        Assert.Contains(exports, l => l.Result == "Failed");
        Assert.DoesNotContain(marker, JsonSerializer.Serialize(exports));
        for (var i = 0; i < 4; i++) await Login(locked, "unknown", app.Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login(locked, "unknown", app.Password)).StatusCode);
        Assert.Contains(await app.ReadAudit(), l => l.Action == "LoginRateLimited");
    }

    [Fact]
    public async Task EndpointConvention_CompleteExplicitMatrix_MinimalAnonymous_FailClosed()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        var actions = app.Factory.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>().ToArray();
        Assert.Equal(actions.Length, EndpointPermissionConvention.Matrix.Count);
        foreach (var action in actions)
        {
            Assert.True(EndpointPermissionConvention.Matrix.TryGetValue($"{action.ControllerName}.{action.ActionName}", out var permission));
            if (permission == "Anonymous")
            {
                Assert.Contains($"{action.ControllerName}.{action.ActionName}", new[] { "Health.GetHealth", "Auth.Csrf", "Auth.Login" });
                Assert.Contains(action.EndpointMetadata, m => m is IAllowAnonymous);
            }
            else
            {
                Assert.DoesNotContain(action.EndpointMetadata, m => m is IAllowAnonymous);
                Assert.Contains(action.EndpointMetadata, m => m is IAuthorizeData auth &&
                    (permission == "Authenticated" ? auth.Policy is null : auth.Policy == permission));
            }
        }
        var authorization = app.Factory.Services.GetRequiredService<IAuthorizationService>();
        var administrator = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "Administrador") }, "Identity"));
        Assert.False((await authorization.AuthorizeAsync(administrator, null, "Deny.Unknown")).Succeeded);
    }

    [Fact]
    public async Task OfflineCli_RequiresSecret_AtomicallyBootstrapsOnce_NoListener_NoSecretOutput()
    {
        await using var app = await IdentityHttpApp.CreateAsync(seedAdmin: false);
        var missing = await app.BootstrapCli(password: null);
        Assert.Equal(1, missing.ExitCode);
        var results = await Task.WhenAll(app.BootstrapCli(app.Password), app.BootstrapCli(app.Password));
        Assert.Single(results.Where(r => r.ExitCode == 0));
        Assert.Single(results.Where(r => r.ExitCode == 1));
        foreach (var result in results.Append(missing))
        {
            Assert.DoesNotContain(app.Password, result.Output);
            Assert.DoesNotContain("Now listening", result.Output);
        }
        await app.WithScope(async scope =>
        {
            var db = scope.GetRequiredService<ApplicationDbContext>();
            var user = Assert.Single(await db.Users.ToListAsync());
            Assert.NotEqual(app.Password, user.PasswordHash);
            Assert.True(await scope.GetRequiredService<UserManager<ApplicationUser>>().CheckPasswordAsync(user, app.Password));
            Assert.Equal(5, await db.Roles.CountAsync());
            Assert.Single(await db.AuditLogs.Where(a => a.Action == "BootstrapAdmin").ToListAsync());
        });
        Assert.Equal(1, (await app.BootstrapCli(app.Password)).ExitCode);
        using var browser = app.Browser();
        Assert.Equal(HttpStatusCode.OK, (await Login(browser, "offline-admin", app.Password)).StatusCode);
    }

    [Fact]
    public async Task RealHttp_ConcurrentAdminRevocations_PreserveLastActiveAdmin_AndIgnoreUntrustedHttpsHeaders()
    {
        await using var app = await IdentityHttpApp.CreateAsync();
        using var first = app.Browser();
        using var second = app.Browser();
        await app.CreateUser("second-admin", "Administrador");
        await Login(first, "admin", app.Password);
        await Login(second, "second-admin", app.Password);
        await Csrf(first);
        await Csrf(second);
        var firstId = (await first.GetFromJsonAsync<SessionDto>("/api/auth/session"))!.Id;
        var secondId = (await second.GetFromJsonAsync<SessionDto>("/api/auth/session"))!.Id;
        var changes = await Task.WhenAll(
            first.PutAsJsonAsync($"/api/users/{secondId}/active", new { isActive = false }),
            second.PutAsJsonAsync($"/api/users/{firstId}/active", new { isActive = false }));
        Assert.Single(changes.Where(c => c.StatusCode == HttpStatusCode.OK));
        Assert.Single(changes.Where(c => c.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized));
        await app.WithScope(async scope =>
        {
            var admins = await scope.GetRequiredService<UserManager<ApplicationUser>>().GetUsersInRoleAsync("Administrador");
            Assert.Single(admins.Where(a => a.IsActive));
        });
        using var plain = app.Browser();
        plain.BaseAddress = new Uri("http://localhost");
        plain.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        plain.DefaultRequestHeaders.Add("X-Forwarded-For", "127.0.0.1");
        Assert.Equal(HttpStatusCode.BadRequest, (await plain.GetAsync("/api/auth/csrf")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await plain.GetAsync("/api/health")).StatusCode);
    }

    internal static async Task Csrf(HttpClient browser)
    {
        var csrf = await browser.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        browser.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf.GetProperty("requestToken").GetString());
    }

    internal static async Task<HttpResponseMessage> Login(HttpClient browser, string name, string password)
    {
        await Csrf(browser);
        return await browser.PostAsJsonAsync("/api/auth/login", new { userName = name, password });
    }

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan span) => now += span;
    }

    private sealed class IdentityHttpApp : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; private set; } = null!;
        public TestClock Clock { get; } = new();
        public string Password { get; } = $"Test9!{Guid.NewGuid():N}";
        private string connection = "";
        private readonly string keyPath = Path.Combine(AppContext.BaseDirectory, $"identity-keys-{Guid.NewGuid():N}");

        public static async Task<IdentityHttpApp> CreateAsync(bool seedAdmin = true)
        {
            var app = new IdentityHttpApp();
            var configured = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
            if (string.IsNullOrWhiteSpace(configured))
                throw new InvalidOperationException("Las pruebas HTTP requieren TEST_POSTGRES_CONNECTION en PostgreSQL aislado.");
            var cs = new NpgsqlConnectionStringBuilder(configured);
            if (cs.Host != "127.0.0.1" || cs.Port == 5432 || cs.Username != "identity_preflight_owner" ||
                cs.Database != "agile_talent_360_block1_test")
                throw new InvalidOperationException("La conexión de pruebas debe apuntar exclusivamente al servidor aislado.");
            cs.Database = $"agile_identity_http_{Guid.NewGuid():N}";
            app.connection = cs.ConnectionString;
            await using (var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(app.connection).Options))
                await db.Database.MigrateAsync();
            app.Factory = app.CreateFactory();
            await app.WithScope(async scope =>
            {
                Assert.Equal(0, await scope.GetRequiredService<ApplicationDbContext>().Users.CountAsync());
                Assert.Equal(5, await scope.GetRequiredService<ApplicationDbContext>().Roles.CountAsync());
                if (!seedAdmin) return;
                await scope.GetRequiredService<IdentityAdministration>().CreateAsync(new CreateUserRequest
                {
                    UserName = "admin", Email = "admin@example.invalid", FullName = "Test Administrator",
                    Password = app.Password, Role = "Administrador"
                }, bootstrap: true);
                await Assert.ThrowsAsync<IdentityOperationException>(() =>
                    scope.GetRequiredService<IdentityAdministration>().CreateAsync(new CreateUserRequest
                    {
                        UserName = "second", Email = "second@example.invalid", FullName = "Second",
                        Password = app.Password, Role = "Administrador"
                    }, bootstrap: true));
            });
            return app;
        }

        private WebApplicationFactory<Program> CreateFactory() =>
            new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", connection);
                builder.ConfigureLogging(logging => logging.ClearProviders());
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                    services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(connection));
                    services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyPath));
                    services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, o => o.TimeProvider = Clock);
                });
            });

        public async Task RestartAsync()
        {
            await Factory.DisposeAsync();
            Factory = CreateFactory();
        }

        public HttpClient Browser(bool handleCookies = true) => Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = handleCookies
        });

        public async Task WithScope(Func<IServiceProvider, Task> action)
        {
            using var scope = Factory.Services.CreateScope();
            await action(scope.ServiceProvider);
        }

        public async Task CreateUser(string name, string role) => await WithScope(async scope =>
        {
            var db = scope.GetRequiredService<ApplicationDbContext>();
            await scope.GetRequiredService<IdentityAdministration>().CreateAsync(new CreateUserRequest
            {
                UserName = name, Email = $"{Guid.NewGuid():N}@example.invalid", FullName = $"Test {role}", Password = Password, Role = role
            }, actorId: (await db.Users.SingleAsync(u => u.UserName == "admin")).Id);
        });

        public async Task<List<AuditLog>> ReadAudit()
        {
            List<AuditLog> result = [];
            await WithScope(async scope => result = await scope.GetRequiredService<ApplicationDbContext>().AuditLogs.AsNoTracking().ToListAsync());
            return result;
        }

        public async Task<(int ExitCode, string Output)> BootstrapCli(string? password)
        {
            var start = new ProcessStartInfo("dotnet")
            {
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory
            };
            start.ArgumentList.Add(typeof(Program).Assembly.Location);
            start.ArgumentList.Add("--bootstrap-admin");
            start.Environment["ConnectionStrings__DefaultConnection"] = connection;
            start.Environment["DataProtection__KeyPath"] = keyPath;
            start.Environment["AUTH_BOOTSTRAP_USERNAME"] = "offline-admin";
            start.Environment["AUTH_BOOTSTRAP_EMAIL"] = "offline-admin@example.invalid";
            start.Environment["AUTH_BOOTSTRAP_FULLNAME"] = "Offline Administrator";
            start.Environment["Logging__LogLevel__Default"] = "None";
            if (password is not null) start.Environment["AUTH_BOOTSTRAP_PASSWORD"] = password;
            else start.Environment.Remove("AUTH_BOOTSTRAP_PASSWORD");
            using var process = Process.Start(start)!;
            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                throw;
            }
            return (process.ExitCode, await output + await error);
        }

        public async ValueTask DisposeAsync()
        {
            await Factory.DisposeAsync();
            await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
            await db.Database.EnsureDeletedAsync();
            if (Directory.Exists(keyPath)) Directory.Delete(keyPath, recursive: true);
        }
    }
}
