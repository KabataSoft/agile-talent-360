using System.ComponentModel.DataAnnotations;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Services;

public sealed class ServiceFormCatalogsDto
{
    public IReadOnlyList<ServiceEligibleContractOptionDto> EligibleContracts { get; init; } = Array.Empty<ServiceEligibleContractOptionDto>();
    public IReadOnlyList<ServiceContractFilterOptionDto> Contracts { get; init; } = Array.Empty<ServiceContractFilterOptionDto>();
    public IReadOnlyList<ServiceClientFilterOptionDto> Clients { get; init; } = Array.Empty<ServiceClientFilterOptionDto>();
    public IReadOnlyList<ServiceTeamMemberOptionDto> TeamMembers { get; init; } = Array.Empty<ServiceTeamMemberOptionDto>();
    public IReadOnlyList<ServiceCatalogOverviewItemDto> ServiceCatalogItems { get; init; } = Array.Empty<ServiceCatalogOverviewItemDto>();
    public IReadOnlyList<ServiceStatusDefinitionDto> StatusDefinitions { get; init; } = Array.Empty<ServiceStatusDefinitionDto>();
}

public sealed class ServiceEligibleContractOptionDto
{
    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractTitle { get; init; } = string.Empty;
    public string FeeType { get; init; } = string.Empty;
    public decimal AgreedAmount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ClientIndustry { get; init; } = string.Empty;

    public long OpportunityId { get; init; }
    public string OpportunityCode { get; init; } = string.Empty;
    public string OpportunityTitle { get; init; } = string.Empty;
    public long? SuggestedResponsibleTeamMemberId { get; init; }
    public string? SuggestedResponsibleName { get; init; }

    public long ServiceCatalogItemId { get; init; }
    public string CatalogCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;

    public string StartDateCostaRica { get; init; } = string.Empty;
    public string? EndDateCostaRica { get; init; }
    public string? AcceptedByClientContact { get; init; }
    public string? AcceptedAtCostaRica { get; init; }

    public long? ExistingPendingServiceId { get; init; }
    public string? ExistingPendingServiceCode { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class ServiceContractFilterOptionDto
{
    public long Id { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public bool IsAccepted { get; init; }
    public bool HasService { get; init; }
    public string? OperationalServiceCode { get; init; }
}

public sealed class ServiceClientFilterOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

public sealed class ServiceTeamMemberOptionDto
{
    public long Id { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
}

public sealed class ServiceCatalogOverviewItemDto
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsOperationalInCurrentPhase { get; init; }
    public bool IsActive { get; init; }
    public int RegisteredOrdersCount { get; init; }
}

public sealed class ServiceStatusDefinitionDto
{
    public string Code { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string OperationalPhase { get; init; } = string.Empty;
    public int SequenceOrder { get; init; }
    public bool RequiresNotesOnEnter { get; init; }
    public bool IsTerminal { get; init; }
}

public sealed class ServicesListResponseDto
{
    public IReadOnlyList<ServiceListItemDto> Items { get; init; } = Array.Empty<ServiceListItemDto>();

    public int TotalCount { get; init; }
    public int PendingActivationCount { get; init; }
    public int ActiveCount { get; init; }
    public int InExecutionCount { get; init; }
    public int SuspendedCount { get; init; }
    public int FinishedCount { get; init; }
    public int ReadyContractsCount { get; init; }
    public int TotalLinkedVacanciesCount { get; init; }

    // Separación estricta por moneda (CRC vs USD) según el contrato vinculado
    public decimal ActiveAmountCrc { get; init; }
    public decimal ActiveAmountUsd { get; init; }

    public IReadOnlyList<string> AvailableResponsibles { get; init; } = Array.Empty<string>();
}

public sealed class ServiceListItemDto
{
    public long Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? OperationalNotes { get; init; }

    public string Status { get; init; } = ServiceStatuses.PendienteActivacion;
    public string StatusDisplayName { get; init; } = string.Empty;
    public IReadOnlyList<string> AllowedNextStatuses { get; init; } = Array.Empty<string>();

    public long? ResponsibleTeamMemberId { get; init; }
    public string? ResponsibleMemberCode { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;
    public string? ResponsibleRoleTitle { get; init; }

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

    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractTitle { get; init; } = string.Empty;
    public string ContractFeeType { get; init; } = string.Empty;
    public decimal ContractAgreedAmount { get; init; }
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;
    public string? ContractAcceptedBy { get; init; }
    public string? ContractAcceptedAtCostaRica { get; init; }

    public long ServiceCatalogItemId { get; init; }
    public string CatalogCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;
    public bool IsOperationalInCurrentPhase { get; init; }

    public DateTime StartDateUtc { get; init; }
    public string StartDateCostaRica { get; init; } = string.Empty;
    public DateTime? EndDateUtc { get; init; }
    public string? EndDateCostaRica { get; init; }
    public bool IsEndDateOverdue { get; init; }

    public int LinkedVacanciesCount { get; init; }
    public int ActiveVacanciesCount { get; init; }

    public bool IsSyntheticData { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
    public string? UpdatedAtCostaRica { get; init; }
}

public sealed class ServiceClientContactDto
{
    public long Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? JobTitle { get; init; }
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public bool IsPrimary { get; init; }
}

public sealed class ServiceLinkedVacancySummaryDto
{
    public long Id { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int PlazasCount { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;
    public string OpenedAtCostaRica { get; init; } = string.Empty;
    public string? TargetFillDateCostaRica { get; init; }
}

public sealed class ServiceAuditEntryDto
{
    public long Id { get; init; }
    public string Action { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string TimestampCostaRica { get; init; } = string.Empty;
    public string? Details { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class ServiceDetailDto
{
    public ServiceListItemDto Service { get; init; } = new();
    public IReadOnlyList<ServiceClientContactDto> ClientContacts { get; init; } = Array.Empty<ServiceClientContactDto>();
    public IReadOnlyList<ServiceLinkedVacancySummaryDto> LinkedVacancies { get; init; } = Array.Empty<ServiceLinkedVacancySummaryDto>();
    public IReadOnlyList<ServiceAuditEntryDto> AuditTrail { get; init; } = Array.Empty<ServiceAuditEntryDto>();
}

public sealed class ActivateOrRegisterServiceRequestDto
{
    [Range(1, long.MaxValue, ErrorMessage = "Debe seleccionar un contrato comercial aceptado.")]
    public long ContractId { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }

    [MaxLength(150, ErrorMessage = "El nombre del responsable operativo no puede exceder 150 caracteres.")]
    public string? ResponsibleName { get; set; }

    [Required(ErrorMessage = "La descripción o alcance operativo del servicio contratado es obligatoria.")]
    [MaxLength(260, ErrorMessage = "La descripción operativa del servicio no puede exceder 260 caracteres.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(180, ErrorMessage = "Las notas de seguimiento operativo no pueden exceder 180 caracteres.")]
    public string? OperationalNotes { get; set; }

    [Required(ErrorMessage = "La fecha de inicio operativo es obligatoria.")]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "El estado operativo inicial es obligatorio.")]
    [MaxLength(30)]
    public string InitialStatus { get; set; } = ServiceStatuses.Activo;

    public bool IsSyntheticData { get; set; } = true;
}

public sealed class UpdateServiceOperationalInfoRequestDto
{
    public long? ResponsibleTeamMemberId { get; set; }

    [MaxLength(150, ErrorMessage = "El nombre del responsable operativo no puede exceder 150 caracteres.")]
    public string? ResponsibleName { get; set; }

    [Required(ErrorMessage = "La descripción o alcance operativo del servicio contratado es obligatoria.")]
    [MaxLength(260, ErrorMessage = "La descripción operativa del servicio no puede exceder 260 caracteres.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(180, ErrorMessage = "Las notas de seguimiento operativo no pueden exceder 180 caracteres.")]
    public string? OperationalNotes { get; set; }

    [Required(ErrorMessage = "La fecha de inicio operativo es obligatoria.")]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}

public sealed class TransitionServiceStatusRequestDto
{
    [Required(ErrorMessage = "Debe indicar el nuevo estado operativo del servicio.")]
    [MaxLength(30)]
    public string TargetStatus { get; set; } = string.Empty;

    [MaxLength(240, ErrorMessage = "La nota de seguimiento o justificación no puede exceder 240 caracteres.")]
    public string? Notes { get; set; }
}
