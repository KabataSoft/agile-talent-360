using AgileTalent360.WebApi.Security;
using Microsoft.AspNetCore.Mvc;

namespace AgileTalent360.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SecurityController : ControllerBase
{
    private readonly IDemoWriteKeyValidator _validator;

    public SecurityController(IDemoWriteKeyValidator validator)
    {
        _validator = validator;
    }

    [HttpGet("status")]
    public IActionResult GetSecurityStatus()
    {
        return Ok(new
        {
            authenticationImplemented = true,
            writeProtectionMode = "IdentityCookieWithBackendPermissionsAndCsrf",
            demoWriteProtectionConfigured = _validator.IsConfigured(),
            headerName = DemoWriteKeyValidator.HeaderName,
            description = "Las operaciones privadas requieren una sesión individual vigente y permisos del servidor. Las escrituras requieren además protección CSRF."
        });
    }

    [HttpPost("verify-write-key")]
    [RequireDemoWriteAccess]
    public IActionResult VerifyWriteKey()
    {
        if (_validator.Validate(HttpContext) != DemoWriteValidationOutcome.Authorized)
            return Unauthorized(new { code = "INVALID_DEMO_KEY", message = "La clave de demostración no es válida." });
        return Ok(new
        {
            authorized = true,
            mode = "DemoWriteAccessKey",
            message = "Clave de escritura de demostración verificada correctamente para esta sesión."
        });
    }
}
