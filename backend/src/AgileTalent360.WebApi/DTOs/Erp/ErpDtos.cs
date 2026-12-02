using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Erp;

public sealed class ErpCatalogsResponseDto
{
    public IReadOnlyList<ErpClientOptionDto> Clients { get; init; } = Array.Empty<ErpClientOptionDto>();
    public IReadOnlyList<ErpContractOptionDto> Contracts { get; init; } = Array.Empty<ErpContractOptionDto>();
    public IReadOnlyList<ErpEligibleServiceOptionDto> EligibleServices { get; init; } = Array.Empty<ErpEligibleServiceOptionDto>();
    public IReadOnlyList<ErpTeamMemberOptionDto> TeamMembers { get; init; } = Array.Empty<ErpTeamMemberOptionDto>();
    public IReadOnlyList<ErpCatalogDescriptorDto> ServiceCatalogItems { get; init; } = Array.Empty<ErpCatalogDescriptorDto>();
    public IReadOnlyList<ErpCodeLabelDto> RevenueEconomicStatuses { get; init; } = Array.Empty<ErpCodeLabelDto>();
    public IReadOnlyList<ErpCodeLabelDto> CostNatures { get; init; } = Array.Empty<ErpCodeLabelDto>();
    public IReadOnlyList<ErpCodeLabelDto> CostCategories { get; init; } = Array.Empty<ErpCodeLabelDto>();
    public IReadOnlyList<string> SupportedCurrencies { get; init; } = new[] { CurrencyCodes.CRC, CurrencyCodes.USD };
}

public sealed class ErpCodeLabelDto
{
    public string Code { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public sealed class ErpCatalogDescriptorDto
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsOperationalInCurrentPhase { get; init; }
    public int RegisteredServicesCount { get; init; }
}

public sealed class ErpClientOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

public sealed class ErpContractOptionDto
{
    public long Id { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public string FeeType { get; init; } = string.Empty;
    public decimal AgreedAmount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string Status { get; init; } = string.Empty;
    public bool IsAccepted { get; init; }
    public long? ServiceId { get; init; }
    public string? ServiceCode { get; init; }
    public string? ServiceStatus { get; init; }
}

public sealed class ErpLinkedVacancyOptionDto
{
    public long Id { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}

public sealed class ErpEligibleServiceOptionDto
{
    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long OpportunityId { get; init; }
    public string OpportunityCode { get; init; } = string.Empty;

    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractTitle { get; init; } = string.Empty;
    public string FeeType { get; init; } = string.Empty;
    public decimal ContractAgreedAmount { get; init; }
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;
    public string ContractStartDateCostaRica { get; init; } = string.Empty;

    public long ServiceCatalogItemId { get; init; }
    public string CatalogCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;

    public long? ResponsibleTeamMemberId { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;

    public IReadOnlyList<ErpLinkedVacancyOptionDto> LinkedVacancies { get; init; } = Array.Empty<ErpLinkedVacancyOptionDto>();
    public bool IsSyntheticData { get; init; }
}

public sealed class ErpTeamMemberOptionDto
{
    public long Id { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
}

public sealed class ErpCurrencyFinancialSummaryDto
{
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public int AcceptedContractsCount { get; init; }
    public decimal ContractedValue { get; init; }

    public int RevenueEntriesCount { get; init; }
    public decimal RecognizedRevenue { get; init; }
    public decimal BilledRevenue { get; init; }
    public decimal CollectedRevenue { get; init; }
    public decimal PendingToCollectRevenue { get; init; }
    public decimal BilledPendingCollectionRevenue { get; init; }

    public int EstimatedCostEntriesCount { get; init; }
    public decimal EstimatedCosts { get; init; }

    public int RealCostEntriesCount { get; init; }
    public decimal RealCosts { get; init; }

    public decimal EstimatedResult { get; init; }
    public decimal? EstimatedMarginPercent { get; init; }
    public bool HasSufficientDataForEstimatedMargin { get; init; }

    public decimal RealizedResult { get; init; }
    public decimal? RealizedMarginPercent { get; init; }
    public bool HasSufficientDataForRealizedMargin { get; init; }
}

public sealed class ErpOverviewResponseDto
{
    public ErpCurrencyFinancialSummaryDto CrcSummary { get; init; } = new() { Currency = CurrencyCodes.CRC };
    public ErpCurrencyFinancialSummaryDto UsdSummary { get; init; } = new() { Currency = CurrencyCodes.USD };

    public int TotalServicesCount { get; init; }
    public int ActiveServicesCount { get; init; }
    public int ServicesWithMovementsCount { get; init; }
    public int ServicesWithoutMovementsCount { get; init; }
    public int ProfitableServicesCount { get; init; }
    public int LossOrDeviationServicesCount { get; init; }
    public int MixedCurrencyUncomparableServicesCount { get; init; }

    public IReadOnlyList<ErpServiceEconomicRowDto> Services { get; init; } = Array.Empty<ErpServiceEconomicRowDto>();
    public IReadOnlyList<ErpClientProfitabilityRowDto> ClientProfitability { get; init; } = Array.Empty<ErpClientProfitabilityRowDto>();
    public ErpExecutiveIndicatorsDto ExecutiveIndicators { get; init; } = new();
    public IReadOnlyList<string> AvailableResponsibles { get; init; } = Array.Empty<string>();
}

public sealed class ErpServiceEconomicRowDto
{
    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceDescription { get; init; } = string.Empty;
    public string ServiceStatus { get; init; } = string.Empty;
    public string ServiceStatusDisplayName { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long OpportunityId { get; init; }
    public string OpportunityCode { get; init; } = string.Empty;

    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractTitle { get; init; } = string.Empty;
    public string FeeType { get; init; } = string.Empty;
    public decimal ContractAgreedAmount { get; init; }
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;
    public bool IsContractAccepted { get; init; }

    public string CatalogCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;

    public long? ResponsibleTeamMemberId { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;

    public int LinkedVacanciesCount { get; init; }
    public int RevenueEntriesCount { get; init; }
    public int CostEntriesCount { get; init; }

    // Subtotales estrictos en moneda original sin mezclar CRC y USD
    public decimal RecognizedRevenueCrc { get; init; }
    public decimal CollectedRevenueCrc { get; init; }
    public decimal PendingCollectionCrc { get; init; }
    public decimal EstimatedCostsCrc { get; init; }
    public decimal RealCostsCrc { get; init; }

    public decimal RecognizedRevenueUsd { get; init; }
    public decimal CollectedRevenueUsd { get; init; }
    public decimal PendingCollectionUsd { get; init; }
    public decimal EstimatedCostsUsd { get; init; }
    public decimal RealCostsUsd { get; init; }

    // Evaluación comparable en la moneda del contrato (solo si misma moneda o tipo de cambio explícito)
    public bool IsComparableInContractCurrency { get; init; }
    public bool UsesExplicitExchangeRateConversion { get; init; }
    public string? ExchangeRateNotes { get; init; }
    public string? MarginUnavailableReason { get; init; }

    public decimal? ComparableRecognizedRevenue { get; init; }
    public decimal? ComparableCollectedRevenue { get; init; }
    public decimal? ComparablePendingCollection { get; init; }
    public decimal? ComparableEstimatedCosts { get; init; }
    public decimal? ComparableRealCosts { get; init; }

    public decimal? EstimatedResult { get; init; }
    public decimal? EstimatedMarginPercent { get; init; }
    public bool HasSufficientDataForEstimatedMargin { get; init; }

    public decimal? RealizedResult { get; init; }
    public decimal? RealizedMarginPercent { get; init; }
    public bool HasSufficientDataForRealizedMargin { get; init; }

    public bool HasCostOverrunVsEstimate { get; init; }
    public string ProfitabilityStatusCode { get; init; } = string.Empty;
    public string ProfitabilityStatusLabel { get; init; } = string.Empty;

    public string StartDateNaturalCr { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class ErpClientProfitabilityRowDto
{
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public int AcceptedContractsCount { get; init; }
    public int TotalServicesCount { get; init; }
    public int ActiveServicesCount { get; init; }

    public ErpCurrencyFinancialSummaryDto Crc { get; init; } = new() { Currency = CurrencyCodes.CRC };
    public ErpCurrencyFinancialSummaryDto Usd { get; init; } = new() { Currency = CurrencyCodes.USD };
    public bool IsSyntheticData { get; init; }
}

public sealed class ErpRevenueEntryDto
{
    public long Id { get; init; }
    public string RevenueCode { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;

    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;

    public long? JobPositionId { get; init; }
    public string? JobCode { get; init; }
    public string? JobTitle { get; init; }

    public long? ResponsibleTeamMemberId { get; init; }
    public string RecordedByName { get; init; } = string.Empty;

    public string EntryType { get; init; } = ErpEntryTypes.Registro;
    public string EntryTypeLabel { get; init; } = string.Empty;
    public long? AdjustmentOfRevenueEntryId { get; init; }
    public string? AdjustmentOfRevenueCode { get; init; }
    public string? AdjustmentReason { get; init; }

    public string Concept { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;

    public string EconomicStatus { get; init; } = RevenueEconomicStatuses.Registrado;
    public string EconomicStatusLabel { get; init; } = string.Empty;

    public string EffectiveDateUtcIso { get; init; } = string.Empty;
    public string EffectiveDateNaturalCr { get; init; } = string.Empty;

    public string? DocumentReference { get; init; }
    public string? BilledAtNaturalCr { get; init; }

    public decimal CollectedAmount { get; init; }
    public decimal PendingAmount { get; init; }
    public string? CollectedAtNaturalCr { get; init; }
    public string? PaymentReference { get; init; }

    public decimal? ExchangeRate { get; init; }
    public string? ExchangeRateDateNaturalCr { get; init; }
    public string? ExchangeRateSource { get; init; }

    public string? Observations { get; init; }
    public bool IsSyntheticData { get; init; }
    public string CreatedAtNaturalCr { get; init; } = string.Empty;
}

public sealed class ErpCostEntryDto
{
    public long Id { get; init; }
    public string CostCode { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string ContractCurrency { get; init; } = CurrencyCodes.CRC;

    public long ServiceId { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;

    public long? JobPositionId { get; init; }
    public string? JobCode { get; init; }
    public string? JobTitle { get; init; }

    public long? ResponsibleTeamMemberId { get; init; }
    public string RecordedByName { get; init; } = string.Empty;

    public string CostNature { get; init; } = CostNatures.Real;
    public string CostNatureLabel { get; init; } = string.Empty;

    public string EntryType { get; init; } = ErpEntryTypes.Registro;
    public string EntryTypeLabel { get; init; } = string.Empty;
    public long? AdjustmentOfCostEntryId { get; init; }
    public string? AdjustmentOfCostCode { get; init; }
    public string? AdjustmentReason { get; init; }

    public string CostCategory { get; init; } = string.Empty;
    public string CostCategoryLabel { get; init; } = string.Empty;

    public string Concept { get; init; } = string.Empty;
    public decimal? HoursWorked { get; init; }
    public decimal? HourlyRate { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;

    public string EffectiveDateUtcIso { get; init; } = string.Empty;
    public string EffectiveDateNaturalCr { get; init; } = string.Empty;

    public string? DocumentReference { get; init; }

    public decimal? ExchangeRate { get; init; }
    public string? ExchangeRateDateNaturalCr { get; init; }
    public string? ExchangeRateSource { get; init; }

    public string? Observations { get; init; }
    public bool IsSyntheticData { get; init; }
    public string CreatedAtNaturalCr { get; init; } = string.Empty;
}

public sealed class ErpRevenuesListResponseDto
{
    public IReadOnlyList<ErpRevenueEntryDto> Items { get; init; } = Array.Empty<ErpRevenueEntryDto>();
    public int TotalCount { get; init; }
    public decimal TotalRecognizedCrc { get; init; }
    public decimal TotalCollectedCrc { get; init; }
    public decimal TotalPendingCrc { get; init; }
    public decimal TotalRecognizedUsd { get; init; }
    public decimal TotalCollectedUsd { get; init; }
    public decimal TotalPendingUsd { get; init; }
}

public sealed class ErpCostsListResponseDto
{
    public IReadOnlyList<ErpCostEntryDto> Items { get; init; } = Array.Empty<ErpCostEntryDto>();
    public int TotalCount { get; init; }
    public decimal TotalEstimatedCrc { get; init; }
    public decimal TotalRealCrc { get; init; }
    public decimal TotalEstimatedUsd { get; init; }
    public decimal TotalRealUsd { get; init; }
}

public sealed class ErpAuditTrailItemDto
{
    public long Id { get; init; }
    public string Module { get; init; } = string.Empty;
    public string EntityName { get; init; } = string.Empty;
    public string? EntityId { get; init; }
    public string Action { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string TimestampNaturalCr { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class ErpServiceEconomicDetailDto
{
    public ErpServiceEconomicRowDto Summary { get; init; } = new();
    public string? ContractAcceptedBy { get; init; }
    public string? ContractAcceptedAtNaturalCr { get; init; }
    public string? ContractTermsSummary { get; init; }
    public IReadOnlyList<ErpLinkedVacancyOptionDto> LinkedVacancies { get; init; } = Array.Empty<ErpLinkedVacancyOptionDto>();
    public IReadOnlyList<ErpCostCategoryBreakdownDto> CostCategoryBreakdown { get; init; } = Array.Empty<ErpCostCategoryBreakdownDto>();
    public IReadOnlyList<ErpRevenueEntryDto> RevenueEntries { get; init; } = Array.Empty<ErpRevenueEntryDto>();
    public IReadOnlyList<ErpCostEntryDto> CostEntries { get; init; } = Array.Empty<ErpCostEntryDto>();
    public IReadOnlyList<ErpAuditTrailItemDto> AuditTrail { get; init; } = Array.Empty<ErpAuditTrailItemDto>();
}

public sealed class ErpCostCategoryBreakdownDto
{
    public string CostCategory { get; init; } = string.Empty;
    public string CostCategoryLabel { get; init; } = string.Empty;
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public decimal EstimatedAmount { get; init; }
    public decimal RealAmount { get; init; }
    public int EntriesCount { get; init; }
}

public sealed class ErpExecutiveIndicatorsDto
{
    // 1. Comerciales
    public int OpenOpportunitiesCount { get; init; }
    public int WonOpportunitiesCount { get; init; }
    public decimal WeightedPipelineCrc { get; init; }
    public decimal WeightedPipelineUsd { get; init; }
    public int AcceptedContractsCount { get; init; }

    // 2. Operativos
    public int ActiveServicesCount { get; init; }
    public int OpenVacanciesCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int HiredApplicationsCount { get; init; }

    // 3. Económicos
    public decimal ContractedValueCrc { get; init; }
    public decimal ContractedValueUsd { get; init; }
    public decimal RecognizedRevenueCrc { get; init; }
    public decimal RecognizedRevenueUsd { get; init; }
    public decimal RealCostsCrc { get; init; }
    public decimal RealCostsUsd { get; init; }
    public decimal RealizedResultCrc { get; init; }
    public decimal RealizedResultUsd { get; init; }
    public decimal? RealizedMarginPercentCrc { get; init; }
    public decimal? RealizedMarginPercentUsd { get; init; }

    // 4. BPM (reales observados, separados de Bizagi y excluyendo anomalías históricas como INT-0003)
    public int PendingClientDecisionsCount { get; init; }
    public int OverdueClientDecisionsCount { get; init; }
    public decimal? ObservedAvgClientDecisionWaitMinutes { get; init; }
    public int ValidClientDecisionBpmSamplesCount { get; init; }
    public int ExcludedTemporalAnomaliesCount { get; init; }
    public decimal AcademicBizagiTargetMinutes { get; init; } = AcademicBpmBenchmarks.ToBeEstimatedMinutes;

    // 5. Propuesta formal de sustitución de Inicio y publicación Metabase (Sección 12)
    public IReadOnlyList<ErpIndicatorGovernanceProposalItemDto> GovernanceProposals { get; init; } = Array.Empty<ErpIndicatorGovernanceProposalItemDto>();
}

public sealed class ErpIndicatorGovernanceProposalItemDto
{
    public string Family { get; init; } = string.Empty; // Comercial | Operativo | Económico | BPM
    public string IndicatorName { get; init; } = string.Empty;
    public string CurrentDashboardState { get; init; } = string.Empty;
    public string RealPostgreSqlSource { get; init; } = string.Empty;
    public string CurrentObservedValue { get; init; } = string.Empty;
    public string TargetDestination { get; init; } = string.Empty; // Inicio | Metabase | Ambos
    public string Bti29SafetyNote { get; init; } = string.Empty;
}

// =========================================================================
// REQUEST DTOs (MUTACIONES AUDITADAS PROTEGIDAS)
// =========================================================================

public sealed class CreateServiceRevenueRequestDto
{
    public long ServiceId { get; init; }
    public long? ClientId { get; init; }
    public long? ContractId { get; init; }
    public long? JobPositionId { get; init; }
    public long? ResponsibleTeamMemberId { get; init; }
    public string? RecordedByName { get; init; }

    public string Concept { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string EconomicStatus { get; init; } = RevenueEconomicStatuses.Registrado;
    public DateTime EffectiveDateUtc { get; init; }

    public string? DocumentReference { get; init; }
    public DateTime? BilledAtUtc { get; init; }
    public decimal? CollectedAmount { get; init; }
    public DateTime? CollectedAtUtc { get; init; }
    public string? PaymentReference { get; init; }

    public decimal? ExchangeRate { get; init; }
    public DateTime? ExchangeRateDateUtc { get; init; }
    public string? ExchangeRateSource { get; init; }

    public string? Observations { get; init; }
    public bool IsSyntheticData { get; init; } = false;
}

public sealed class UpdateRevenueCollectionStatusRequestDto
{
    public string TargetEconomicStatus { get; init; } = string.Empty;
    public string? DocumentReference { get; init; }
    public DateTime? BilledAtUtc { get; init; }
    public decimal? CollectedAmount { get; init; }
    public DateTime? CollectedAtUtc { get; init; }
    public string? PaymentReference { get; init; }
    public long? ResponsibleTeamMemberId { get; init; }
    public string? RecordedByName { get; init; }
    public string? ReasonOrNotes { get; init; }
}

public sealed class RectifyServiceRevenueRequestDto
{
    public decimal AdjustmentAmount { get; init; }
    public DateTime EffectiveDateUtc { get; init; }
    public string AdjustmentReason { get; init; } = string.Empty;
    public string? Concept { get; init; }
    public string? DocumentReference { get; init; }
    public long? ResponsibleTeamMemberId { get; init; }
    public string? RecordedByName { get; init; }
    public decimal? ExchangeRate { get; init; }
    public DateTime? ExchangeRateDateUtc { get; init; }
    public string? ExchangeRateSource { get; init; }
}

public sealed class CreateServiceCostRequestDto
{
    public long ServiceId { get; init; }
    public long? ClientId { get; init; }
    public long? ContractId { get; init; }
    public long? JobPositionId { get; init; }
    public long? ResponsibleTeamMemberId { get; init; }
    public string? RecordedByName { get; init; }

    public string CostNature { get; init; } = CostNatures.Real;
    public string CostCategory { get; init; } = CostCategories.GastosOperativosServicio;
    public string Concept { get; init; } = string.Empty;

    public decimal? HoursWorked { get; init; }
    public decimal? HourlyRate { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public DateTime EffectiveDateUtc { get; init; }

    public string? DocumentReference { get; init; }
    public decimal? ExchangeRate { get; init; }
    public DateTime? ExchangeRateDateUtc { get; init; }
    public string? ExchangeRateSource { get; init; }

    public string? Observations { get; init; }
    public bool IsSyntheticData { get; init; } = false;
}

public sealed class RectifyServiceCostRequestDto
{
    public decimal AdjustmentAmount { get; init; }
    public DateTime EffectiveDateUtc { get; init; }
    public string AdjustmentReason { get; init; } = string.Empty;
    public string? Concept { get; init; }
    public string? DocumentReference { get; init; }
    public long? ResponsibleTeamMemberId { get; init; }
    public string? RecordedByName { get; init; }
    public decimal? ExchangeRate { get; init; }
    public DateTime? ExchangeRateDateUtc { get; init; }
    public string? ExchangeRateSource { get; init; }
}
