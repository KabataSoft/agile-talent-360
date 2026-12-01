export type VacancyStatusCode =
  | 'Borrador'
  | 'Activa'
  | 'EnEvaluacion'
  | 'Cerrada'
  | 'Cancelada';

export type VacancyPriorityCode = 'Baja' | 'Media' | 'Alta' | 'Critica';

export interface VacancyStatusDefinition {
  code: VacancyStatusCode;
  displayName: string;
  sequenceOrder: number;
  requiresNotesOnEnter: boolean;
  isTerminalWithoutReopen: boolean;
}

export interface VacancyPriorityDefinition {
  code: VacancyPriorityCode;
  displayName: string;
  severityOrder: number;
}

export interface VacancyClientOption {
  id: number;
  clientCode: string;
  name: string;
  industry: string;
  isActive: boolean;
}

export interface VacancyServiceOption {
  id: number;
  serviceCode: string;
  description: string;
  status: string;
  statusDisplayName: string;
  eligibleForNewVacancies: boolean;
  clientId: number;
  clientCode: string;
  clientName: string;
  contractId: number;
  contractNumber: string;
  catalogName: string;
  suggestedResponsibleTeamMemberId?: number | null;
  suggestedResponsibleName?: string | null;
}

export interface RecruiterWorkloadItem {
  teamMemberId: number;
  memberCode: string;
  fullName: string;
  email: string;
  roleTitle: string;
  department: string;
  draftCount: number;
  activeCount: number;
  inEvaluationCount: number;
  openLoadCount: number;
  overdueCount: number;
  closedCount: number;
  cancelledCount: number;
  totalAssignedCount: number;
}

export interface VacancyFormCatalogs {
  clients: VacancyClientOption[];
  services: VacancyServiceOption[];
  recruiters: RecruiterWorkloadItem[];
  statuses: VacancyStatusDefinition[];
  priorities: VacancyPriorityDefinition[];
  currencies: string[];
}

export interface VacancyListItem {
  id: number;
  jobCode: string;
  title: string;
  description: string;
  requirements: string;
  operationalNotes?: string | null;
  location: string;
  plazasCount: number;
  salaryMin?: number | null;
  salaryMax?: number | null;
  currency: 'CRC' | 'USD' | string;
  priority: VacancyPriorityCode | string;
  priorityDisplayName: string;
  status: VacancyStatusCode | string;
  statusDisplayName: string;
  allowedNextStatuses: VacancyStatusCode[];
  isEditable: boolean;
  canReopen: boolean;
  clientId: number;
  clientCode: string;
  clientName: string;
  clientIndustry: string;
  clientIsActive: boolean;
  serviceId?: number | null;
  serviceCode?: string | null;
  serviceStatus?: string | null;
  serviceStatusDisplayName?: string | null;
  contractId?: number | null;
  contractNumber?: string | null;
  responsibleTeamMemberId?: number | null;
  responsibleMemberCode?: string | null;
  responsibleName: string;
  responsibleRoleTitle?: string | null;
  openedAtUtc: string;
  openedAtCostaRica: string;
  openedDateCostaRica: string;
  targetFillDateUtc?: string | null;
  targetFillDateCostaRica?: string | null;
  targetDateCostaRica?: string | null;
  closedAtUtc?: string | null;
  closedAtCostaRica?: string | null;
  elapsedDays: number;
  remainingDays?: number | null;
  overdueDays: number;
  isOverdue: boolean;
  isDueSoon: boolean;
  applicationsCount: number;
  activeApplicationsCount: number;
  presentedFinalistsCount?: number;
  pendingClientDecisionsCount?: number;
  overdueClientDecisionsCount?: number;
  approvedClientDecisionsCount?: number;
  progressPercentage: number;
  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
}

export interface VacanciesListResponse {
  items: VacancyListItem[];
  page: number;
  pageSize: number;
  totalFilteredCount: number;
  totalPages: number;
  totalCount: number;
  draftCount: number;
  activeCount: number;
  inEvaluationCount: number;
  closedCount: number;
  cancelledCount: number;
  overdueCount: number;
  dueSoonCount: number;
  totalApplicationsCount: number;
  baselineBti29Count: number;
  recruiterWorkloads: RecruiterWorkloadItem[];
}

export interface VacancyApplicationSummary {
  id: number;
  candidateId: number;
  candidateCode: string;
  candidateFullName: string;
  candidateEmail: string;
  candidatePhone?: string | null;
  candidateLocation: string;
  candidateHeadline?: string | null;
  candidateSkills?: string | null;
  candidateExpectedSalary?: number | null;
  candidateExpectedSalaryCurrency: string;
  candidateIsAvailable: boolean;
  status: string;
  statusDisplayName: string;
  stageCode: string;
  stageName: string;
  stageProgressPercentage: number;
  isTerminalStage: boolean;
  allowedNextStageCodes: string[];
  applicationDateCostaRica: string;
  interviewsCount: number;
  alignmentDecision: string;
  alignmentDecisionDisplayName: string;
  reviewedByName?: string | null;
  reviewedAtDate?: string | null;
  experienceNotes?: string | null;
  skillsEvaluation?: string | null;
  discardReason?: string | null;
  observations?: string | null;
  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  stageHistories: import('./candidates').ApplicationStageHistoryItem[];
  interviews?: import('./interviews').InterviewBriefSummary[];
  clientDecision?: import('./clientDecisions').ClientDecisionBriefSummary | null;
}

export interface VacancyAuditEntry {
  id: number;
  action: string;
  performedBy: string;
  actorType: string;
  result: string;
  details?: string | null;
  timestampCostaRica: string;
  isSyntheticData: boolean;
}

export interface VacancyDetail {
  vacancy: VacancyListItem;
  applications: VacancyApplicationSummary[];
  auditTrail: VacancyAuditEntry[];
  auditScopeNote: string;
}

export interface CreateVacancyPayload {
  jobCode?: string;
  clientId: number;
  serviceId: number;
  responsibleTeamMemberId: number;
  title: string;
  description: string;
  requirements: string;
  operationalNotes?: string;
  location?: string;
  plazasCount: number;
  salaryMin?: number | null;
  salaryMax?: number | null;
  currency: string;
  priority: string;
  initialStatus: string;
  openedAt?: string;
  targetFillDate?: string | null;
  isSyntheticData: boolean;
}

export interface UpdateVacancyPayload {
  serviceId?: number | null;
  responsibleTeamMemberId: number;
  title: string;
  description: string;
  requirements: string;
  operationalNotes?: string;
  location?: string;
  plazasCount: number;
  salaryMin?: number | null;
  salaryMax?: number | null;
  currency: string;
  priority: string;
  openedAt: string;
  targetFillDate?: string | null;
}

export interface TransitionVacancyStatusPayload {
  targetStatus: VacancyStatusCode | string;
  notes?: string;
}

export interface ReopenVacancyPayload {
  reopeningReason: string;
}
