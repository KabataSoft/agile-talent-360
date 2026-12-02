using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.DTOs.Erp;

namespace AgileTalent360.WebApi.DTOs.Dashboard;

public sealed class HomeDashboardResponseDto
{
    public string GeneratedAtUtcIso { get; init; } = string.Empty;
    public string GeneratedAtCostaRicaIso { get; init; } = string.Empty;
    public string GeneratedAtNaturalCr { get; init; } = string.Empty;
    public int AppliedDueSoonThresholdHours { get; init; } = AcademicBpmBenchmarks.DefaultDueSoonThresholdHours;

    public HomeDataCompositionDto DataComposition { get; init; } = new();
    public HomeExecutiveSummaryDto ExecutiveSummary { get; init; } = new();
    public HomeCommercialAndServicesDto CommercialAndServices { get; init; } = new();
    public HomeTalentAndBpmDto TalentAndBpm { get; init; } = new();
    public HomeEconomicsSectionDto Economics { get; init; } = new();
    public IReadOnlyList<HomePriorityActionItemDto> PriorityActions { get; init; } = Array.Empty<HomePriorityActionItemDto>();
    public IReadOnlyList<HomeCountingRuleDto> CountingRules { get; init; } = Array.Empty<HomeCountingRuleDto>();
}

public sealed class HomeDataCompositionDto
{
    public bool HasAnyPersistedRecords { get; init; }
    public int TotalCoreRecordsEvaluated { get; init; }
    public int SyntheticDemoRecordsCount { get; init; }
    public int OperationalNonSyntheticRecordsCount { get; init; }
    public bool ContainsSyntheticDemoData { get; init; }
    public bool ContainsOperationalRealData { get; init; }
    public string ClassificationBadgeLabel { get; init; } = string.Empty;
    public string TransparencyNotice { get; init; } = string.Empty;
}

public sealed class HomeExecutiveSummaryDto
{
    public int ActiveOrInExecutionServicesCount { get; init; }
    public int PendingActivationTotalCount { get; init; }

    public int OpenProcessVacanciesCount { get; init; }
    public int OpenProcessPlazasCount { get; init; }

    public int ActiveApplicationsCount { get; init; }
    public int RegisteredCandidatesCount { get; init; }

    public int PriorityAttentionCount { get; init; }
    public int CriticalAttentionCount { get; init; }
    public int OverdueItemsTotalCount { get; init; }

    public decimal ContractedValueCrc { get; init; }
    public decimal ContractedValueUsd { get; init; }
    public decimal RealizedResultCrc { get; init; }
    public decimal RealizedResultUsd { get; init; }
    public decimal? RealizedMarginPercentCrc { get; init; }
    public decimal? RealizedMarginPercentUsd { get; init; }
}

public sealed class HomeCommercialAndServicesDto
{
    // Clientes CRM
    public int ActiveClientsCount { get; init; }
    public int InactiveClientsCount { get; init; }
    public int TotalClientsCount { get; init; }

    // Oportunidades comerciales
    public int OpenOpportunitiesCount { get; init; }
    public int InNegotiationOpportunitiesCount { get; init; }
    public int ProposalSentOpportunitiesCount { get; init; }
    public int EarlyStageOpportunitiesCount { get; init; }
    public int WonOpportunitiesCount { get; init; }
    public int LostOpportunitiesCount { get; init; }
    public int TotalOpportunitiesCount { get; init; }

    public decimal OpenPipelineAmountCrc { get; init; }
    public decimal WeightedPipelineAmountCrc { get; init; }
    public decimal OpenPipelineAmountUsd { get; init; }
    public decimal WeightedPipelineAmountUsd { get; init; }

    // Contratos comerciales
    public int AcceptedContractsCount { get; init; }
    public int PendingOrDraftContractsCount { get; init; }
    public int CancelledContractsCount { get; init; }
    public decimal ContractedValueCrc { get; init; }
    public decimal ContractedValueUsd { get; init; }

    // Servicios contratados
    public int ActiveOrInExecutionServicesCount { get; init; }
    public int ActiveOnlyServicesCount { get; init; }
    public int InExecutionOnlyServicesCount { get; init; }
    public int PendingActivationServiceOrdersCount { get; init; }
    public int AcceptedContractsAwaitingServiceOrderCount { get; init; }
    public int PendingActivationTotalCount { get; init; }
    public int SuspendedServicesCount { get; init; }
    public int CompletedServicesCount { get; init; }
    public int TotalServiceOrdersCount { get; init; }

    public string CommercialGovernanceNote { get; init; } = string.Empty;
    public IReadOnlyList<HomeServiceSnapshotItemDto> ServicesSnapshot { get; init; } = Array.Empty<HomeServiceSnapshotItemDto>();
}

public sealed class HomeServiceSnapshotItemDto
{
    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public decimal ContractAgreedAmount { get; init; }
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;
    public string ResponsibleName { get; init; } = string.Empty;
    public int LinkedVacanciesCount { get; init; }
    public string ProfitabilityStatusCode { get; init; } = string.Empty;
    public string ProfitabilityStatusLabel { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class HomeTalentAndBpmDto
{
    // Vacantes vs. Plazas (estrictamente diferenciadas)
    public int OpenActiveVacanciesCount { get; init; }
    public int InEvaluationVacanciesCount { get; init; }
    public int OpenProcessVacanciesCount { get; init; }
    public int DraftVacanciesCount { get; init; }
    public int ClosedVacanciesCount { get; init; }
    public int CancelledVacanciesCount { get; init; }
    public int TotalVacanciesCount { get; init; }
    public int OpenProcessPlazasCount { get; init; }
    public int TotalRegisteredPlazasCount { get; init; }
    public int HighOrCriticalOpenVacanciesCount { get; init; }
    public int OverdueTargetFillVacanciesCount { get; init; }

    // Candidatos vs. Postulaciones vs. Contrataciones formales
    public int RegisteredCandidatesCount { get; init; }
    public int TotalApplicationsCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int TernaFinalApplicationsCount { get; init; }
    public int OfertaPresentadaApplicationsCount { get; init; }
    public int FinalistStageApplicationsCount { get; init; }
    public int FormalHiresCount { get; init; }
    public int DiscardedApplicationsCount { get; init; }
    public int ClientApprovedPendingHireTransitionCount { get; init; }
    public int FavorableInterviewsWithoutFormalHireCount { get; init; }

    // Entrevistas
    public int TotalInterviewsCount { get; init; }
    public int UpcomingInterviewsCount { get; init; }
    public int OverduePendingInterviewsCount { get; init; }
    public int CompletedInterviewsCount { get; init; }
    public int BpmValidCompletedInterviewsCount { get; init; }
    public int NoShowInterviewsCount { get; init; }
    public int CancelledInterviewsCount { get; init; }
    public int ExcludedInterviewAnomaliesCount { get; init; }

    // Presentaciones y decisiones del cliente + tiempos BPM
    public int PresentedFinalistsCount { get; init; }
    public int PendingClientDecisionsCount { get; init; }
    public int OverdueClientDecisionsCount { get; init; }
    public int DueSoonClientDecisionsCount { get; init; }
    public int OnTrackClientDecisionsCount { get; init; }
    public int CasesRequiringFollowUpCount { get; init; }
    public int DefinitiveClientDecisionsCount { get; init; }
    public int ApprovedClientDecisionsCount { get; init; }
    public int RejectedClientDecisionsCount { get; init; }
    public int OnHoldClientDecisionsCount { get; init; }

    public int ValidClientResponseBpmSamplesCount { get; init; }
    public bool HasSufficientDataForClientResponseAvg { get; init; }
    public decimal? ObservedAvgClientResponseMinutes { get; init; }
    public string ObservedAvgClientResponseDisplay { get; init; } = "Sin datos suficientes";

    public int RespondedWithinDeadlineCount { get; init; }
    public int RespondedOutsideDeadlineCount { get; init; }
    public int TotalEvaluatedDeadlineResponsesCount { get; init; }
    public bool HasSufficientDataForDeadlineCompliance { get; init; }
    public decimal? VerifiableClientDeadlineCompliancePercent { get; init; }

    public int TotalExcludedBpmAnomaliesCount { get; init; }
    public IReadOnlyList<string> ExcludedAnomaliesSummaries { get; init; } = Array.Empty<string>();

    public IReadOnlyList<HomeRecruitmentStageCountDto> FunnelStages { get; init; } = Array.Empty<HomeRecruitmentStageCountDto>();
    public IReadOnlyList<HomeVacancySpotlightDto> ActiveVacanciesSpotlight { get; init; } = Array.Empty<HomeVacancySpotlightDto>();
    public IReadOnlyList<HomeScheduledCommitmentDto> UpcomingAndPendingCommitments { get; init; } = Array.Empty<HomeScheduledCommitmentDto>();
    public IReadOnlyList<HomeBpmBottleneckDto> ObservedBottlenecks { get; init; } = Array.Empty<HomeBpmBottleneckDto>();
    public HomeAcademicBizagiNoteDto AcademicBizagiReference { get; init; } = new();
}

public sealed class HomeRecruitmentStageCountDto
{
    public string StageCode { get; init; } = string.Empty;
    public string StageLabel { get; init; } = string.Empty;
    public int SequenceOrder { get; init; }
    public int ApplicationsCount { get; init; }
    public decimal? ShareOfTotalPercent { get; init; }
    public bool IsTerminal { get; init; }
    public string TargetModule { get; init; } = "talento-candidatos";
}

public sealed class HomeVacancySpotlightDto
{
    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public long? ServiceId { get; init; }
    public string? ServiceCode { get; init; }
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public int PlazasCount { get; init; }
    public int TotalApplicationsCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int FinalistsCount { get; init; }
    public string OpenedAtNaturalCr { get; init; } = string.Empty;
    public string? TargetFillDateNaturalCr { get; init; }
    public bool IsOverdueTargetFill { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class HomeScheduledCommitmentDto
{
    public string CommitmentId { get; init; } = string.Empty;
    public string CommitmentType { get; init; } = string.Empty; // Interview | ClientDecision
    public string TypeBadgeLabel { get; init; } = string.Empty;
    public string ReferenceCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string ResponsibleName { get; init; } = string.Empty;
    public DateTime ScheduledOrDeadlineUtc { get; init; }
    public string ScheduledOrDeadlineNaturalCr { get; init; } = string.Empty;
    public string TemporalStateCode { get; init; } = string.Empty; // Vencido | ProximoAVencer | Programado
    public string TemporalStateLabel { get; init; } = string.Empty;
    public string TargetModule { get; init; } = string.Empty;
    public string TargetEntityType { get; init; } = string.Empty;
    public long TargetEntityId { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class HomeBpmBottleneckDto
{
    public string BottleneckCode { get; init; } = string.Empty;
    public string Area { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public int AffectedCount { get; init; }
    public string Severity { get; init; } = "Media"; // Critica | Alta | Media | Informativa
    public string Explanation { get; init; } = string.Empty;
    public string TargetModule { get; init; } = string.Empty;
}

public sealed class HomeAcademicBizagiNoteDto
{
    public string BenchmarkCode { get; init; } = AcademicBpmBenchmarks.ReclutamientoBenchmarkCode;
    public decimal AsIsCycleMinutes { get; init; } = AcademicBpmBenchmarks.AsIsMinutes;
    public decimal ToBeEstimatedCycleMinutes { get; init; } = AcademicBpmBenchmarks.ToBeEstimatedMinutes;
    public decimal TheoreticalReductionPercentage { get; init; } = AcademicBpmBenchmarks.ExpectedReductionPercentage;
    public decimal ClientDecisionWaitAsIsMinutes { get; init; } = AcademicBpmBenchmarks.ClientDecisionWaitAsIsMinutes;
    public decimal ClientDecisionWaitToBeMinutes { get; init; } = AcademicBpmBenchmarks.ClientDecisionWaitToBeMinutes;
    public bool IsAcademicSimulationOnly { get; init; } = true;
    public string StrictSeparationDisclaimer { get; init; } = string.Empty;
}

public sealed class HomeEconomicsSectionDto
{
    public ErpCurrencyFinancialSummaryDto Crc { get; init; } = new() { Currency = CurrencyCodes.CRC };
    public ErpCurrencyFinancialSummaryDto Usd { get; init; } = new() { Currency = CurrencyCodes.USD };

    public int TotalEvaluatedServicesCount { get; init; }
    public int ActiveOrInExecutionServicesCount { get; init; }
    public int ProfitableServicesCount { get; init; }
    public int LossOrDeviationServicesCount { get; init; }
    public int ServicesWithoutMovementsCount { get; init; }
    public int MixedCurrencyUncomparableServicesCount { get; init; }

    public int TotalFinancialMovementsCount { get; init; }
    public int SyntheticFinancialMovementsCount { get; init; }
    public bool AllFinancialMovementsAreSynthetic { get; init; }
    public string FinancialDataClassificationNote { get; init; } = string.Empty;
    public string CurrencyAndAccountingRuleNote { get; init; } = string.Empty;

    public IReadOnlyList<HomeEconomicDeviationItemDto> ServicesWithDeviationsOrLosses { get; init; } = Array.Empty<HomeEconomicDeviationItemDto>();
}

public sealed class HomeEconomicDeviationItemDto
{
    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ContractNumber { get; init; } = string.Empty;
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string ProfitabilityStatusCode { get; init; } = string.Empty;
    public string ProfitabilityStatusLabel { get; init; } = string.Empty;
    public decimal? ComparableRecognizedRevenue { get; init; }
    public decimal? ComparableEstimatedCosts { get; init; }
    public decimal? ComparableRealCosts { get; init; }
    public decimal? RealizedResult { get; init; }
    public bool IsSyntheticData { get; init; }
}

public sealed class HomePriorityActionItemDto
{
    public string ActionId { get; init; } = string.Empty;
    public int PriorityRank { get; init; }
    public string SeverityCode { get; init; } = "Alta"; // Critica | Alta | Media
    public string SeverityLabel { get; init; } = string.Empty;
    public string CategoryCode { get; init; } = string.Empty;
    public string CategoryLabel { get; init; } = string.Empty;

    public string WhatHappened { get; init; } = string.Empty;
    public string EntityCode { get; init; } = string.Empty;
    public string EntityTitle { get; init; } = string.Empty;
    public string? ClientName { get; init; }
    public string WhyAttentionNeeded { get; init; } = string.Empty;
    public string StatusOrDueSummary { get; init; } = string.Empty;
    public string? ReferenceDateNaturalCr { get; init; }

    public HomeActionNavigationDto Navigation { get; init; } = new();
    public bool IsSyntheticData { get; init; }
}

public sealed class HomeActionNavigationDto
{
    public string Module { get; init; } = "inicio";
    public string EntityType { get; init; } = string.Empty; // clientDecision | interview | service | activateServiceForContract | contract | vacancy | erpService | opportunity | client
    public long? EntityId { get; init; }
    public string ActionLabel { get; init; } = "Ir al módulo";
}

public sealed class HomeCountingRuleDto
{
    public string Section { get; init; } = string.Empty;
    public string Indicator { get; init; } = string.Empty;
    public string RuleDefinition { get; init; } = string.Empty;
    public string PostgreSqlSources { get; init; } = string.Empty;
}
