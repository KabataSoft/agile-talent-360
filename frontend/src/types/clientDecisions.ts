import { InterviewBriefSummary } from './interviews';
import { ApplicationStageHistoryItem } from './candidates';

export type ClientDecisionStatusCode = 'Pendiente' | 'Aceptado' | 'Rechazado' | 'EnEspera';

export type ClientDecisionOutcomeCode =
  | 'Pendiente'
  | 'Aceptado'
  | 'Rechazado'
  | 'SolicitaInformacion'
  | 'SolicitaEvaluacion'
  | 'EnEspera'
  | 'CanceladoRetirado';

export type ClientDecisionSlaAlertCode =
  | 'EnPlazo'
  | 'ProximoAVencer'
  | 'Vencido'
  | 'RespondidoEnPlazo'
  | 'RespondidoFueraDePlazo'
  | 'CerradoSinRespuesta';

export interface ClientDecisionOutcomeOption {
  code: ClientDecisionOutcomeCode | string;
  dbStatusCode: ClientDecisionStatusCode | string;
  displayName: string;
  guidance: string;
  isDefinitive: boolean;
  requiresResponseTimestamp: boolean;
}

export interface ClientCommunicationChannelOption {
  code: string;
  displayName: string;
}

export interface ClientFollowUpActionOption {
  code: string;
  displayName: string;
  guidance: string;
  allowsNewDeadline: boolean;
}

export interface ClientDecisionSlaStateOption {
  code: ClientDecisionSlaAlertCode | string;
  displayName: string;
  description: string;
}

export interface ClientDecisionClientOption {
  id: number;
  clientCode: string;
  name: string;
  industry: string;
  primaryContactName?: string | null;
  primaryContactEmail?: string | null;
  contacts: string[];
}

export interface ClientDecisionVacancyOption {
  id: number;
  jobCode: string;
  title: string;
  status: string;
  statusDisplayName: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  responsibleTeamMemberId?: number | null;
  responsibleName: string;
}

export interface ClientDecisionResponsibleOption {
  teamMemberId: number;
  memberCode: string;
  fullName: string;
  roleTitle: string;
  email: string;
}

export interface FinalistEligibleApplicationOption {
  jobApplicationId: number;
  applicationStatus: string;
  applicationStatusDisplayName: string;
  stageProgressPercentage: number;
  candidateId: number;
  candidateCode: string;
  candidateFullName: string;
  candidateEmail: string;
  candidateHeadline?: string | null;
  jobPositionId: number;
  jobCode: string;
  jobTitle: string;
  jobStatus: string;
  jobStatusDisplayName: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  clientPrimaryContact?: string | null;
  vacancyResponsibleName: string;
  alignmentDecision: string;
  alignmentDecisionDisplayName: string;
  interviewsCount: number;
  completedInterviewsCount: number;
  favorableInterviewsCount: number;
  latestInterviewRecommendation?: string | null;
  latestInterviewValidCompletedAtUtc?: string | null;
  latestInterviewValidCompletedAtCostaRica?: string | null;
  hasInterviewWithTemporalAnomaly: boolean;
  hasExistingClientDecision: boolean;
  existingClientDecisionId?: number | null;
  existingClientDecisionStatus?: string | null;
  isEligibleToPresent: boolean;
  requiresPromotionToTernaFinal: boolean;
  eligibilityReason?: string | null;
  isBaselineBti29: boolean;
  isSyntheticData: boolean;
}

export interface ClientDecisionFormCatalogs {
  outcomes: ClientDecisionOutcomeOption[];
  communicationChannels: ClientCommunicationChannelOption[];
  followUpActions: ClientFollowUpActionOption[];
  slaAlertStates: ClientDecisionSlaStateOption[];
  clients: ClientDecisionClientOption[];
  vacancies: ClientDecisionVacancyOption[];
  responsibles: ClientDecisionResponsibleOption[];
  eligibleApplications: FinalistEligibleApplicationOption[];
  defaultDueSoonThresholdHours: number;
  dueSoonThresholdNote: string;
}

export interface ClientDecisionBriefSummary {
  id: number;
  decisionCode: string;
  jobApplicationId: number;
  databaseStatus: string;
  outcomeCode: string;
  outcomeDisplayName: string;
  isDefinitive: boolean;
  isPendingResponse: boolean;
  isOverdue: boolean;
  slaAlertCode: ClientDecisionSlaAlertCode | string;
  slaAlertDisplayName: string;
  presentedAtUtc: string;
  presentedAtSpanish: string;
  decisionDeadlineUtc: string;
  decisionDeadlineSpanish: string;
  decisionDateUtc?: string | null;
  decisionDateSpanish?: string | null;
  decidedByContact?: string | null;
  coordinatorName: string;
  observedWaitMinutes?: number | null;
  nextActionSummary: string;
}

export interface ClientDecisionListItem {
  id: number;
  decisionCode: string;
  jobApplicationId: number;
  applicationStatus: string;
  applicationStatusDisplayName: string;
  applicationProgressPercentage: number;
  applicationAlignmentDisplayName: string;
  applicationReviewedBy?: string | null;

  candidateId: number;
  candidateCode: string;
  candidateFullName: string;
  candidateEmail: string;
  candidateHeadline?: string | null;

  jobPositionId: number;
  jobCode: string;
  jobTitle: string;
  jobStatus: string;
  jobStatusDisplayName: string;

  clientId: number;
  clientCode: string;
  clientName: string;
  clientIndustry: string;

  serviceId?: number | null;
  serviceCode?: string | null;

  responsibleName: string;
  presentationChannel: string;
  presentationChannelDisplayName: string;
  presentationSummary?: string | null;
  internalNotes?: string | null;

  presentedAtUtc: string;
  presentedAtCostaRica: string;
  decisionDeadlineUtc: string;
  decisionDeadlineCostaRica: string;

  decisionStatus: string;
  decisionStatusDisplayName: string;
  outcomeCode: string;
  outcomeDisplayName: string;
  isDefinitiveDecision: boolean;
  isPendingResponse: boolean;

  decisionDateUtc?: string | null;
  decisionDateCostaRica?: string | null;
  decidedByContact?: string | null;
  responseChannel?: string | null;
  responseChannelDisplayName?: string | null;
  decisionReason?: string | null;
  recordedByName?: string | null;
  nextAction: string;

  slaAlertCode: ClientDecisionSlaAlertCode | string;
  slaAlertDisplayName: string;
  isOverdue: boolean;
  isDueSoon: boolean;
  requiresFollowUp: boolean;

  observedResponseMinutes?: number | null;
  observedElapsedPendingMinutes?: number | null;
  overdueMinutes?: number | null;
  remainingUntilDeadlineMinutes?: number | null;
  interviewToPresentationMinutes?: number | null;
  observedWaitDisplay: string;
  deadlineVarianceDisplay: string;
  interviewToPresentationDisplay: string;

  followUpActionsCount: number;
  lastFollowUpAtUtc?: string | null;
  lastFollowUpAtCostaRica?: string | null;
  averageFollowUpIntervalMinutes?: number | null;

  hasTemporalAnomaly: boolean;
  isExcludedFromBpmMetrics: boolean;
  temporalAnomalyCode?: string | null;
  temporalAnomalySummary?: string | null;
  hasRelatedInterviewAnomaly: boolean;
  relatedInterviewAnomalyNote?: string | null;

  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  updatedAtUtc?: string | null;
  updatedAtCostaRica?: string | null;
}

export interface ClientDecisionBpmSummary {
  totalPresentedFinalists: number;
  pendingDecisionsCount: number;
  respondedDecisionsCount: number;
  approvedDecisionsCount: number;
  rejectedDecisionsCount: number;
  additionalInfoOrEvaluationCount: number;
  cancelledOrWithdrawnCount: number;
  overduePendingCount: number;
  dueSoonPendingCount: number;
  onTimePendingCount: number;
  respondedWithinDeadlineCount: number;
  respondedLateCount: number;
  casesRequiringFollowUpCount: number;

  validObservedResponseSamplesCount: number;
  averageValidResponseMinutes?: number | null;
  averageValidResponseDisplay: string;
  validInterviewToPresentationSamplesCount: number;
  averageInterviewToPresentationMinutes?: number | null;
  averageInterviewToPresentationDisplay: string;
  validFollowUpIntervalsCount: number;
  averageFollowUpIntervalMinutes?: number | null;
  averageFollowUpIntervalDisplay: string;
  excludedTemporalAnomalyCount: number;
  syntheticRecordsCount: number;
  baselineBti29DecisionsCount: number;
  dueSoonThresholdHours: number;
  dueSoonThresholdExplanation: string;

  academicComparison: AcademicVsOperationalComparison;
}

export interface AcademicVsOperationalComparison {
  benchmarkCode: string;
  processName: string;
  sourceReference: string;
  academicAsIsTotalCycleMinutes: number;
  academicToBeTotalCycleMinutes: number;
  academicExpectedReductionPercent: number;
  academicAsIsInterviewCoordinationWaitMinutes: number;
  academicToBeInterviewCoordinationWaitMinutes: number;
  academicAsIsClientDecisionWaitMinutes: number;
  academicToBeClientDecisionWaitMinutes: number;

  observedValidClientDecisionSamples: number;
  observedAverageClientDecisionWaitMinutes?: number | null;
  observedAverageClientDecisionWaitDisplay: string;
  observedPendingClientDecisionsCount: number;
  observedOverdueClientDecisionsCount: number;
  excludedAnomalousRecordsCount: number;
  syntheticDecisionsIncludedInSampleCount: number;
  methodologicalDisclaimer: string;
}

export interface ClientDecisionsListResponse {
  items: ClientDecisionListItem[];
  page: number;
  pageSize: number;
  totalFilteredCount: number;
  totalPages: number;
  bpmSummary: ClientDecisionBpmSummary;
}

export interface ClientFollowUpTimelineEntry {
  auditLogId: number;
  actionTypeCode: string;
  actionTypeDisplayName: string;
  performedBy: string;
  occurredAtUtc: string;
  occurredAtCostaRica: string;
  communicationChannel?: string | null;
  clientContactName?: string | null;
  previousDeadlineUtc?: string | null;
  previousDeadlineCostaRica?: string | null;
  newDeadlineUtc?: string | null;
  newDeadlineCostaRica?: string | null;
  notes: string;
  minutesSincePreviousAction?: number | null;
  intervalSincePreviousDisplay: string;
  isSyntheticData: boolean;
}

export interface ClientDecisionAuditEntry {
  id: number;
  action: string;
  performedBy: string;
  actorType: string;
  result: string;
  details?: string | null;
  timestampUtc: string;
  timestampCostaRica: string;
  isSyntheticData: boolean;
}

export interface ClientDecisionObservedTimingDetail {
  hasSufficientPresentationToResponseData: boolean;
  presentationToResponseMinutes?: number | null;
  presentationToResponseDisplay: string;
  pendingElapsedMinutes?: number | null;
  pendingElapsedDisplay: string;
  overdueMinutes?: number | null;
  overdueDisplay: string;
  interviewToPresentationMinutes?: number | null;
  interviewToPresentationDisplay: string;
  referenceCompletedInterviewCode?: string | null;
  referenceCompletedInterviewAtUtc?: string | null;
  referenceCompletedInterviewAtCostaRica?: string | null;
  excludedAnomalousInterviewsNote?: string | null;
  followUpIntervalsCount: number;
  averageFollowUpIntervalMinutes?: number | null;
  averageFollowUpIntervalDisplay: string;
  isValidForBpmAverages: boolean;
  bpmValidityExplanation: string;
}

export interface ClientDecisionDetail {
  decision: ClientDecisionListItem;
  relatedInterviews: InterviewBriefSummary[];
  applicationStageHistories: ApplicationStageHistoryItem[];
  followUpTimeline: ClientFollowUpTimelineEntry[];
  observedTimings: ClientDecisionObservedTimingDetail;
  auditTrail: ClientDecisionAuditEntry[];
}

export interface PresentFinalistPayload {
  jobApplicationId: number;
  clientId?: number | null;
  jobPositionId?: number | null;
  candidateId?: number | null;
  presentedAt: string;
  decisionDeadline: string;
  responsibleCoordinatorName: string;
  presentationChannel: string;
  presentationSummary: string;
  internalNotes?: string;
  nextAction?: string;
  promoteApplicationToTernaFinalIfEligible?: boolean;
  isSyntheticData?: boolean;
}

export interface RecordClientDecisionResponsePayload {
  outcomeCode: string;
  responseDate: string;
  decidedByContact?: string;
  communicationChannel: string;
  reasonOrObservations: string;
  recordedByName: string;
  nextStep: string;
  confirmFormalCorrection?: boolean;
  correctionJustification?: string;
  transitionApplicationToOfertaPresentada?: boolean;
}

export interface UpdateCommitmentDeadlinePayload {
  newDecisionDeadline: string;
  responsibleName: string;
  reason: string;
  clientContactName?: string;
  nextAction?: string;
}

export interface RecordClientFollowUpActionPayload {
  actionTypeCode: string;
  occurredAt?: string | null;
  performedByName: string;
  communicationChannel?: string;
  clientContactName?: string;
  notes: string;
  newCommitmentDeadline?: string | null;
  nextAction?: string;
}
