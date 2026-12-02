using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("contracts")]
public class Contract
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ContractNumber { get; set; } = string.Empty;

    public long ClientId { get; set; }
    public Client? Client { get; set; }

    public long OpportunityId { get; set; }
    public CommercialOpportunity? Opportunity { get; set; }

    public long ServiceCatalogItemId { get; set; }
    public ServiceCatalogItem? ServiceCatalogItem { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string FeeType { get; set; } = "TarifaFija";

    public decimal AgreedAmount { get; set; }

    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.Default;

    public DateTime StartDateUtc { get; set; }

    public DateTime? EndDateUtc { get; set; }

    /// <summary>
    /// Inicia siempre en Borrador o PendienteAceptacion; nunca se crea automáticamente como firmado/aceptado.
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = ContractStatuses.Borrador;

    public bool IsAccepted { get; set; } = false;

    public DateTime? AcceptedAtUtc { get; set; }

    [MaxLength(150)]
    public string? AcceptedByClientContact { get; set; }

    [MaxLength(2000)]
    public string? TermsSummary { get; set; }

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Service? Service { get; set; }
    public ICollection<ServiceRevenueEntry> RevenueEntries { get; set; } = new List<ServiceRevenueEntry>();
    public ICollection<ServiceCostEntry> CostEntries { get; set; } = new List<ServiceCostEntry>();

    public void RegisterClientAcceptance(string acceptedByClientContact, DateTime? acceptedAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(acceptedByClientContact))
        {
            throw new InvalidOperationException(
                "Para formalizar y aceptar un contrato es obligatorio indicar el representante del cliente que aceptó.");
        }

        if (Status == ContractStatuses.Cancelado)
        {
            throw new InvalidOperationException("No se puede aceptar un contrato que ha sido cancelado.");
        }

        AcceptedByClientContact = acceptedByClientContact.Trim();
        AcceptedAtUtc = CostaRicaTimeHelper.EnsureUtc(acceptedAtUtc ?? DateTime.UtcNow);
        IsAccepted = true;
        Status = ContractStatuses.Aceptado;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
