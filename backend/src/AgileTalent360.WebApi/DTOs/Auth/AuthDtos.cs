using System.ComponentModel.DataAnnotations;

namespace AgileTalent360.WebApi.DTOs.Auth;

public sealed record SessionDto(long Id, string UserName, string FullName, string[] Roles, string[] Permissions);
public sealed record UserDto(long Id, string UserName, string? Email, string FullName, bool IsActive, string[] Roles);

public sealed class LoginRequest
{
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [StringLength(100, ErrorMessage = "El usuario no puede superar 100 caracteres.")]
    public string UserName { get; set; } = "";
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(1024, ErrorMessage = "La contraseña supera la longitud permitida.")]
    public string Password { get; set; } = "";
}

public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [StringLength(100, ErrorMessage = "El usuario no puede superar 100 caracteres.")]
    public string UserName { get; set; } = "";
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar 256 caracteres.")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre completo no puede superar 200 caracteres.")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(1024, MinimumLength = 14, ErrorMessage = "La contraseña debe tener entre 14 y 1024 caracteres.")]
    public string Password { get; set; } = "";
    [Required(ErrorMessage = "El rol es obligatorio.")] public string Role { get; set; } = "";
}

public sealed class ChangeRoleRequest
{
    [Required(ErrorMessage = "El rol es obligatorio.")] public string Role { get; set; } = "";
}

public sealed class ChangeActiveRequest
{
    [Required(ErrorMessage = "El estado activo es obligatorio.")] public bool? IsActive { get; set; }
}
