using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("commercial_opportunities")]
public class CommercialOpportunity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string OpportunityCode { get; set; } = string.Empty;

    public long ClientId { get; set; }
    public Client? Client { get; set; }

    public long ServiceCatalogItemId { get; set; }
    public ServiceCatalogItem? ServiceCatalogItem { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }
    public TeamMember? ResponsibleTeamMember { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string Stage { get; set; } = OpportunityStages.Contacto;

    public int Probability { get; set; } = 10;

    public decimal EstimatedAmount { get; set; }

    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.Default;

    public DateTime ExpectedCloseDateUtc { get; set; }

    [Required]
    [MaxLength(150)]
    public string ResponsibleName { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = OpportunityStatuses.Abierta;

    [MaxLength(500)]
    public string? LossReason { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Contract? Contract { get; set; }
    public Service? Service { get; set; }
    public ICollection<CommercialActivity> Activities { get; set; } = new List<CommercialActivity>();
    public ICollection<OpportunityStageHistory> StageHistories { get; set; } = new List<OpportunityStageHistory>();

    /// <summary>
    /// Pronóstico ponderado de la oportunidad conservando estrictamente su moneda original (CRC o USD).
    /// </summary>
    public MonetaryAmount GetWeightedForecast()
    {
        if (Status == OpportunityStatuses.Perdida)
        {
            return MonetaryAmount.Zero(Currency);
        }

        var weighted = EstimatedAmount * (Probability / 100m);
        return new MonetaryAmount(weighted, Currency);
    }
}
