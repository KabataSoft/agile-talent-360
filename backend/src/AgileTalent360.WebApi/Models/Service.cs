using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("services")]
public class Service
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ServiceCode { get; set; } = string.Empty;

    public long ClientId { get; set; }
    public Client? Client { get; set; }

    public long OpportunityId { get; set; }
    public CommercialOpportunity? Opportunity { get; set; }

    public long ContractId { get; set; }
    public Contract? Contract { get; set; }

    public long ServiceCatalogItemId { get; set; }
    public ServiceCatalogItem? ServiceCatalogItem { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = ServiceStatuses.PendienteActivacion;

    public DateTime StartDateUtc { get; set; }

    public DateTime? EndDateUtc { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<JobPosition> JobPositions { get; set; } = new List<JobPosition>();
    public ICollection<ServiceRevenueEntry> RevenueEntries { get; set; } = new List<ServiceRevenueEntry>();
    public ICollection<ServiceCostEntry> CostEntries { get; set; } = new List<ServiceCostEntry>();
}
