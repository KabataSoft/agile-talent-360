using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("job_positions")]
public class JobPosition
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string JobCode { get; set; } = string.Empty;

    public long? ServiceId { get; set; }
    public Service? Service { get; set; }

    public long ClientId { get; set; }
    public Client? Client { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }
    public TeamMember? ResponsibleTeamMember { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Requirements { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Location { get; set; } = "San José, Costa Rica";

    public int PlazasCount { get; set; } = 1;

    public decimal? SalaryMin { get; set; }

    public decimal? SalaryMax { get; set; }

    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.Default;

    [Required]
    [MaxLength(150)]
    public string ResponsibleName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Priority { get; set; } = JobPositionPriorities.Media;

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = JobPositionStatuses.Activa;

    /// <summary>
    /// Fecha oficial de apertura de la vacante (almacenada en UTC).
    /// </summary>
    public DateTime OpenedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Fecha límite o prevista de cobertura de la vacante (almacenada en UTC).
    /// </summary>
    public DateTime? TargetFillDateUtc { get; set; }

    /// <summary>
    /// Fecha real de cierre o cancelación de la vacante (almacenada en UTC).
    /// </summary>
    public DateTime? ClosedAtUtc { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
    public ICollection<ServiceRevenueEntry> RevenueEntries { get; set; } = new List<ServiceRevenueEntry>();
    public ICollection<ServiceCostEntry> CostEntries { get; set; } = new List<ServiceCostEntry>();
}
