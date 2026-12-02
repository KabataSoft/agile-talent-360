import { DashboardEntityTargetType } from './dashboard';
import { ErpClientProfitabilityRow, ErpCurrencyFinancialSummary } from './erp';
import { ModuleId } from './navigation';

export type ReportFamilyKey =
  | 'comercial'
  | 'vacantes-reclutamiento'
  | 'entrevistas-seleccion'
  | 'decisiones-bpm'
  | 'economico-erp';

export type ReportFilterKey =
  | 'search'
  | 'clientId'
  | 'serviceId'
  | 'contractId'
  | 'jobPositionId'
  | 'responsible'
  | 'status'
  | 'priority'
  | 'currency'
  | 'dateRange';

export interface ReportFilterState {
  search: string;
  clientId: string;
  serviceId: string;
  contractId: string;
  jobPositionId: string;
  responsible: string;
  status: string;
  priority: string;
  currency: string;
  dateFrom: string;
  dateTo: string;
  page: number;
  pageSize: number;
}

export interface ReportPagination {
  page: number;
  pageSize: number;
  totalFilteredCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface ReportOriginLink {
  module: ModuleId;
  entityType: DashboardEntityTargetType;
  entityId: number;
  entityCode: string;
  actionLabel: string;
}

export interface ReportDataComposition {
  totalFilteredRecords: number;
  syntheticDemoRecordsCount: number;
  operationalRealRecordsCount: number;
  containsSyntheticDemoData: boolean;
  containsOperationalRealData: boolean;
  classificationBadgeLabel: string;
  governanceNotice: string;
}

export interface ReportAppliedFilters {
  search?: string | null;
  clientId?: number | null;
  serviceId?: number | null;
  contractId?: number | null;
  jobPositionId?: number | null;
  responsible?: string | null;
  status?: string | null;
  priority?: string | null;
  currency?: string | null;
  dateFromIso?: string | null;
  dateToIso?: string | null;
}

export interface ReportFamilyDescriptor {
  key: ReportFamilyKey;
  code: string;
  title: string;
  shortTitle: string;
  category: string;
  description: string;
  dateFilterLabel: string;
  supportedFilters: ReportFilterKey[];
  sourceTables: string[];
  governanceRules: string[];
}

export interface ReportSelectOption {
  code: string;
  label: string;
}

export interface ReportClientOption {
  id: number;
  clientCode: string;
  name: string;
  isActive: boolean;
  isSyntheticData: boolean;
}

export interface ReportContractOption {
  id: number;
  contractNumber: string;
  title: string;
  clientId: number;
  clientName: string;
  currency: string;
  status: string;
  isAccepted: boolean;
}

export interface ReportServiceOption {
  id: number;
  serviceCode: string;
  catalogName: string;
  clientId: number;
  clientName: string;
  contractId: number;
  status: string;
}

export interface ReportVacancyOption {
  id: number;
  jobCode: string;
  title: string;
  clientId: number;
  clientName: string;
  serviceId?: number | null;
  status: string;
  priority: string;
}

export interface ReportsCatalogResponse {
  generatedAtNaturalCr: string;
  authenticationLimitationNotice: string;
  privacyAndPiiNotice: string;
  metabaseComplementaryNotice: string;
  maxCsvExportRows: number;
  families: ReportFamilyDescriptor[];
  clients: ReportClientOption[];
  contracts?: ReportContractOption[];
  services: ReportServiceOption[];
  vacancies: ReportVacancyOption[];
  responsibles: string[];
  currencies: ReportSelectOption[];
  priorities: ReportSelectOption[];
  statusesByFamily: Record<string, ReportSelectOption[]>;
}

// Familia A: Comercial
export interface CommercialReportSummary {
  totalClientsInScopeCount: number;
  activeClientsCount: number;
  inactiveClientsCount: number;
  clientsWithAcceptedContractsCount: number;
  clientsWithContractedServicesCount: number;
  totalOpportunitiesCount: number;
  openOpportunitiesCount: number;
  wonOpportunitiesCount: number;
  lostOpportunitiesCount: number;
  openPipelineCrc: number;
  openPipelineUsd: number;
  weightedForecastCrc: number;
  weightedForecastUsd: number;
  wonEstimatedCrc: number;
  wonEstimatedUsd: number;
  acceptedContractsCount: number;
  pendingOrDraftContractsCount: number;
  cancelledContractsCount: number;
  contractedValueCrc: number;
  contractedValueUsd: number;
  totalContractedServicesCount: number;
  activeOrExecutionServicesCount: number;
  pendingActivationServicesCount: number;
  finalizedServicesCount: number;
}

export interface CommercialStageBreakdownRow {
  stageCode: string;
  stageLabel: string;
  statusCode: string;
  statusLabel: string;
  opportunitiesCount: number;
  estimatedAmountCrc: number;
  estimatedAmountUsd: number;
}

export interface CommercialClientSummaryRow {
  clientId: number;
  clientCode: string;
  clientName: string;
  industry: string;
  isClientActive: boolean;
  openOpportunitiesCount: number;
  wonOpportunitiesCount: number;
  lostOpportunitiesCount: number;
  acceptedContractsCount: number;
  contractedValueCrc: number;
  contractedValueUsd: number;
  contractedServicesCount: number;
  contractedServicesSummary: string[];
  isSyntheticData: boolean;
  clientLink: ReportOriginLink;
}

export interface CommercialReportRow {
  rowKey: string;
  recordKind: 'CadenaComercial' | 'ClienteSinOportunidad' | string;
  clientId: number;
  clientCode: string;
  clientName: string;
  industry: string;
  isClientActive: boolean;
  opportunityId?: number | null;
  opportunityCode?: string | null;
  opportunityTitle?: string | null;
  opportunityStageCode?: string | null;
  opportunityStageLabel?: string | null;
  opportunityStatusCode?: string | null;
  opportunityStatusLabel?: string | null;
  probabilityPercent?: number | null;
  opportunityCurrency?: string | null;
  opportunityEstimatedAmount?: number | null;
  contractId?: number | null;
  contractNumber?: string | null;
  contractStatusCode?: string | null;
  contractStatusLabel?: string | null;
  isContractAccepted: boolean;
  contractCurrency?: string | null;
  contractAgreedAmount?: number | null;
  contractedAcceptedAmountCrc: number;
  contractedAcceptedAmountUsd: number;
  serviceId?: number | null;
  serviceCode?: string | null;
  serviceCatalogName?: string | null;
  serviceStatusCode?: string | null;
  serviceStatusLabel?: string | null;
  responsibleName: string;
  referenceDateIsoCr: string;
  referenceDateNaturalCr: string;
  isSyntheticData: boolean;
  primaryOriginLink: ReportOriginLink;
  relatedLinks: ReportOriginLink[];
}

export interface CommercialReportResponse {
  generatedAtNaturalCr: string;
  commercialGovernanceRule: string;
  appliedFilters: ReportAppliedFilters;
  dataComposition: ReportDataComposition;
  summary: CommercialReportSummary;
  opportunitiesByStageAndStatus: CommercialStageBreakdownRow[];
  clientSummaries: CommercialClientSummaryRow[];
  items: CommercialReportRow[];
  pagination: ReportPagination;
}

// Familia B: Vacantes y Reclutamiento
export interface VacanciesRecruitmentSummary {
  totalVacanciesCount: number;
  activeVacanciesCount: number;
  inEvaluationVacanciesCount: number;
  openProcessVacanciesCount: number;
  draftVacanciesCount: number;
  closedVacanciesCount: number;
  cancelledVacanciesCount: number;
  closedOrCancelledProcessesCount: number;
  overdueTargetVacanciesCount: number;
  totalConfiguredPlazasCount: number;
  openVacanciesConfiguredPlazasCount: number;
  availableUncoveredPlazasCount: number;
  totalApplicationsCount: number;
  activeApplicationsCount: number;
  closedApplicationsCount: number;
  uniqueCandidatesInApplicationsCount: number;
  formalHiresCount: number;
  discardedApplicationsCount: number;
}

export interface RecruitmentStageDistributionRow {
  orderIndex: number;
  stageCode: string;
  stageLabel: string;
  isTerminalStage: boolean;
  applicationsCount: number;
  uniqueCandidatesCount: number;
  shareOfApplicationsPercent: number;
}

export interface VacancyClientBreakdownRow {
  clientId: number;
  clientCode: string;
  clientName: string;
  totalVacanciesCount: number;
  openVacanciesCount: number;
  closedProcessesCount: number;
  configuredPlazasCount: number;
  availablePlazasCount: number;
  applicationsCount: number;
  uniqueCandidatesCount: number;
  formalHiresCount: number;
  clientLink: ReportOriginLink;
}

export interface VacancyRecruitmentReportRow {
  jobPositionId: number;
  jobCode: string;
  title: string;
  location: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  serviceId?: number | null;
  serviceCode?: string | null;
  contractId?: number | null;
  contractNumber?: string | null;
  isBaselineBti29: boolean;
  statusCode: string;
  statusLabel: string;
  isProcessClosed: boolean;
  priorityCode: string;
  priorityLabel: string;
  responsibleName: string;
  OpenedAtIsoCr?: string;
  openedAtIsoCr: string;
  openedAtNaturalCr: string;
  targetFillDateIsoCr?: string | null;
  targetFillDateNaturalCr?: string | null;
  isTargetDateOverdue: boolean;
  closedAtNaturalCr?: string | null;
  configuredPlazasCount: number;
  availablePlazasCount: number;
  totalApplicationsCount: number;
  activeApplicationsCount: number;
  closedApplicationsCount: number;
  uniqueCandidatesCount: number;
  earlyStagesCount: number;
  interviewAndReferencesCount: number;
  finalistStagesCount: number;
  formalHiresCount: number;
  discardedCount: number;
  stageDistributionCompact: string;
  isSyntheticData: boolean;
  primaryOriginLink: ReportOriginLink;
  relatedLinks: ReportOriginLink[];
}

export interface VacanciesRecruitmentReportResponse {
  generatedAtNaturalCr: string;
  distinctionGovernanceRule: string;
  appliedFilters: ReportAppliedFilters;
  dataComposition: ReportDataComposition;
  summary: VacanciesRecruitmentSummary;
  candidatesByStage: RecruitmentStageDistributionRow[];
  vacanciesByClient: VacancyClientBreakdownRow[];
  items: VacancyRecruitmentReportRow[];
  pagination: ReportPagination;
}

// Familia C: Entrevistas y Selección
export interface InterviewsSelectionSummary {
  totalInterviewsCount: number;
  scheduledPendingCount: number;
  rescheduledPendingCount: number;
  totalWithRescheduleHistoryCount: number;
  completedCount: number;
  cancelledCount: number;
  noShowCount: number;
  overduePendingCount: number;
  favorableEvaluationsCount: number;
  favorableWithObservationsCount: number;
  unfavorableEvaluationsCount: number;
  pendingManualEvaluationCount: number;
  scopedApplicationsCount: number;
  finalistStageApplicationsCount: number;
  formallyPresentedFinalistsCount: number;
  formalHiresInScopeCount: number;
  excludedTemporalAnomaliesCount: number;
}

export interface ManualEvaluationBreakdownRow {
  outcomeCode: string;
  outcomeLabel: string;
  interviewsCount: number;
  shareOfCompletedPercent: number;
}

export interface InterviewSelectionReportRow {
  interviewId: number;
  interviewCode: string;
  roundNumber: number;
  interviewType: string;
  modalityLabel: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  jobPositionId: number;
  jobCode: string;
  jobTitle: string;
  jobApplicationId: number;
  applicationStatusCode: string;
  applicationStageLabel: string;
  candidateId: number;
  candidateCode: string;
  candidateDeidentifiedRef: string;
  interviewerName: string;
  scheduledAtIsoCr: string;
  scheduledAtNaturalCr: string;
  completedAtNaturalCr?: string | null;
  statusCode: string;
  statusLabel: string;
  rescheduleCount: number;
  isOverduePending: boolean;
  isNoShow: boolean;
  manualOutcomeCode?: string | null;
  manualOutcomeLabel: string;
  isPresentedToClient: boolean;
  linkedDecisionCode?: string | null;
  isFormalHire: boolean;
  hasTemporalAnomaly: boolean;
  temporalAnomalyNote?: string | null;
  isSyntheticData: boolean;
  primaryOriginLink: ReportOriginLink;
  relatedLinks: ReportOriginLink[];
}

export interface InterviewsSelectionReportResponse {
  generatedAtNaturalCr: string;
  evaluationGovernanceRule: string;
  piiMinimizationNote: string;
  appliedFilters: ReportAppliedFilters;
  dataComposition: ReportDataComposition;
  summary: InterviewsSelectionSummary;
  manualEvaluationBreakdown: ManualEvaluationBreakdownRow[];
  applicationsStageDistribution: RecruitmentStageDistributionRow[];
  items: InterviewSelectionReportRow[];
  pagination: ReportPagination;
}

// Familia D: Decisiones del Cliente y BPM
export interface ClientDecisionsBpmSummary {
  presentedFinalistsCount: number;
  pendingDecisionsCount: number;
  definitiveDecisionsCount: number;
  approvedCount: number;
  rejectedCount: number;
  informationRequestsCount: number;
  additionalEvaluationRequestsCount: number;
  onHoldTotalCount: number;
  administrativelyClosedCount: number;
  overdueCasesCount: number;
  dueSoonCasesCount: number;
  validRespondedCasesForAvgCount: number;
  hasCalculableResponseTimeAvg: boolean;
  observedAvgResponseMinutes?: number | null;
  observedAvgResponseDisplay: string;
  evaluatedDeadlineCasesCount: number;
  respondedOnTimeCount: number;
  respondedLateCount: number;
  hasCalculableDeadlineCompliance: boolean;
  deadlineCompliancePercent?: number | null;
  deadlineComplianceDisplay: string;
}

export interface BpmAnomalyRecordDetail {
  recordCode: string;
  sourceEntity: string;
  classification: string;
  anomalyCode: string;
  explanation: string;
  impactOnMetrics: string;
  originLink: ReportOriginLink;
}

export interface BpmAnomalyVerification {
  directAnomalousInterviewsCount: number;
  directAnomalousDecisionsCount: number;
  totalDistinctAnomalousRecordsCount: number;
  decisionsWithUpstreamInterviewSubmetricExclusionCount: number;
  verifiableRuleDefinition: string;
  records: BpmAnomalyRecordDetail[];
}

export interface ReportBottleneckItem {
  code: string;
  stageName: string;
  severity: string;
  affectedCasesCount: number;
  evidenceDetail: string;
  targetModule: ModuleId;
}

export interface IsolatedAcademicBizagi {
  benchmarkCode: string;
  processName: string;
  asIsTotalMinutes: number;
  toBeEstimatedMinutes: number;
  theoreticalReductionPercent: number;
  clientDecisionWaitAsIsMinutes: number;
  clientDecisionWaitToBeMinutes: number;
  interviewCoordinationAsIsMinutes: number;
  interviewCoordinationToBeMinutes: number;
  isAcademicSimulationOnly: boolean;
  strictSeparationDisclaimer: string;
}

export interface ClientDecisionBpmReportRow {
  decisionId: number;
  decisionCode: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  jobPositionId: number;
  jobCode: string;
  jobTitle: string;
  candidateId: number;
  candidateCode: string;
  candidateDeidentifiedRef: string;
  coordinatorName: string;
  presentedAtIsoCr: string;
  presentedAtNaturalCr: string;
  decisionDeadlineIsoCr: string;
  decisionDeadlineNaturalCr: string;
  decisionDateNaturalCr?: string | null;
  databaseStatus: string;
  outcomeCode: string;
  outcomeLabel: string;
  isDefinitive: boolean;
  isPendingClientAction: boolean;
  isInformationRequest: boolean;
  isOverdue: boolean;
  slaAlertCode: string;
  slaAlertLabel: string;
  observedResponseMinutes?: number | null;
  observedResponseDisplay: string;
  observedInterviewToPresentationMinutes?: number | null;
  isExcludedFromResponseMetrics: boolean;
  hasUpstreamAnomalousInterviewExcluded: boolean;
  anomalyVerificationNote?: string | null;
  nextAction: string;
  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  primaryOriginLink: ReportOriginLink;
  relatedLinks: ReportOriginLink[];
}

export interface ClientDecisionsBpmReportResponse {
  generatedAtNaturalCr: string;
  bpmGovernanceRule: string;
  piiMinimizationNote: string;
  appliedFilters: ReportAppliedFilters;
  dataComposition: ReportDataComposition;
  summary: ClientDecisionsBpmSummary;
  anomalyVerification: BpmAnomalyVerification;
  observedBottlenecks: ReportBottleneckItem[];
  academicBizagiBenchmark: IsolatedAcademicBizagi;
  items: ClientDecisionBpmReportRow[];
  pagination: ReportPagination;
}

// Familia E: Económico ERP
export interface EconomicErpOperationalSummary {
  totalServicesInScopeCount: number;
  activeOrExecutionServicesCount: number;
  servicesWithMovementsCount: number;
  servicesWithoutMovementsCount: number;
  profitableServicesCount: number;
  lossOrDeviationServicesCount: number;
  mixedCurrencyUncomparableServicesCount: number;
}

export interface EconomicErpServiceReportRow {
  serviceId: number;
  serviceCode: string;
  catalogName: string;
  serviceDescription: string;
  serviceStatusCode: string;
  serviceStatusLabel: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  contractId: number;
  contractNumber: string;
  contractCurrency: string;
  contractAgreedAmount: number;
  contractedAmountCrc: number;
  contractedAmountUsd: number;
  responsibleName: string;
  startDateIsoCr: string;
  startDateNaturalCr: string;
  linkedVacanciesCount: number;
  revenueEntriesCount: number;
  costEntriesCount: number;
  recognizedRevenueCrc: number;
  billedRevenueCrc: number;
  collectedRevenueCrc: number;
  pendingCollectionCrc: number;
  billedPendingCollectionCrc: number;
  estimatedCostsCrc: number;
  realCostsCrc: number;
  realizedResultCrc: number;
  realizedMarginPercentCrc?: number | null;
  recognizedRevenueUsd: number;
  billedRevenueUsd: number;
  collectedRevenueUsd: number;
  pendingCollectionUsd: number;
  billedPendingCollectionUsd: number;
  estimatedCostsUsd: number;
  realCostsUsd: number;
  realizedResultUsd: number;
  realizedMarginPercentUsd?: number | null;
  isComparableInContractCurrency: boolean;
  comparableEstimatedResult?: number | null;
  comparableEstimatedMarginPercent?: number | null;
  hasSufficientDataForEstimatedMargin: boolean;
  comparableRealizedResult?: number | null;
  comparableRealizedMarginPercent?: number | null;
  hasSufficientDataForRealizedMargin: boolean;
  profitabilityStatusCode: string;
  profitabilityStatusLabel: string;
  marginUnavailableReason?: string | null;
  isSyntheticData: boolean;
  primaryOriginLink: ReportOriginLink;
  relatedLinks: ReportOriginLink[];
}

export interface EconomicErpReportResponse {
  generatedAtNaturalCr: string;
  financialGovernanceRule: string;
  appliedFilters: ReportAppliedFilters;
  dataComposition: ReportDataComposition;
  crcSummary: ErpCurrencyFinancialSummary;
  usdSummary: ErpCurrencyFinancialSummary;
  operationalSummary: EconomicErpOperationalSummary;
  clientProfitability: ErpClientProfitabilityRow[];
  items: EconomicErpServiceReportRow[];
  pagination: ReportPagination;
}

export interface CsvDownloadSummary {
  fileName: string;
  exportedRows: number;
  isTruncated: boolean;
}
