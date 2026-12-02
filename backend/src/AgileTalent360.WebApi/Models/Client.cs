using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

[Table("clients")]
public class Client
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ClientCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? LegalName { get; set; }

    /// <summary>
    /// Cédula jurídica o identificación tributaria (índice único cuando se especifica).
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string TaxId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Industry { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string City { get; set; } = "San José";

    [Required]
    [MaxLength(60)]
    public string Country { get; set; } = "Costa Rica";

    public bool IsActive { get; set; } = true;

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ClientContact> Contacts { get; set; } = new List<ClientContact>();
    public ICollection<CommercialOpportunity> Opportunities { get; set; } = new List<CommercialOpportunity>();
    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<JobPosition> JobPositions { get; set; } = new List<JobPosition>();
    public ICollection<ServiceRevenueEntry> RevenueEntries { get; set; } = new List<ServiceRevenueEntry>();
    public ICollection<ServiceCostEntry> CostEntries { get; set; } = new List<ServiceCostEntry>();
}
