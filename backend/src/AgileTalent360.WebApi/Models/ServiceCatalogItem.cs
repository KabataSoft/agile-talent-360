using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

[Table("service_catalog_items")]
public class ServiceCatalogItem
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Indica si el tipo de servicio ya tiene flujo operativo implementado (Fase 2: Reclutamiento y Selección)
    /// o permanece catalogado para ampliación futura.
    /// </summary>
    public bool IsOperationalInCurrentPhase { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CommercialOpportunity> Opportunities { get; set; } = new List<CommercialOpportunity>();
    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
}
