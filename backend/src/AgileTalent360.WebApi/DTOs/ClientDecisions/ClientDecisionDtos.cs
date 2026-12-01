using System.ComponentModel.DataAnnotations;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.ClientDecisions;

public sealed class ClientDecisionCatalogOptionDto
{
    public string Code { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string? DatabaseStatus { get; init; }
    public string? Description { get; init; }
    public bool IsDefinitive { get; init; }
}

public sealed class ClientDecisionTeamMemberOptionDto
{
    public long Id { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
}

public sealed class ClientContactOptionDto
{
    public long Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? JobTitle { get; init; }
    public string Email { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
}

public sealed class ClientDecisionClientOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public IReadOnlyList<ClientContactOptionDto> Contacts { get; init; } = Array.Empty<ClientContactOptionDto>();
}

public sealed class ClientDecisionVacancyOptionDto
{
    public long Id { get; init; }
    public string PositionCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ResponsibleName { get; init; } = string.Empty;
}

public sealed class ClientDecisionCandidateOptionDto
{
    public long Id { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Headline { get; init; }
}

public sealed class PresentableApplicationOptionDto
{
    public long JobApplicationId { get; init; }
    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateName { get; init; } = string.Empty;
    public string? CandidateHeadline { get; init; }
    public long JobPositionId { get; init; }
    public string PositionCode { get; init; } = string.Empty;
    public string PositionTitle { get; init; } = string.Empty;
    public string PositionStatus { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ApplicationStatus { get; init; } = string.Empty;
    public string StageDisplayName { get; init; } = string.Empty;
    public int StageProgressPercentage { get; init; }
    public string AlignmentDecision { get; init; } = string.Empty;
    public string AlignmentDecisionDisplayName { get; init; } = string.Empty;
    public bool IsDirectlyEligibleForPresentation { get; init; }
    public bool CanExplicitlyPromoteToFinalistStage { get; init; }
    public bool AlreadyHasClientDecision { get; init; }
    public long? ExistingClientDecisionId { get; init; }
    public string? ExistingClientDecisionCode { get; init; }
    public int CompletedInterviewsCount { get; init; }
    public int FavorableInterviewsCount { get; init; }
    public string? LatestValidInterviewRecommendation { get; init; }
    public string? LatestValidInterviewCompletedSpanish { get; init; }
    public bool HasExcludedAnomalousInterview { get; init; }
    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class ClientDecisionFormCatalogsDto
{
    public IReadOnlyList<ClientDecisionCatalogOptionDto> ResponseOutcomes { get; init; } = Array.Empty<ClientDecisionCatalogOptionDto>();
    public IReadOnlyList<ClientDecisionCatalogOptionDto> DatabaseStatuses { get; init; } = Array.Empty<ClientDecisionCatalogOptionDto>();
    public IReadOnlyList<ClientDecisionCatalogOptionDto> CommunicationChannels { get; init; } = Array.Empty<ClientDecisionCatalogOptionDto>();
    public IReadOnlyList<ClientDecisionCatalogOptionDto> FollowUpActionTypes { get; init; } = Array.Empty<ClientDecisionCatalogOptionDto>();
    public IReadOnlyList<ClientDecisionCatalogOptionDto> SlaAlertStates { get; init; } = Array.Empty<ClientDecisionCatalogOptionDto>();
    public IReadOnlyList<int> ConfigurableDueSoonHoursOptions { get; init; } = new[] { 12, 24, 48, 72 };
    public int DefaultDueSoonThresholdHours { get; init; } = AcademicBpmBenchmarks.DefaultDueSoonThresholdHours;
    public string DueSoonThresholdPolicyNote { get; init; } = string.Empty;
    public IReadOnlyList<ClientDecisionTeamMemberOptionDto> TeamMembers { get; init; } = Array.Empty<ClientDecisionTeamMemberOptionDto>();
    public IReadOnlyList<ClientDecisionClientOptionDto> Clients { get; init; } = Array.Empty<ClientDecisionClientOptionDto>();
    public IReadOnlyList<ClientDecisionVacancyOptionDto> Vacancies { get; init; } = Array.Empty<ClientDecisionVacancyOptionDto>();
    public IReadOnlyList<ClientDecisionCandidateOptionDto> Candidates { get; init; } = Array.Empty<ClientDecisionCandidateOptionDto>();
    public IReadOnlyList<PresentableApplicationOptionDto> PresentableApplications { get; init; } = Array.Empty<PresentableApplicationOptionDto>();
}

public sealed class ClientDecisionBriefSummaryDto
{
    public long Id { get; init; }
    public string DecisionCode { get; init; } = string.Empty;
    public long JobApplicationId { get; init; }
    public string DatabaseStatus { get; init; } = string.Empty;
    public string OutcomeCode { get; init; } = string.Empty;
    public string OutcomeDisplayName { get; init; } = string.Empty;
    public bool IsDefinitive { get; init; }
    public bool IsPendingResponse { get; init; }
    public bool IsOverdue { get; init; }
    public string SlaAlertCode { get; init; } = string.Empty;
    public string SlaAlertDisplayName { get; init; } = string.Empty;
    public DateTime PresentedAtUtc { get; init; }
    public string PresentedAtSpanish { get; init; } = string.Empty;
    public DateTime DecisionDeadlineUtc { get; init; }
    public string DecisionDeadlineSpanish { get; init; } = string.Empty;
    public DateTime? DecisionDateUtc { get; init; }
    public string? DecisionDateSpanish { get; init; }
    public string? DecidedByContact { get; init; }
    public string CoordinatorName { get; init; } = string.Empty;
    public int? ObservedWaitMinutes { get; init; }
    public string? NextActionSummary { get; init; }
}

public sealed class ClientDecisionListItemDto
{
    public long Id { get; init; }
    public string DecisionCode { get; init; } = string.Empty;

    public long JobApplicationId { get; init; }
    public string ApplicationStatus { get; init; } = string.Empty;
    public string ApplicationStageName { get; init; } = string.Empty;
    public int ApplicationStageProgressPercentage { get; init; }
    public string RecruiterAlignmentDecision { get; init; } = string.Empty;
    public string RecruiterAlignmentDisplayName { get; init; } = string.Empty;

    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateFullName { get; init; } = string.Empty;
    public string? CandidateHeadline { get; init; }
    public string CandidateEmail { get; init; } = string.Empty;

    public long JobPositionId { get; init; }
    public string PositionCode { get; init; } = string.Empty;
    public string PositionTitle { get; init; } = string.Empty;
    public string PositionStatus { get; init; } = string.Empty;
    public string PositionStatusDisplayName { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long? CoordinatorTeamMemberId { get; init; }
    public string CoordinatorName { get; init; } = string.Empty;
    public string PresentationChannel { get; init; } = string.Empty;
    public string PresentationChannelDisplayName { get; init; } = string.Empty;
    public string? PresentationSummary { get; init; }

    public DateTime PresentedAtUtc { get; init; }
    public string PresentedAtCostaRica { get; init; } = string.Empty;
    public string PresentedAtSpanish { get; init; } = string.Empty;

    public DateTime DecisionDeadlineUtc { get; init; }
    public string DecisionDeadlineCostaRica { get; init; } = string.Empty;
    public string DecisionDeadlineSpanish { get; init; } = string.Empty;

    public string DatabaseStatus { get; init; } = string.Empty;
    public string OutcomeCode { get; init; } = string.Empty;
    public string OutcomeDisplayName { get; init; } = string.Empty;
    public bool IsDefinitive { get; init; }
    public bool IsAdministrativelyClosed { get; init; }
    public bool IsPendingClientAction { get; init; }

    public DateTime? DecisionDateUtc { get; init; }
    public string? DecisionDateCostaRica { get; init; }
    public string? DecisionDateSpanish { get; init; }
    public string? DecidedByContact { get; init; }
    public string? ResponseChannel { get; init; }
    public string? ResponseChannelDisplayName { get; init; }
    public string? ResponseRecordedByName { get; init; }

    public string? CleanObservations { get; init; }
    public string NextAction { get; init; } = string.Empty;

    public string SlaAlertCode { get; init; } = string.Empty;
    public string SlaAlertDisplayName { get; init; } = string.Empty;
    public bool IsOverdue { get; init; }
    public bool IsDueSoon { get; init; }
    public bool RequiresFollowUp { get; init; }
    public int? OverdueMinutes { get; init; }
    public int? RemainingMinutesUntilDeadline { get; init; }

    // Mediciones BPM reales (null = Sin datos suficientes o excluido por anomalía)
    public int? ObservedPresentationToResponseMinutes { get; init; }
    public int? ObservedPendingElapsedMinutes { get; init; }
    public int? ObservedInterviewToPresentationMinutes { get; init; }
    public string ObservedWaitDisplayLabel { get; init; } = string.Empty;
    public string? LatestValidInterviewCode { get; init; }
    public string? LatestValidInterviewOutcomeDisplayName { get; init; }
    public bool HasExcludedAnomalousInterview { get; init; }

    public bool HasTemporalAnomaly { get; init; }
    public bool IsExcludedFromBpmMetrics { get; init; }
    public string? TemporalAnomalyCode { get; init; }
    public string? TemporalAnomalySummary { get; init; }

    public int FollowUpActionsCount { get; init; }
    public string? LastFollowUpAtSpanish { get; init; }

    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string CreatedAtSpanish { get; init; } = string.Empty;
    public string? UpdatedAtSpanish { get; init; }
}

public sealed class AcademicBizagiSubprocessBenchmarkDto
{
    public string StageName { get; init; } = string.Empty;
    public decimal AsIsMinutes { get; init; }
    public decimal ToBeEstimatedMinutes { get; init; }
    public decimal EstimatedReductionPercentage { get; init; }
}

public sealed class AcademicBizagiReferenceDto
{
    public string BenchmarkCode { get; init; } = AcademicBpmBenchmarks.ReclutamientoBenchmarkCode;
    public string ProcessName { get; init; } = string.Empty;
    public decimal TotalCycleAsIsMinutes { get; init; }
    public decimal TotalCycleToBeEstimatedMinutes { get; init; }
    public decimal ExpectedCycleReductionPercentage { get; init; }
    public decimal InterviewCoordinationAsIsMinutes { get; init; } = AcademicBpmBenchmarks.InterviewCoordinationAsIsMinutes;
    public decimal InterviewCoordinationToBeMinutes { get; init; } = AcademicBpmBenchmarks.InterviewCoordinationToBeMinutes;
    public decimal ClientDecisionWaitAsIsMinutes { get; init; } = AcademicBpmBenchmarks.ClientDecisionWaitAsIsMinutes;
    public decimal ClientDecisionWaitToBeMinutes { get; init; } = AcademicBpmBenchmarks.ClientDecisionWaitToBeMinutes;
    public bool IsAcademicReferenceOnly { get; init; } = true;
    public string MethodologyDisclaimer { get; init; } = string.Empty;
    public IReadOnlyList<AcademicBizagiSubprocessBenchmarkDto> KeySubprocesses { get; init; } = Array.Empty<AcademicBizagiSubprocessBenchmarkDto>();
}

public sealed class ObservedClientDecisionBpmMetricsDto
{
    public int ValidRespondedCasesCount { get; init; }
    public double? AveragePresentationToResponseMinutes { get; init; }
    public int ValidActivePendingCasesCount { get; init; }
    public double? AverageCurrentPendingElapsedMinutes { get; init; }
    public int ValidInterviewToPresentationCasesCount { get; init; }
    public double? AverageInterviewToPresentationMinutes { get; init; }
    public int ValidFollowUpIntervalsCount { get; init; }
    public double? AverageMinutesBetweenFollowUps { get; init; }
    public int ExcludedTemporalAnomalyRecordsCount { get; init; }
    public int ExcludedLinkedInterviewAnomaliesCount { get; init; }
    public int SyntheticRecordsInSampleCount { get; init; }
    public int OperationalNonSyntheticRecordsCount { get; init; }
    public string SampleCompositionNote { get; init; } = string.Empty;
}

public sealed class AcademicVsOperationalComparisonDto
{
    public AcademicBizagiReferenceDto AcademicBizagiDesign { get; init; } = new();
    public ObservedClientDecisionBpmMetricsDto ObservedAgileTalent360 { get; init; } = new();
    public string SeparationRuleNote { get; init; } = string.Empty;
}

public sealed class ClientDecisionSummaryMetricsDto
{
    public int TotalPresentedFinalistsCount { get; init; }
    public int PendingDecisionsCount { get; init; }
    public int ResponsesReceivedCount { get; init; }
    public int DefinitiveResponsesCount { get; init; }
    public int ApprovedCount { get; init; }
    public int RejectedCount { get; init; }
    public int OnHoldClientActionCount { get; init; }
    public int AdministrativelyClosedCount { get; init; }
    public int OverdueDecisionsCount { get; init; }
    public int DueSoonDecisionsCount { get; init; }
    public int OnTrackDecisionsCount { get; init; }
    public int RespondedOnTimeCount { get; init; }
    public int RespondedLateCount { get; init; }
    public int CasesRequiringFollowUpCount { get; init; }
    public double? AverageValidResponseMinutes { get; init; }
    public double? AverageValidInterviewToPresentationMinutes { get; init; }
    public int TemporalAnomaliesExcludedCount { get; init; }
    public int SyntheticCasesCount { get; init; }
    public int OperationalRealCasesCount { get; init; }
    public int AppliedDueSoonThresholdHours { get; init; }
    public string DueSoonThresholdLabel { get; init; } = string.Empty;
    public string BpmMethodologyNote { get; init; } = string.Empty;
}

public sealed class ClientDecisionsListResponseDto
{
    public ClientDecisionSummaryMetricsDto Summary { get; init; } = new();
    public AcademicVsOperationalComparisonDto BpmComparison { get; init; } = new();
    public IReadOnlyList<ClientDecisionListItemDto> Items { get; init; } = Array.Empty<ClientDecisionListItemDto>();
    public int TotalFilteredCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
}

public sealed class ClientFollowUpHistoryItemDto
{
    public long AuditLogId { get; init; }
    public string ActionTypeCode { get; init; } = string.Empty;
    public string ActionTypeDisplayName { get; init; } = string.Empty;
    public string ResponsibleName { get; init; } = string.Empty;
    public string PerformedByActor { get; init; } = string.Empty;
    public string? ChannelCode { get; init; }
    public string? ChannelDisplayName { get; init; }
    public string? ClientContactName { get; init; }
    public string SummaryNotes { get; init; } = string.Empty;
    public DateTime OccurredAtUtc { get; init; }
    public string OccurredAtCostaRica { get; init; } = string.Empty;
    public string OccurredAtSpanish { get; init; } = string.Empty;
    public string? PreviousDeadlineSpanish { get; init; }
    public string? NewDeadlineSpanish { get; init; }
    public int? ObservedMinutesSincePreviousEvent { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class ClientDecisionAuditEntryDto
{
    public long Id { get; init; }
    public string Action { get; init; } = string.Empty;
    public string ActionDisplayName { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string? Details { get; init; }
    public DateTime TimestampUtc { get; init; }
    public string TimestampCostaRica { get; init; } = string.Empty;
    public string TimestampSpanish { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class ClientDecisionCaseBpmBreakdownDto
{
    public int? MinutesApplicationToPresentation { get; init; }
    public int? MinutesLastValidInterviewToPresentation { get; init; }
    public string? LastValidInterviewReference { get; init; }
    public bool HasAnomalousInterviewExcluded { get; init; }
    public string? ExcludedInterviewNote { get; init; }
    public int? MinutesPresentationToResponse { get; init; }
    public int? MinutesCurrentPendingWait { get; init; }
    public int? MinutesDeadlineVariance { get; init; }
    public int FollowUpEventsCount { get; init; }
    public double? AverageMinutesBetweenFollowUpEvents { get; init; }
    public bool IsCaseValidForBpmAverages { get; init; }
    public string BpmCaseStatusNote { get; init; } = string.Empty;
}

public sealed class ClientDecisionDetailDto
{
    public ClientDecisionListItemDto Decision { get; init; } = null!;
    public ClientDecisionCaseBpmBreakdownDto CaseBpm { get; init; } = new();
    public IReadOnlyList<AgileTalent360.WebApi.DTOs.Interviews.InterviewBriefSummaryDto> RelatedInterviews { get; init; }
        = Array.Empty<AgileTalent360.WebApi.DTOs.Interviews.InterviewBriefSummaryDto>();
    public IReadOnlyList<AgileTalent360.WebApi.DTOs.Candidates.ApplicationStageHistoryItemDto> ApplicationStageHistories { get; init; }
        = Array.Empty<AgileTalent360.WebApi.DTOs.Candidates.ApplicationStageHistoryItemDto>();
    public IReadOnlyList<ClientContactOptionDto> ClientContacts { get; init; } = Array.Empty<ClientContactOptionDto>();
    public IReadOnlyList<ClientFollowUpHistoryItemDto> FollowUpTimeline { get; init; } = Array.Empty<ClientFollowUpHistoryItemDto>();
    public IReadOnlyList<ClientDecisionAuditEntryDto> AuditTrail { get; init; } = Array.Empty<ClientDecisionAuditEntryDto>();
}

public sealed class PresentFinalistRequestDto
{
    [Required(ErrorMessage = "Debe seleccionar la postulación del candidato finalista.")]
    public long JobApplicationId { get; init; }

    public long? JobPositionId { get; init; }
    public long? ClientId { get; init; }
    public long? CandidateId { get; init; }

    public DateTime? PresentedAt { get; init; }

    [Required(ErrorMessage = "Debe indicar la fecha límite esperada para recibir respuesta del cliente.")]
    public DateTime DecisionDeadline { get; init; }

    public long? CoordinatorTeamMemberId { get; init; }

    [MaxLength(150)]
    public string? CoordinatorName { get; init; }

    [Required(ErrorMessage = "Debe indicar el medio de presentación al cliente.")]
    [MaxLength(50)]
    public string PresentationChannel { get; init; } = ClientCommunicationChannels.InformeEjecutivoCorreo;

    [Required(ErrorMessage = "Debe documentar el resumen ejecutivo de la presentación al cliente.")]
    [MinLength(8, ErrorMessage = "El resumen de presentación debe tener al menos 8 caracteres.")]
    [MaxLength(600)]
    public string PresentationSummary { get; init; } = string.Empty;

    [MaxLength(1000)]
    public string? InternalObservations { get; init; }

    [MaxLength(220)]
    public string? NextAction { get; init; }

    /// <summary>
    /// Transición explícita y auditada a TernaFinal cuando la postulación aún está en EnEntrevistas o Referencias.
    /// Nunca ocurre de forma silenciosa o automática si es false.
    /// </summary>
    public bool ExplicitPromoteToTernaFinal { get; init; }

    [MaxLength(300)]
    public string? StagePromotionNotes { get; init; }
}

public sealed class RecordClientDecisionRequestDto
{
    [Required(ErrorMessage = "Debe seleccionar el resultado comunicado por el cliente.")]
    [MaxLength(40)]
    public string OutcomeCode { get; init; } = string.Empty;

    [Required(ErrorMessage = "Debe indicar la fecha y hora efectiva de respuesta del cliente.")]
    public DateTime DecisionDate { get; init; }

    [MaxLength(150)]
    public string? DecidedByContact { get; init; }

    [Required(ErrorMessage = "Debe indicar el medio por el cual el cliente comunicó la decisión.")]
    [MaxLength(50)]
    public string CommunicationChannel { get; init; } = ClientCommunicationChannels.InformeEjecutivoCorreo;

    public long? RecordedByTeamMemberId { get; init; }

    [MaxLength(150)]
    public string? RecordedByName { get; init; }

    [Required(ErrorMessage = "Debe registrar el motivo u observaciones de la decisión del cliente.")]
    [MinLength(6, ErrorMessage = "El motivo u observaciones debe contener al menos 6 caracteres.")]
    [MaxLength(1000)]
    public string ReasonOrObservations { get; init; } = string.Empty;

    [Required(ErrorMessage = "Debe indicar el próximo paso administrativo del proceso.")]
    [MinLength(4, ErrorMessage = "El próximo paso debe contener al menos 4 caracteres.")]
    [MaxLength(240)]
    public string NextStep { get; init; } = string.Empty;

    /// <summary>
    /// Solo cuando se rectifica formalmente un resultado definitivo previo con justificación obligatoria.
    /// </summary>
    public bool IsFormalCorrection { get; init; }

    [MaxLength(400)]
    public string? CorrectionReason { get; init; }
}

public sealed class UpdateClientDecisionDeadlineRequestDto
{
    [Required(ErrorMessage = "Debe indicar la nueva fecha límite comprometida.")]
    public DateTime NewDecisionDeadline { get; init; }

    public long? ResponsibleTeamMemberId { get; init; }

    [MaxLength(150)]
    public string? ResponsibleName { get; init; }

    [MaxLength(150)]
    public string? AgreedWithClientContact { get; init; }

    [Required(ErrorMessage = "Debe documentar el motivo de actualización de la fecha compromiso.")]
    [MinLength(5, ErrorMessage = "El motivo debe contener al menos 5 caracteres.")]
    [MaxLength(500)]
    public string Reason { get; init; } = string.Empty;

    [MaxLength(240)]
    public string? NextAction { get; init; }
}

public sealed class RecordClientFollowUpRequestDto
{
    [Required(ErrorMessage = "Debe seleccionar el tipo de acción de seguimiento.")]
    [MaxLength(50)]
    public string ActionType { get; init; } = ClientFollowUpActionTypes.ContactoCliente;

    public DateTime? OccurredAt { get; init; }

    public long? ResponsibleTeamMemberId { get; init; }

    [MaxLength(150)]
    public string? ResponsibleName { get; init; }

    [MaxLength(50)]
    public string? CommunicationChannel { get; init; }

    [MaxLength(150)]
    public string? ClientContactName { get; init; }

    [Required(ErrorMessage = "Debe detallar la gestión u observación de seguimiento realizada.")]
    [MinLength(6, ErrorMessage = "El detalle de seguimiento debe tener al menos 6 caracteres.")]
    [MaxLength(800)]
    public string Notes { get; init; } = string.Empty;

    public DateTime? NewCommitmentDeadline { get; init; }

    [MaxLength(240)]
    public string? NextAction { get; init; }
}
