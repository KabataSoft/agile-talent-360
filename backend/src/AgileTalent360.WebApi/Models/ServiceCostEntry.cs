using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("service_cost_entries")]
public class ServiceCostEntry
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string CostCode { get; set; } = string.Empty;

    public long ClientId { get; set; }
    public Client? Client { get; set; }

    public long ContractId { get; set; }
    public Contract? Contract { get; set; }

    public long ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>
    /// Vínculo informativo opcional con vacante cuando corresponda.
    /// </summary>
    public long? JobPositionId { get; set; }
    public JobPosition? JobPosition { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }
    public TeamMember? ResponsibleTeamMember { get; set; }

    [Required]
    [MaxLength(150)]
    public string RecordedByName { get; set; } = string.Empty;

    /// <summary>
    /// Distingue estrictamente 'Estimado' (presupuestado) frente a 'Real' (efectivamente incurrido).
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string CostNature { get; set; } = CostNatures.Real;

    [Required]
    [MaxLength(30)]
    public string EntryType { get; set; } = ErpEntryTypes.Registro;

    public long? AdjustmentOfCostEntryId { get; set; }
    public ServiceCostEntry? AdjustmentOfCostEntry { get; set; }
    public ICollection<ServiceCostEntry> Adjustments { get; set; } = new List<ServiceCostEntry>();

    [MaxLength(500)]
    public string? AdjustmentReason { get; set; }

    [Required]
    [MaxLength(40)]
    public string CostCategory { get; set; } = CostCategories.GastosOperativosServicio;

    [Required]
    [MaxLength(250)]
    public string Concept { get; set; } = string.Empty;

    public decimal? HoursWorked { get; set; }

    public decimal? HourlyRate { get; set; }

    public decimal Amount { get; set; }

    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.Default;

    public DateTime EffectiveDateUtc { get; set; }

    [MaxLength(100)]
    public string? DocumentReference { get; set; }

    /// <summary>
    /// Tipo de cambio explícito opcional expresado en CRC por 1 USD.
    /// </summary>
    public decimal? ExchangeRate { get; set; }

    public DateTime? ExchangeRateDateUtc { get; set; }

    [MaxLength(120)]
    public string? ExchangeRateSource { get; set; }

    [MaxLength(2000)]
    public string? Observations { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
