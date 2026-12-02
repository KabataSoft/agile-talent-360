using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.DTOs.Erp;

namespace AgileTalent360.WebApi.DTOs.Reports;

public static class ReportFamilyKeys
{
    public const string Comercial = "comercial";
    public const string VacantesReclutamiento = "vacantes-reclutamiento";
    public const string EntrevistasSeleccion = "entrevistas-seleccion";
    public const string DecisionesBpm = "decisiones-bpm";
    public const string EconomicoErp = "economico-erp";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Comercial,
        VacantesReclutamiento,
        EntrevistasSeleccion,
        DecisionesBpm,
        EconomicoErp
    };

    public static bool IsValid(string? key) =>
        !string.IsNullOrWhiteSpace(key) && All.Contains(key.Trim().ToLowerInvariant());
}

public static class ReportFilterKeys
{
    public const string Search = "search";
    public const string ClientId = "clientId";
    public const string ServiceId = "serviceId";
    public const string ContractId = "contractId";
    public const string JobPositionId = "jobPositionId";
    public const string Responsible = "responsible";
    public const string Status = "status";
    public const string Priority = "priority";
    public const string Currency = "currency";
    public const string DateRange = "dateRange";
}

public sealed class ReportQueryParametersDto
{
    public string? Search { get; init; }
    public long? ClientId { get; init; }
    public long? ServiceId { get; init; }
    public long? ContractId { get; init; }
    public long? JobPositionId { get; init; }
    public string? Responsible { get; init; }
    public string? Status { get; init; }
    public string? Priority { get; init; }
    public string? Currency { get; init; }
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 15;
}

public sealed class ReportPaginationDto
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalFilteredCount { get; init; }
    public int TotalPages { get; init; }
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}

public sealed class ReportOriginLinkDto
{
    public string Module { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public long EntityId { get; init; }
    public string EntityCode { get; init; } = string.Empty;
    public string ActionLabel { get; init; } = string.Empty;
}

public sealed class ReportDataCompositionDto
{
    public int TotalFilteredRecords { get; init; }
    public int SyntheticDemoRecordsCount { get; init; }
    public int OperationalRealRecordsCount { get; init; }
    public bool ContainsSyntheticDemoData { get; init; }
    public bool ContainsOperationalRealData { get; init; }
    public string ClassificationBadgeLabel { get; init; } = string.Empty;
    public string GovernanceNotice { get; init; } = string.Empty;
}

public sealed class ReportAppliedFiltersDto
{
    public string? Search { get; init; }
    public long? ClientId { get; init; }
    public long? ServiceId { get; init; }
    public long? ContractId { get; init; }
    public long? JobPositionId { get; init; }
    public string? Responsible { get; init; }
    public string? Status { get; init; }
    public string? Priority { get; init; }
    public string? Currency { get; init; }
    public string? DateFromIso { get; init; }
    public string? DateToIso { get; init; }
}

public sealed class ReportFamilyDescriptorDto
{
    public string Key { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ShortTitle { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string DateFilterLabel { get; init; } = string.Empty;
    public IReadOnlyList<string> SupportedFilters { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> SourceTables { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> GovernanceRules { get; init; } = Array.Empty<string>();
}

public sealed class ReportSelectOptionDto
{
    public string Code { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
}

public sealed class ReportClientOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class ReportContractOptionDto
{
    public long Id { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string Status { get; init; } = string.Empty;
    public bool IsAccepted { get; init; }
}

public sealed class ReportServiceOptionDto
{
    public long Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public long ContractId { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class ReportVacancyOptionDto
{
    public long Id { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public long? ServiceId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
}

public sealed class ReportsCatalogResponseDto
{
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public string AuthenticationLimitationNotice { get; init; } = string.Empty;
    public string PrivacyAndPiiNotice { get; init; } = string.Empty;
    public string MetabaseComplementaryNotice { get; init; } = string.Empty;
    public int MaxCsvExportRows { get; init; }

    public IReadOnlyList<ReportFamilyDescriptorDto> Families { get; init; } = Array.Empty<ReportFamilyDescriptorDto>();
    public IReadOnlyList<ReportClientOptionDto> Clients { get; init; } = Array.Empty<ReportClientOptionDto>();
    public IReadOnlyList<ReportContractOptionDto> Contracts { get; init; } = Array.Empty<ReportContractOptionDto>();
    public IReadOnlyList<ReportServiceOptionDto> Services { get; init; } = Array.Empty<ReportServiceOptionDto>();
    public IReadOnlyList<ReportVacancyOptionDto> Vacancies { get; init; } = Array.Empty<ReportVacancyOptionDto>();
    public IReadOnlyList<string> Responsibles { get; init; } = Array.Empty<string>();
    public IReadOnlyList<ReportSelectOptionDto> Currencies { get; init; } = Array.Empty<ReportSelectOptionDto>();
    public IReadOnlyList<ReportSelectOptionDto> Priorities { get; init; } = Array.Empty<ReportSelectOptionDto>();
    public IReadOnlyDictionary<string, IReadOnlyList<ReportSelectOptionDto>> StatusesByFamily { get; init; } =
        new Dictionary<string, IReadOnlyList<ReportSelectOptionDto>>();
}

// ============================================================================
// FAMILIA A: REPORTE COMERCIAL
// ============================================================================

public sealed class CommercialReportSummaryDto
{
    public int TotalClientsInScopeCount { get; init; }
    public int ActiveClientsCount { get; init; }
    public int InactiveClientsCount { get; init; }
    public int ClientsWithAcceptedContractsCount { get; init; }
    public int ClientsWithContractedServicesCount { get; init; }

    public int TotalOpportunitiesCount { get; init; }
    public int OpenOpportunitiesCount { get; init; }
    public int WonOpportunitiesCount { get; init; }
    public int LostOpportunitiesCount { get; init; }

    public decimal OpenPipelineCrc { get; init; }
    public decimal OpenPipelineUsd { get; init; }
    public decimal WeightedForecastCrc { get; init; }
    public decimal WeightedForecastUsd { get; init; }
    public decimal WonEstimatedCrc { get; init; }
    public decimal WonEstimatedUsd { get; init; }

    public int AcceptedContractsCount { get; init; }
    public int PendingOrDraftContractsCount { get; init; }
    public int CancelledContractsCount { get; init; }
    public decimal ContractedValueCrc { get; init; }
    public decimal ContractedValueUsd { get; init; }

    public int TotalContractedServicesCount { get; init; }
    public int ActiveOrExecutionServicesCount { get; init; }
    public int PendingActivationServicesCount { get; init; }
    public int FinalizedServicesCount { get; init; }
}

public sealed class CommercialStageBreakdownRowDto
{
    public string StageCode { get; init; } = string.Empty;
    public string StageLabel { get; init; } = string.Empty;
    public string StatusCode { get; init; } = string.Empty;
    public string StatusLabel { get; init; } = string.Empty;
    public int OpportunitiesCount { get; init; }
    public decimal EstimatedAmountCrc { get; init; }
    public decimal EstimatedAmountUsd { get; init; }
}

public sealed class CommercialClientSummaryRowDto
{
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public bool IsClientActive { get; init; }
    public int OpenOpportunitiesCount { get; init; }
    public int WonOpportunitiesCount { get; init; }
    public int LostOpportunitiesCount { get; init; }
    public int AcceptedContractsCount { get; init; }
    public decimal ContractedValueCrc { get; init; }
    public decimal ContractedValueUsd { get; init; }
    public int ContractedServicesCount { get; init; }
    public IReadOnlyList<string> ContractedServicesSummary { get; init; } = Array.Empty<string>();
    public bool IsSyntheticData { get; init; }
    public ReportOriginLinkDto ClientLink { get; init; } = new();
}

public sealed class CommercialReportRowDto
{
    public string RowKey { get; init; } = string.Empty;
    public string RecordKind { get; init; } = string.Empty; // CadenaComercial | ClienteSinOportunidad

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public bool IsClientActive { get; init; }

    public long? OpportunityId { get; init; }
    public string? OpportunityCode { get; init; }
    public string? OpportunityTitle { get; init; }
    public string? OpportunityStageCode { get; init; }
    public string? OpportunityStageLabel { get; init; }
    public string? OpportunityStatusCode { get; init; }
    public string? OpportunityStatusLabel { get; init; }
    public int? ProbabilityPercent { get; init; }
    public string? OpportunityCurrency { get; init; }
    public decimal? OpportunityEstimatedAmount { get; init; }

    public long? ContractId { get; init; }
    public string? ContractNumber { get; init; }
    public string? ContractStatusCode { get; init; }
    public string? ContractStatusLabel { get; init; }
    public bool IsContractAccepted { get; init; }
    public string? ContractCurrency { get; init; }
    public decimal? ContractAgreedAmount { get; init; }
    public decimal ContractedAcceptedAmountCrc { get; init; }
    public decimal ContractedAcceptedAmountUsd { get; init; }

    public long? ServiceId { get; init; }
    public string? ServiceCode { get; init; }
    public string? ServiceCatalogName { get; init; }
    public string? ServiceStatusCode { get; init; }
    public string? ServiceStatusLabel { get; init; }

    public string ResponsibleName { get; init; } = string.Empty;
    public string ReferenceDateIsoCr { get; init; } = string.Empty;
    public string ReferenceDateNaturalCr { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }

    public ReportOriginLinkDto PrimaryOriginLink { get; init; } = new();
    public IReadOnlyList<ReportOriginLinkDto> RelatedLinks { get; init; } = Array.Empty<ReportOriginLinkDto>();
}

public sealed class CommercialReportResponseDto
{
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public string CommercialGovernanceRule { get; init; } = string.Empty;
    public ReportAppliedFiltersDto AppliedFilters { get; init; } = new();
    public ReportDataCompositionDto DataComposition { get; init; } = new();
    public CommercialReportSummaryDto Summary { get; init; } = new();
    public IReadOnlyList<CommercialStageBreakdownRowDto> OpportunitiesByStageAndStatus { get; init; } = Array.Empty<CommercialStageBreakdownRowDto>();
    public IReadOnlyList<CommercialClientSummaryRowDto> ClientSummaries { get; init; } = Array.Empty<CommercialClientSummaryRowDto>();
    public IReadOnlyList<CommercialReportRowDto> Items { get; init; } = Array.Empty<CommercialReportRowDto>();
    public ReportPaginationDto Pagination { get; init; } = new();
}

// ============================================================================
// FAMILIA B: REPORTE DE VACANTES Y RECLUTAMIENTO
// ============================================================================

public sealed class VacanciesRecruitmentSummaryDto
{
    public int TotalVacanciesCount { get; init; }
    public int ActiveVacanciesCount { get; init; }
    public int InEvaluationVacanciesCount { get; init; }
    public int OpenProcessVacanciesCount { get; init; }
    public int DraftVacanciesCount { get; init; }
    public int ClosedVacanciesCount { get; init; }
    public int CancelledVacanciesCount { get; init; }
    public int ClosedOrCancelledProcessesCount { get; init; }
    public int OverdueTargetVacanciesCount { get; init; }

    public int TotalConfiguredPlazasCount { get; init; }
    public int OpenVacanciesConfiguredPlazasCount { get; init; }
    public int AvailableUncoveredPlazasCount { get; init; }

    public int TotalApplicationsCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int ClosedApplicationsCount { get; init; }
    public int UniqueCandidatesInApplicationsCount { get; init; }
    public int FormalHiresCount { get; init; }
    public int DiscardedApplicationsCount { get; init; }
}

public sealed class RecruitmentStageDistributionRowDto
{
    public int OrderIndex { get; init; }
    public string StageCode { get; init; } = string.Empty;
    public string StageLabel { get; init; } = string.Empty;
    public bool IsTerminalStage { get; init; }
    public int ApplicationsCount { get; init; }
    public int UniqueCandidatesCount { get; init; }
    public decimal ShareOfApplicationsPercent { get; init; }
}

public sealed class VacancyClientBreakdownRowDto
{
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public int TotalVacanciesCount { get; init; }
    public int OpenVacanciesCount { get; init; }
    public int ClosedProcessesCount { get; init; }
    public int ConfiguredPlazasCount { get; init; }
    public int AvailablePlazasCount { get; init; }
    public int ApplicationsCount { get; init; }
    public int UniqueCandidatesCount { get; init; }
    public int FormalHiresCount { get; init; }
    public ReportOriginLinkDto ClientLink { get; init; } = new();
}

public sealed class VacancyRecruitmentReportRowDto
{
    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long? ServiceId { get; init; }
    public string? ServiceCode { get; init; }
    public long? ContractId { get; init; }
    public string? ContractNumber { get; init; }
    public bool IsBaselineBti29 { get; init; }

    public string StatusCode { get; init; } = string.Empty;
    public string StatusLabel { get; init; } = string.Empty;
    public bool IsProcessClosed { get; init; }
    public string PriorityCode { get; init; } = string.Empty;
    public string PriorityLabel { get; init; } = string.Empty;
    public string ResponsibleName { get; init; } = string.Empty;

    public string OpenedAtIsoCr { get; init; } = string.Empty;
    public string OpenedAtNaturalCr { get; init; } = string.Empty;
    public string? TargetFillDateIsoCr { get; init; }
    public string? TargetFillDateNaturalCr { get; init; }
    public bool IsTargetDateOverdue { get; init; }
    public string? ClosedAtNaturalCr { get; init; }

    public int ConfiguredPlazasCount { get; init; }
    public int AvailablePlazasCount { get; init; }

    public int TotalApplicationsCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int ClosedApplicationsCount { get; init; }
    public int UniqueCandidatesCount { get; init; }
    public int EarlyStagesCount { get; init; }
    public int InterviewAndReferencesCount { get; init; }
    public int FinalistStagesCount { get; init; }
    public int FormalHiresCount { get; init; }
    public int DiscardedCount { get; init; }
    public string StageDistributionCompact { get; init; } = string.Empty;

    public bool IsSyntheticData { get; init; }
    public ReportOriginLinkDto PrimaryOriginLink { get; init; } = new();
    public IReadOnlyList<ReportOriginLinkDto> RelatedLinks { get; init; } = Array.Empty<ReportOriginLinkDto>();
}

public sealed class VacanciesRecruitmentReportResponseDto
{
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public string DistinctionGovernanceRule { get; init; } = string.Empty;
    public ReportAppliedFiltersDto AppliedFilters { get; init; } = new();
    public ReportDataCompositionDto DataComposition { get; init; } = new();
    public VacanciesRecruitmentSummaryDto Summary { get; init; } = new();
    public IReadOnlyList<RecruitmentStageDistributionRowDto> CandidatesByStage { get; init; } = Array.Empty<RecruitmentStageDistributionRowDto>();
    public IReadOnlyList<VacancyClientBreakdownRowDto> VacanciesByClient { get; init; } = Array.Empty<VacancyClientBreakdownRowDto>();
    public IReadOnlyList<VacancyRecruitmentReportRowDto> Items { get; init; } = Array.Empty<VacancyRecruitmentReportRowDto>();
    public ReportPaginationDto Pagination { get; init; } = new();
}

// ============================================================================
// FAMILIA C: REPORTE DE ENTREVISTAS Y SELECCIÓN
// ============================================================================

public sealed class InterviewsSelectionSummaryDto
{
    public int TotalInterviewsCount { get; init; }
    public int ScheduledPendingCount { get; init; }
    public int RescheduledPendingCount { get; init; }
    public int TotalWithRescheduleHistoryCount { get; init; }
    public int CompletedCount { get; init; }
    public int CancelledCount { get; init; }
    public int NoShowCount { get; init; }
    public int OverduePendingCount { get; init; }

    public int FavorableEvaluationsCount { get; init; }
    public int FavorableWithObservationsCount { get; init; }
    public int UnfavorableEvaluationsCount { get; init; }
    public int PendingManualEvaluationCount { get; init; }

    public int ScopedApplicationsCount { get; init; }
    public int FinalistStageApplicationsCount { get; init; }
    public int FormallyPresentedFinalistsCount { get; init; }
    public int FormalHiresInScopeCount { get; init; }
    public int ExcludedTemporalAnomaliesCount { get; init; }
}

public sealed class ManualEvaluationBreakdownRowDto
{
    public string OutcomeCode { get; init; } = string.Empty;
    public string OutcomeLabel { get; init; } = string.Empty;
    public int InterviewsCount { get; init; }
    public decimal ShareOfCompletedPercent { get; init; }
}

public sealed class InterviewSelectionReportRowDto
{
    public long InterviewId { get; init; }
    public string InterviewCode { get; init; } = string.Empty;
    public int RoundNumber { get; init; }
    public string InterviewType { get; init; } = string.Empty;
    public string ModalityLabel { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string JobTitle { get; init; } = string.Empty;

    public long JobApplicationId { get; init; }
    public string ApplicationStatusCode { get; init; } = string.Empty;
    public string ApplicationStageLabel { get; init; } = string.Empty;

    // Minimización estricta de PII: código + iniciales (sin correo, teléfono, salario ni nombre completo personal)
    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateDeidentifiedRef { get; init; } = string.Empty;

    public string InterviewerName { get; init; } = string.Empty;
    public string ScheduledAtIsoCr { get; init; } = string.Empty;
    public string ScheduledAtNaturalCr { get; init; } = string.Empty;
    public string? CompletedAtNaturalCr { get; init; }

    public string StatusCode { get; init; } = string.Empty;
    public string StatusLabel { get; init; } = string.Empty;
    public int RescheduleCount { get; init; }
    public bool IsOverduePending { get; init; }
    public bool IsNoShow { get; init; }

    public string? ManualOutcomeCode { get; init; }
    public string ManualOutcomeLabel { get; init; } = string.Empty;
    public bool IsPresentedToClient { get; init; }
    public string? LinkedDecisionCode { get; init; }
    public bool IsFormalHire { get; init; }

    public bool HasTemporalAnomaly { get; init; }
    public string? TemporalAnomalyNote { get; init; }
    public bool IsSyntheticData { get; init; }

    public ReportOriginLinkDto PrimaryOriginLink { get; init; } = new();
    public IReadOnlyList<ReportOriginLinkDto> RelatedLinks { get; init; } = Array.Empty<ReportOriginLinkDto>();
}

public sealed class InterviewsSelectionReportResponseDto
{
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public string EvaluationGovernanceRule { get; init; } = string.Empty;
    public string PiiMinimizationNote { get; init; } = string.Empty;
    public ReportAppliedFiltersDto AppliedFilters { get; init; } = new();
    public ReportDataCompositionDto DataComposition { get; init; } = new();
    public InterviewsSelectionSummaryDto Summary { get; init; } = new();
    public IReadOnlyList<ManualEvaluationBreakdownRowDto> ManualEvaluationBreakdown { get; init; } = Array.Empty<ManualEvaluationBreakdownRowDto>();
    public IReadOnlyList<RecruitmentStageDistributionRowDto> ApplicationsStageDistribution { get; init; } = Array.Empty<RecruitmentStageDistributionRowDto>();
    public IReadOnlyList<InterviewSelectionReportRowDto> Items { get; init; } = Array.Empty<InterviewSelectionReportRowDto>();
    public ReportPaginationDto Pagination { get; init; } = new();
}

// ============================================================================
// FAMILIA D: REPORTE DE DECISIONES DEL CLIENTE Y BPM
// ============================================================================

public sealed class ClientDecisionsBpmSummaryDto
{
    public int PresentedFinalistsCount { get; init; }
    public int PendingDecisionsCount { get; init; }
    public int DefinitiveDecisionsCount { get; init; }
    public int ApprovedCount { get; init; }
    public int RejectedCount { get; init; }
    public int InformationRequestsCount { get; init; }
    public int AdditionalEvaluationRequestsCount { get; init; }
    public int OnHoldTotalCount { get; init; }
    public int AdministrativelyClosedCount { get; init; }
    public int OverdueCasesCount { get; init; }
    public int DueSoonCasesCount { get; init; }

    public int ValidRespondedCasesForAvgCount { get; init; }
    public bool HasCalculableResponseTimeAvg { get; init; }
    public decimal? ObservedAvgResponseMinutes { get; init; }
    public string ObservedAvgResponseDisplay { get; init; } = "Sin datos suficientes";

    public int EvaluatedDeadlineCasesCount { get; init; }
    public int RespondedOnTimeCount { get; init; }
    public int RespondedLateCount { get; init; }
    public bool HasCalculableDeadlineCompliance { get; init; }
    public decimal? DeadlineCompliancePercent { get; init; }
    public string DeadlineComplianceDisplay { get; init; } = "No calculable (sin respuestas cerradas con plazo evaluado)";
}

public sealed class BpmAnomalyRecordDetailDto
{
    public string RecordCode { get; init; } = string.Empty;
    public string SourceEntity { get; init; } = string.Empty;
    public string Classification { get; init; } = string.Empty; // AnomaliaDirecta | SubtramoAfectadoPorEntrevistaAnomala
    public string AnomalyCode { get; init; } = string.Empty;
    public string Explanation { get; init; } = string.Empty;
    public string ImpactOnMetrics { get; init; } = string.Empty;
    public ReportOriginLinkDto OriginLink { get; init; } = new();
}

public sealed class BpmAnomalyVerificationDto
{
    public int DirectAnomalousInterviewsCount { get; init; }
    public int DirectAnomalousDecisionsCount { get; init; }
    public int TotalDistinctAnomalousRecordsCount { get; init; }
    public int DecisionsWithUpstreamInterviewSubmetricExclusionCount { get; init; }
    public string VerifiableRuleDefinition { get; init; } = string.Empty;
    public IReadOnlyList<BpmAnomalyRecordDetailDto> Records { get; init; } = Array.Empty<BpmAnomalyRecordDetailDto>();
}

public sealed class ReportBottleneckItemDto
{
    public string Code { get; init; } = string.Empty;
    public string StageName { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public int AffectedCasesCount { get; init; }
    public string EvidenceDetail { get; init; } = string.Empty;
    public string TargetModule { get; init; } = string.Empty;
}

public sealed class IsolatedAcademicBizagiDto
{
    public string BenchmarkCode { get; init; } = AcademicBpmBenchmarks.ReclutamientoBenchmarkCode;
    public string ProcessName { get; init; } = string.Empty;
    public decimal AsIsTotalMinutes { get; init; }
    public decimal ToBeEstimatedMinutes { get; init; }
    public decimal TheoreticalReductionPercent { get; init; }
    public decimal ClientDecisionWaitAsIsMinutes { get; init; }
    public decimal ClientDecisionWaitToBeMinutes { get; init; }
    public decimal InterviewCoordinationAsIsMinutes { get; init; }
    public decimal InterviewCoordinationToBeMinutes { get; init; }
    public bool IsAcademicSimulationOnly { get; init; } = true;
    public string StrictSeparationDisclaimer { get; init; } = string.Empty;
}

public sealed class ClientDecisionBpmReportRowDto
{
    public long DecisionId { get; init; }
    public string DecisionCode { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string JobTitle { get; init; } = string.Empty;

    // Minimización estricta de PII
    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateDeidentifiedRef { get; init; } = string.Empty;

    public string CoordinatorName { get; init; } = string.Empty;
    public string PresentedAtIsoCr { get; init; } = string.Empty;
    public string PresentedAtNaturalCr { get; init; } = string.Empty;
    public string DecisionDeadlineIsoCr { get; init; } = string.Empty;
    public string DecisionDeadlineNaturalCr { get; init; } = string.Empty;
    public string? DecisionDateNaturalCr { get; init; }

    public string DatabaseStatus { get; init; } = string.Empty;
    public string OutcomeCode { get; init; } = string.Empty;
    public string OutcomeLabel { get; init; } = string.Empty;
    public bool IsDefinitive { get; init; }
    public bool IsPendingClientAction { get; init; }
    public bool IsInformationRequest { get; init; }
    public bool IsOverdue { get; init; }
    public string SlaAlertCode { get; init; } = string.Empty;
    public string SlaAlertLabel { get; init; } = string.Empty;

    public int? ObservedResponseMinutes { get; init; }
    public string ObservedResponseDisplay { get; init; } = string.Empty;
    public int? ObservedInterviewToPresentationMinutes { get; init; }

    public bool IsExcludedFromResponseMetrics { get; init; }
    public bool HasUpstreamAnomalousInterviewExcluded { get; init; }
    public string? AnomalyVerificationNote { get; init; }

    public string NextAction { get; init; } = string.Empty;
    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }

    public ReportOriginLinkDto PrimaryOriginLink { get; init; } = new();
    public IReadOnlyList<ReportOriginLinkDto> RelatedLinks { get; init; } = Array.Empty<ReportOriginLinkDto>();
}

public sealed class ClientDecisionsBpmReportResponseDto
{
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public string BpmGovernanceRule { get; init; } = string.Empty;
    public string PiiMinimizationNote { get; init; } = string.Empty;
    public ReportAppliedFiltersDto AppliedFilters { get; init; } = new();
    public ReportDataCompositionDto DataComposition { get; init; } = new();
    public ClientDecisionsBpmSummaryDto Summary { get; init; } = new();
    public BpmAnomalyVerificationDto AnomalyVerification { get; init; } = new();
    public IReadOnlyList<ReportBottleneckItemDto> ObservedBottlenecks { get; init; } = Array.Empty<ReportBottleneckItemDto>();
    public IsolatedAcademicBizagiDto AcademicBizagiBenchmark { get; init; } = new();
    public IReadOnlyList<ClientDecisionBpmReportRowDto> Items { get; init; } = Array.Empty<ClientDecisionBpmReportRowDto>();
    public ReportPaginationDto Pagination { get; init; } = new();
}

// ============================================================================
// FAMILIA E: REPORTE ECONÓMICO ERP
// ============================================================================

public sealed class EconomicErpOperationalSummaryDto
{
    public int TotalServicesInScopeCount { get; init; }
    public int ActiveOrExecutionServicesCount { get; init; }
    public int ServicesWithMovementsCount { get; init; }
    public int ServicesWithoutMovementsCount { get; init; }
    public int ProfitableServicesCount { get; init; }
    public int LossOrDeviationServicesCount { get; init; }
    public int MixedCurrencyUncomparableServicesCount { get; init; }
}

public sealed class EconomicErpServiceReportRowDto
{
    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;
    public string ServiceDescription { get; init; } = string.Empty;
    public string ServiceStatusCode { get; init; } = string.Empty;
    public string ServiceStatusLabel { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;
    public decimal ContractAgreedAmount { get; init; }
    public decimal ContractedAmountCrc { get; init; }
    public decimal ContractedAmountUsd { get; init; }

    public string ResponsibleName { get; init; } = string.Empty;
    public string StartDateIsoCr { get; init; } = string.Empty;
    public string StartDateNaturalCr { get; init; } = string.Empty;
    public int LinkedVacanciesCount { get; init; }
    public int RevenueEntriesCount { get; init; }
    public int CostEntriesCount { get; init; }

    // Montos estrictamente separados por moneda (CRC vs USD) y naturaleza (Estimado vs Real)
    public decimal RecognizedRevenueCrc { get; init; }
    public decimal BilledRevenueCrc { get; init; }
    public decimal CollectedRevenueCrc { get; init; }
    public decimal PendingCollectionCrc { get; init; }
    public decimal BilledPendingCollectionCrc { get; init; }
    public decimal EstimatedCostsCrc { get; init; }
    public decimal RealCostsCrc { get; init; }
    public decimal RealizedResultCrc { get; init; }
    public decimal? RealizedMarginPercentCrc { get; init; }

    public decimal RecognizedRevenueUsd { get; init; }
    public decimal BilledRevenueUsd { get; init; }
    public decimal CollectedRevenueUsd { get; init; }
    public decimal PendingCollectionUsd { get; init; }
    public decimal BilledPendingCollectionUsd { get; init; }
    public decimal EstimatedCostsUsd { get; init; }
    public decimal RealCostsUsd { get; init; }
    public decimal RealizedResultUsd { get; init; }
    public decimal? RealizedMarginPercentUsd { get; init; }

    public bool IsComparableInContractCurrency { get; init; }
    public decimal? ComparableEstimatedResult { get; init; }
    public decimal? ComparableEstimatedMarginPercent { get; init; }
    public bool HasSufficientDataForEstimatedMargin { get; init; }
    public decimal? ComparableRealizedResult { get; init; }
    public decimal? ComparableRealizedMarginPercent { get; init; }
    public bool HasSufficientDataForRealizedMargin { get; init; }

    public string ProfitabilityStatusCode { get; init; } = string.Empty;
    public string ProfitabilityStatusLabel { get; init; } = string.Empty;
    public string? MarginUnavailableReason { get; init; }
    public bool IsSyntheticData { get; init; }

    public ReportOriginLinkDto PrimaryOriginLink { get; init; } = new();
    public IReadOnlyList<ReportOriginLinkDto> RelatedLinks { get; init; } = Array.Empty<ReportOriginLinkDto>();
}

public sealed class EconomicErpReportResponseDto
{
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public string FinancialGovernanceRule { get; init; } = string.Empty;
    public ReportAppliedFiltersDto AppliedFilters { get; init; } = new();
    public ReportDataCompositionDto DataComposition { get; init; } = new();
    public ErpCurrencyFinancialSummaryDto CrcSummary { get; init; } = new() { Currency = CurrencyCodes.CRC };
    public ErpCurrencyFinancialSummaryDto UsdSummary { get; init; } = new() { Currency = CurrencyCodes.USD };
    public EconomicErpOperationalSummaryDto OperationalSummary { get; init; } = new();
    public IReadOnlyList<ErpClientProfitabilityRowDto> ClientProfitability { get; init; } = Array.Empty<ErpClientProfitabilityRowDto>();
    public IReadOnlyList<EconomicErpServiceReportRowDto> Items { get; init; } = Array.Empty<EconomicErpServiceReportRowDto>();
    public ReportPaginationDto Pagination { get; init; } = new();
}

public sealed class CsvExportFileDto
{
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = "text/csv; charset=utf-8";
    public byte[] ContentBytes { get; init; } = Array.Empty<byte>();
    public int ExportedRowsCount { get; init; }
    public bool IsTruncatedByLimit { get; init; }
}
