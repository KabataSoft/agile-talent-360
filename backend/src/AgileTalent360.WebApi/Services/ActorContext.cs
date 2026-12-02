using AgileTalent360.WebApi.Common;
using System.Security.Claims;

namespace AgileTalent360.WebApi.Services;

public sealed record ActorDescriptor(
    string ActorType,
    string ActorIdentifier,
    string IpAddress,
    bool IsAuthenticated)
{
    public static ActorDescriptor SystemStartup() => new(
        ActorTypes.SystemStartup,
        "Proceso de Arranque del Sistema (Sin Autenticación)",
        "127.0.0.1",
        false);

    public static ActorDescriptor ControlledDemoSeeder() => new(
        ActorTypes.ControlledDemoSeeder,
        "Cargador Controlado de Datos Sintéticos (Sin Autenticación)",
        "127.0.0.1",
        false);
}

public interface IActorContextResolver
{
    ActorDescriptor ResolveCurrentActor();
}

/// <summary>
/// Resuelve el actor responsable sin simular jamás sesiones autenticadas inexistentes.
/// Preparado para conectarse con ClaimsPrincipal real en fases futuras de seguridad.
/// </summary>
public sealed class HttpActorContextResolver : IActorContextResolver
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpActorContextResolver(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public ActorDescriptor ResolveCurrentActor()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return ActorDescriptor.SystemStartup();
        }

        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        if (httpContext.User?.Identity?.IsAuthenticated == true &&
            long.TryParse(httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return new ActorDescriptor(
                "AuthenticatedUser",
                $"user:{userId} ({httpContext.User.Identity.Name})",
                "NotCollected",
                true);
        }

        // Sin autenticación individual activa: identificamos si la escritura fue autorizada con clave demo o en lectura local.
        var declaredRef = httpContext.Request.Headers["X-Operator-Reference"].FirstOrDefault();
        string? decodedRef = declaredRef;
        if (!string.IsNullOrWhiteSpace(declaredRef))
        {
            try
            {
                decodedRef = Uri.UnescapeDataString(declaredRef);
            }
            catch (UriFormatException)
            {
                decodedRef = declaredRef;
            }
        }

        var cleanRef = string.IsNullOrWhiteSpace(decodedRef)
            ? null
            : decodedRef.Trim()[..Math.Min(decodedRef.Trim().Length, 80)];

        var isDemoWriteAuthorized = httpContext.Items.TryGetValue("DemoWriteAuthorized", out var flag) && flag is true;
        if (isDemoWriteAuthorized)
        {
            var demoIdentifier = cleanRef is null
                ? "Operador Local (Clave Demo Verificada - Sin Login Individual)"
                : $"{cleanRef} (Clave Demo Verificada - Sin Login Individual)";

            return new ActorDescriptor(
                ActorTypes.DemoProtectedOperator,
                demoIdentifier,
                ip,
                false);
        }

        var identifier = cleanRef is null
            ? "Operador Local (Sesión Sin Autenticar)"
            : $"{cleanRef} (Sin Autenticar)";

        return new ActorDescriptor(
            ActorTypes.UnauthenticatedLocalOperator,
            identifier,
            ip,
            false);
    }
}
