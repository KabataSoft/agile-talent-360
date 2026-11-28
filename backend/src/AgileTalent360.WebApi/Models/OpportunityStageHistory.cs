using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

[Table("opportunity_stage_histories")]
public class OpportunityStageHistory
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public long OpportunityId { get; set; }
    public CommercialOpportunity? Opportunity { get; set; }

    [MaxLength(40)]
    public string? PreviousStage { get; set; }

    [Required]
    [MaxLength(40)]
    public string NewStage { get; set; } = string.Empty;

    public int NewProbability { get; set; }

    [Required]
    [MaxLength(200)]
    public string ChangedByActor { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
