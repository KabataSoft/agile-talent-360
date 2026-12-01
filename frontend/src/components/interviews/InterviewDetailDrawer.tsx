import React, { useState } from 'react';
import { InterviewDetail, InterviewListItem } from '../../types/interviews';
import { InterviewOperationType } from './InterviewOperationsModal';
import {
  formatCostaRicaDateTime,
  formatCostaRicaDateTimeLong,
} from './costaRicaDateFormat';

interface InterviewDetailDrawerProps {
  detail: InterviewDetail | null;
  loading: boolean;
  onClose: () => void;
  onEditPending: (interview: InterviewListItem) => void;
  onScheduleNewRound: (jobApplicationId: number) => void;
  onOpenOperation: (interview: InterviewListItem, op: InterviewOperationType) => void;
  onSelectOtherInterview?: (interviewId: number) => void;
  onOpenCandidate?: (candidateId: number) => void;
  onOpenVacancy?: (vacancyId: number) => void;
  onOpenClient?: (clientId: number) => void;
}

function getStatusBadgeClass(status: string, isNoShow: boolean, isOverdue: boolean): string {
  if (isNoShow) return 'bg-orange-100 text-orange-800 border-orange-200';
  if (status === 'Completada') return 'bg-emerald-100 text-emerald-800 border-emerald-200';
  if (status === 'Cancelada') return 'bg-rose-100 text-rose-800 border-rose-200';
  if (isOverdue) return 'bg-amber-100 text-amber-800 border-amber-300';
  if (status === 'Reprogramada') return 'bg-violet-100 text-violet-800 border-violet-200';
  return 'bg-indigo-100 text-indigo-800 border-indigo-200';
}

function formatMinutesDuration(minutes?: number | null, excludedByAnomaly?: boolean): string {
  if (excludedByAnomaly) return 'Excluido (anomalía temporal)';
  if (minutes === null || minutes === undefined) return 'Pendiente de evento';
  if (minutes < 0) return `${minutes} min (anticipada)`;
  if (minutes < 60) return `${minutes} min`;
  const hours = Math.floor(minutes / 60);
  const rem = minutes % 60;
  if (hours < 24) return rem > 0 ? `${hours} h ${rem} min` : `${hours} h`;
  const days = Math.floor(hours / 24);
  const remHours = hours % 24;
  return remHours > 0 ? `${days} d ${remHours} h` : `${days} d`;
}

export const InterviewDetailDrawer: React.FC<InterviewDetailDrawerProps> = ({
  detail,
  loading,
  onClose,
  onEditPending,
  onScheduleNewRound,
  onOpenOperation,
  onSelectOtherInterview,
  onOpenCandidate,
  onOpenVacancy,
  onOpenClient,
}) => {
  const [activeTab, setActiveTab] = useState<'summary' | 'rounds' | 'bpm' | 'audit'>('summary');

  if (!detail && !loading) return null;

  const interview = detail?.interview ?? null;
  const canScheduleAnotherRound = Boolean(
    interview &&
      interview.applicationStatus !== 'Contratado' &&
      interview.applicationStatus !== 'Descartado' &&
      (interview.jobStatus === 'Activa' || interview.jobStatus === 'EnEvaluacion')
  );

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-[#090A1A]/60 backdrop-blur-sm">
      <div className="w-full max-w-3xl bg-[#F8F9FC] h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {loading || !detail || !interview ? (
          <div className="flex-1 flex flex-col items-center justify-center p-8 text-slate-500">
            <div className="w-9 h-9 rounded-full border-2 border-[#6366F1] border-t-transparent animate-spin mb-3" />
            <p className="text-sm font-medium">
              Cargando expediente de entrevista desde PostgreSQL...
            </p>
          </div>
        ) : (
          <>
            {/* Header oscuro ejecutivo */}
            <div className="px-6 py-5 bg-[#090A1A] text-white border-b border-slate-800 shrink-0">
              <div className="flex items-start justify-between gap-4">
                <div>
                  <div className="flex flex-wrap items-center gap-2 mb-1.5">
                    <span className="px-2.5 py-0.5 rounded-md bg-white/10 text-indigo-300 font-mono text-[11px] font-bold border border-white/10">
                      INT-{String(interview.id).padStart(4, '0')} · Ronda #{interview.roundNumber}
                    </span>
                    <span
                      className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${getStatusBadgeClass(
                        interview.status,
                        interview.isNoShow,
                        interview.isOverduePending
                      )}`}
                    >
                      {interview.statusDisplayName}
                      {interview.isOverduePending ? ' · Vencida sin realizar' : ''}
                    </span>
                    {interview.isSyntheticData && (
                      <span className="px-2 py-0.5 rounded-md bg-amber-500/20 text-amber-200 border border-amber-400/30 text-[10px] font-semibold">
                        Dato Simulado
                      </span>
                    )}
                    {interview.hasTemporalAnomaly && (
                      <span className="px-2 py-0.5 rounded-md bg-amber-400/25 text-amber-100 border border-amber-300/40 text-[10px] font-bold">
                        Anomalía Temporal Histórica · Excluida BPM
                      </span>
                    )}
                  </div>
                  <h2 className="text-xl font-bold tracking-tight text-white">
                    {interview.interviewType}
                  </h2>
                  <p className="text-xs text-slate-300 mt-1">
                    {interview.candidateFullName} ({interview.candidateCode}) ·{' '}
                    <span className="text-indigo-300 font-semibold">
                      {interview.jobCode} {interview.jobTitle}
                    </span>{' '}
                    · {interview.clientName}
                  </p>
                </div>

                <button
                  type="button"
                  onClick={onClose}
                  className="p-2 rounded-xl text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
                  aria-label="Cerrar expediente"
                >
                  <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth="2"
                      d="M6 18L18 6M6 6l12 12"
                    />
                  </svg>
                </button>
              </div>

              {/* Barra de acciones operativas y enlaces cruzados */}
              <div className="mt-4 pt-3.5 border-t border-slate-800/90 flex flex-wrap items-center justify-between gap-2">
                <div className="flex flex-wrap items-center gap-2">
                  {onOpenCandidate && (
                    <button
                      type="button"
                      onClick={() => onOpenCandidate(interview.candidateId)}
                      className="px-3 py-1.5 rounded-lg bg-white/10 hover:bg-white/15 text-xs font-semibold text-indigo-200 border border-white/10 transition-colors"
                    >
                      Expediente Candidato ↗
                    </button>
                  )}
                  {onOpenVacancy && (
                    <button
                      type="button"
                      onClick={() => onOpenVacancy(interview.jobPositionId)}
                      className="px-3 py-1.5 rounded-lg bg-white/10 hover:bg-white/15 text-xs font-semibold text-indigo-200 border border-white/10 transition-colors"
                    >
                      Expediente Vacante ↗
                    </button>
                  )}
                  {onOpenClient && (
                    <button
                      type="button"
                      onClick={() => onOpenClient(interview.clientId)}
                      className="px-3 py-1.5 rounded-lg bg-white/5 hover:bg-white/10 text-xs font-medium text-slate-300 border border-white/10 transition-colors"
                    >
                      Cliente ↗
                    </button>
                  )}
                </div>

                <div className="flex flex-wrap items-center gap-2">
                  {interview.isEditable && (
                    <>
                      <button
                        type="button"
                        onClick={() => onEditPending(interview)}
                        className="px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-xs font-semibold text-slate-200 border border-slate-700"
                      >
                        Editar
                      </button>
                      <button
                        type="button"
                        onClick={() => onOpenOperation(interview, 'reschedule')}
                        className="px-3 py-1.5 rounded-lg bg-amber-500/20 hover:bg-amber-500/30 text-xs font-semibold text-amber-200 border border-amber-400/30"
                      >
                        Reprogramar
                      </button>
                      <button
                        type="button"
                        onClick={() => onOpenOperation(interview, 'cancel')}
                        className="px-3 py-1.5 rounded-lg bg-rose-500/20 hover:bg-rose-500/30 text-xs font-semibold text-rose-200 border border-rose-400/30"
                      >
                        Cancelar / No asistió
                      </button>
                      <button
                        type="button"
                        onClick={() => onOpenOperation(interview, 'result')}
                        className="px-3.5 py-1.5 rounded-lg bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-xs font-bold text-white shadow-sm hover:opacity-95"
                      >
                        Registrar Realización
                      </button>
                    </>
                  )}
                  {canScheduleAnotherRound && (
                    <button
                      type="button"
                      onClick={() => onScheduleNewRound(interview.jobApplicationId)}
                      className="px-3 py-1.5 rounded-lg bg-indigo-500/20 hover:bg-indigo-500/30 text-xs font-semibold text-indigo-200 border border-indigo-400/30"
                    >
                      + Nueva ronda
                    </button>
                  )}
                </div>
              </div>
            </div>

            {/* Separación explícita de 3 niveles de estado */}
            <div className="px-6 py-3 bg-white border-b border-slate-200 grid grid-cols-1 sm:grid-cols-3 gap-2.5 text-xs shrink-0">
              <div className="p-2.5 rounded-xl bg-slate-50 border border-slate-200/80">
                <span className="text-[10px] uppercase font-bold text-slate-400 block">
                  1. Estado de la Vacante
                </span>
                <span className="font-bold text-slate-800 mt-0.5 block">
                  {interview.jobCode} · {interview.jobStatusDisplayName}
                </span>
              </div>
              <div className="p-2.5 rounded-xl bg-slate-50 border border-slate-200/80">
                <span className="text-[10px] uppercase font-bold text-slate-400 block">
                  2. Etapa de la Postulación
                </span>
                <span className="font-bold text-slate-800 mt-0.5 block">
                  {interview.applicationStageName} ({interview.applicationProgressPercentage}%)
                </span>
              </div>
              <div className="p-2.5 rounded-xl bg-[#EEF2FF]/70 border border-indigo-200/80">
                <span className="text-[10px] uppercase font-bold text-[#4F46E5] block">
                  3. Estado de esta Entrevista
                </span>
                <span className="font-bold text-slate-900 mt-0.5 block">
                  {interview.statusDisplayName} ·{' '}
                  {interview.resultOutcomeDisplayName || 'Pendiente'}
                </span>
              </div>
            </div>

            {/* Pestañas del expediente */}
            <div className="px-6 bg-white border-b border-slate-200 flex items-center gap-1 overflow-x-auto shrink-0">
              {[
                { key: 'summary', label: 'Ficha y Resultado' },
                {
                  key: 'rounds',
                  label: `Rondas y Postulaciones (${detail.applicationRounds.length})`,
                },
                { key: 'bpm', label: 'Tiempos Observados (BPM)' },
                { key: 'audit', label: `Historial y Auditoría (${detail.auditTrail.length})` },
              ].map((tab) => (
                <button
                  key={tab.key}
                  type="button"
                  onClick={() => setActiveTab(tab.key as any)}
                  className={`px-3.5 py-2.5 text-xs font-bold border-b-2 transition-colors whitespace-nowrap ${
                    activeTab === tab.key
                      ? 'border-[#6366F1] text-[#4F46E5]'
                      : 'border-transparent text-slate-500 hover:text-slate-800'
                  }`}
                >
                  {tab.label}
                </button>
              ))}
            </div>

            {/* Contenido */}
            <div className="flex-1 overflow-y-auto p-6 space-y-5 text-xs">
              {activeTab === 'summary' && (
                <>
                  {interview.hasTemporalAnomaly && (
                    <div className="p-4 rounded-2xl bg-amber-50 border border-amber-300 text-amber-950 space-y-1">
                      <p className="font-bold text-amber-900">
                        Inconsistencia temporal histórica identificada (Excluida de métricas BPM)
                      </p>
                      <p className="leading-relaxed text-amber-900/95">
                        {interview.temporalAnomalyDetail}
                      </p>
                    </div>
                  )}

                  {/* Ficha general */}
                  <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-4">
                    <h3 className="text-sm font-bold text-slate-900">
                      Datos de Coordinación y Contexto Empresarial
                    </h3>
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                      <div>
                        <span className="text-[10px] font-bold uppercase text-slate-400 block">
                          Candidato
                        </span>
                        <p className="font-bold text-slate-900 mt-0.5">
                          {interview.candidateFullName} ({interview.candidateCode})
                        </p>
                        <p className="text-slate-500 mt-0.5">
                          {interview.candidateHeadline || 'Perfil profesional registrado'} ·{' '}
                          {interview.candidateEmail}
                        </p>
                      </div>
                      <div>
                        <span className="text-[10px] font-bold uppercase text-slate-400 block">
                          Vacante y Empresa Cliente
                        </span>
                        <p className="font-bold text-slate-900 mt-0.5">
                          {interview.jobCode} · {interview.jobTitle}
                        </p>
                        <p className="text-slate-500 mt-0.5">
                          {interview.clientName} ({interview.clientCode}) · Postulación #
                          {interview.jobApplicationId}
                        </p>
                      </div>
                      <div className="space-y-1.5">
                        <div>
                          <span className="text-[10px] font-bold uppercase text-slate-400 block">
                            Fecha y Hora Programada (Costa Rica)
                          </span>
                          <p className="font-bold text-slate-900 mt-0.5">
                            {formatCostaRicaDateTimeLong(interview.scheduledAtCostaRica)}
                          </p>
                        </div>
                        {interview.completedAtCostaRica && (
                          <div>
                            <span className="text-[10px] font-bold uppercase text-emerald-700 block">
                              Fecha Efectiva de Realización (Costa Rica)
                            </span>
                            <p
                              className={`font-semibold mt-0.5 ${
                                interview.hasTemporalAnomaly ? 'text-amber-800' : 'text-emerald-700'
                              }`}
                            >
                              {formatCostaRicaDateTimeLong(interview.completedAtCostaRica)}
                            </p>
                          </div>
                        )}
                      </div>
                      <div>
                        <span className="text-[10px] font-bold uppercase text-slate-400 block">
                          Responsable y Modalidad
                        </span>
                        <p className="font-bold text-slate-900 mt-0.5">
                          {interview.interviewerName}
                        </p>
                        <p className="text-slate-600 mt-0.5">
                          Modalidad: <strong>{interview.modalityDisplayName}</strong>
                          {interview.locationOrLinkDetail
                            ? ` · ${interview.locationOrLinkDetail}`
                            : ''}
                        </p>
                      </div>
                    </div>
                  </div>

                  {/* Resultado y Evaluación Humana */}
                  <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-4">
                    <div className="flex items-center justify-between gap-2">
                      <h3 className="text-sm font-bold text-slate-900">
                        Resultado, Observaciones y Valoración Manual
                      </h3>
                      <span className="px-2.5 py-0.5 rounded-full bg-slate-100 text-slate-700 font-semibold text-[11px]">
                        {interview.resultOutcomeDisplayName || 'Pendiente de realización'}
                      </span>
                    </div>

                    {interview.lastStatusReason && (
                      <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-200 text-amber-900">
                        <span className="text-[10px] font-bold uppercase block">
                          Motivo registrado de reprogramación / cierre ({interview.rescheduleCount}{' '}
                          reprogramación{interview.rescheduleCount === 1 ? '' : 'es'})
                        </span>
                        <p className="mt-1 font-medium">{interview.lastStatusReason}</p>
                      </div>
                    )}

                    {(interview.manualEvaluation ||
                      interview.reviewedCompetencies ||
                      interview.suggestedNextStep ||
                      interview.recordedByCoordinator) && (
                      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                        <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/80">
                          <span className="text-[10px] font-bold uppercase text-slate-400 block">
                            Evaluación Manual
                          </span>
                          <p className="text-slate-800 font-medium mt-1">
                            {interview.manualEvaluation || 'No especificada'}
                          </p>
                        </div>
                        <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/80">
                          <span className="text-[10px] font-bold uppercase text-slate-400 block">
                            Competencias Revisadas
                          </span>
                          <p className="text-slate-800 font-medium mt-1">
                            {interview.reviewedCompetencies || 'No especificadas'}
                          </p>
                        </div>
                        <div className="p-3 rounded-xl bg-[#EEF2FF]/60 border border-indigo-200/80">
                          <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                            Próximo Paso Sugerido
                          </span>
                          <p className="text-slate-900 font-semibold mt-1">
                            {interview.suggestedNextStep || 'Pendiente de definición'}
                          </p>
                        </div>
                      </div>
                    )}

                    <div>
                      <span className="text-[10px] font-bold uppercase text-slate-400 block mb-1">
                        Observaciones registradas
                      </span>
                      {interview.feedbackNotes ? (
                        <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-slate-700 whitespace-pre-wrap leading-relaxed">
                          {interview.feedbackNotes}
                        </div>
                      ) : (
                        <div className="p-4 rounded-xl border border-dashed border-slate-200 text-slate-400 text-center">
                          Todavía no se han registrado observaciones detalladas en esta entrevista.
                        </div>
                      )}
                    </div>
                  </div>
                </>
              )}

              {activeTab === 'rounds' && (
                <>
                  <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-3">
                    <div className="flex items-center justify-between">
                      <h3 className="text-sm font-bold text-slate-900">
                        Rondas de Entrevista en esta Postulación (#{interview.jobApplicationId})
                      </h3>
                      <span className="text-[11px] text-slate-500">
                        {interview.jobCode} · {interview.jobTitle}
                      </span>
                    </div>

                    <div className="space-y-2.5">
                      {detail.applicationRounds.map((round) => {
                        const isCurrent = round.id === interview.id;
                        return (
                          <div
                            key={round.id}
                            className={`p-3.5 rounded-xl border flex flex-wrap items-center justify-between gap-3 ${
                              isCurrent
                                ? 'bg-[#EEF2FF]/70 border-indigo-300'
                                : 'bg-slate-50 border-slate-200/80'
                            }`}
                          >
                            <div>
                              <div className="flex flex-wrap items-center gap-2">
                                <span className="font-mono font-bold text-slate-900">
                                  Ronda #{round.roundNumber}
                                </span>
                                <span className="font-semibold text-slate-800">
                                  {round.interviewType}
                                </span>
                                <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-white border border-slate-200 text-slate-700">
                                  {round.statusDisplayName}
                                </span>
                                {round.hasTemporalAnomaly && (
                                  <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-amber-100 border border-amber-300 text-amber-800">
                                    Excluida BPM
                                  </span>
                                )}
                              </div>
                              <p className="text-[11px] text-slate-500 mt-1">
                                Programada: {formatCostaRicaDateTime(round.scheduledAtCostaRica)}
                                {round.completedAtCostaRica
                                  ? ` · Realizada: ${formatCostaRicaDateTime(
                                      round.completedAtCostaRica
                                    )}`
                                  : ''}{' '}
                                · {round.interviewerName} · {round.modalityDisplayName} · Resultado:{' '}
                                {round.resultOutcomeDisplayName || 'Pendiente'}
                              </p>
                            </div>
                            {!isCurrent && onSelectOtherInterview && (
                              <button
                                type="button"
                                onClick={() => onSelectOtherInterview(round.id)}
                                className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 text-xs font-semibold text-[#4F46E5] hover:bg-indigo-50"
                              >
                                Abrir ronda
                              </button>
                            )}
                          </div>
                        );
                      })}
                    </div>
                  </div>

                  <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-3">
                    <h3 className="text-sm font-bold text-slate-900">
                      Independencia entre Postulaciones (Otras Vacantes del Candidato)
                    </h3>
                    {detail.otherVacancyInterviewsForCandidate.length === 0 ? (
                      <div className="p-4 rounded-xl border border-dashed border-slate-200 text-slate-400 text-center">
                        Este candidato no registra entrevistas en otras vacantes distintas a{' '}
                        {interview.jobCode}.
                      </div>
                    ) : (
                      <div className="space-y-2.5">
                        {detail.otherVacancyInterviewsForCandidate.map((other) => (
                          <div
                            key={other.id}
                            className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-wrap items-center justify-between gap-3"
                          >
                            <div>
                              <p className="font-bold text-slate-800">{other.interviewType}</p>
                              <p className="text-[11px] text-slate-500 mt-0.5">
                                Postulación #{other.jobApplicationId} · Ronda #{other.roundNumber} ·{' '}
                                Programada: {formatCostaRicaDateTime(other.scheduledAtCostaRica)}
                                {other.completedAtCostaRica
                                  ? ` · Realizada: ${formatCostaRicaDateTime(
                                      other.completedAtCostaRica
                                    )}`
                                  : ''}{' '}
                                · {other.statusDisplayName}
                              </p>
                            </div>
                            {onSelectOtherInterview && (
                              <button
                                type="button"
                                onClick={() => onSelectOtherInterview(other.id)}
                                className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 text-xs font-semibold text-[#4F46E5] hover:bg-indigo-50"
                              >
                                Ver expediente
                              </button>
                            )}
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                </>
              )}

              {activeTab === 'bpm' && (
                <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-4">
                  <div>
                    <h3 className="text-sm font-bold text-slate-900">
                      Marcas de Tiempo Verificables para Análisis Operativo (BPM)
                    </h3>
                    <p className="text-[11px] text-slate-500 mt-0.5">
                      Datos reales observados en PostgreSQL para futuros análisis de espera,
                      reprogramaciones y cuellos de botella (sin mezclar estimaciones académicas de
                      Bizagi).
                    </p>
                  </div>

                  {interview.bpmObserved.isExcludedFromBpmSequenceMetrics && (
                    <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-300 text-amber-950 space-y-1">
                      <p className="font-bold text-amber-900">
                        Registro excluido de cálculos de secuencia BPM ({interview.bpmObserved.temporalAnomalyCode})
                      </p>
                      <p className="leading-relaxed text-amber-900/95">
                        {interview.bpmObserved.temporalAnomalyDetail}
                      </p>
                    </div>
                  )}

                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80">
                      <span className="text-[10px] font-bold uppercase text-slate-400 block">
                        Evaluación curricular / filtro previo (CR)
                      </span>
                      <p className="font-semibold text-slate-800 mt-1">
                        {interview.bpmObserved.curriculumFilterReachedAtCostaRica
                          ? formatCostaRicaDateTime(
                              interview.bpmObserved.curriculumFilterReachedAtCostaRica
                            )
                          : 'Sin transición previa'}
                      </p>
                    </div>
                    <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80">
                      <span className="text-[10px] font-bold uppercase text-slate-400 block">
                        Registro de programación en sistema (CR)
                      </span>
                      <p className="font-semibold text-slate-800 mt-1">
                        {formatCostaRicaDateTime(
                          interview.bpmObserved.interviewRegisteredAtCostaRica
                        )}
                      </p>
                    </div>
                    <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80">
                      <span className="text-[10px] font-bold uppercase text-slate-400 block">
                        Cita agendada (CR)
                      </span>
                      <p className="font-semibold text-slate-800 mt-1">
                        {formatCostaRicaDateTime(interview.bpmObserved.scheduledAtCostaRica)}
                      </p>
                    </div>
                    <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80">
                      <span className="text-[10px] font-bold uppercase text-slate-400 block">
                        Realización efectiva registrada (CR)
                      </span>
                      <p className="font-semibold text-slate-800 mt-1">
                        {interview.bpmObserved.completedAtCostaRica
                          ? formatCostaRicaDateTime(interview.bpmObserved.completedAtCostaRica)
                          : 'Pendiente de realización'}
                      </p>
                    </div>
                  </div>

                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 pt-1">
                    <div className="p-3.5 rounded-xl bg-[#EEF2FF]/65 border border-indigo-200/80">
                      <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                        Evaluación Curricular → Programación
                      </span>
                      <p className="text-sm font-bold text-slate-900 mt-1">
                        {formatMinutesDuration(
                          interview.bpmObserved.observedMinutesFilterToRegistration,
                          interview.bpmObserved.isExcludedFromBpmSequenceMetrics
                        )}
                      </p>
                    </div>
                    <div className="p-3.5 rounded-xl bg-[#EEF2FF]/65 border border-indigo-200/80">
                      <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                        Programación → Realización
                      </span>
                      <p className="text-sm font-bold text-slate-900 mt-1">
                        {formatMinutesDuration(
                          interview.bpmObserved.observedMinutesRegistrationToExecution,
                          interview.bpmObserved.isExcludedFromBpmSequenceMetrics
                        )}
                      </p>
                    </div>
                    <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80">
                      <span className="text-[10px] font-bold uppercase text-slate-500 block">
                        Reprogramaciones / Incidencias
                      </span>
                      <p className="text-sm font-bold text-slate-900 mt-1">
                        {interview.bpmObserved.rescheduleCount} reprog. ·{' '}
                        {interview.bpmObserved.hasAttendanceIncidence
                          ? 'Con incidencia'
                          : 'Sin incumplimiento'}
                      </p>
                    </div>
                  </div>
                </div>
              )}

              {activeTab === 'audit' && (
                <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-3">
                  <h3 className="text-sm font-bold text-slate-900">
                    Bitácora de Auditoría (`audit_logs`)
                  </h3>
                  {detail.auditTrail.length === 0 ? (
                    <div className="p-5 rounded-xl border border-dashed border-slate-200 text-slate-400 text-center">
                      No existen eventos registrados en `audit_logs` para esta entrevista (registro
                      semilla anterior a la auditoría operativa).
                    </div>
                  ) : (
                    <div className="space-y-2.5">
                      {detail.auditTrail.map((log) => (
                        <div
                          key={log.id}
                          className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 space-y-1"
                        >
                          <div className="flex flex-wrap items-center justify-between gap-2">
                            <span className="px-2 py-0.5 rounded-md bg-indigo-100 text-indigo-800 font-mono text-[11px] font-bold">
                              {log.action}
                            </span>
                            <span className="text-[11px] text-slate-500">
                              {formatCostaRicaDateTime(log.timestampCostaRica)} (CR)
                            </span>
                          </div>
                          <p className="text-slate-800 font-medium">
                            {log.details || 'Operación auditada en base de datos.'}
                          </p>
                          <p className="text-[11px] text-slate-500">
                            Origen: {log.performedBy} ({log.actorType})
                          </p>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              )}
            </div>
          </>
        )}
      </div>
    </div>
  );
};
