using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

/// <summary>
/// Entrevistas coordinadas caso por caso por cada postulación (Mejora BPM 1 - Taller 2).
/// </summary>
[Table("interviews")]
public class Interview
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public long JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }

    public int RoundNumber { get; set; } = 1;

    [Required]
    [MaxLength(80)]
    public string InterviewType { get; set; } = "Entrevista de Selección";

    public DateTime ScheduledAtUtc { get; set; }

    [Required]
    [MaxLength(150)]
    public string InterviewerName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? ModalityOrLocation { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = InterviewStatuses.Programada;

    [MaxLength(60)]
    public string? ResultOutcome { get; set; }

    [MaxLength(2000)]
    public string? FeedbackNotes { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
