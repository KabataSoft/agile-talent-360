using System.ComponentModel.DataAnnotations;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Opportunities;

public sealed class OpportunityFormCatalogsDto
{
    public IReadOnlyList<OpportunityClientOptionDto> ActiveClients { get; init; } = Array.Empty<OpportunityClientOptionDto>();
    public IReadOnlyList<OpportunityServiceOptionDto> ServiceCatalogItems { get; init; } = Array.Empty<OpportunityServiceOptionDto>();
    public IReadOnlyList<OpportunityTeamMemberOptionDto> TeamMembers { get; init; } = Array.Empty<OpportunityTeamMemberOptionDto>();
    public IReadOnlyList<OpportunityStageDefinitionDto> StageDefinitions { get; init; } = Array.Empty<OpportunityStageDefinitionDto>();
    public string ProbabilityReferenceNote { get; init; } = string.Empty;
}

public sealed class OpportunityClientOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public string? PrimaryContactName { get; init; }
    public string? PrimaryContactEmail { get; init; }
}

public sealed class OpportunityServiceOptionDto
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsOperationalInCurrentPhase { get; init; }
}

public sealed class OpportunityTeamMemberOptionDto
{
    public long Id { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
}

public sealed class OpportunityStageDefinitionDto
{
    public string Code { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int SequenceOrder { get; init; }
    public int ReferenceProbability { get; init; }
    public bool RequiresAcceptedContract { get; init; }
}

public sealed class OpportunitiesBoardResponseDto
{
    public IReadOnlyList<OpportunityCardDto> Items { get; init; } = Array.Empty<OpportunityCardDto>();
    public int TotalCount { get; init; }
    public int OpenCount { get; init; }
    public int WonCount { get; init; }
    public int LostCount { get; init; }
    public int FormalizedContractsCount { get; init; }
    public int OverdueActivitiesCount { get; init; }

    // Importes separados estrictamente por moneda (nunca se suman CRC y USD sin conversión explícita)
    public decimal OpenPipelineCrc { get; init; }
    public decimal OpenWeightedForecastCrc { get; init; }
    public decimal WonAmountCrc { get; init; }

    public decimal OpenPipelineUsd { get; init; }
    public decimal OpenWeightedForecastUsd { get; init; }
    public decimal WonAmountUsd { get; init; }

    public IReadOnlyList<string> AvailableResponsibles { get; init; } = Array.Empty<string>();
}

public sealed class NextCommercialActivitySummaryDto
{
    public long Id { get; init; }
    public string ActivityType { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTime ScheduledAtUtc { get; init; }
    public string ScheduledAtCostaRica { get; init; } = string.Empty;
    public string ResponsibleName { get; init; } = string.Empty;
    public bool IsOverdue { get; init; }
}

public sealed class OpportunityCardDto
{
    public long Id { get; init; }
    public string OpportunityCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ClientIndustry { get; init; } = string.Empty;
    public string? PrimaryContactName { get; init; }
    public string? PrimaryContactEmail { get; init; }

    public long ServiceCatalogItemId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;

    public long? ResponsibleTeamMemberId { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;

    public string Stage { get; init; } = OpportunityStages.Contacto;
    public string StageDisplayName { get; init; } = string.Empty;
    public int Probability { get; init; }

    public decimal EstimatedAmount { get; init; }
    public decimal WeightedForecastAmount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;

    public string Status { get; init; } = OpportunityStatuses.Abierta;
    public string? LossReason { get; init; }

    public DateTime ExpectedCloseDateUtc { get; init; }
    public string ExpectedCloseDateCostaRica { get; init; } = string.Empty;
    public bool IsExpectedCloseOverdue { get; init; }

    public bool HasContract { get; init; }
    public bool IsContractAccepted { get; init; }
    public string? ContractNumber { get; init; }

    public long? OperationalServiceId { get; init; }
    public string? OperationalServiceCode { get; init; }
    public string? OperationalServiceStatus { get; init; }

    public int TotalActivitiesCount { get; init; }
    public int PendingActivitiesCount { get; init; }
    public int OverdueActivitiesCount { get; init; }
    public NextCommercialActivitySummaryDto? NextActivity { get; init; }

    public string? Notes { get; init; }
    public bool IsSyntheticData { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
    public string? UpdatedAtCostaRica { get; init; }
}

public sealed class OpportunityClientContactSummaryDto
{
    public long Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? JobTitle { get; init; }
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public bool IsPrimary { get; init; }
}

public sealed class OpportunityContractSummaryDto
{
    public long Id { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public decimal AgreedAmount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string Status { get; init; } = string.Empty;
    public bool IsAccepted { get; init; }
    public string? AcceptedByClientContact { get; init; }
    public string? AcceptedAtCostaRica { get; init; }
}

public sealed class OpportunityOperationalServiceSummaryDto
{
    public long Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public string ResponsibleName { get; init; } = string.Empty;
    public string StartDateCostaRica { get; init; } = string.Empty;
    public string? EndDateCostaRica { get; init; }
}

public sealed class CommercialActivityDto
{
    public long Id { get; init; }
    public long OpportunityId { get; init; }
    public string ActivityType { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? Outcome { get; init; }
    public DateTime ScheduledAtUtc { get; init; }
    public string ScheduledAtCostaRica { get; init; } = string.Empty;
    public DateTime? CompletedAtUtc { get; init; }
    public string? CompletedAtCostaRica { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;
    public bool IsCompleted { get; init; }
    public bool IsOverdue { get; init; }
    public string Status { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
}

public sealed class OpportunityStageHistoryDto
{
    public long Id { get; init; }
    public string? PreviousStage { get; init; }
    public string? PreviousStageDisplayName { get; init; }
    public string NewStage { get; init; } = string.Empty;
    public string NewStageDisplayName { get; init; } = string.Empty;
    public int NewProbability { get; init; }
    public string ChangedByActor { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public DateTime ChangedAtUtc { get; init; }
    public string ChangedAtCostaRica { get; init; } = string.Empty;
}

public sealed class OpportunityDetailDto
{
    public OpportunityCardDto Opportunity { get; init; } = new();
    public IReadOnlyList<OpportunityClientContactSummaryDto> ClientContacts { get; init; } = Array.Empty<OpportunityClientContactSummaryDto>();
    public OpportunityContractSummaryDto? ContractSummary { get; init; }
    public OpportunityOperationalServiceSummaryDto? ServiceSummary { get; init; }
    public IReadOnlyList<CommercialActivityDto> Activities { get; init; } = Array.Empty<CommercialActivityDto>();
    public IReadOnlyList<OpportunityStageHistoryDto> StageHistories { get; init; } = Array.Empty<OpportunityStageHistoryDto>();
}

public sealed class CreateOpportunityRequestDto
{
    [Range(1, long.MaxValue, ErrorMessage = "Debe seleccionar una empresa cliente válida.")]
    public long ClientId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Debe seleccionar el servicio propuesto del catálogo.")]
    public long ServiceCatalogItemId { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }

    [MaxLength(150, ErrorMessage = "El nombre del responsable no puede exceder 150 caracteres.")]
    public string? ResponsibleName { get; set; }

    [Required(ErrorMessage = "El nombre o título de la oportunidad es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título de la oportunidad no puede exceder 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "La etapa comercial inicial es obligatoria.")]
    [MaxLength(40)]
    public string Stage { get; set; } = OpportunityStages.Contacto;

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El monto estimado debe ser mayor o igual a cero.")]
    public decimal EstimatedAmount { get; set; }

    [Required(ErrorMessage = "La moneda es obligatoria (CRC o USD).")]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.CRC;

    [Required(ErrorMessage = "La fecha prevista de cierre es obligatoria.")]
    public DateTime ExpectedCloseDate { get; set; }

    [MaxLength(2000, ErrorMessage = "Las observaciones no pueden exceder 2000 caracteres.")]
    public string? Notes { get; set; }

    public bool IsSyntheticData { get; set; } = true;
}

public sealed class UpdateOpportunityRequestDto
{
    [Range(1, long.MaxValue, ErrorMessage = "Debe seleccionar una empresa cliente válida.")]
    public long ClientId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Debe seleccionar el servicio propuesto del catálogo.")]
    public long ServiceCatalogItemId { get; set; }

    public long? ResponsibleTeamMemberId { get; set; }

    [MaxLength(150, ErrorMessage = "El nombre del responsable no puede exceder 150 caracteres.")]
    public string? ResponsibleName { get; set; }

    [Required(ErrorMessage = "El nombre o título de la oportunidad es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título de la oportunidad no puede exceder 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El monto estimado debe ser mayor o igual a cero.")]
    public decimal EstimatedAmount { get; set; }

    [Required(ErrorMessage = "La moneda es obligatoria (CRC o USD).")]
    [MaxLength(3)]
    public string Currency { get; set; } = CurrencyCodes.CRC;

    [Required(ErrorMessage = "La fecha prevista de cierre es obligatoria.")]
    public DateTime ExpectedCloseDate { get; set; }

    [MaxLength(2000, ErrorMessage = "Las observaciones no pueden exceder 2000 caracteres.")]
    public string? Notes { get; set; }
}

public sealed class TransitionOpportunityStageRequestDto
{
    [Required(ErrorMessage = "Debe indicar la etapa destino.")]
    [MaxLength(40)]
    public string TargetStage { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Las notas de cambio de etapa no pueden exceder 1000 caracteres.")]
    public string? Notes { get; set; }
}

public sealed class CloseOpportunityLostRequestDto
{
    [Required(ErrorMessage = "Es obligatorio indicar el motivo por el cual se perdió la oportunidad.")]
    [MaxLength(500, ErrorMessage = "El motivo de pérdida no puede exceder 500 caracteres.")]
    public string LossReason { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public sealed class CreateCommercialActivityRequestDto
{
    [Required(ErrorMessage = "Debe seleccionar el tipo de actividad comercial.")]
    [MaxLength(60)]
    public string ActivityType { get; set; } = "Llamada";

    [Required(ErrorMessage = "La descripción u objetivo de la actividad es obligatoria.")]
    [MaxLength(380, ErrorMessage = "La descripción de la actividad no puede exceder 380 caracteres.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "El resultado resumido no puede exceder 100 caracteres.")]
    public string? Outcome { get; set; }

    [Required(ErrorMessage = "La fecha y hora programada de la actividad es obligatoria.")]
    public DateTime ScheduledAt { get; set; }

    [Required(ErrorMessage = "Debe indicar la persona responsable de la actividad.")]
    [MaxLength(150, ErrorMessage = "El nombre del responsable no puede exceder 150 caracteres.")]
    public string ResponsibleName { get; set; } = string.Empty;

    public bool IsCompleted { get; set; } = false;

    public bool IsSyntheticData { get; set; } = true;
}

public sealed class UpdateCommercialActivityRequestDto
{
    [Required(ErrorMessage = "Debe seleccionar el tipo de actividad comercial.")]
    [MaxLength(60)]
    public string ActivityType { get; set; } = "Llamada";

    [Required(ErrorMessage = "La descripción u objetivo de la actividad es obligatoria.")]
    [MaxLength(380, ErrorMessage = "La descripción de la actividad no puede exceder 380 caracteres.")]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "El resultado resumido no puede exceder 100 caracteres.")]
    public string? Outcome { get; set; }

    [Required(ErrorMessage = "La fecha y hora programada de la actividad es obligatoria.")]
    public DateTime ScheduledAt { get; set; }

    [Required(ErrorMessage = "Debe indicar la persona responsable de la actividad.")]
    [MaxLength(150, ErrorMessage = "El nombre del responsable no puede exceder 150 caracteres.")]
    public string ResponsibleName { get; set; } = string.Empty;

    public bool IsCompleted { get; set; } = false;
}
