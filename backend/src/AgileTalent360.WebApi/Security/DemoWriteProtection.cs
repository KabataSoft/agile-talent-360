using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AgileTalent360.WebApi.Security;

public enum DemoWriteValidationOutcome
{
    Authorized,
    MissingOrInvalidKey,
    ServerKeyNotConfigured
}

public interface IDemoWriteKeyValidator
{
    DemoWriteValidationOutcome Validate(HttpContext httpContext);
    bool IsConfigured();
}

/// <summary>
/// Alternativa segura para el entorno local de demostración mientras no exista autenticación individual (JWT/OIDC).
/// Exige cabecera X-Demo-Write-Key validada en tiempo constante contra DEMO_WRITE_ACCESS_KEY (en variables de entorno)
/// y opera en modo fail-closed si la variable no fue configurada.
/// </summary>
public sealed class DemoWriteKeyValidator : IDemoWriteKeyValidator
{
    public const string HeaderName = "X-Demo-Write-Key";
    public const string ConfigKey = "DEMO_WRITE_ACCESS_KEY";

    private readonly IConfiguration _configuration;

    public DemoWriteKeyValidator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public bool IsConfigured()
    {
        var expected = ResolveExpectedKey();
        return !string.IsNullOrWhiteSpace(expected);
    }

    public DemoWriteValidationOutcome Validate(HttpContext httpContext)
    {
        var expected = ResolveExpectedKey();
        if (string.IsNullOrWhiteSpace(expected))
        {
            return DemoWriteValidationOutcome.ServerKeyNotConfigured;
        }

        if (!httpContext.Request.Headers.TryGetValue(HeaderName, out var providedValues))
        {
            return DemoWriteValidationOutcome.MissingOrInvalidKey;
        }

        var provided = providedValues.FirstOrDefault()?.Trim();
        if (string.IsNullOrEmpty(provided))
        {
            return DemoWriteValidationOutcome.MissingOrInvalidKey;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(expected.Trim());
        var providedBytes = Encoding.UTF8.GetBytes(provided);

        // Comparación criptográfica en tiempo constante
        if (expectedBytes.Length != providedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
        {
            return DemoWriteValidationOutcome.MissingOrInvalidKey;
        }

        httpContext.Items["DemoWriteAuthorized"] = true;
        return DemoWriteValidationOutcome.Authorized;
    }

    private string? ResolveExpectedKey() => _configuration[ConfigKey];
}

public sealed class RequireDemoWriteAccessAttribute : TypeFilterAttribute
{
    public RequireDemoWriteAccessAttribute()
        : base(typeof(DemoWriteAuthorizationFilter))
    {
    }
}

public sealed class DemoWriteAuthorizationFilter : IAsyncActionFilter
{
    private readonly IDemoWriteKeyValidator _validator;
    private readonly ILogger<DemoWriteAuthorizationFilter> _logger;

    public DemoWriteAuthorizationFilter(
        IDemoWriteKeyValidator validator,
        ILogger<DemoWriteAuthorizationFilter> logger)
    {
        _validator = validator;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated == true)
        {
            await next();
            return;
        }

        var outcome = _validator.Validate(context.HttpContext);

        switch (outcome)
        {
            case DemoWriteValidationOutcome.Authorized:
                await next();
                return;

            case DemoWriteValidationOutcome.ServerKeyNotConfigured:
                context.Result = new ObjectResult(new
                {
                    code = "DEMO_WRITE_KEY_NOT_CONFIGURED",
                    message = "Las operaciones de escritura están bloqueadas porque DEMO_WRITE_ACCESS_KEY no está configurada en el entorno del servidor."
                })
                {
                    StatusCode = StatusCodes.Status503ServiceUnavailable
                };
                return;

            default:
                _logger.LogWarning(
                    "Intento de escritura rechazado sin clave demo válida en {Method} {Path}.",
                    context.HttpContext.Request.Method,
                    context.HttpContext.Request.Path);

                context.Result = new UnauthorizedObjectResult(new
                {
                    code = "DEMO_WRITE_AUTH_REQUIRED",
                    message = "Operación de escritura protegida. Ingrese la clave de autorización del entorno de demostración (X-Demo-Write-Key) para crear o modificar registros."
                });
                return;
        }
    }
}
