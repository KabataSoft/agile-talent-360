using System.ComponentModel.DataAnnotations;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Contracts;

public sealed class ContractFormCatalogsDto
{
    public IReadOnlyList<ContractEligibleOpportunityOptionDto> EligibleOpportunities { get; init; } = Array.Empty<ContractEligibleOpportunityOptionDto>();
    public IReadOnlyList<ContractClientFilterOptionDto> Clients { get; init; } = Array.Empty<ContractClientFilterOptionDto>();
    public IReadOnlyList<ContractServiceOptionDto> ServiceCatalogItems { get; init; } = Array.Empty<ContractServiceOptionDto>();
    public IReadOnlyList<string> SupportedFeeTypes { get; init; } = Array.Empty<string>();
}

public sealed class ContractEligibleOpportunityOptionDto
{
    public long Id { get; init; }
    public string OpportunityCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Stage { get; init; } = string.Empty;
    public string StageDisplayName { get; init; } = string.Empty;
    public int Probability { get; init; }

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string? PrimaryContactName { get; init; }

    public long ServiceCatalogItemId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;

    public decimal EstimatedAmount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public bool IsSyntheticData { get; init; }
}

public sealed class ContractClientFilterOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

public sealed class ContractServiceOptionDto
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsOperationalInCurrentPhase { get; init; }
}

public sealed class ContractsListResponseDto
{
    public IReadOnlyList<ContractListItemDto> Items { get; init; } = Array.Empty<ContractListItemDto>();
    public int TotalCount { get; init; }
    public int DraftCount { get; init; }
    public int PendingAcceptanceCount { get; init; }
    public int AcceptedCount { get; init; }
    public int CancelledCount { get; init; }
    public int ReadyForServiceActivationCount { get; init; }

    // Separación estricta por moneda (CRC vs USD)
    public decimal AcceptedAmountCrc { get; init; }
    public decimal PendingFormalizationAmountCrc { get; init; }
    public decimal AcceptedAmountUsd { get; init; }
    public decimal PendingFormalizationAmountUsd { get; init; }
}

public sealed class ContractListItemDto
{
    public long Id { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string FeeType { get; init; } = "TarifaFija";
    public decimal AgreedAmount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ClientIndustry { get; init; } = string.Empty;

    public long OpportunityId { get; init; }
    public string OpportunityCode { get; init; } = string.Empty;
    public string OpportunityTitle { get; init; } = string.Empty;
    public string OpportunityStage { get; init; } = string.Empty;
    public string OpportunityStageDisplayName { get; init; } = string.Empty;
    public string OpportunityStatus { get; init; } = string.Empty;

    // Catálogo comercial ofrecido (service_catalog_items)
    public long ServiceCatalogItemId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;

    // Servicio operativo contratado (services — Bloque 3B)
    public long? OperationalServiceId { get; init; }
    public string? OperationalServiceCode { get; init; }
    public string? OperationalServiceStatus { get; init; }
    public string? OperationalServiceStatusDisplayName { get; init; }
    public string? OperationalServiceDescription { get; init; }
    public string? OperationalServiceResponsibleName { get; init; }
    public string? OperationalServiceStartDateCostaRica { get; init; }
    public string? OperationalServiceEndDateCostaRica { get; init; }

    public DateTime StartDateUtc { get; init; }
    public string StartDateCostaRica { get; init; } = string.Empty;
    public DateTime? EndDateUtc { get; init; }
    public string? EndDateCostaRica { get; init; }

    public string Status { get; init; } = ContractStatuses.Borrador;
    public bool IsAccepted { get; init; }
    public DateTime? AcceptedAtUtc { get; init; }
    public string? AcceptedAtCostaRica { get; init; }
    public string? AcceptedByClientContact { get; init; }

    public string? TermsSummary { get; init; }
    public string? CleanTerms { get; init; }
    public string? AcceptanceCondition { get; init; }

    public bool IsSyntheticData { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
    public string? UpdatedAtCostaRica { get; init; }
}

public sealed class ContractClientContactDto
{
    public long Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? JobTitle { get; init; }
    public string Email { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
}

public sealed class ContractAuditEntryDto
{
    public long Id { get; init; }
    public string Action { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string TimestampCostaRica { get; init; } = string.Empty;
    public string? Details { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class ContractDetailDto
{
    public ContractListItemDto Contract { get; init; } = new();
    public IReadOnlyList<ContractClientContactDto> ClientContacts { get; init; } = Array.Empty<ContractClientContactDto>();
    public IReadOnlyList<ContractAuditEntryDto> AuditTrail { get; init; } = Array.Empty<ContractAuditEntryDto>();
}

public sealed class CreateContractRequestDto
{
    [Range(1, long.MaxValue, ErrorMessage = "Debe seleccionar una oportunidad comercial válida.")]
    public long OpportunityId { get; set; }

    public long? ClientId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Debe indicar el servicio comercial acordado.")]
    public long ServiceCatalogItemId { get; set; }

    [Required(ErrorMessage = "El título del contrato comercial es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título del contrato no puede exceder 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "La modalidad de tarifa es obligatoria.")]
    [MaxLength(50)]
    public string FeeType { get; set; } = "TarifaFija";

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El monto acordado debe ser mayor o igual a cero.")]
    public decimal AgreedAmount { get; set; }

    [Required(ErrorMessage = "La moneda del contrato es obligatoria (CRC o USD).")]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.CRC;

    [Required(ErrorMessage = "La fecha de inicio de vigencia es obligatoria.")]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "El estado inicial del contrato es obligatorio.")]
    [MaxLength(30)]
    public string InitialStatus { get; set; } = ContractStatuses.Borrador;

    [MaxLength(1600, ErrorMessage = "El resumen de condiciones contractuales no puede exceder 1600 caracteres.")]
    public string? TermsSummary { get; set; }

    public bool IsSyntheticData { get; set; } = true;
}

public sealed class UpdateContractRequestDto
{
    [Range(1, long.MaxValue, ErrorMessage = "Debe indicar el servicio comercial acordado.")]
    public long ServiceCatalogItemId { get; set; }

    [Required(ErrorMessage = "El título del contrato comercial es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título del contrato no puede exceder 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "La modalidad de tarifa es obligatoria.")]
    [MaxLength(50)]
    public string FeeType { get; set; } = "TarifaFija";

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El monto acordado debe ser mayor o igual a cero.")]
    public decimal AgreedAmount { get; set; }

    [Required(ErrorMessage = "La moneda del contrato es obligatoria (CRC o USD).")]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.CRC;

    [Required(ErrorMessage = "La fecha de inicio de vigencia es obligatoria.")]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "El estado del contrato es obligatorio.")]
    [MaxLength(30)]
    public string Status { get; set; } = ContractStatuses.Borrador;

    [MaxLength(1600, ErrorMessage = "El resumen de condiciones contractuales no puede exceder 1600 caracteres.")]
    public string? TermsSummary { get; set; }
}

public sealed class AcceptContractRequestDto
{
    [Required(ErrorMessage = "Debe indicar el representante o contacto del cliente que confirmó la aceptación.")]
    [MaxLength(150, ErrorMessage = "El identificador del representante no puede exceder 150 caracteres.")]
    public string AcceptedByClientContact { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe describir bajo qué condición o medio se confirmó la aceptación contractual.")]
    [MaxLength(350, ErrorMessage = "La condición de aceptación no puede exceder 350 caracteres.")]
    public string AcceptanceCondition { get; set; } = string.Empty;

    public DateTime? AcceptedAt { get; set; }

    public bool AdvanceOpportunityToSigned { get; set; } = true;
}
