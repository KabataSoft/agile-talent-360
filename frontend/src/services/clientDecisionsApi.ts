import { ApplicationStageHistoryItem } from '../types/candidates';
import { apiFetch as fetch } from './auth';
import {
  ClientDecisionAuditEntry,
  ClientDecisionBpmSummary,
  ClientDecisionDetail,
  ClientDecisionFormCatalogs,
  ClientDecisionListItem,
  ClientDecisionsListResponse,
  ClientFollowUpTimelineEntry,
  PresentFinalistPayload,
  RecordClientDecisionResponsePayload,
  RecordClientFollowUpActionPayload,
  UpdateCommitmentDeadlinePayload,
} from '../types/clientDecisions';
import { InterviewBriefSummary } from '../types/interviews';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export interface ClientDecisionQueryFilters {
  search?: string;
  clientId?: number | null;
  jobPositionId?: number | null;
  candidateId?: number | null;
  jobApplicationId?: number | null;
  responsible?: string;
  status?: string;
  outcomeCode?: string;
  slaView?: 'all' | 'pending' | 'overdue' | 'due_soon' | 'responded' | 'requires_followup';
  presentedFrom?: string;
  presentedTo?: string;
  sortBy?: 'deadline_asc' | 'deadline_desc' | 'presented_desc' | 'presented_asc' | 'wait_desc' | 'client_asc';
  dueSoonThresholdHours?: number;
  page?: number;
  pageSize?: number;
}

export function formatObservedMinutesHuman(minutes?: number | null): string {
  if (minutes == null || Number.isNaN(minutes)) {
    return 'Sin datos suficientes';
  }
  const abs = Math.abs(Math.round(minutes));
  if (abs < 60) {
    return `${abs} min`;
  }
  const days = Math.floor(abs / 1440);
  const remAfterDays = abs % 1440;
  const hours = Math.floor(remAfterDays / 60);
  const mins = remAfterDays % 60;
  if (days > 0) {
    return hours > 0 ? `${days} d ${hours} h (${abs} min)` : `${days} d (${abs} min)`;
  }
  return mins > 0 ? `${hours} h ${mins} min (${abs} min)` : `${hours} h (${abs} min)`;
}

function getDbStatusDisplayName(dbStatus: string): string {
  switch (dbStatus) {
    case 'Pendiente':
      return 'Pendiente';
    case 'Aceptado':
      return 'Aprobado / Seleccionado';
    case 'Rechazado':
      return 'Rechazado';
    case 'EnEspera':
      return 'En espera / Acción intermedia';
    default:
      return dbStatus;
  }
}

interface RawCatalogOption {
  code: string;
  label: string;
  databaseStatus?: string | null;
  description?: string | null;
  isDefinitive: boolean;
}

interface RawClientDecisionCatalogsDto {
  responseOutcomes: RawCatalogOption[];
  databaseStatuses: RawCatalogOption[];
  communicationChannels: RawCatalogOption[];
  followUpActionTypes: RawCatalogOption[];
  slaAlertStates: RawCatalogOption[];
  configurableDueSoonHoursOptions: number[];
  defaultDueSoonThresholdHours: number;
  dueSoonThresholdPolicyNote: string;
  teamMembers: Array<{
    id: number;
    memberCode: string;
    fullName: string;
    roleTitle: string;
    department: string;
  }>;
  clients: Array<{
    id: number;
    clientCode: string;
    name: string;
    industry: string;
    contacts: Array<{
      id: number;
      fullName: string;
      jobTitle?: string | null;
      email?: string | null;
      isPrimary: boolean;
    }>;
  }>;
  vacancies: Array<{
    id: number;
    positionCode: string;
    title: string;
    status: string;
    statusDisplayName: string;
    clientId: number;
    clientCode: string;
    clientName: string;
    responsibleName: string;
  }>;
  presentableApplications: Array<{
    jobApplicationId: number;
    candidateId: number;
    candidateCode: string;
    candidateName: string;
    candidateHeadline?: string | null;
    jobPositionId: number;
    positionCode: string;
    positionTitle: string;
    positionStatus: string;
    clientId: number;
    clientCode: string;
    clientName: string;
    applicationStatus: string;
    stageDisplayName: string;
    stageProgressPercentage: number;
    alignmentDecision: string;
    alignmentDecisionDisplayName: string;
    isDirectlyEligibleForPresentation: boolean;
    canExplicitlyPromoteToFinalistStage: boolean;
    alreadyHasClientDecision: boolean;
    existingClientDecisionId?: number | null;
    existingClientDecisionCode?: string | null;
    completedInterviewsCount: number;
    favorableInterviewsCount: number;
    latestValidInterviewRecommendation?: string | null;
    latestValidInterviewCompletedSpanish?: string | null;
    hasExcludedAnomalousInterview: boolean;
    isBaselineBti29: boolean;
    isSyntheticData: boolean;
  }>;
  candidates: Array<{
    id: number;
    candidateCode: string;
    fullName: string;
    email: string;
    headline?: string | null;
  }>;
}

interface RawDecisionListItemDto {
  id: number;
  decisionCode: string;
  jobApplicationId: number;
  applicationStatus: string;
  applicationStageName: string;
  applicationStageProgressPercentage: number;
  recruiterAlignmentDecision: string;
  recruiterAlignmentDisplayName: string;
  candidateId: number;
  candidateCode: string;
  candidateFullName: string;
  candidateHeadline?: string | null;
  candidateEmail: string;
  jobPositionId: number;
  positionCode: string;
  positionTitle: string;
  positionStatus: string;
  positionStatusDisplayName: string;
  clientId: number;
  clientCode: string;
  clientName: string;
  coordinatorTeamMemberId?: number | null;
  coordinatorName: string;
  presentationChannel: string;
  presentationChannelDisplayName: string;
  presentationSummary?: string | null;
  presentedAtUtc: string;
  presentedAtCostaRica: string;
  presentedAtSpanish: string;
  decisionDeadlineUtc: string;
  decisionDeadlineCostaRica: string;
  decisionDeadlineSpanish: string;
  databaseStatus: string;
  outcomeCode: string;
  outcomeDisplayName: string;
  isDefinitive: boolean;
  isAdministrativelyClosed: boolean;
  isPendingClientAction: boolean;
  decisionDateUtc?: string | null;
  decisionDateCostaRica?: string | null;
  decisionDateSpanish?: string | null;
  decidedByContact?: string | null;
  responseChannel?: string | null;
  responseChannelDisplayName?: string | null;
  responseRecordedByName?: string | null;
  cleanObservations?: string | null;
  nextAction: string;
  slaAlertCode: string;
  slaAlertDisplayName: string;
  isOverdue: boolean;
  isDueSoon: boolean;
  requiresFollowUp: boolean;
  overdueMinutes?: number | null;
  remainingMinutesUntilDeadline?: number | null;
  observedPresentationToResponseMinutes?: number | null;
  observedPendingElapsedMinutes?: number | null;
  observedInterviewToPresentationMinutes?: number | null;
  observedWaitDisplayLabel: string;
  latestValidInterviewCode?: string | null;
  latestValidInterviewOutcomeDisplayName?: string | null;
  hasExcludedAnomalousInterview: boolean;
  hasTemporalAnomaly: boolean;
  isExcludedFromBpmMetrics: boolean;
  temporalAnomalyCode?: string | null;
  temporalAnomalySummary?: string | null;
  followUpActionsCount: number;
  lastFollowUpAtSpanish?: string | null;
  isBaselineBti29: boolean;
  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtSpanish: string;
  updatedAtSpanish?: string | null;
}

interface RawSummaryMetricsDto {
  totalPresentedFinalistsCount: number;
  pendingDecisionsCount: number;
  responsesReceivedCount: number;
  definitiveResponsesCount: number;
  approvedCount: number;
  rejectedCount: number;
  onHoldClientActionCount: number;
  administrativelyClosedCount: number;
  overdueDecisionsCount: number;
  dueSoonDecisionsCount: number;
  onTrackDecisionsCount: number;
  respondedOnTimeCount: number;
  respondedLateCount: number;
  casesRequiringFollowUpCount: number;
  averageValidResponseMinutes?: number | null;
  averageValidInterviewToPresentationMinutes?: number | null;
  temporalAnomaliesExcludedCount: number;
  syntheticCasesCount: number;
  operationalRealCasesCount: number;
  appliedDueSoonThresholdHours: number;
  dueSoonThresholdLabel: string;
  bpmMethodologyNote: string;
}

interface RawBpmComparisonDto {
  academicBizagiDesign: {
    benchmarkCode: string;
    processName: string;
    totalCycleAsIsMinutes: number;
    totalCycleToBeEstimatedMinutes: number;
    expectedCycleReductionPercentage: number;
    interviewCoordinationAsIsMinutes: number;
    interviewCoordinationToBeMinutes: number;
    clientDecisionWaitAsIsMinutes: number;
    clientDecisionWaitToBeMinutes: number;
    methodologyDisclaimer: string;
  };
  observedAgileTalent360: {
    validRespondedCasesCount: number;
    averagePresentationToResponseMinutes?: number | null;
    validActivePendingCasesCount: number;
    averageCurrentPendingElapsedMinutes?: number | null;
    validInterviewToPresentationCasesCount: number;
    averageInterviewToPresentationMinutes?: number | null;
    validFollowUpIntervalsCount: number;
    averageMinutesBetweenFollowUps?: number | null;
    excludedTemporalAnomalyRecordsCount: number;
    excludedLinkedInterviewAnomaliesCount: number;
    syntheticRecordsInSampleCount: number;
    operationalNonSyntheticRecordsCount: number;
    sampleCompositionNote: string;
  };
  separationRuleNote: string;
}

interface RawListResponseDto {
  summary: RawSummaryMetricsDto;
  bpmComparison: RawBpmComparisonDto;
  items: RawDecisionListItemDto[];
  totalFilteredCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

interface RawDetailDto {
  decision: RawDecisionListItemDto;
  caseBpm: {
    minutesApplicationToPresentation?: number | null;
    minutesLastValidInterviewToPresentation?: number | null;
    lastValidInterviewReference?: string | null;
    hasAnomalousInterviewExcluded: boolean;
    excludedInterviewNote?: string | null;
    minutesPresentationToResponse?: number | null;
    minutesCurrentPendingWait?: number | null;
    minutesDeadlineVariance?: number | null;
    followUpEventsCount: number;
    averageMinutesBetweenFollowUpEvents?: number | null;
    isCaseValidForBpmAverages: boolean;
    bpmCaseStatusNote: string;
  };
  relatedInterviews: InterviewBriefSummary[];
  applicationStageHistories?: ApplicationStageHistoryItem[];
  followUpTimeline: Array<{
    auditLogId: number;
    actionTypeCode: string;
    actionTypeDisplayName: string;
    responsibleName: string;
    performedByActor: string;
    channelCode?: string | null;
    channelDisplayName?: string | null;
    clientContactName?: string | null;
    summaryNotes: string;
    occurredAtUtc: string;
    occurredAtCostaRica: string;
    occurredAtSpanish: string;
    previousDeadlineSpanish?: string | null;
    newDeadlineSpanish?: string | null;
    observedMinutesSincePreviousEvent?: number | null;
    isSyntheticData: boolean;
  }>;
  auditTrail: Array<{
    id: number;
    action: string;
    actionDisplayName: string;
    performedBy: string;
    actorType: string;
    details?: string | null;
    timestampUtc: string;
    timestampCostaRica: string;
    timestampSpanish: string;
    isSyntheticData: boolean;
  }>;
}

function mapDecisionListItem(raw: RawDecisionListItemDto): ClientDecisionListItem {
  let deadlineVarianceDisplay = 'Dentro del plazo comprometido';
  if (raw.isOverdue && raw.overdueMinutes != null) {
    deadlineVarianceDisplay = `Vencida hace ${formatObservedMinutesHuman(raw.overdueMinutes)}`;
  } else if (raw.isPendingClientAction && raw.remainingMinutesUntilDeadline != null) {
    deadlineVarianceDisplay = `Restan ${formatObservedMinutesHuman(raw.remainingMinutesUntilDeadline)}`;
  } else if (raw.slaAlertCode === 'RespondidoFueraDePlazo') {
    deadlineVarianceDisplay = 'Respondida fuera del plazo comprometido';
  } else if (raw.slaAlertCode === 'RespondidoEnPlazo') {
    deadlineVarianceDisplay = 'Respondida dentro del plazo comprometido';
  } else if (raw.slaAlertCode === 'CerradoSinRespuesta') {
    deadlineVarianceDisplay = 'Expediente cerrado sin respuesta del cliente';
  }

  return {
    id: raw.id,
    decisionCode: raw.decisionCode,
    jobApplicationId: raw.jobApplicationId,
    applicationStatus: raw.applicationStatus,
    applicationStatusDisplayName: raw.applicationStageName,
    applicationProgressPercentage: raw.applicationStageProgressPercentage,
    applicationAlignmentDisplayName: raw.recruiterAlignmentDisplayName,
    applicationReviewedBy: raw.coordinatorName,

    candidateId: raw.candidateId,
    candidateCode: raw.candidateCode,
    candidateFullName: raw.candidateFullName,
    candidateEmail: raw.candidateEmail,
    candidateHeadline: raw.candidateHeadline,

    jobPositionId: raw.jobPositionId,
    jobCode: raw.positionCode,
    jobTitle: raw.positionTitle,
    jobStatus: raw.positionStatus,
    jobStatusDisplayName: raw.positionStatusDisplayName,

    clientId: raw.clientId,
    clientCode: raw.clientCode,
    clientName: raw.clientName,
    clientIndustry: '',

    responsibleName: raw.coordinatorName,
    presentationChannel: raw.presentationChannel,
    presentationChannelDisplayName: raw.presentationChannelDisplayName,
    presentationSummary: raw.presentationSummary,
    internalNotes: raw.cleanObservations,

    presentedAtUtc: raw.presentedAtUtc,
    presentedAtCostaRica: raw.presentedAtSpanish,
    decisionDeadlineUtc: raw.decisionDeadlineUtc,
    decisionDeadlineCostaRica: raw.decisionDeadlineSpanish,

    decisionStatus: raw.databaseStatus,
    decisionStatusDisplayName: getDbStatusDisplayName(raw.databaseStatus),
    outcomeCode: raw.outcomeCode,
    outcomeDisplayName: raw.outcomeDisplayName,
    isDefinitiveDecision: raw.isDefinitive,
    isPendingResponse: raw.isPendingClientAction,

    decisionDateUtc: raw.decisionDateUtc,
    decisionDateCostaRica: raw.decisionDateSpanish,
    decidedByContact: raw.decidedByContact,
    responseChannel: raw.responseChannel,
    responseChannelDisplayName: raw.responseChannelDisplayName,
    decisionReason: raw.cleanObservations,
    recordedByName: raw.responseRecordedByName,
    nextAction: raw.nextAction,

    slaAlertCode: raw.slaAlertCode,
    slaAlertDisplayName: raw.slaAlertDisplayName,
    isOverdue: raw.isOverdue,
    isDueSoon: raw.isDueSoon,
    requiresFollowUp: raw.requiresFollowUp,

    observedResponseMinutes: raw.observedPresentationToResponseMinutes,
    observedElapsedPendingMinutes: raw.observedPendingElapsedMinutes,
    overdueMinutes: raw.overdueMinutes,
    remainingUntilDeadlineMinutes: raw.remainingMinutesUntilDeadline,
    interviewToPresentationMinutes: raw.observedInterviewToPresentationMinutes,
    observedWaitDisplay:
      raw.observedWaitDisplayLabel ||
      (raw.observedPresentationToResponseMinutes != null
        ? formatObservedMinutesHuman(raw.observedPresentationToResponseMinutes)
        : raw.observedPendingElapsedMinutes != null
        ? `${formatObservedMinutesHuman(raw.observedPendingElapsedMinutes)} en espera`
        : 'Sin datos suficientes'),
    deadlineVarianceDisplay,
    interviewToPresentationDisplay:
      raw.observedInterviewToPresentationMinutes != null
        ? formatObservedMinutesHuman(raw.observedInterviewToPresentationMinutes)
        : 'Sin datos suficientes',

    followUpActionsCount: raw.followUpActionsCount,
    lastFollowUpAtCostaRica: raw.lastFollowUpAtSpanish,

    hasTemporalAnomaly: raw.hasTemporalAnomaly,
    isExcludedFromBpmMetrics: raw.isExcludedFromBpmMetrics,
    temporalAnomalyCode: raw.temporalAnomalyCode,
    temporalAnomalySummary: raw.temporalAnomalySummary,
    hasRelatedInterviewAnomaly: raw.hasExcludedAnomalousInterview,
    relatedInterviewAnomalyNote: raw.hasExcludedAnomalousInterview
      ? 'La postulación contiene una entrevista con anomalía histórica (p. ej. INT-0003) excluida de métricas BPM.'
      : null,

    isBaselineBti29: raw.isBaselineBti29,
    isSyntheticData: raw.isSyntheticData,
    updatedAtCostaRica: raw.updatedAtSpanish,
  };
}

function mapBpmSummary(
  summary: RawSummaryMetricsDto,
  comparison: RawBpmComparisonDto
): ClientDecisionBpmSummary {
  const acad = comparison.academicBizagiDesign;
  const obs = comparison.observedAgileTalent360;

  return {
    totalPresentedFinalists: summary.totalPresentedFinalistsCount,
    pendingDecisionsCount: summary.pendingDecisionsCount,
    respondedDecisionsCount: summary.responsesReceivedCount,
    approvedDecisionsCount: summary.approvedCount,
    rejectedDecisionsCount: summary.rejectedCount,
    additionalInfoOrEvaluationCount: summary.onHoldClientActionCount,
    cancelledOrWithdrawnCount: summary.administrativelyClosedCount,
    overduePendingCount: summary.overdueDecisionsCount,
    dueSoonPendingCount: summary.dueSoonDecisionsCount,
    onTimePendingCount: summary.onTrackDecisionsCount,
    respondedWithinDeadlineCount: summary.respondedOnTimeCount,
    respondedLateCount: summary.respondedLateCount,
    casesRequiringFollowUpCount: summary.casesRequiringFollowUpCount,

    validObservedResponseSamplesCount: obs.validRespondedCasesCount,
    averageValidResponseMinutes: summary.averageValidResponseMinutes,
    averageValidResponseDisplay: formatObservedMinutesHuman(summary.averageValidResponseMinutes),
    validInterviewToPresentationSamplesCount: obs.validInterviewToPresentationCasesCount,
    averageInterviewToPresentationMinutes: summary.averageValidInterviewToPresentationMinutes,
    averageInterviewToPresentationDisplay: formatObservedMinutesHuman(
      summary.averageValidInterviewToPresentationMinutes
    ),
    validFollowUpIntervalsCount: obs.validFollowUpIntervalsCount,
    averageFollowUpIntervalMinutes: obs.averageMinutesBetweenFollowUps,
    averageFollowUpIntervalDisplay: formatObservedMinutesHuman(obs.averageMinutesBetweenFollowUps),
    excludedTemporalAnomalyCount: summary.temporalAnomaliesExcludedCount,
    syntheticRecordsCount: summary.syntheticCasesCount,
    baselineBti29DecisionsCount: summary.syntheticCasesCount > 0 ? 1 : 0,
    dueSoonThresholdHours: summary.appliedDueSoonThresholdHours,
    dueSoonThresholdExplanation: summary.dueSoonThresholdLabel || summary.bpmMethodologyNote,

    academicComparison: {
      benchmarkCode: acad.benchmarkCode,
      processName: acad.processName,
      sourceReference: 'Rediseño académico Bizagi — Aplicaciones Administrativas',
      academicAsIsTotalCycleMinutes: acad.totalCycleAsIsMinutes,
      academicToBeTotalCycleMinutes: acad.totalCycleToBeEstimatedMinutes,
      academicExpectedReductionPercent: acad.expectedCycleReductionPercentage,
      academicAsIsInterviewCoordinationWaitMinutes: acad.interviewCoordinationAsIsMinutes,
      academicToBeInterviewCoordinationWaitMinutes: acad.interviewCoordinationToBeMinutes,
      academicAsIsClientDecisionWaitMinutes: acad.clientDecisionWaitAsIsMinutes,
      academicToBeClientDecisionWaitMinutes: acad.clientDecisionWaitToBeMinutes,

      observedValidClientDecisionSamples: obs.validRespondedCasesCount,
      observedAverageClientDecisionWaitMinutes: obs.averagePresentationToResponseMinutes,
      observedAverageClientDecisionWaitDisplay: formatObservedMinutesHuman(
        obs.averagePresentationToResponseMinutes
      ),
      observedPendingClientDecisionsCount: summary.pendingDecisionsCount,
      observedOverdueClientDecisionsCount: summary.overdueDecisionsCount,
      excludedAnomalousRecordsCount:
        obs.excludedTemporalAnomalyRecordsCount + obs.excludedLinkedInterviewAnomaliesCount,
      syntheticDecisionsIncludedInSampleCount: obs.syntheticRecordsInSampleCount,
      methodologicalDisclaimer:
        comparison.separationRuleNote || acad.methodologyDisclaimer || obs.sampleCompositionNote,
    },
  };
}

function mapDetail(raw: RawDetailDto): ClientDecisionDetail {
  const decision = mapDecisionListItem(raw.decision);
  const cb = raw.caseBpm;

  const followUpTimeline: ClientFollowUpTimelineEntry[] = (raw.followUpTimeline ?? []).map(
    (f) => ({
      auditLogId: f.auditLogId,
      actionTypeCode: f.actionTypeCode,
      actionTypeDisplayName: f.actionTypeDisplayName,
      performedBy: f.responsibleName || f.performedByActor,
      occurredAtUtc: f.occurredAtUtc,
      occurredAtCostaRica: f.occurredAtSpanish,
      communicationChannel: f.channelDisplayName || f.channelCode,
      clientContactName: f.clientContactName,
      previousDeadlineCostaRica: f.previousDeadlineSpanish,
      newDeadlineCostaRica: f.newDeadlineSpanish,
      notes: f.summaryNotes,
      minutesSincePreviousAction: f.observedMinutesSincePreviousEvent,
      intervalSincePreviousDisplay:
        f.observedMinutesSincePreviousEvent != null
          ? formatObservedMinutesHuman(f.observedMinutesSincePreviousEvent)
          : 'Evento inicial / sin referencia previa',
      isSyntheticData: f.isSyntheticData,
    })
  );

  const auditTrail: ClientDecisionAuditEntry[] = (raw.auditTrail ?? []).map((a) => ({
    id: a.id,
    action: a.actionDisplayName ? `${a.actionDisplayName} (${a.action})` : a.action,
    performedBy: a.performedBy,
    actorType: a.actorType,
    result: 'Registrado',
    details: a.details,
    timestampUtc: a.timestampUtc,
    timestampCostaRica: a.timestampSpanish,
    isSyntheticData: a.isSyntheticData,
  }));

  return {
    decision,
    relatedInterviews: raw.relatedInterviews ?? [],
    applicationStageHistories: raw.applicationStageHistories ?? [],
    followUpTimeline,
    observedTimings: {
      hasSufficientPresentationToResponseData: cb.minutesPresentationToResponse != null,
      presentationToResponseMinutes: cb.minutesPresentationToResponse,
      presentationToResponseDisplay: formatObservedMinutesHuman(cb.minutesPresentationToResponse),
      pendingElapsedMinutes: cb.minutesCurrentPendingWait,
      pendingElapsedDisplay:
        cb.minutesCurrentPendingWait != null
          ? formatObservedMinutesHuman(cb.minutesCurrentPendingWait)
          : decision.isPendingResponse
          ? 'Sin datos suficientes'
          : 'No aplica (caso respondido)',
      overdueMinutes: decision.overdueMinutes,
      overdueDisplay:
        decision.overdueMinutes != null && decision.overdueMinutes > 0
          ? `${formatObservedMinutesHuman(decision.overdueMinutes)} de atraso`
          : 'Sin atraso activo',
      interviewToPresentationMinutes: cb.minutesLastValidInterviewToPresentation,
      interviewToPresentationDisplay: formatObservedMinutesHuman(
        cb.minutesLastValidInterviewToPresentation
      ),
      referenceCompletedInterviewCode: cb.lastValidInterviewReference,
      excludedAnomalousInterviewsNote: cb.excludedInterviewNote,
      followUpIntervalsCount: cb.followUpEventsCount,
      averageFollowUpIntervalMinutes: cb.averageMinutesBetweenFollowUpEvents,
      averageFollowUpIntervalDisplay: formatObservedMinutesHuman(
        cb.averageMinutesBetweenFollowUpEvents
      ),
      isValidForBpmAverages: cb.isCaseValidForBpmAverages,
      bpmValidityExplanation: cb.bpmCaseStatusNote,
    },
    auditTrail,
  };
}

export async function fetchClientDecisionCatalogs(): Promise<ClientDecisionFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/client-decisions/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  const raw = await parseResponseOrThrow<RawClientDecisionCatalogsDto>(response);

  const candidatesById = new Map((raw.candidates ?? []).map((c) => [c.id, c]));
  const clientsById = new Map((raw.clients ?? []).map((c) => [c.id, c]));
  const vacanciesById = new Map((raw.vacancies ?? []).map((v) => [v.id, v]));

  return {
    outcomes: (raw.responseOutcomes ?? []).map((o) => ({
      code: o.code,
      dbStatusCode: o.databaseStatus ?? o.code,
      displayName: o.label,
      guidance: o.description ?? '',
      isDefinitive: Boolean(o.isDefinitive),
      requiresResponseTimestamp: true,
    })),
    communicationChannels: (raw.communicationChannels ?? []).map((c) => ({
      code: c.code,
      displayName: c.label,
    })),
    followUpActions: (raw.followUpActionTypes ?? []).map((f) => ({
      code: f.code,
      displayName: f.label,
      guidance: f.description ?? '',
      allowsNewDeadline:
        f.code === 'NuevaFechaCompromiso' ||
        f.code === 'ContactoCliente' ||
        f.code === 'RecordatorioRealizado',
    })),
    slaAlertStates: (raw.slaAlertStates ?? []).map((s) => ({
      code: s.code,
      displayName: s.label,
      description: s.description ?? '',
    })),
    clients: (raw.clients ?? []).map((c) => {
      const primary = c.contacts?.find((ct) => ct.isPrimary) ?? c.contacts?.[0];
      return {
        id: c.id,
        clientCode: c.clientCode,
        name: c.name,
        industry: c.industry,
        primaryContactName: primary?.fullName ?? null,
        primaryContactEmail: primary?.email ?? null,
        contacts: (c.contacts ?? []).map((ct) =>
          ct.jobTitle ? `${ct.fullName} (${ct.jobTitle})` : ct.fullName
        ),
      };
    }),
    vacancies: (raw.vacancies ?? []).map((v) => ({
      id: v.id,
      jobCode: v.positionCode,
      title: v.title,
      status: v.status,
      statusDisplayName: v.statusDisplayName,
      clientId: v.clientId,
      clientCode: v.clientCode,
      clientName: v.clientName,
      responsibleName: v.responsibleName,
    })),
    responsibles: (raw.teamMembers ?? []).map((t) => ({
      teamMemberId: t.id,
      memberCode: t.memberCode,
      fullName: t.fullName,
      roleTitle: t.roleTitle,
      email: t.department,
    })),
    eligibleApplications: (raw.presentableApplications ?? []).map((a) => {
      const cand = candidatesById.get(a.candidateId);
      const client = clientsById.get(a.clientId);
      const vac = vacanciesById.get(a.jobPositionId);
      const primaryContact =
        client?.contacts?.find((ct) => ct.isPrimary)?.fullName ??
        client?.contacts?.[0]?.fullName ??
        null;
      const isEligible =
        !a.alreadyHasClientDecision &&
        (a.isDirectlyEligibleForPresentation || a.canExplicitlyPromoteToFinalistStage);

      let eligibilityReason: string | null = null;
      if (a.alreadyHasClientDecision) {
        eligibilityReason = `Ya cuenta con expediente registrado (${
          a.existingClientDecisionCode ?? `#${a.existingClientDecisionId}`
        }).`;
      } else if (!isEligible) {
        eligibilityReason = `La postulación se encuentra en etapa «${a.stageDisplayName}» o en una vacante cerrada.`;
      }

      return {
        jobApplicationId: a.jobApplicationId,
        applicationStatus: a.applicationStatus,
        applicationStatusDisplayName: a.stageDisplayName,
        stageProgressPercentage: a.stageProgressPercentage,
        candidateId: a.candidateId,
        candidateCode: a.candidateCode,
        candidateFullName: a.candidateName,
        candidateEmail: cand?.email ?? '',
        candidateHeadline: a.candidateHeadline ?? cand?.headline,
        jobPositionId: a.jobPositionId,
        jobCode: a.positionCode,
        jobTitle: a.positionTitle,
        jobStatus: a.positionStatus,
        jobStatusDisplayName: vac?.statusDisplayName ?? a.positionStatus,
        clientId: a.clientId,
        clientCode: a.clientCode,
        clientName: a.clientName,
        clientPrimaryContact: primaryContact,
        vacancyResponsibleName: vac?.responsibleName ?? 'Reclutamiento ATP',
        alignmentDecision: a.alignmentDecision,
        alignmentDecisionDisplayName: a.alignmentDecisionDisplayName,
        interviewsCount: a.completedInterviewsCount,
        completedInterviewsCount: a.completedInterviewsCount,
        favorableInterviewsCount: a.favorableInterviewsCount,
        latestInterviewRecommendation: a.latestValidInterviewRecommendation,
        latestInterviewValidCompletedAtCostaRica: a.latestValidInterviewCompletedSpanish,
        hasInterviewWithTemporalAnomaly: a.hasExcludedAnomalousInterview,
        hasExistingClientDecision: a.alreadyHasClientDecision,
        existingClientDecisionId: a.existingClientDecisionId,
        existingClientDecisionStatus: a.existingClientDecisionCode,
        isEligibleToPresent: isEligible,
        requiresPromotionToTernaFinal:
          !a.isDirectlyEligibleForPresentation && a.canExplicitlyPromoteToFinalistStage,
        eligibilityReason,
        isBaselineBti29: a.isBaselineBti29,
        isSyntheticData: a.isSyntheticData,
      };
    }),
    defaultDueSoonThresholdHours: raw.defaultDueSoonThresholdHours ?? 24,
    dueSoonThresholdNote: raw.dueSoonThresholdPolicyNote ?? '',
  };
}

export async function fetchClientDecisions(
  filters: ClientDecisionQueryFilters
): Promise<ClientDecisionsListResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.clientId && filters.clientId > 0) params.set('clientId', String(filters.clientId));
  if (filters.jobPositionId && filters.jobPositionId > 0) {
    params.set('jobPositionId', String(filters.jobPositionId));
  }
  if (filters.candidateId && filters.candidateId > 0) {
    params.set('candidateId', String(filters.candidateId));
  }
  if (filters.jobApplicationId && filters.jobApplicationId > 0) {
    params.set('jobApplicationId', String(filters.jobApplicationId));
  }
  if (filters.responsible?.trim()) params.set('responsible', filters.responsible.trim());

  const effectiveStatus = filters.outcomeCode?.trim() || filters.status?.trim();
  if (effectiveStatus) {
    params.set('status', effectiveStatus);
  }

  if (filters.slaView && filters.slaView !== 'all') {
    const quickViewMap: Record<string, string> = {
      pending: 'pending',
      overdue: 'overdue',
      due_soon: 'duesoon',
      responded: 'responded',
      requires_followup: 'followup',
    };
    params.set('quickView', quickViewMap[filters.slaView] ?? filters.slaView);
  }

  if (filters.presentedFrom?.trim()) params.set('presentedFrom', filters.presentedFrom.trim());
  if (filters.presentedTo?.trim()) params.set('presentedTo', filters.presentedTo.trim());

  if (filters.sortBy?.trim()) {
    const sortMap: Record<string, string> = {
      deadline_asc: 'deadlineasc',
      deadline_desc: 'deadlinedesc',
      presented_desc: 'presenteddesc',
      presented_asc: 'presentedasc',
      wait_desc: 'waitingdesc',
      client_asc: 'clientasc',
    };
    params.set('sortBy', sortMap[filters.sortBy] ?? filters.sortBy);
  }

  if (filters.dueSoonThresholdHours && filters.dueSoonThresholdHours > 0) {
    params.set('dueSoonHours', String(filters.dueSoonThresholdHours));
  }
  params.set('page', String(filters.page ?? 1));
  params.set('pageSize', String(filters.pageSize ?? 10));

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/client-decisions?${qs}` : `${API_BASE_URL}/client-decisions`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  const raw = await parseResponseOrThrow<RawListResponseDto>(response);

  return {
    items: (raw.items ?? []).map(mapDecisionListItem),
    page: raw.page,
    pageSize: raw.pageSize,
    totalFilteredCount: raw.totalFilteredCount,
    totalPages: raw.totalPages,
    bpmSummary: mapBpmSummary(raw.summary, raw.bpmComparison),
  };
}

export async function fetchClientDecisionBpmSummary(
  dueSoonThresholdHours = 24
): Promise<ClientDecisionBpmSummary> {
  const response = await fetch(
    `${API_BASE_URL}/client-decisions/bpm-summary?dueSoonHours=${dueSoonThresholdHours}`,
    { headers: { Accept: 'application/json' } }
  );
  const raw = await parseResponseOrThrow<{
    summary: RawSummaryMetricsDto;
    bpmComparison: RawBpmComparisonDto;
  }>(response);
  return mapBpmSummary(raw.summary, raw.bpmComparison);
}

export async function fetchClientDecisionDetail(
  id: number,
  dueSoonThresholdHours = 24
): Promise<ClientDecisionDetail> {
  const response = await fetch(
    `${API_BASE_URL}/client-decisions/${id}?dueSoonHours=${dueSoonThresholdHours}`,
    { headers: { Accept: 'application/json' } }
  );
  const raw = await parseResponseOrThrow<RawDetailDto>(response);
  return mapDetail(raw);
}

export async function presentFinalist(
  payload: PresentFinalistPayload
): Promise<ClientDecisionDetail> {
  const requestBody = {
    jobApplicationId: payload.jobApplicationId,
    jobPositionId: payload.jobPositionId,
    clientId: payload.clientId,
    candidateId: payload.candidateId,
    presentedAt: payload.presentedAt,
    decisionDeadline: payload.decisionDeadline,
    coordinatorName: payload.responsibleCoordinatorName,
    presentationChannel: payload.presentationChannel,
    presentationSummary: payload.presentationSummary,
    internalObservations: payload.internalNotes,
    nextAction: payload.nextAction,
    explicitPromoteToTernaFinal: Boolean(payload.promoteApplicationToTernaFinalIfEligible),
    stagePromotionNotes: payload.promoteApplicationToTernaFinalIfEligible
      ? 'Transición explícita a Terna Final autorizada al presentar finalista al cliente.'
      : undefined,
  };

  const response = await fetch(`${API_BASE_URL}/client-decisions`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(requestBody),
  });
  const raw = await parseResponseOrThrow<RawDetailDto>(response);
  return mapDetail(raw);
}

export async function recordClientDecisionResponse(
  id: number,
  payload: RecordClientDecisionResponsePayload
): Promise<ClientDecisionDetail> {
  const requestBody = {
    outcomeCode: payload.outcomeCode,
    decisionDate: payload.responseDate,
    decidedByContact: payload.decidedByContact,
    communicationChannel: payload.communicationChannel,
    recordedByName: payload.recordedByName,
    reasonOrObservations: payload.reasonOrObservations,
    nextStep: payload.nextStep,
    isFormalCorrection: Boolean(payload.confirmFormalCorrection),
    correctionReason: payload.correctionJustification,
  };

  const response = await fetch(`${API_BASE_URL}/client-decisions/${id}/decision`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(requestBody),
  });
  const raw = await parseResponseOrThrow<RawDetailDto>(response);
  return mapDetail(raw);
}

export async function updateClientCommitmentDeadline(
  id: number,
  payload: UpdateCommitmentDeadlinePayload
): Promise<ClientDecisionDetail> {
  const requestBody = {
    newDecisionDeadline: payload.newDecisionDeadline,
    responsibleName: payload.responsibleName,
    agreedWithClientContact: payload.clientContactName,
    reason: payload.reason,
    nextAction: payload.nextAction,
  };

  const response = await fetch(`${API_BASE_URL}/client-decisions/${id}/deadline`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(requestBody),
  });
  const raw = await parseResponseOrThrow<RawDetailDto>(response);
  return mapDetail(raw);
}

export async function recordClientFollowUpAction(
  id: number,
  payload: RecordClientFollowUpActionPayload
): Promise<ClientDecisionDetail> {
  const requestBody = {
    actionType: payload.actionTypeCode,
    occurredAt: payload.occurredAt || undefined,
    responsibleName: payload.performedByName,
    communicationChannel: payload.communicationChannel || undefined,
    clientContactName: payload.clientContactName || undefined,
    notes: payload.notes,
    newCommitmentDeadline: payload.newCommitmentDeadline || undefined,
    nextAction: payload.nextAction || undefined,
  };

  const response = await fetch(`${API_BASE_URL}/client-decisions/${id}/follow-up`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(requestBody),
  });
  const raw = await parseResponseOrThrow<RawDetailDto>(response);
  return mapDetail(raw);
}
