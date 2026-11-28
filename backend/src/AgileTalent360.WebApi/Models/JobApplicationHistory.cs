using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

[Table("job_application_histories")]
public class JobApplicationHistory
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public long JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }

    public long? SelectionStageId { get; set; }
    public SelectionStage? SelectionStage { get; set; }

    [MaxLength(40)]
    public string? PreviousStatus { get; set; }

    [Required]
    [MaxLength(40)]
    public string NewStatus { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string ChangedByActor { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
