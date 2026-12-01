import React, { useState } from 'react';
import {
  ApplicationItem,
  CandidateDetail,
} from '../../types/candidates';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';
import { getAlignmentBadgeStyle } from './ApplicationEvaluationAndStageModal';
import { formatCostaRicaDateTime } from '../interviews/costaRicaDateFormat';

interface CandidateDetailDrawerProps {
  detail: CandidateDetail;
  isWriteAuthorized: boolean;
  onRequireWriteAuth: () => void;
  onEditCandidate: () => void;
  onOpenCreateApplication: () => void;
  onManageApplication: (app: ApplicationItem) => void;
  onNavigateToVacancy?: (vacancyId: number) => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToInterview?: (interviewId: number) => void;
  onScheduleInterviewForApplication?: (applicationId: number) => void;
  onNavigateToClientDecision?: (decisionId: number) => void;
  onPresentFinalistForApplication?: (applicationId: number) => void;
  onClose: () => void;
}

export function getStageBadgeStyle(stageCode: string): { pill: string; dot: string } {
  switch (stageCode) {
    case 'Contratado':
      return {
        pill: 'bg-emerald-50 text-emerald-700 border-emerald-200',
        dot: 'bg-emerald-500',
      };
    case 'TernaFinal':
    case 'OfertaPresentada':
      return {
        pill: 'bg-[#EEF2FF] text-[#4F46E5] border-indigo-200',
        dot: 'bg-[#6366F1]',
      };
    case 'EnEntrevistas':
    case 'Referencias':
      return {
        pill: 'bg-sky-50 text-sky-700 border-sky-200',
        dot: 'bg-sky-500',
      };
    case 'FiltroCurricular':
      return {
        pill: 'bg-amber-50 text-amber-800 border-amber-200',
        dot: 'bg-amber-500',
      };
    case 'Descartado':
      return {
        pill: 'bg-rose-50 text-rose-700 border-rose-200',
        dot: 'bg-rose-500',
      };
    default:
      return {
        pill: 'bg-slate-100 text-slate-700 border-slate-200',
        dot: 'bg-slate-400',
      };
  }
}

function formatCrDate(iso?: string | null): string {
  if (!iso) return '—';
  try {
    return new Date(iso).toLocaleDateString('es-CR', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
    });
  } catch {
    return iso;
  }
}

function formatCrDateTime(iso?: string | null): string {
  if (!iso) return '—';
  try {
    return new Date(iso).toLocaleString('es-CR', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    });
  } catch {
    return iso;
  }
}

export const CandidateDetailDrawer: React.FC<CandidateDetailDrawerProps> = ({
  detail,
  isWriteAuthorized,
  onRequireWriteAuth,
  onEditCandidate,
  onOpenCreateApplication,
  onManageApplication,
  onNavigateToVacancy,
  onNavigateToClient,
  onNavigateToInterview,
  onScheduleInterviewForApplication,
  onNavigateToClientDecision,
  onPresentFinalistForApplication,
  onClose,
}) => {
  const { candidate, applications, auditTrail, auditScopeNote } = detail;
  const [activeTab, setActiveTab] = useState<'profile' | 'applications' | 'evaluations'>(
    'profile'
  );

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-[#090A1A]/60 backdrop-blur-sm">
      <div className="bg-white w-full max-w-2xl h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Cabecera corporativa azul oscuro */}
        <div className="px-6 pt-6 pb-4 bg-[#090A1A] text-white border-b border-slate-800 shrink-0">
          <div className="flex items-start justify-between gap-4">
            <div className="space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300 border border-white/10">
                  {candidate.candidateCode}
                </span>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-white/10 text-white border border-white/15">
                  <span
                    className={`w-2 h-2 rounded-full ${
                      candidate.isAvailable ? 'bg-emerald-400' : 'bg-slate-400'
                    }`}
                  />
                  {candidate.availabilityDisplayName}
                </span>
                {candidate.isBaselineBti29 ? (
                  <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-sky-500/20 text-sky-300 border border-sky-400/30">
                    Línea Base BTI29
                  </span>
                ) : (
                  candidate.isSyntheticData && (
                    <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                      Dato Simulado
                    </span>
                  )
                )}
              </div>

              <h2 className="text-lg sm:text-xl font-bold tracking-tight text-white">
                {candidate.fullName}
              </h2>
              <p className="text-xs text-slate-400">
                {candidate.headline || 'Perfil profesional'} · {candidate.location} ·{' '}
                <strong className="text-indigo-300">
                  {applications.length} postulación(es)
                </strong>
              </p>
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar expediente del candidato"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>

          {/* Pestañas del Expediente del Candidato */}
          <div className="flex flex-wrap items-center gap-2 mt-5 pt-3 border-t border-slate-800/80">
            <button
              type="button"
              onClick={() => setActiveTab('profile')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all ${
                activeTab === 'profile'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-400 hover:text-white hover:bg-white/5'
              }`}
            >
              Perfil profesional
            </button>

            <button
              type="button"
              onClick={() => setActiveTab('applications')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
                activeTab === 'applications'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-400 hover:text-white hover:bg-white/5'
              }`}
            >
              <span>Postulaciones</span>
              <span className="px-1.5 py-0.2 rounded-full text-[10px] bg-white/15 text-white">
                {applications.length}
              </span>
            </button>

            <button
              type="button"
              onClick={() => setActiveTab('evaluations')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all ${
                activeTab === 'evaluations'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-400 hover:text-white hover:bg-white/5'
              }`}
            >
              Evaluaciones y seguimiento
            </button>
          </div>
        </div>

        {/* Contenido */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {activeTab === 'profile' && (
            <>
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                    Resumen del Perfil y Acciones Operativas
                  </h3>

                  <div className="flex flex-wrap items-center gap-2">
                    <button
                      type="button"
                      onClick={() => {
                        if (!isWriteAuthorized) {
                          onRequireWriteAuth();
                          return;
                        }
                        onEditCandidate();
                      }}
                      className="px-3 py-1.5 rounded-xl border border-slate-200 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50"
                    >
                      Editar perfil
                    </button>

                    {candidate.isAvailable && (
                      <button
                        type="button"
                        onClick={() => {
                          if (!isWriteAuthorized) {
                            onRequireWriteAuth();
                            return;
                          }
                          onOpenCreateApplication();
                        }}
                        className="px-3.5 py-1.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-xs hover:opacity-95"
                      >
                        + Postular a vacante
                      </button>
                    )}
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Correo electrónico
                    </span>
                    <p className="font-mono text-[11px] text-slate-800 break-all mt-0.5">
                      {candidate.email}
                    </p>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Teléfono / Ubicación
                    </span>
                    <p className="font-semibold text-slate-800 mt-0.5">
                      {candidate.phone || 'No indicado'}
                    </p>
                    <p className="text-[11px] text-slate-500">{candidate.location}</p>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Expectativa salarial
                    </span>
                    <p className="font-bold text-[#4F46E5] mt-0.5">
                      {candidate.expectedSalary != null
                        ? formatMoneyByCurrency(
                            candidate.expectedSalary,
                            candidate.expectedSalaryCurrency
                          )
                        : 'A convenir'}
                    </p>
                    <p className="text-[11px] text-slate-500">
                      {candidate.activeApplicationsCount} proceso(s) activo(s)
                    </p>
                  </div>
                </div>
              </div>

              {/* Competencias, Experiencia y Formación */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4 text-xs">
                <div>
                  <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block mb-2">
                    Habilidades y Competencias Registradas
                  </span>
                  {candidate.skillsList.length > 0 ? (
                    <div className="flex flex-wrap gap-1.5">
                      {candidate.skillsList.map((sk, idx) => (
                        <span
                          key={idx}
                          className="px-2.5 py-1 rounded-lg bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200 font-semibold text-[11px]"
                        >
                          {sk}
                        </span>
                      ))}
                    </div>
                  ) : (
                    <p className="text-slate-500">Sin competencias detalladas.</p>
                  )}
                </div>

                <div className="pt-3 border-t border-slate-100">
                  <span className="text-[11px] font-bold text-slate-700 block mb-1">
                    Experiencia profesional
                  </span>
                  <p className="text-slate-600 leading-relaxed whitespace-pre-line">
                    {candidate.experienceSummary ||
                      'Sin resumen de experiencia registrado en este perfil.'}
                  </p>
                </div>

                {candidate.educationSummary && (
                  <div className="pt-3 border-t border-slate-100">
                    <span className="text-[11px] font-bold text-slate-700 block mb-1">
                      Formación académica y certificaciones
                    </span>
                    <p className="text-slate-600 leading-relaxed">
                      {candidate.educationSummary}
                    </p>
                  </div>
                )}
              </div>
            </>
          )}

          {activeTab === 'applications' && (
            <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                    Vacantes Asociadas y Avance Independiente ({applications.length})
                  </h3>
                  <p className="text-[11px] text-slate-500">
                    Cada postulación mantiene su propia etapa en{' '}
                    <code className="font-mono">selection_stages</code> y evaluación frente a los
                    requisitos del puesto.
                  </p>
                </div>

                {candidate.isAvailable && (
                  <button
                    type="button"
                    onClick={() => {
                      if (!isWriteAuthorized) {
                        onRequireWriteAuth();
                        return;
                      }
                      onOpenCreateApplication();
                    }}
                    className="px-3.5 py-1.5 rounded-xl bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200 text-xs font-semibold hover:bg-indigo-100"
                  >
                    + Asociar a otra vacante
                  </button>
                )}
              </div>

              {applications.length === 0 ? (
                <div className="p-6 rounded-xl bg-slate-50 border border-slate-200/80 text-center text-xs text-slate-500">
                  Este candidato aún no ha sido postulado a ninguna vacante.
                </div>
              ) : (
                <div className="space-y-3">
                  {applications.map((app) => {
                    const stBadge = getStageBadgeStyle(app.stageCode);
                    const alBadge = getAlignmentBadgeStyle(app.alignmentDecision);

                    return (
                      <div
                        key={app.id}
                        className="p-4 rounded-2xl bg-slate-50/90 border border-slate-200/80 space-y-3 text-xs"
                      >
                        <div className="flex flex-wrap items-start justify-between gap-2">
                          <div>
                            <div className="flex flex-wrap items-center gap-2">
                              <span className="font-mono text-[11px] font-bold text-[#4F46E5]">
                                {app.jobCode}
                              </span>
                              <span className="font-bold text-slate-900 text-sm">
                                {app.jobTitle}
                              </span>
                              {app.isBaselineBti29 && (
                                <span className="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-sky-100 text-sky-800">
                                  Base BTI29
                                </span>
                              )}
                            </div>
                            <p className="text-[11px] text-slate-500 mt-0.5">
                              Cliente: <strong className="text-slate-700">{app.clientName}</strong>{' '}
                              ({app.clientCode}) · Estado vacante: {app.jobStatusDisplayName} ·
                              Postulación: {formatCrDate(app.applicationDateCostaRica)}
                            </p>
                          </div>

                          <span
                            className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-semibold border ${stBadge.pill}`}
                          >
                            <span className={`w-1.5 h-1.5 rounded-full ${stBadge.dot}`} />
                            {app.stageName} ({app.stageProgressPercentage}%)
                          </span>
                        </div>

                        {/* Barra de avance individual */}
                        <div className="w-full h-1.5 bg-slate-200 rounded-full overflow-hidden">
                          <div
                            className="h-full bg-gradient-to-r from-[#6366F1] to-[#7C3AED]"
                            style={{
                              width: `${Math.min(100, Math.max(0, app.stageProgressPercentage))}%`,
                            }}
                          />
                        </div>

                        <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
                          <div className="flex flex-wrap items-center gap-2">
                            <span
                              className={`inline-flex items-center gap-1.5 px-2 py-0.5 rounded-full text-[10px] font-semibold border ${alBadge.pill}`}
                            >
                              <span className={`w-1.5 h-1.5 rounded-full ${alBadge.dot}`} />
                              {app.alignmentDecisionDisplayName}
                            </span>

                            {onNavigateToVacancy && (
                              <button
                                type="button"
                                onClick={() => onNavigateToVacancy(app.jobPositionId)}
                                className="text-[11px] font-semibold text-[#4F46E5] hover:underline"
                              >
                                Abrir vacante →
                              </button>
                            )}

                            {onNavigateToClient && app.clientId > 0 && (
                              <button
                                type="button"
                                onClick={() => onNavigateToClient(app.clientId)}
                                className="text-[11px] font-semibold text-slate-600 hover:underline"
                              >
                                Cliente →
                              </button>
                            )}
                          </div>

                          <div className="flex flex-wrap items-center gap-1.5">
                            {onScheduleInterviewForApplication && app.status !== 'Contratado' && app.status !== 'Descartado' && (
                              <button
                                type="button"
                                onClick={() => onScheduleInterviewForApplication(app.id)}
                                className="px-2.5 py-1.5 rounded-xl bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200 text-[11px] font-semibold hover:bg-indigo-100"
                              >
                                + Entrevista
                              </button>
                            )}
                            {!app.clientDecision &&
                              onPresentFinalistForApplication &&
                              (app.status === 'EnEntrevistas' ||
                                app.status === 'Referencias' ||
                                app.status === 'TernaFinal' ||
                                app.status === 'OfertaPresentada') && (
                                <button
                                  type="button"
                                  onClick={() => onPresentFinalistForApplication(app.id)}
                                  className="px-2.5 py-1.5 rounded-xl bg-violet-50 text-violet-700 border border-violet-200 text-[11px] font-semibold hover:bg-violet-100"
                                >
                                  Presentar a cliente
                                </button>
                              )}
                            {app.clientDecision && onNavigateToClientDecision && (
                              <button
                                type="button"
                                onClick={() => onNavigateToClientDecision(app.clientDecision!.id)}
                                className="px-2.5 py-1.5 rounded-xl bg-cyan-50 text-cyan-800 border border-cyan-200 text-[11px] font-semibold hover:bg-cyan-100"
                              >
                                Decisión ({app.clientDecision.outcomeDisplayName})
                              </button>
                            )}
                            <button
                              type="button"
                              onClick={() => {
                                if (!isWriteAuthorized) {
                                  onRequireWriteAuth();
                                  return;
                                }
                                onManageApplication(app);
                              }}
                              className="px-3 py-1.5 rounded-xl bg-[#090A1A] text-white text-[11px] font-semibold hover:bg-slate-800"
                            >
                              Evaluar / Cambiar etapa
                            </button>
                          </div>
                        </div>

                        {/* Entrevistas vinculadas a esta postulación específica */}
                        <div className="pt-2.5 border-t border-slate-200/75 space-y-2">
                          <div className="flex items-center justify-between">
                            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">
                              Entrevistas de esta postulación ({app.interviews?.length ?? app.interviewsCount})
                            </span>
                            <span className="text-[10px] text-slate-400">
                              Vacante: {app.jobCode}
                            </span>
                          </div>
                          {!app.interviews || app.interviews.length === 0 ? (
                            <p className="text-[11px] text-slate-400 italic">
                              Sin entrevistas programadas todavía para la vacante {app.jobCode}.
                            </p>
                          ) : (
                            <div className="space-y-1.5">
                              {app.interviews.map((iv) => (
                                <div
                                  key={iv.id}
                                  className="px-3 py-2 rounded-xl bg-white border border-slate-200/80 flex flex-wrap items-center justify-between gap-2"
                                >
                                  <div>
                                    <div className="flex flex-wrap items-center gap-1.5">
                                      <span className="font-mono font-bold text-slate-800 text-[11px]">
                                        Ronda #{iv.roundNumber}
                                      </span>
                                      <span className="font-semibold text-slate-700 text-[11px]">
                                        {iv.interviewType}
                                      </span>
                                      <span
                                        className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${
                                          iv.isNoShow
                                            ? 'bg-orange-50 text-orange-800 border-orange-200'
                                            : iv.status === 'Completada'
                                            ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                                            : iv.status === 'Cancelada'
                                            ? 'bg-rose-50 text-rose-700 border-rose-200'
                                            : iv.isOverduePending
                                            ? 'bg-amber-50 text-amber-800 border-amber-300'
                                            : 'bg-indigo-50 text-indigo-700 border-indigo-200'
                                        }`}
                                      >
                                        {iv.statusDisplayName}
                                      </span>
                                      {iv.hasTemporalAnomaly && (
                                        <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-amber-50 text-amber-800 border border-amber-300">
                                          Excluida BPM
                                        </span>
                                      )}
                                    </div>
                                    <p className="text-[11px] text-slate-500 mt-0.5">
                                      Programada: {formatCostaRicaDateTime(iv.scheduledAtCostaRica)}
                                      {iv.completedAtCostaRica
                                        ? ` · Realizada: ${formatCostaRicaDateTime(
                                            iv.completedAtCostaRica
                                          )}`
                                        : ''}{' '}
                                      · {iv.interviewerName} · {iv.modalityDisplayName} · Resultado:{' '}
                                      <strong>{iv.resultOutcomeDisplayName || 'Pendiente'}</strong>
                                    </p>
                                  </div>
                                  {onNavigateToInterview && (
                                    <button
                                      type="button"
                                      onClick={() => onNavigateToInterview(iv.id)}
                                      className="text-[11px] font-bold text-[#4F46E5] hover:underline shrink-0"
                                    >
                                      Expediente entrevista →
                                    </button>
                                  )}
                                </div>
                              ))}
                            </div>
                          )}
                        </div>

                        {/* Historial de presentación al cliente y decisión por postulación */}
                        {app.clientDecision && (
                          <div className="pt-2.5 border-t border-slate-200/75">
                            <div className="px-3 py-2.5 rounded-xl bg-indigo-50/45 border border-indigo-200/80 flex flex-wrap items-center justify-between gap-2">
                              <div>
                                <div className="flex flex-wrap items-center gap-1.5">
                                  <span className="font-mono font-bold text-indigo-800 text-[11px]">
                                    {app.clientDecision.decisionCode}
                                  </span>
                                  <span className="px-2 py-0.5 rounded-full bg-white border border-indigo-200 text-[10px] font-bold text-indigo-800">
                                    {app.clientDecision.outcomeDisplayName}
                                  </span>
                                  <span
                                    className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${
                                      app.clientDecision.isOverdue
                                        ? 'bg-rose-100 text-rose-800 border-rose-200'
                                        : app.clientDecision.slaAlertCode === 'ProximoAVencer'
                                        ? 'bg-amber-100 text-amber-800 border-amber-300'
                                        : 'bg-emerald-50 text-emerald-800 border-emerald-200'
                                    }`}
                                  >
                                    {app.clientDecision.slaAlertDisplayName}
                                  </span>
                                </div>
                                <p className="text-[11px] text-slate-600 mt-0.5">
                                  Cliente: <strong>{app.clientName}</strong> · Presentado:{' '}
                                  {formatCostaRicaDateTime(app.clientDecision.presentedAtUtc)} ·
                                  Límite:{' '}
                                  {formatCostaRicaDateTime(app.clientDecision.decisionDeadlineUtc)}
                                  {app.clientDecision.decisionDateUtc
                                    ? ` · Respuesta: ${formatCostaRicaDateTime(
                                        app.clientDecision.decisionDateUtc
                                      )}`
                                    : ''}{' '}
                                  · Espera:{' '}
                                  <strong>
                                    {app.clientDecision.observedWaitMinutes != null
                                      ? `${app.clientDecision.observedWaitMinutes} min`
                                      : 'Sin datos suficientes'}
                                  </strong>
                                </p>
                              </div>
                              {onNavigateToClientDecision && (
                                <button
                                  type="button"
                                  onClick={() => onNavigateToClientDecision(app.clientDecision!.id)}
                                  className="text-[11px] font-bold text-indigo-700 hover:underline shrink-0"
                                >
                                  Expediente seguimiento →
                                </button>
                              )}
                            </div>
                          </div>
                        )}
                      </div>
                    );
                  })}
                </div>
              )}
            </div>
          )}

          {activeTab === 'evaluations' && (
            <div className="space-y-4">
              {/* Evaluaciones manuales verificables e historial por vacante */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
                <div>
                  <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                    Evaluaciones Manuales frente a Requisitos e Historial de Etapas
                  </h3>
                  <p className="text-[11px] text-slate-500 mt-0.5">
                    Información real almacenada en <code className="font-mono">job_applications</code>{' '}
                    y <code className="font-mono">job_application_histories</code>. Sin calificaciones
                    automáticas inventadas.
                  </p>
                </div>

                {applications.length === 0 ? (
                  <p className="text-xs text-slate-500">
                    No existen evaluaciones porque el candidato aún no participa en procesos de
                    selección.
                  </p>
                ) : (
                  <div className="space-y-3">
                    {applications.map((app) => {
                      const alBadge = getAlignmentBadgeStyle(app.alignmentDecision);
                      return (
                        <div
                          key={app.id}
                          className="p-4 rounded-xl bg-slate-50 border border-slate-200/80 space-y-2 text-xs"
                        >
                          <div className="flex flex-wrap items-center justify-between gap-2">
                            <span className="font-bold text-slate-900">
                              {app.jobCode} — {app.jobTitle} ({app.clientName})
                            </span>
                            <span
                              className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[10px] font-semibold border ${alBadge.pill}`}
                            >
                              <span className={`w-1.5 h-1.5 rounded-full ${alBadge.dot}`} />
                              {app.alignmentDecisionDisplayName}
                            </span>
                          </div>

                          {app.reviewedByName && (
                            <p className="text-[11px] text-slate-500">
                              Revisor operativo: <strong>{app.reviewedByName}</strong>
                              {app.reviewedAtDate ? ` · Fecha: ${app.reviewedAtDate}` : ''}
                            </p>
                          )}

                          {app.experienceNotes && (
                            <p className="text-slate-700">
                              <strong>Experiencia:</strong> {app.experienceNotes}
                            </p>
                          )}
                          {app.skillsEvaluation && (
                            <p className="text-slate-700">
                              <strong>Competencias:</strong> {app.skillsEvaluation}
                            </p>
                          )}
                          {app.observations && (
                            <p className="text-slate-600">
                              <strong>Observaciones:</strong> {app.observations}
                            </p>
                          )}
                          {app.discardReason && (
                            <p className="text-rose-700 font-medium">
                              <strong>Motivo de descarte:</strong> {app.discardReason}
                            </p>
                          )}

                          {app.stageHistories.length > 0 && (
                            <div className="pt-2 border-t border-slate-200/70 space-y-1">
                              <span className="text-[10px] font-bold uppercase text-slate-400 block">
                                Trazabilidad de etapas ({app.stageHistories.length})
                              </span>
                              {app.stageHistories.map((h) => (
                                <div
                                  key={h.id}
                                  className="text-[11px] text-slate-600 flex flex-wrap justify-between gap-1"
                                >
                                  <span>
                                    •{' '}
                                    <strong>
                                      {h.previousStatusDisplayName
                                        ? `${h.previousStatusDisplayName} → ${h.stageName}`
                                        : h.stageName}
                                    </strong>
                                    {h.notes ? ` — ${h.notes}` : ''}
                                  </span>
                                  <span className="font-mono text-[10px] text-slate-400">
                                    {formatCrDateTime(h.changedAtCostaRica)}
                                  </span>
                                </div>
                              ))}
                            </div>
                          )}
                        </div>
                      );
                    })}
                  </div>
                )}
              </div>

              {/* Bitácora en audit_logs */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3">
                <div>
                  <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                    Bitácora de Auditoría Relacionada (<code className="font-mono">audit_logs</code>:{' '}
                    {auditTrail.length})
                  </h3>
                  <p className="text-[11px] text-slate-500 mt-0.5">{auditScopeNote}</p>
                </div>

                {auditTrail.length === 0 ? (
                  <div className="p-3.5 rounded-xl bg-amber-50/70 border border-amber-200 text-xs text-amber-900">
                    Sin eventos interactivos nuevos en <code className="font-mono">audit_logs</code>{' '}
                    para <span className="font-mono font-semibold">{candidate.candidateCode}</span>.
                  </div>
                ) : (
                  <div className="space-y-2">
                    {auditTrail.map((log) => (
                      <div
                        key={log.id}
                        className="p-3 rounded-xl bg-slate-50 border border-slate-200/80 text-xs space-y-0.5"
                      >
                        <div className="flex flex-wrap items-center justify-between gap-2">
                          <span className="font-bold text-slate-900">{log.action}</span>
                          <span className="font-mono text-[10px] text-slate-500">
                            {formatCrDateTime(log.timestampCostaRica)}
                          </span>
                        </div>
                        {log.details && <p className="text-slate-600">{log.details}</p>}
                        <p className="text-[10px] text-slate-400">
                          Actor: {log.performedBy} ({log.actorType})
                        </p>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
