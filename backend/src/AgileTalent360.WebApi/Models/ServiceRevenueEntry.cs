using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("service_revenue_entries")]
public class ServiceRevenueEntry
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string RevenueCode { get; set; } = string.Empty;

    public long ClientId { get; set; }
    public Client? Client { get; set; }

    public long ContractId { get; set; }
    public Contract? Contract { get; set; }

    public long ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>
    /// Vínculo informativo opcional con vacante cuando corresponda.
    /// Nunca multiplica ni duplica el importe al agregar por servicio, contrato o cliente.
    /// </summary>
    public long? JobPositionId { get; set; }
    public JobPosition? JobPosition { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }
    public TeamMember? ResponsibleTeamMember { get; set; }

    [Required]
    [MaxLength(150)]
    public string RecordedByName { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string EntryType { get; set; } = ErpEntryTypes.Registro;

    public long? AdjustmentOfRevenueEntryId { get; set; }
    public ServiceRevenueEntry? AdjustmentOfRevenueEntry { get; set; }
    public ICollection<ServiceRevenueEntry> Adjustments { get; set; } = new List<ServiceRevenueEntry>();

    [MaxLength(500)]
    public string? AdjustmentReason { get; set; }

    [Required]
    [MaxLength(250)]
    public string Concept { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.Default;

    [Required]
    [MaxLength(30)]
    public string EconomicStatus { get; set; } = RevenueEconomicStatuses.Registrado;

    public DateTime EffectiveDateUtc { get; set; }

    [MaxLength(100)]
    public string? DocumentReference { get; set; }

    public DateTime? BilledAtUtc { get; set; }

    public decimal CollectedAmount { get; set; } = 0m;

    public DateTime? CollectedAtUtc { get; set; }

    [MaxLength(100)]
    public string? PaymentReference { get; set; }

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
