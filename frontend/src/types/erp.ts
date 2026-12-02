export type CurrencyCode = 'CRC' | 'USD';

export type RevenueEconomicStatusCode =
  | 'Registrado'
  | 'Facturado'
  | 'ParcialmenteCobrado'
  | 'Cobrado'
  | 'Anulado';

export type CostNatureCode = 'Estimado' | 'Real';

export type ErpEntryTypeCode = 'Registro' | 'AjusteRectificativo';

export interface ErpCodeLabelOption {
  code: string;
  label: string;
  description?: string | null;
}

export interface ErpCatalogDescriptor {
  id: number;
  code: string;
  name: string;
  description?: string | null;
  isOperationalInCurrentPhase: boolean;
  registeredServicesCount: number;
}

export interface ErpTeamMemberOption {
  id: number;
  memberCode: string;
  fullName: string;
  roleTitle: string;
  department: string;
}

export interface ErpLinkedVacancyOption {
  id: number;
  jobCode: string;
  title: string;
  status: string;
}

export interface ErpClientOption {
  id: number;
  clientCode: string;
  name: string;
  industry: string;
  isActive: boolean;
}

export interface ErpContractOption {
  id: number;
  contractNumber: string;
  title: string;
  clientId: number;
  clientName: string;
  feeType: string;
  agreedAmount: number;
  currency: CurrencyCode;
  status: string;
  isAccepted: boolean;
  serviceId?: number | null;
  serviceCode?: string | null;
  serviceStatus?: string | null;
}

export interface ErpEligibleServiceOption {
  serviceId: number;
  serviceCode: string;
  description: string;
  status: string;
  statusDisplayName: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  opportunityId: number;
  opportunityCode: string;
  contractId: number;
  contractNumber: string;
  contractTitle: string;
  feeType: string;
  contractAgreedAmount: number;
  contractCurrency: CurrencyCode;
  contractStartDateCostaRica: string;
  serviceCatalogItemId: number;
  catalogCode: string;
  catalogName: string;
  responsibleTeamMemberId?: number | null;
  responsibleName: string;
  linkedVacancies: ErpLinkedVacancyOption[];
  isSyntheticData: boolean;
}

export interface ErpCatalogsResponse {
  clients: ErpClientOption[];
  contracts: ErpContractOption[];
  eligibleServices: ErpEligibleServiceOption[];
  teamMembers: ErpTeamMemberOption[];
  serviceCatalogItems: ErpCatalogDescriptor[];
  revenueEconomicStatuses: ErpCodeLabelOption[];
  costNatures: ErpCodeLabelOption[];
  costCategories: ErpCodeLabelOption[];
  supportedCurrencies: CurrencyCode[];
}

export interface ErpCurrencyFinancialSummary {
  currency: CurrencyCode;
  acceptedContractsCount: number;
  contractedValue: number;

  revenueEntriesCount: number;
  recognizedRevenue: number;
  billedRevenue: number;
  collectedRevenue: number;
  pendingToCollectRevenue: number;
  billedPendingCollectionRevenue: number;

  estimatedCostEntriesCount: number;
  estimatedCosts: number;

  realCostEntriesCount: number;
  realCosts: number;

  estimatedResult: number;
  estimatedMarginPercent?: number | null;
  hasSufficientDataForEstimatedMargin: boolean;

  realizedResult: number;
  realizedMarginPercent?: number | null;
  hasSufficientDataForRealizedMargin: boolean;
}

export interface ErpServiceEconomicRow {
  serviceId: number;
  serviceCode: string;
  serviceDescription: string;
  serviceStatus: string;
  serviceStatusDisplayName: string;

  clientId: number;
  clientCode: string;
  clientName: string;

  opportunityId: number;
  opportunityCode: string;

  contractId: number;
  contractNumber: string;
  contractTitle: string;
  feeType: string;
  contractAgreedAmount: number;
  contractCurrency: CurrencyCode;
  isContractAccepted: boolean;

  catalogCode: string;
  catalogName: string;

  responsibleTeamMemberId?: number | null;
  responsibleName: string;

  linkedVacanciesCount: number;
  revenueEntriesCount: number;
  costEntriesCount: number;

  recognizedRevenueCrc: number;
  collectedRevenueCrc: number;
  pendingCollectionCrc: number;
  estimatedCostsCrc: number;
  realCostsCrc: number;

  recognizedRevenueUsd: number;
  collectedRevenueUsd: number;
  pendingCollectionUsd: number;
  estimatedCostsUsd: number;
  realCostsUsd: number;

  isComparableInContractCurrency: boolean;
  usesExplicitExchangeRateConversion: boolean;
  exchangeRateNotes?: string | null;
  marginUnavailableReason?: string | null;

  comparableRecognizedRevenue?: number | null;
  comparableCollectedRevenue?: number | null;
  comparablePendingCollection?: number | null;
  comparableEstimatedCosts?: number | null;
  comparableRealCosts?: number | null;

  estimatedResult?: number | null;
  estimatedMarginPercent?: number | null;
  hasSufficientDataForEstimatedMargin: boolean;

  realizedResult?: number | null;
  realizedMarginPercent?: number | null;
  hasSufficientDataForRealizedMargin: boolean;

  hasCostOverrunVsEstimate: boolean;
  profitabilityStatusCode: string;
  profitabilityStatusLabel: string;

  startDateNaturalCr: string;
  isSyntheticData: boolean;
}

export interface ErpClientProfitabilityRow {
  clientId: number;
  clientCode: string;
  clientName: string;
  industry: string;
  acceptedContractsCount: number;
  totalServicesCount: number;
  activeServicesCount: number;

  crc: ErpCurrencyFinancialSummary;
  usd: ErpCurrencyFinancialSummary;
  isSyntheticData: boolean;
}

export interface ErpRevenueEntry {
  id: number;
  revenueCode: string;

  clientId: number;
  clientCode: string;
  clientName: string;

  contractId: number;
  contractNumber: string;
  contractCurrency: CurrencyCode;

  serviceId: number;
  serviceCode: string;
  catalogName: string;

  jobPositionId?: number | null;
  jobCode?: string | null;
  jobTitle?: string | null;

  responsibleTeamMemberId?: number | null;
  recordedByName: string;

  entryType: ErpEntryTypeCode;
  entryTypeLabel: string;
  adjustmentOfRevenueEntryId?: number | null;
  adjustmentOfRevenueCode?: string | null;
  adjustmentReason?: string | null;

  concept: string;
  amount: number;
  currency: CurrencyCode;
  economicStatus: RevenueEconomicStatusCode;
  economicStatusLabel: string;

  effectiveDateUtcIso: string;
  effectiveDateNaturalCr: string;
  documentReference?: string | null;
  billedAtNaturalCr?: string | null;
  collectedAmount: number;
  pendingAmount: number;
  collectedAtNaturalCr?: string | null;
  paymentReference?: string | null;

  exchangeRate?: number | null;
  exchangeRateDateNaturalCr?: string | null;
  exchangeRateSource?: string | null;

  observations?: string | null;
  isSyntheticData: boolean;
  createdAtNaturalCr: string;
}

export interface ErpCostEntry {
  id: number;
  costCode: string;

  clientId: number;
  clientCode: string;
  clientName: string;

  contractId: number;
  contractNumber: string;
  contractCurrency: CurrencyCode;

  serviceId: number;
  serviceCode: string;
  catalogName: string;

  jobPositionId?: number | null;
  jobCode?: string | null;
  jobTitle?: string | null;

  responsibleTeamMemberId?: number | null;
  recordedByName: string;

  costNature: CostNatureCode;
  costNatureLabel: string;
  entryType: ErpEntryTypeCode;
  entryTypeLabel: string;
  adjustmentOfCostEntryId?: number | null;
  adjustmentOfCostCode?: string | null;
  adjustmentReason?: string | null;

  costCategory: string;
  costCategoryLabel: string;
  concept: string;
  hoursWorked?: number | null;
  hourlyRate?: number | null;
  amount: number;
  currency: CurrencyCode;

  effectiveDateUtcIso: string;
  effectiveDateNaturalCr: string;
  documentReference?: string | null;

  exchangeRate?: number | null;
  exchangeRateDateNaturalCr?: string | null;
  exchangeRateSource?: string | null;

  observations?: string | null;
  isSyntheticData: boolean;
  createdAtNaturalCr: string;
}

export interface ErpIndicatorGovernanceProposalItem {
  family: string;
  indicatorName: string;
  currentDashboardState: string;
  realPostgreSqlSource: string;
  currentObservedValue: string;
  targetDestination: string;
  bti29SafetyNote: string;
}

export interface ErpExecutiveIndicators {
  openOpportunitiesCount: number;
  wonOpportunitiesCount: number;
  weightedPipelineCrc: number;
  weightedPipelineUsd: number;
  acceptedContractsCount: number;

  activeServicesCount: number;
  openVacanciesCount: number;
  activeApplicationsCount: number;
  hiredApplicationsCount: number;

  contractedValueCrc: number;
  contractedValueUsd: number;
  recognizedRevenueCrc: number;
  recognizedRevenueUsd: number;
  realCostsCrc: number;
  realCostsUsd: number;
  realizedResultCrc: number;
  realizedResultUsd: number;
  realizedMarginPercentCrc?: number | null;
  realizedMarginPercentUsd?: number | null;

  pendingClientDecisionsCount: number;
  overdueClientDecisionsCount: number;
  observedAvgClientDecisionWaitMinutes?: number | null;
  validClientDecisionBpmSamplesCount: number;
  excludedTemporalAnomaliesCount: number;
  academicBizagiTargetMinutes: number;

  governanceProposals: ErpIndicatorGovernanceProposalItem[];
}

export interface ErpOverviewResponse {
  crcSummary: ErpCurrencyFinancialSummary;
  usdSummary: ErpCurrencyFinancialSummary;

  totalServicesCount: number;
  activeServicesCount: number;
  servicesWithMovementsCount: number;
  servicesWithoutMovementsCount: number;
  profitableServicesCount: number;
  lossOrDeviationServicesCount: number;
  mixedCurrencyUncomparableServicesCount: number;

  services: ErpServiceEconomicRow[];
  clientProfitability: ErpClientProfitabilityRow[];
  executiveIndicators: ErpExecutiveIndicators;
  availableResponsibles: string[];
}

export interface ErpRevenuesListResponse {
  items: ErpRevenueEntry[];
  totalCount: number;
  totalRecognizedCrc: number;
  totalCollectedCrc: number;
  totalPendingCrc: number;
  totalRecognizedUsd: number;
  totalCollectedUsd: number;
  totalPendingUsd: number;
}

export interface ErpCostsListResponse {
  items: ErpCostEntry[];
  totalCount: number;
  totalEstimatedCrc: number;
  totalRealCrc: number;
  totalEstimatedUsd: number;
  totalRealUsd: number;
}

export interface ErpAuditTrailItem {
  id: number;
  module: string;
  entityName: string;
  entityId?: string | null;
  action: string;
  actorType: string;
  performedBy: string;
  timestampNaturalCr: string;
  details: string;
  isSyntheticData: boolean;
}

export interface ErpCostCategoryBreakdown {
  costCategory: string;
  costCategoryLabel: string;
  currency: CurrencyCode;
  estimatedAmount: number;
  realAmount: number;
  entriesCount: number;
}

export interface ErpServiceEconomicDetail {
  summary: ErpServiceEconomicRow;
  contractAcceptedBy?: string | null;
  contractAcceptedAtNaturalCr?: string | null;
  contractTermsSummary?: string | null;
  linkedVacancies: ErpLinkedVacancyOption[];
  costCategoryBreakdown: ErpCostCategoryBreakdown[];
  revenueEntries: ErpRevenueEntry[];
  costEntries: ErpCostEntry[];
  auditTrail: ErpAuditTrailItem[];
}

export interface CreateServiceRevenuePayload {
  serviceId: number;
  jobPositionId?: number | null;
  responsibleTeamMemberId?: number | null;
  recordedByName?: string | null;
  concept: string;
  amount: number;
  currency: CurrencyCode;
  economicStatus: RevenueEconomicStatusCode;
  effectiveDateUtc: string;
  documentReference?: string | null;
  billedAtUtc?: string | null;
  collectedAmount?: number | null;
  collectedAtUtc?: string | null;
  paymentReference?: string | null;
  exchangeRate?: number | null;
  exchangeRateDateUtc?: string | null;
  exchangeRateSource?: string | null;
  observations?: string | null;
  isSyntheticData?: boolean | null;
}

export interface UpdateRevenueCollectionStatusPayload {
  targetEconomicStatus: RevenueEconomicStatusCode;
  documentReference?: string | null;
  billedAtUtc?: string | null;
  collectedAmount?: number | null;
  collectedAtUtc?: string | null;
  paymentReference?: string | null;
  reasonOrNotes?: string | null;
  responsibleTeamMemberId?: number | null;
  recordedByName?: string | null;
}

export interface RectifyServiceRevenuePayload {
  adjustmentAmount: number;
  adjustmentReason: string;
  effectiveDateUtc: string;
  concept?: string | null;
  documentReference?: string | null;
  responsibleTeamMemberId?: number | null;
  recordedByName?: string | null;
}

export interface CreateServiceCostPayload {
  serviceId: number;
  jobPositionId?: number | null;
  responsibleTeamMemberId?: number | null;
  recordedByName?: string | null;
  costNature: CostNatureCode;
  costCategory: string;
  concept: string;
  hoursWorked?: number | null;
  hourlyRate?: number | null;
  amount: number;
  currency: CurrencyCode;
  effectiveDateUtc: string;
  documentReference?: string | null;
  exchangeRate?: number | null;
  exchangeRateDateUtc?: string | null;
  exchangeRateSource?: string | null;
  observations?: string | null;
  isSyntheticData?: boolean | null;
}

export interface RectifyServiceCostPayload {
  adjustmentAmount: number;
  adjustmentReason: string;
  effectiveDateUtc: string;
  concept?: string | null;
  documentReference?: string | null;
  responsibleTeamMemberId?: number | null;
  recordedByName?: string | null;
}
