using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AgileTalent360.WebApi.Models;

public sealed class ApplicationUser : IdentityUser<long>
{
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
