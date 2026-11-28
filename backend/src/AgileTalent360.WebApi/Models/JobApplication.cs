using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("job_applications")]
public class JobApplication
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public long JobPositionId { get; set; }
    public JobPosition? JobPosition { get; set; }

    public long CandidateId { get; set; }
    public Candidate? Candidate { get; set; }

    public long? CurrentSelectionStageId { get; set; }
    public SelectionStage? CurrentSelectionStage { get; set; }

    [Required]
    [MaxLength(40)]
    public string Status { get; set; } = JobApplicationStatuses.Postulado;

    public DateTime ApplicationDateUtc { get; set; } = DateTime.UtcNow;

    [MaxLength(1000)]
    public string? ExperienceNotes { get; set; }

    [MaxLength(1000)]
    public string? SkillsEvaluation { get; set; }

    [MaxLength(2000)]
    public string? Observations { get; set; }

    [MaxLength(500)]
    public string? DiscardReason { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<JobApplicationHistory> Histories { get; set; } = new List<JobApplicationHistory>();
    public ICollection<Interview> Interviews { get; set; } = new List<Interview>();
    public ClientDecision? ClientDecision { get; set; }
}
