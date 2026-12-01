export type SelectionStageCode =
  | 'Postulado'
  | 'FiltroCurricular'
  | 'EnEntrevistas'
  | 'Referencias'
  | 'TernaFinal'
  | 'OfertaPresentada'
  | 'Contratado'
  | 'Descartado';

export type ProfileAlignmentDecisionCode =
  | 'PendienteRevision'
  | 'CumpleRequisitos'
  | 'CumpleParcialmente'
  | 'NoCumplePerfil';

export interface SelectionStageOption {
  id: number;
  stageCode: SelectionStageCode | string;
  stageName: string;
  sequenceOrder: number;
  progressPercentage: number;
  isActiveFunnelStage: boolean;
  isTerminalClosedStage: boolean;
}

export interface AlignmentDecisionOption {
  code: ProfileAlignmentDecisionCode | string;
  displayName: string;
  guidance: string;
}

export interface OpenVacancyOption {
  id: number;
  jobCode: string;
  title: string;
  status: string;
  statusDisplayName: string;
  priority: string;
  priorityDisplayName: string;
  location: string;
  requirements: string;
  salaryMin?: number | null;
  salaryMax?: number | null;
  currency: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  serviceCode?: string | null;
  responsibleName: string;
}

export interface CandidateRecruiterOption {
  id: number;
  memberCode: string;
  fullName: string;
  roleTitle: string;
}

export interface CandidateFormCatalogs {
  selectionStages: SelectionStageOption[];
  alignmentDecisions: AlignmentDecisionOption[];
  openVacancies: OpenVacancyOption[];
  recruiters: CandidateRecruiterOption[];
  locations: string[];
  currencies: string[];
}

export interface ApplicationStageHistoryItem {
  id: number;
  selectionStageId?: number | null;
  stageName: string;
  previousStatus?: string | null;
  previousStatusDisplayName?: string | null;
  newStatus: string;
  newStatusDisplayName: string;
  changedByActor: string;
  notes?: string | null;
  changedAtCostaRica: string;
  isSyntheticData: boolean;
}

export interface ApplicationItem {
  id: number;
  jobPositionId: number;
  jobCode: string;
  jobTitle: string;
  jobStatus: string;
  jobStatusDisplayName: string;
  jobPriority: string;
  jobPriorityDisplayName: string;
  jobLocation: string;
  jobRequirements: string;
  jobSalaryMin?: number | null;
  jobSalaryMax?: number | null;
  jobCurrency: string;
  jobResponsibleName: string;

  clientId: number;
  clientCode: string;
  clientName: string;
  serviceId?: number | null;
  serviceCode?: string | null;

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

  currentSelectionStageId?: number | null;
  status: string;
  statusDisplayName: string;
  stageCode: string;
  stageName: string;
  stageSequenceOrder: number;
  stageProgressPercentage: number;
  isTerminalStage: boolean;
  allowedNextStageCodes: string[];

  applicationDateUtc: string;
  applicationDateCostaRica: string;

  alignmentDecision: ProfileAlignmentDecisionCode | string;
  alignmentDecisionDisplayName: string;
  reviewedByName?: string | null;
  reviewedAtDate?: string | null;
  experienceNotes?: string | null;
  skillsEvaluation?: string | null;
  observations?: string | null;
  discardReason?: string | null;

  interviewsCount: number;
  interviews?: import('./interviews').InterviewBriefSummary[];
  clientDecision?: import('./clientDecisions').ClientDecisionBriefSummary | null;
  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  updatedAtCostaRica?: string | null;

  stageHistories: ApplicationStageHistoryItem[];
}

export interface CandidateListItem {
  id: number;
  candidateCode: string;
  fullName: string;
  email: string;
  phone?: string | null;
  location: string;
  headline?: string | null;
  skills?: string | null;
  skillsList: string[];
  experienceSummary?: string | null;
  educationSummary?: string | null;
  expectedSalary?: number | null;
  expectedSalaryCurrency: string;
  isAvailable: boolean;
  availabilityDisplayName: string;

  totalApplicationsCount: number;
  activeApplicationsCount: number;
  highestProgressPercentage: number;
  latestStageDisplayName?: string | null;
  appliedJobCodes: string[];

  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
}

export interface CandidatesListResponse {
  items: CandidateListItem[];
  page: number;
  pageSize: number;
  totalFilteredCount: number;
  totalPages: number;
  totalCount: number;
  availableCount: number;
  unavailableCount: number;
  withActiveProcessesCount: number;
  shortlistedCount: number;
  hiredCount: number;
  totalApplicationsCount: number;
  baselineBti29Count: number;
}

export interface CandidateAuditEntry {
  id: number;
  entityName: string;
  entityId?: string | null;
  action: string;
  performedBy: string;
  actorType: string;
  details?: string | null;
  timestampCostaRica: string;
  isSyntheticData: boolean;
}

export interface CandidateDetail {
  candidate: CandidateListItem;
  applications: ApplicationItem[];
  auditTrail: CandidateAuditEntry[];
  auditScopeNote: string;
}

export interface CreateCandidatePayload {
  candidateCode?: string;
  fullName: string;
  email: string;
  phone?: string;
  location?: string;
  headline?: string;
  skills: string;
  experienceSummary?: string;
  educationSummary?: string;
  expectedSalary?: number | null;
  expectedSalaryCurrency: string;
  isAvailable: boolean;
  isSyntheticData: boolean;
}

export interface UpdateCandidatePayload {
  fullName: string;
  email: string;
  phone?: string;
  location?: string;
  headline?: string;
  skills: string;
  experienceSummary?: string;
  educationSummary?: string;
  expectedSalary?: number | null;
  expectedSalaryCurrency: string;
  isAvailable: boolean;
}

export interface CreateApplicationPayload {
  jobPositionId: number;
  candidateId: number;
  responsibleTeamMemberId?: number | null;
  experienceNotes?: string;
  skillsEvaluation?: string;
  alignmentDecision?: string;
  observations?: string;
  isSyntheticData: boolean;
}

export interface TransitionApplicationStagePayload {
  targetStageCode: string;
  responsibleTeamMemberId?: number | null;
  notes?: string;
  discardReason?: string;
}

export interface EvaluateApplicationProfilePayload {
  alignmentDecision: string;
  reviewedByTeamMemberId?: number | null;
  experienceNotes?: string;
  skillsEvaluation?: string;
  observations?: string;
}
