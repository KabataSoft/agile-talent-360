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
            authenticationImplemented = false,
            writeProtectionMode = "DemoWriteAccessKey",
            writeProtectionConfigured = _validator.IsConfigured(),
            headerName = DemoWriteKeyValidator.HeaderName,
            description = "Las operaciones de lectura están disponibles localmente; toda operación de escritura exige la clave local de demostración mientras se incorpora autenticación individual."
        });
    }

    [HttpPost("verify-write-key")]
    [RequireDemoWriteAccess]
    public IActionResult VerifyWriteKey()
    {
        return Ok(new
        {
            authorized = true,
            mode = "DemoWriteAccessKey",
            message = "Clave de escritura de demostración verificada correctamente para esta sesión."
        });
    }
}
