using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("audit_logs")]
public class AuditLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Module { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EntityName { get; set; } = "System";

    [MaxLength(100)]
    public string? EntityId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ActorType { get; set; } = ActorTypes.UnauthenticatedLocalOperator;

    [Required]
    [MaxLength(200)]
    public string PerformedBy { get; set; } = "Operador Local (Sesión Sin Autenticar)";

    [Required]
    [MaxLength(30)]
    public string Result { get; set; } = "Success";

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string TimestampCostaRica => CostaRicaTimeHelper.FormatCostaRicaIso(Timestamp);

    [Required]
    [MaxLength(50)]
    public string IpAddress { get; set; } = "127.0.0.1";

    [MaxLength(2000)]
    public string? Details { get; set; }

    public bool IsSyntheticData { get; set; } = false;
}
