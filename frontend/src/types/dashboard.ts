import { CurrencyCode, ErpCurrencyFinancialSummary } from './erp';
import { ModuleId } from './navigation';

export type PrioritySeverityCode = 'Critica' | 'Alta' | 'Media';

export type DashboardEntityTargetType =
  | 'client'
  | 'opportunity'
  | 'contract'
  | 'activateServiceForContract'
  | 'service'
  | 'vacancy'
  | 'candidate'
  | 'interview'
  | 'clientDecision'
  | 'erpService';

export interface HomeDataComposition {
  hasAnyPersistedRecords: boolean;
  totalCoreRecordsEvaluated: number;
  syntheticDemoRecordsCount: number;
  operationalNonSyntheticRecordsCount: number;
  containsSyntheticDemoData: boolean;
  containsOperationalRealData: boolean;
  classificationBadgeLabel: string;
  transparencyNotice: string;
}

export interface HomeExecutiveSummary {
  activeOrInExecutionServicesCount: number;
  pendingActivationTotalCount: number;
  openProcessVacanciesCount: number;
  openProcessPlazasCount: number;
  activeApplicationsCount: number;
  registeredCandidatesCount: number;
  priorityAttentionCount: number;
  criticalAttentionCount: number;
  overdueItemsTotalCount: number;
  contractedValueCrc: number;
  contractedValueUsd: number;
  realizedResultCrc: number;
  realizedResultUsd: number;
  realizedMarginPercentCrc?: number | null;
  realizedMarginPercentUsd?: number | null;
}

export interface HomeServiceSnapshotItem {
  serviceId: number;
  serviceCode: string;
  catalogName: string;
  status: string;
  statusDisplayName: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  contractId: number;
  contractNumber: string;
  contractAgreedAmount: number;
  contractCurrency: CurrencyCode;
  responsibleName: string;
  linkedVacanciesCount: number;
  profitabilityStatusCode: string;
  profitabilityStatusLabel: string;
  isSyntheticData: boolean;
}

export interface HomeCommercialAndServices {
  activeClientsCount: number;
  inactiveClientsCount: number;
  totalClientsCount: number;

  openOpportunitiesCount: number;
  inNegotiationOpportunitiesCount: number;
  proposalSentOpportunitiesCount: number;
  earlyStageOpportunitiesCount: number;
  wonOpportunitiesCount: number;
  lostOpportunitiesCount: number;
  totalOpportunitiesCount: number;

  openPipelineAmountCrc: number;
  weightedPipelineAmountCrc: number;
  openPipelineAmountUsd: number;
  weightedPipelineAmountUsd: number;

  acceptedContractsCount: number;
  pendingOrDraftContractsCount: number;
  cancelledContractsCount: number;
  contractedValueCrc: number;
  contractedValueUsd: number;

  activeOrInExecutionServicesCount: number;
  activeOnlyServicesCount: number;
  inExecutionOnlyServicesCount: number;
  pendingActivationServiceOrdersCount: number;
  acceptedContractsAwaitingServiceOrderCount: number;
  pendingActivationTotalCount: number;
  suspendedServicesCount: number;
  completedServicesCount: number;
  totalServiceOrdersCount: number;

  commercialGovernanceNote: string;
  servicesSnapshot: HomeServiceSnapshotItem[];
}

export interface HomeRecruitmentStageCount {
  stageCode: string;
  stageLabel: string;
  sequenceOrder: number;
  applicationsCount: number;
  shareOfTotalPercent?: number | null;
  isTerminal: boolean;
  targetModule: ModuleId;
}

export interface HomeVacancySpotlight {
  jobPositionId: number;
  jobCode: string;
  title: string;
  clientId: number;
  clientName: string;
  serviceId: number;
  serviceCode?: string | null;
  status: string;
  statusDisplayName: string;
  priority: string;
  plazasCount: number;
  totalApplicationsCount: number;
  activeApplicationsCount: number;
  finalistsCount: number;
  openedAtNaturalCr: string;
  targetFillDateNaturalCr?: string | null;
  isOverdueTargetFill: boolean;
  isSyntheticData: boolean;
}

export interface HomeScheduledCommitment {
  commitmentId: string;
  commitmentType: 'Interview' | 'ClientDecision' | string;
  typeBadgeLabel: string;
  ReferenceCode?: string;
  referenceCode: string;
  title: string;
  subtitle: string;
  responsibleName: string;
  scheduledOrDeadlineUtc: string;
  scheduledOrDeadlineNaturalCr: string;
  temporalStateCode: 'Vencido' | 'ProximoAVencer' | 'Programado' | string;
  temporalStateLabel: string;
  targetModule: ModuleId;
  targetEntityType: DashboardEntityTargetType;
  targetEntityId: number;
  isSyntheticData: boolean;
}

export interface HomeBpmBottleneck {
  bottleneckCode: string;
  area: string;
  title: string;
  affectedCount: number;
  severity: 'Critica' | 'Alta' | 'Media' | 'Informativa' | string;
  explanation: string;
  targetModule: ModuleId;
}

export interface HomeAcademicBizagiNote {
  benchmarkCode: string;
  asIsCycleMinutes: number;
  toBeEstimatedCycleMinutes: number;
  theoreticalReductionPercentage: number;
  clientDecisionWaitAsIsMinutes: number;
  clientDecisionWaitToBeMinutes: number;
  isAcademicSimulationOnly: boolean;
  strictSeparationDisclaimer: string;
}

export interface HomeTalentAndBpm {
  openActiveVacanciesCount: number;
  inEvaluationVacanciesCount: number;
  openProcessVacanciesCount: number;
  draftVacanciesCount: number;
  closedVacanciesCount: number;
  cancelledVacanciesCount: number;
  totalVacanciesCount: number;
  openProcessPlazasCount: number;
  totalRegisteredPlazasCount: number;
  highOrCriticalOpenVacanciesCount: number;
  overdueTargetFillVacanciesCount: number;

  registeredCandidatesCount: number;
  totalApplicationsCount: number;
  activeApplicationsCount: number;
  ternaFinalApplicationsCount: number;
  ofertaPresentadaApplicationsCount: number;
  finalistStageApplicationsCount: number;
  formalHiresCount: number;
  discardedApplicationsCount: number;
  clientApprovedPendingHireTransitionCount: number;
  favorableInterviewsWithoutFormalHireCount: number;

  totalInterviewsCount: number;
  upcomingInterviewsCount: number;
  overduePendingInterviewsCount: number;
  completedInterviewsCount: number;
  bpmValidCompletedInterviewsCount: number;
  noShowInterviewsCount: number;
  cancelledInterviewsCount: number;
  excludedInterviewAnomaliesCount: number;

  presentedFinalistsCount: number;
  pendingClientDecisionsCount: number;
  overdueClientDecisionsCount: number;
  dueSoonClientDecisionsCount: number;
  onTrackClientDecisionsCount: number;
  casesRequiringFollowUpCount: number;
  definitiveClientDecisionsCount: number;
  approvedClientDecisionsCount: number;
  rejectedClientDecisionsCount: number;
  onHoldClientDecisionsCount: number;

  validClientResponseBpmSamplesCount: number;
  hasSufficientDataForClientResponseAvg: boolean;
  observedAvgClientResponseMinutes?: number | null;
  observedAvgClientResponseDisplay: string;

  respondedWithinDeadlineCount: number;
  respondedOutsideDeadlineCount: number;
  totalEvaluatedDeadlineResponsesCount: number;
  hasSufficientDataForDeadlineCompliance: boolean;
  verifiableClientDeadlineCompliancePercent?: number | null;

  totalExcludedBpmAnomaliesCount: number;
  excludedAnomaliesSummaries: string[];

  funnelStages: HomeRecruitmentStageCount[];
  activeVacanciesSpotlight: HomeVacancySpotlight[];
  upcomingAndPendingCommitments: HomeScheduledCommitment[];
  observedBottlenecks: HomeBpmBottleneck[];
  academicBizagiReference: HomeAcademicBizagiNote;
}

export interface HomeEconomicDeviationItem {
  serviceId: number;
  serviceCode: string;
  clientName: string;
  contractNumber: string;
  currency: CurrencyCode;
  profitabilityStatusCode: string;
  profitabilityStatusLabel: string;
  comparableRecognizedRevenue?: number | null;
  comparableEstimatedCosts?: number | null;
  comparableRealCosts?: number | null;
  realizedResult?: number | null;
  isSyntheticData: boolean;
}

export interface HomeEconomicsSection {
  crc: ErpCurrencyFinancialSummary;
  usd: ErpCurrencyFinancialSummary;
  totalEvaluatedServicesCount: number;
  activeOrInExecutionServicesCount: number;
  profitableServicesCount: number;
  lossOrDeviationServicesCount: number;
  servicesWithoutMovementsCount: number;
  mixedCurrencyUncomparableServicesCount: number;
  totalFinancialMovementsCount: number;
  syntheticFinancialMovementsCount: number;
  allFinancialMovementsAreSynthetic: boolean;
  financialDataClassificationNote: string;
  currencyAndAccountingRuleNote: string;
  servicesWithDeviationsOrLosses: HomeEconomicDeviationItem[];
}

export interface HomeActionNavigation {
  module: ModuleId;
  entityType?: DashboardEntityTargetType | null;
  entityId?: number | null;
  actionLabel: string;
}

export interface HomePriorityActionItem {
  actionId: string;
  priorityRank: number;
  severityCode: PrioritySeverityCode | string;
  severityLabel: string;
  categoryCode: string;
  categoryLabel: string;
  whatHappened: string;
  entityCode: string;
  entityTitle: string;
  clientName?: string | null;
  whyAttentionNeeded: string;
  statusOrDueSummary: string;
  referenceDateNaturalCr?: string | null;
  navigation: HomeActionNavigation;
  isSyntheticData: boolean;
}

export interface HomeCountingRule {
  section: string;
  indicator: string;
  ruleDefinition: string;
  postgreSqlSources: string;
}

export interface HomeDashboardResponse {
  generatedAtUtcIso: string;
  generatedAtCostaRicaIso: string;
  generatedAtNaturalCr: string;
  appliedDueSoonThresholdHours: number;
  dataComposition: HomeDataComposition;
  executiveSummary: HomeExecutiveSummary;
  commercialAndServices: HomeCommercialAndServices;
  talentAndBpm: HomeTalentAndBpm;
  economics: HomeEconomicsSection;
  priorityActions: HomePriorityActionItem[];
  countingRules: HomeCountingRule[];
}
