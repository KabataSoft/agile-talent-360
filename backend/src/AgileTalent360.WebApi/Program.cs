using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuración de Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Configuración de Entity Framework Core con PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Host=db;Port=5432;Database=agile_talent_360_db;Username=agile_admin;Password=CambiarEstePasswordSeguro123!";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(connectionString);
});

builder.Services.AddHttpContextAccessor();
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

// Configuración de CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAgileTalentClients", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://localhost:5173",
                "http://127.0.0.1:3000",
                "http://127.0.0.1:5173")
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

            return new BadRequestObjectResult(new
            {
                code = "VALIDATION_ERROR",
                message = firstError
            });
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

// Aplicar migraciones e inicialización controlada de la Base de Datos
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var demoSeeder = services.GetRequiredService<IDemoDataSeeder>();
        await DbInitializer.InitializeAsync(dbContext, demoSeeder, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Ocurrió un error al ejecutar las migraciones e inicialización de la base de datos.");
    }
}

// Configuración del pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Agile Talent 360 API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AllowAgileTalentClients");

app.UseAuthorization();

app.MapControllers();

app.Run();
