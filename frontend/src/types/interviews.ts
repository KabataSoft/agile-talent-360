export type InterviewStatusCode =
  | 'Programada'
  | 'Reprogramada'
  | 'Completada'
  | 'Cancelada'
  | 'NoAsistio';

export type InterviewModalityCode = 'Virtual' | 'Presencial' | 'Hibrida';

export type InterviewOutcomeCode =
  | 'Favorable'
  | 'FavorableConObservaciones'
  | 'NoFavorable'
  | 'AusenciaCandidato'
  | 'CanceladaOperativamente'
  | 'CanceladaCandidato'
  | 'CanceladaCliente';

export interface InterviewBriefSummary {
  id: number;
  jobApplicationId: number;
  roundNumber: number;
  interviewType: string;
  scheduledAtCostaRica: string;
  completedAtCostaRica?: string | null;
  interviewerName: string;
  modality: InterviewModalityCode | string;
  modalityDisplayName: string;
  modalityOrLocation?: string | null;
  status: string;
  statusDisplayName: string;
  resultOutcome?: string | null;
  resultOutcomeDisplayName?: string | null;
  feedbackSummary?: string | null;
  isPendingExecution: boolean;
  isOverduePending: boolean;
  isNoShow: boolean;
  hasTemporalAnomaly?: boolean;
  temporalAnomalySummary?: string | null;
}

export interface EligibleApplicationOption {
  applicationId: number;
  applicationStatus: string;
  applicationStageName: string;
  stageProgressPercentage: number;

  jobPositionId: number;
  jobCode: string;
  jobTitle: string;
  jobLocation: string;

  clientId: number;
  clientCode: string;
  clientName: string;

  candidateId: number;
  candidateCode: string;
  candidateFullName: string;
  candidateHeadline?: string | null;

  existingInterviewsCount: number;
  suggestedNextRoundNumber: number;
  suggestedInterviewerTeamMemberId?: number | null;
  suggestedInterviewerName?: string | null;
}

export interface InterviewFilterOption {
  id: number;
  code: string;
  name: string;
}

export interface InterviewerOption {
  teamMemberId?: number | null;
  memberCode?: string | null;
  fullName: string;
  roleTitle: string;
  isActiveTeamMember: boolean;
}

export interface InterviewCatalogCodeLabel {
  code: string;
  displayName: string;
}

export interface InterviewFormCatalogs {
  eligibleApplications: EligibleApplicationOption[];
  clients: InterviewFilterOption[];
  vacancies: InterviewFilterOption[];
  candidates: InterviewFilterOption[];
  interviewers: InterviewerOption[];
  interviewTypes: string[];
  modalities: InterviewCatalogCodeLabel[];
  statuses: InterviewCatalogCodeLabel[];
  completionOutcomes: InterviewCatalogCodeLabel[];
  cancellationTypes: InterviewCatalogCodeLabel[];
}

export interface InterviewBpmObservedTimestamps {
  curriculumFilterReachedAtCostaRica?: string | null;
  interviewRegisteredAtCostaRica: string;
  scheduledAtCostaRica: string;
  completedAtCostaRica?: string | null;
  lastUpdatedAtCostaRica?: string | null;
  observedMinutesFilterToRegistration?: number | null;
  observedMinutesRegistrationToExecution?: number | null;
  observedMinutesFilterToExecution?: number | null;
  observedMinutesRegistrationToScheduledSlot?: number | null;
  observedMinutesScheduledToExecution?: number | null;
  rescheduleCount: number;
  hasAttendanceIncidence: boolean;
  hasTemporalSequenceAnomaly: boolean;
  isExcludedFromBpmSequenceMetrics: boolean;
  temporalAnomalyCode?: string | null;
  temporalAnomalyDetail?: string | null;
}

export interface InterviewListItem {
  id: number;
  jobApplicationId: number;
  roundNumber: number;
  interviewType: string;

  modality: InterviewModalityCode | string;
  modalityDisplayName: string;
  locationOrLinkDetail?: string | null;
  modalityOrLocation?: string | null;

  interviewerTeamMemberId?: number | null;
  interviewerName: string;

  scheduledAtUtc: string;
  scheduledAtCostaRica: string;
  scheduledDateCostaRica: string;
  scheduledInputLocalCr: string;
  earliestAllowedCompletionCostaRica: string;

  completedAtUtc?: string | null;
  completedAtCostaRica?: string | null;

  status: string;
  statusDisplayName: string;
  isPendingExecution: boolean;
  isUpcoming: boolean;
  isOverduePending: boolean;
  isNoShow: boolean;
  isEditable: boolean;
  hasTemporalAnomaly: boolean;
  isExcludedFromBpmMetrics: boolean;
  temporalAnomalyDetail?: string | null;

  resultOutcome?: string | null;
  resultOutcomeDisplayName?: string | null;
  feedbackNotes?: string | null;
  manualEvaluation?: string | null;
  reviewedCompetencies?: string | null;
  suggestedNextStep?: string | null;
  rescheduleCount: number;
  lastStatusReason?: string | null;
  recordedByCoordinator?: string | null;

  applicationStatus: string;
  applicationStageName: string;
  applicationProgressPercentage: number;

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

  bpmObserved: InterviewBpmObservedTimestamps;

  isBaselineSeed: boolean;
  isSyntheticData: boolean;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
}

export interface InterviewsListResponse {
  items: InterviewListItem[];
  page: number;
  pageSize: number;
  totalFilteredCount: number;
  totalPages: number;

  totalCount: number;
  upcomingCount: number;
  overduePendingCount: number;
  pendingTotalCount: number;
  rescheduledCount: number;
  completedCount: number;
  bpmValidCompletedCount?: number;
  temporalAnomalyCount?: number;
  cancelledCount: number;
  noShowCount: number;
  favorableCompletedCount: number;

  bpmScopeNote: string;
}

export interface InterviewAuditEntry {
  id: number;
  action: string;
  performedBy: string;
  actorType: string;
  details?: string | null;
  timestampCostaRica: string;
  isSyntheticData: boolean;
}

export interface InterviewDetail {
  interview: InterviewListItem;
  applicationRounds: InterviewBriefSummary[];
  otherVacancyInterviewsForCandidate: InterviewBriefSummary[];
  auditTrail: InterviewAuditEntry[];
}

export interface ScheduleInterviewPayload {
  jobApplicationId: number;
  roundNumber?: number | null;
  interviewType: string;
  scheduledAt: string;
  interviewerTeamMemberId: number;
  modality: string;
  locationOrLinkDetail?: string;
  preparationNotes?: string;
  isSyntheticData: boolean;
}

export interface UpdateInterviewPayload {
  roundNumber: number;
  interviewType: string;
  scheduledAt: string;
  interviewerTeamMemberId: number;
  modality: string;
  locationOrLinkDetail?: string;
  preparationNotes?: string;
}

export interface RescheduleInterviewPayload {
  newScheduledAt: string;
  interviewerTeamMemberId?: number | null;
  modality?: string;
  locationOrLinkDetail?: string;
  reason: string;
}

export interface CancelInterviewPayload {
  cancellationReason: string;
  cancellationType?: string;
}

export interface RecordInterviewResultPayload {
  resultOutcome: string;
  completedAt?: string | null;
  recordedByTeamMemberId?: number | null;
  feedbackNotes: string;
  manualEvaluation?: string;
  reviewedCompetencies?: string;
  suggestedNextStep?: string;
}
