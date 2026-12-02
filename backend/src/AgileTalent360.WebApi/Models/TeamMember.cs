using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

/// <summary>
/// Responsables internos de cada proceso comercial o de reclutamiento.
/// Preparado para enlazarse con cuentas de usuario del sistema en fases posteriores.
/// </summary>
[Table("team_members")]
public class TeamMember
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string MemberCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string RoleTitle { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Department { get; set; } = "Reclutamiento y Selección";

    public bool IsActive { get; set; } = true;

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<JobPosition> AssignedJobPositions { get; set; } = new List<JobPosition>();
    public ICollection<CommercialOpportunity> AssignedOpportunities { get; set; } = new List<CommercialOpportunity>();
    public ICollection<ServiceRevenueEntry> RecordedRevenueEntries { get; set; } = new List<ServiceRevenueEntry>();
    public ICollection<ServiceCostEntry> RecordedCostEntries { get; set; } = new List<ServiceCostEntry>();
}
