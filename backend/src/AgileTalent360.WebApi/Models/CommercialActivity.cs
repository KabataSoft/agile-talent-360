using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

[Table("commercial_activities")]
public class CommercialActivity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public long OpportunityId { get; set; }
    public CommercialOpportunity? Opportunity { get; set; }

    [Required]
    [MaxLength(60)]
    public string ActivityType { get; set; } = "Seguimiento";

    [Required]
    [MaxLength(500)]
    public string Summary { get; set; } = string.Empty;

    public DateTime ScheduledAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    [Required]
    [MaxLength(150)]
    public string ResponsibleName { get; set; } = string.Empty;

    public bool IsCompleted { get; set; } = false;

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
