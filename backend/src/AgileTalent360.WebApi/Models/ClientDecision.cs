using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

/// <summary>
/// Decisión formal del cliente con fecha límite obligatoria (Mejora BPM 2 - Taller 2).
/// </summary>
[Table("client_decisions")]
public class ClientDecision
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public long JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }

    public DateTime DecisionDeadlineUtc { get; set; }

    [Required]
    [MaxLength(30)]
    public string DecisionStatus { get; set; } = ClientDecisionStatuses.Pendiente;

    public DateTime? DecisionDateUtc { get; set; }

    [MaxLength(150)]
    public string? DecidedByContact { get; set; }

    [MaxLength(2000)]
    public string? Observations { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public bool IsOverdue(DateTime utcNow) =>
        DecisionStatus == ClientDecisionStatuses.Pendiente &&
        CostaRicaTimeHelper.EnsureUtc(utcNow) > CostaRicaTimeHelper.EnsureUtc(DecisionDeadlineUtc);
}
