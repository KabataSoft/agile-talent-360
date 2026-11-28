using AgileTalent360.WebApi.Common;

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
            !string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
        {
            return new ActorDescriptor(
                "AuthenticatedUser",
                httpContext.User.Identity.Name!,
                ip,
                true);
        }

        // Sin autenticación activa: identificamos con transparencia al operador local sin fingir login.
        var declaredRef = httpContext.Request.Headers["X-Operator-Reference"].FirstOrDefault();
        var identifier = string.IsNullOrWhiteSpace(declaredRef)
            ? "Operador Local (Sesión Sin Autenticar)"
            : $"{declaredRef.Trim()[..Math.Min(declaredRef.Trim().Length, 80)]} (Sin Autenticar)";

        return new ActorDescriptor(
            ActorTypes.UnauthenticatedLocalOperator,
            identifier,
            ip,
            false);
    }
}
