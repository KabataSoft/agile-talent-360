using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;
using System.Threading.RateLimiting;

var bootstrapAdmin = args.Contains("--bootstrap-admin", StringComparer.Ordinal);
if (bootstrapAdmin && args.Any(a => a != "--bootstrap-admin"))
    throw new InvalidOperationException("El modo offline no acepta argumentos adicionales; use AUTH_BOOTSTRAP_* o entrada local.");
var builder = WebApplication.CreateBuilder(bootstrapAdmin ? [] : args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore.Identity", LogLevel.Error);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection fuera del repositorio.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddHttpContextAccessor();
builder.Services.AddAgileIdentity();
builder.Services.AddScoped<IdentityAdministration>();
var keyPath = builder.Configuration["DataProtection:KeyPath"] ??
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgileTalent360", "keys");
builder.Services.AddDataProtection().SetApplicationName("AgileTalent360")
    .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED"), "true", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Configure Auth__KnownProxies explícitamente; el reenvío irrestricto no está permitido.");
var knownProxies = builder.Configuration.GetSection("Auth:KnownProxies").Get<string[]>() ?? [];
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var address in knownProxies) options.KnownProxies.Add(IPAddress.Parse(address));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true
        }));
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        http.Request.Path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase)
            ? RateLimitPartition.GetFixedWindowLimiter("login-global", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true
            })
            : RateLimitPartition.GetNoLimiter("other"));
    options.OnRejected = async (context, ct) =>
    {
        var audit = context.HttpContext.RequestServices.GetRequiredService<IAuditService>();
        audit.StageEvent("Seguridad", "Session", null, "LoginRateLimited", result: "Failed",
            explicitActor: new ActorDescriptor("Authentication", "Anonymous", "NotCollected", false));
        await context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>().SaveChangesAsync(ct);
    };
});
builder.Services.AddSingleton<IDemoWriteKeyValidator, DemoWriteKeyValidator>();
builder.Services.AddScoped<IActorContextResolver, HttpActorContextResolver>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IDemoDataSeeder, DemoDataSeeder>();
builder.Services.AddScoped<IClientManagementService, ClientManagementService>();
builder.Services.AddScoped<IOpportunityManagementService, OpportunityManagementService>();
builder.Services.AddScoped<IContractManagementService, ContractManagementService>();
builder.Services.AddScoped<IServiceManagementService, ServiceManagementService>();
builder.Services.AddScoped<IVacancyManagementService, VacancyManagementService>();
builder.Services.AddScoped<ICandidateAndApplicationService, CandidateAndApplicationService>();
builder.Services.AddScoped<IInterviewManagementService, InterviewManagementService>();
builder.Services.AddScoped<IClientDecisionManagementService, ClientDecisionManagementService>();
builder.Services.AddScoped<IErpManagementService, ErpManagementService>();
builder.Services.AddScoped<IHomeDashboardService, HomeDashboardService>();
builder.Services.AddScoped<IManagementReportService, ManagementReportService>();
builder.Services.AddScoped<IAuditQueryService, AuditQueryService>();

var allowedOrigins = builder.Configuration.GetSection("Auth:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Any(origin => !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
    uri.Scheme != Uri.UriSchemeHttps || uri.GetLeftPart(UriPartial.Authority) != origin))
    throw new InvalidOperationException("Los orígenes CORS deben ser autoridades HTTPS explícitas, sin rutas ni comodines.");
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAgileTalentClients", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Content-Disposition", "X-Export-Row-Count", "X-Export-Truncated")
            .AllowCredentials();
    });
});

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(msg => !string.IsNullOrWhiteSpace(msg))
                ?? "Los datos enviados contienen errores de validación.";
            return new BadRequestObjectResult(new { code = "VALIDATION_ERROR", message = firstError });
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Agile Talent 360 API",
        Version = "v1",
        Description = "API Empresarial de Gestión de Talento, CRM, Reclutamiento y ERP Ligero para Agile Talent Partner S.A. (Costa Rica).",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Agile Talent Partner S.A.",
            Url = new Uri("https://agiletalentpartner.cr")
        }
    });
});

var app = builder.Build();
if (bootstrapAdmin)
{
    Environment.ExitCode = await OfflineAdminBootstrap.RunAsync(app.Services);
    return;
}

// Las migraciones requieren una ejecucion explicita fuera del arranque de la API.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var dbContext = services.GetRequiredService<ApplicationDbContext>();
    var demoSeeder = services.GetRequiredService<IDemoDataSeeder>();
    await DbInitializer.InitializeAsync(dbContext, demoSeeder, logger, seedDemoScenarioOnStartup: false);
    await services.GetRequiredService<IdentityAdministration>().EnsureRolesAsync();
}

app.UseExceptionHandler(handler => handler.Run(async http =>
{
    http.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await http.Response.WriteAsJsonAsync(new
    {
        code = "INTERNAL_ERROR",
        message = "No fue posible completar la solicitud. Contacte al administrador."
    });
}));
if (knownProxies.Length > 0) app.UseForwardedHeaders();
app.Use(async (http, next) =>
{
    http.Response.Headers.CacheControl = "no-store";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    if (!http.Request.IsHttps && !http.Request.Path.Equals("/api/health", StringComparison.OrdinalIgnoreCase))
    {
        http.Response.StatusCode = StatusCodes.Status400BadRequest;
        await http.Response.WriteAsJsonAsync(new { code = "HTTPS_REQUIRED", message = "Se requiere una conexión HTTPS segura." });
        return;
    }
    await next();
});
app.UseRouting();
app.UseCors("AllowAgileTalentClients");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
