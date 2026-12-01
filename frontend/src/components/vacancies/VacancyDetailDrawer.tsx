import React, { useEffect, useState } from 'react';
import {
  ReopenVacancyPayload,
  TransitionVacancyStatusPayload,
  VacancyApplicationSummary,
  VacancyDetail,
  VacancyStatusCode,
  VacancyStatusDefinition,
} from '../../types/vacancies';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';
import { getAlignmentBadgeStyle } from '../candidates/ApplicationEvaluationAndStageModal';
import { getStageBadgeStyle } from '../candidates/CandidateDetailDrawer';
import { formatCostaRicaDateTime } from '../interviews/costaRicaDateFormat';

interface VacancyDetailDrawerProps {
  detail: VacancyDetail;
  statusDefinitions: VacancyStatusDefinition[];
  isWriteAuthorized: boolean;
  onRequireWriteAuth: () => void;
  onEditVacancy: () => void;
  onTransitionStatus: (payload: TransitionVacancyStatusPayload) => Promise<void>;
  onReopenVacancy: (payload: ReopenVacancyPayload) => Promise<void>;
  onOpenCreateApplication?: () => void;
  onManageApplication?: (app: VacancyApplicationSummary) => void;
  onNavigateToCandidate?: (candidateId: number) => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToService?: (serviceId: number) => void;
  onNavigateToContract?: (contractId: number) => void;
  onNavigateToInterview?: (interviewId: number) => void;
  onScheduleInterviewForApplication?: (applicationId: number) => void;
  onNavigateToClientDecision?: (decisionId: number) => void;
  onPresentFinalistForApplication?: (applicationId: number) => void;
  onClose: () => void;
}

export function getVacancyStatusStyle(status: string): {
  pill: string;
  dot: string;
} {
  switch (status) {
    case 'Activa':
      return {
        pill: 'bg-emerald-50 text-emerald-700 border-emerald-200',
        dot: 'bg-emerald-500',
      };
    case 'EnEvaluacion':
      return {
        pill: 'bg-[#EEF2FF] text-[#4F46E5] border-indigo-200',
        dot: 'bg-[#6366F1]',
      };
    case 'Borrador':
      return {
        pill: 'bg-amber-50 text-amber-800 border-amber-200',
        dot: 'bg-amber-500',
      };
    case 'Cerrada':
      return {
        pill: 'bg-slate-100 text-slate-700 border-slate-300',
        dot: 'bg-slate-500',
      };
    case 'Cancelada':
      return {
        pill: 'bg-rose-50 text-rose-700 border-rose-200',
        dot: 'bg-rose-500',
      };
    default:
      return {
        pill: 'bg-slate-100 text-slate-600 border-slate-200',
        dot: 'bg-slate-400',
      };
  }
}

export function getVacancyPriorityStyle(priority: string): {
  pill: string;
  dot: string;
} {
  switch (priority) {
    case 'Critica':
      return {
        pill: 'bg-rose-50 text-rose-700 border-rose-200',
        dot: 'bg-rose-500',
      };
    case 'Alta':
      return {
        pill: 'bg-amber-50 text-amber-800 border-amber-200',
        dot: 'bg-amber-500',
      };
    case 'Media':
      return {
        pill: 'bg-sky-50 text-sky-700 border-sky-200',
        dot: 'bg-sky-500',
      };
    default:
      return {
        pill: 'bg-slate-100 text-slate-600 border-slate-200',
        dot: 'bg-slate-400',
      };
  }
}

function formatCrDate(iso?: string | null): string {
  if (!iso) return 'No definida';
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

export const VacancyDetailDrawer: React.FC<VacancyDetailDrawerProps> = ({
  detail,
  statusDefinitions,
  isWriteAuthorized,
  onRequireWriteAuth,
  onEditVacancy,
  onTransitionStatus,
  onReopenVacancy,
  onOpenCreateApplication,
  onManageApplication,
  onNavigateToCandidate,
  onNavigateToClient,
  onNavigateToService,
  onNavigateToContract,
  onNavigateToInterview,
  onScheduleInterviewForApplication,
  onNavigateToClientDecision,
  onPresentFinalistForApplication,
  onClose,
}) => {
  const { vacancy, applications, auditTrail, auditScopeNote } = detail;

  const [activeTab, setActiveTab] = useState<'summary' | 'applications' | 'history'>('summary');
  const [targetStatus, setTargetStatus] = useState<VacancyStatusCode | ''>(
    vacancy.allowedNextStatuses[0] ?? ''
  );
  const [transitionNotes, setTransitionNotes] = useState('');
  const [reopeningReason, setReopeningReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null
  );

  useEffect(() => {
    setTargetStatus(vacancy.allowedNextStatuses[0] ?? '');
    setTransitionNotes('');
    setReopeningReason('');
  }, [vacancy.id, vacancy.status, vacancy.allowedNextStatuses]);

  const statusBadge = getVacancyStatusStyle(vacancy.status);
  const priorityBadge = getVacancyPriorityStyle(vacancy.priority);
  const requiresTransitionNotes =
    targetStatus === 'Cerrada' || targetStatus === 'Cancelada';

  const handleTransitionSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    if (!targetStatus) {
      setFeedback({ type: 'error', text: 'Seleccione un estado destino válido.' });
      return;
    }
    if (requiresTransitionNotes && transitionNotes.trim().length < 5) {
      setFeedback({
        type: 'error',
        text: 'Ingrese una justificación o nota operativa (mínimo 5 caracteres) para cerrar o cancelar.',
      });
      return;
    }

    setBusy(true);
    setFeedback(null);
    try {
      await onTransitionStatus({
        targetStatus,
        notes: transitionNotes.trim() || undefined,
      });
      const def = statusDefinitions.find((s) => s.code === targetStatus);
      setTransitionNotes('');
      setFeedback({
        type: 'success',
        text: `Estado actualizado a «${def?.displayName ?? targetStatus}» y persistido en PostgreSQL.`,
      });
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'No fue posible cambiar el estado de la vacante.',
      });
    } finally {
      setBusy(false);
    }
  };

  const handleReopenSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    if (reopeningReason.trim().length < 5) {
      setFeedback({
        type: 'error',
        text: 'Indique el motivo formal de reapertura (mínimo 5 caracteres).',
      });
      return;
    }

    setBusy(true);
    setFeedback(null);
    try {
      await onReopenVacancy({ reopeningReason: reopeningReason.trim() });
      setReopeningReason('');
      setFeedback({
        type: 'success',
        text: 'Vacante reabierta formalmente en estado «Activa» y registrada en auditoría.',
      });
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'No fue posible reabrir la vacante.',
      });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-[#090A1A]/60 backdrop-blur-sm">
      <div className="bg-white w-full max-w-2xl h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Cabecera corporativa azul noche */}
        <div className="px-6 pt-6 pb-4 bg-[#090A1A] text-white border-b border-slate-800 shrink-0">
          <div className="flex items-start justify-between gap-4">
            <div className="space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300 border border-white/10">
                  {vacancy.jobCode}
                </span>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-white/10 text-white border border-white/15">
                  <span className={`w-2 h-2 rounded-full ${statusBadge.dot}`} />
                  {vacancy.statusDisplayName}
                </span>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-white/10 text-slate-200 border border-white/15">
                  <span className={`w-2 h-2 rounded-full ${priorityBadge.dot}`} />
                  Prioridad {vacancy.priorityDisplayName}
                </span>
                {vacancy.isBaselineBti29 ? (
                  <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-sky-500/20 text-sky-300 border border-sky-400/30">
                    Línea Base BTI29
                  </span>
                ) : (
                  vacancy.isSyntheticData && (
                    <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                      Dato Simulado
                    </span>
                  )
                )}
              </div>

              <h2 className="text-lg sm:text-xl font-bold tracking-tight text-white">
                {vacancy.title}
              </h2>
              <p className="text-xs text-slate-400">
                Cliente: <strong className="text-slate-200">{vacancy.clientName}</strong> (
                {vacancy.clientCode}) · Plazas: <strong className="text-white">{vacancy.plazasCount}</strong>{' '}
                · Postulaciones: <strong className="text-indigo-300">{vacancy.applicationsCount}</strong>
              </p>
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar expediente de vacante"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>

          {/* Pestañas del Expediente de Vacante */}
          <div className="flex items-center gap-2 mt-5 pt-3 border-t border-slate-800/80">
            <button
              type="button"
              onClick={() => setActiveTab('summary')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all ${
                activeTab === 'summary'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-400 hover:text-white hover:bg-white/5'
              }`}
            >
              Resumen de la vacante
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
              <span>Postulaciones asociadas</span>
              <span className="px-1.5 py-0.2 rounded-full text-[10px] bg-white/15 text-white">
                {applications.length}
              </span>
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('history')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
                activeTab === 'history'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-400 hover:text-white hover:bg-white/5'
              }`}
            >
              <span>Seguimiento e historial</span>
              <span className="px-1.5 py-0.2 rounded-full text-[10px] bg-white/15 text-white">
                {auditTrail.length}
              </span>
            </button>
          </div>
        </div>

        {/* Contenido desplazable */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {feedback && (
            <div
              role="status"
              className={`p-3.5 rounded-xl border text-xs font-medium flex items-center justify-between gap-2 ${
                feedback.type === 'success'
                  ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
                  : 'bg-rose-50 border-rose-200 text-rose-700'
              }`}
            >
              <span>{feedback.text}</span>
              <button
                type="button"
                onClick={() => setFeedback(null)}
                className="text-slate-400 hover:text-slate-600 font-bold"
              >
                ×
              </button>
            </div>
          )}

          {activeTab === 'summary' && (
            <>
              {/* Tarjeta de Plazos en Costa Rica y Avance */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                      Plazos e Indicadores Operativos (Costa Rica · UTC-6)
                    </h3>
                  </div>

                  {vacancy.isEditable && (
                    <button
                      type="button"
                      onClick={() => {
                        if (!isWriteAuthorized) {
                          onRequireWriteAuth();
                          return;
                        }
                        onEditVacancy();
                      }}
                      className="px-3 py-1.5 rounded-xl border border-indigo-200 bg-[#EEF2FF] text-[#4F46E5] text-xs font-semibold hover:bg-indigo-100 transition-colors"
                    >
                      Editar vacante
                    </button>
                  )}
                </div>

                <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-xs">
                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Apertura (CR)
                    </span>
                    <p className="font-bold text-slate-900 mt-0.5">
                      {formatCrDate(vacancy.openedAtCostaRica)}
                    </p>
                    <p className="text-[11px] text-slate-500">
                      {vacancy.elapsedDays} día(s) transcurrido(s)
                    </p>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Meta cobertura
                    </span>
                    <p className="font-bold text-slate-900 mt-0.5">
                      {formatCrDate(vacancy.targetFillDateCostaRica)}
                    </p>
                    <p
                      className={`text-[11px] font-semibold ${
                        vacancy.isOverdue
                          ? 'text-rose-600'
                          : vacancy.isDueSoon
                          ? 'text-amber-700'
                          : 'text-slate-500'
                      }`}
                    >
                      {vacancy.overdueDays > 0
                        ? `${vacancy.overdueDays} día(s) de atraso`
                        : vacancy.remainingDays != null
                        ? `${vacancy.remainingDays} día(s) restante(s)`
                        : vacancy.closedAtCostaRica
                        ? `Cerrada: ${formatCrDate(vacancy.closedAtCostaRica)}`
                        : 'Sin plazo activo'}
                    </p>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Postulaciones
                    </span>
                    <p className="font-bold text-slate-900 mt-0.5">
                      {vacancy.applicationsCount} total
                    </p>
                    <p className="text-[11px] text-slate-500">
                      {vacancy.activeApplicationsCount} en proceso
                      {vacancy.presentedFinalistsCount != null && vacancy.presentedFinalistsCount > 0
                        ? ` · ${vacancy.presentedFinalistsCount} finalista(s) (${
                            vacancy.pendingClientDecisionsCount ?? 0
                          } pend., ${vacancy.approvedClientDecisionsCount ?? 0} aprob.)`
                        : ''}
                    </p>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/70">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Avance embudo
                    </span>
                    <p className="font-bold text-[#4F46E5] mt-0.5">
                      {vacancy.progressPercentage}%
                    </p>
                    <div className="w-full h-1.5 bg-slate-200 rounded-full overflow-hidden mt-1.5">
                      <div
                        className="h-full bg-gradient-to-r from-[#6366F1] to-[#7C3AED]"
                        style={{ width: `${Math.min(100, Math.max(0, vacancy.progressPercentage))}%` }}
                      />
                    </div>
                  </div>
                </div>
              </div>

              {/* Tarjeta de Enlaces Empresariales: Cliente, Servicio y Responsable */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Trazabilidad Empresarial y Responsable Asignado
                </h3>

                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-col justify-between gap-2">
                    <div>
                      <span className="text-[10px] font-bold uppercase text-slate-400 block">
                        Empresa Cliente
                      </span>
                      <p className="font-bold text-slate-900 mt-0.5">{vacancy.clientName}</p>
                      <p className="font-mono text-[11px] text-slate-500">
                        {vacancy.clientCode} · {vacancy.clientIndustry}
                      </p>
                    </div>
                    {onNavigateToClient && (
                      <button
                        type="button"
                        onClick={() => onNavigateToClient(vacancy.clientId)}
                        className="text-left text-[11px] font-semibold text-[#4F46E5] hover:underline"
                      >
                        Abrir expediente cliente →
                      </button>
                    )}
                  </div>

                  <div className="p-3.5 rounded-xl bg-[#EEF2FF]/60 border border-indigo-200/80 flex flex-col justify-between gap-2">
                    <div>
                      <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                        Servicio Contratado
                      </span>
                      {vacancy.serviceId && vacancy.serviceCode ? (
                        <>
                          <p className="font-mono font-bold text-slate-900 mt-0.5">
                            {vacancy.serviceCode}
                          </p>
                          <p className="text-[11px] text-slate-600">
                            {vacancy.serviceStatusDisplayName}
                            {vacancy.contractNumber ? ` · ${vacancy.contractNumber}` : ''}
                          </p>
                        </>
                      ) : (
                        <p className="text-[11px] text-slate-500 mt-1">
                          Posición histórica BTI29 sin orden contractual asociada.
                        </p>
                      )}
                    </div>
                    <div className="flex flex-wrap gap-2">
                      {vacancy.serviceId && onNavigateToService && (
                        <button
                          type="button"
                          onClick={() => onNavigateToService(vacancy.serviceId!)}
                          className="text-left text-[11px] font-semibold text-[#4F46E5] hover:underline"
                        >
                          Ver servicio →
                        </button>
                      )}
                      {vacancy.contractId && onNavigateToContract && (
                        <button
                          type="button"
                          onClick={() => onNavigateToContract(vacancy.contractId!)}
                          className="text-left text-[11px] font-semibold text-emerald-700 hover:underline"
                        >
                          Contrato →
                        </button>
                      )}
                    </div>
                  </div>

                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-col justify-between gap-1">
                    <div>
                      <span className="text-[10px] font-bold uppercase text-slate-400 block">
                        Responsable Reclutamiento
                      </span>
                      <p className="font-bold text-slate-900 mt-0.5">{vacancy.responsibleName}</p>
                      <p className="text-[11px] text-slate-500">
                        {vacancy.responsibleRoleTitle || 'Equipo de Talento'}
                        {vacancy.responsibleMemberCode ? ` · ${vacancy.responsibleMemberCode}` : ''}
                      </p>
                    </div>
                    <span className="text-[11px] text-slate-500">
                      Ubicación: {vacancy.location}
                    </span>
                  </div>
                </div>
              </div>

              {/* Transición de estado o Acción formal de reapertura */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Control de Estado de la Vacante
                </h3>

                {vacancy.canReopen ? (
                  <form onSubmit={handleReopenSubmit} className="space-y-3">
                    <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-xs text-amber-900">
                      Esta vacante se encuentra <strong>{vacancy.statusDisplayName}</strong>
                      {vacancy.closedAtCostaRica
                        ? ` desde el ${formatCrDate(vacancy.closedAtCostaRica)}`
                        : ''}
                      . No se permiten ediciones arbitrarias sin ejecutar una{' '}
                      <strong>reapertura formal</strong> justificada.
                    </div>
                    <div>
                      <label className="block text-xs font-semibold text-slate-700 mb-1">
                        Motivo formal de reapertura *
                      </label>
                      <input
                        type="text"
                        value={reopeningReason}
                        onChange={(e) => setReopeningReason(e.target.value)}
                        placeholder="Ej. Solicitud formal del cliente para cubrir plaza adicional o reemplazo..."
                        className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <button
                      type="submit"
                      disabled={busy}
                      className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-xs hover:opacity-95 disabled:opacity-50"
                    >
                      {busy ? 'Procesando...' : 'Ejecutar Reapertura Formal a «Activa»'}
                    </button>
                  </form>
                ) : (
                  <form onSubmit={handleTransitionSubmit} className="space-y-3">
                    <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                      <div>
                        <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                          Siguiente estado permitido
                        </label>
                        <select
                          value={targetStatus}
                          onChange={(e) => setTargetStatus(e.target.value as VacancyStatusCode)}
                          className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                        >
                          {vacancy.allowedNextStatuses.map((code) => {
                            const def = statusDefinitions.find((s) => s.code === code);
                            return (
                              <option key={code} value={code}>
                                {def?.displayName ?? code}
                              </option>
                            );
                          })}
                        </select>
                      </div>

                      <div className="sm:col-span-2">
                        <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                          Observación o motivo {requiresTransitionNotes ? '(obligatorio *)' : '(opcional)'}
                        </label>
                        <input
                          type="text"
                          value={transitionNotes}
                          onChange={(e) => setTransitionNotes(e.target.value)}
                          placeholder={
                            requiresTransitionNotes
                              ? 'Indique motivo de cierre o cancelación (mín. 5 caracteres)...'
                              : 'Comentario operativo del avance...'
                          }
                          className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                        />
                      </div>
                    </div>

                    <div className="flex justify-end">
                      <button
                        type="submit"
                        disabled={busy || !targetStatus}
                        className="px-4 py-2 rounded-xl bg-[#090A1A] text-white text-xs font-semibold hover:bg-slate-800 disabled:opacity-50 transition-colors"
                      >
                        {busy ? 'Actualizando...' : 'Aplicar cambio de estado'}
                      </button>
                    </div>
                  </form>
                )}
              </div>

              {/* Perfil del Puesto, Banda Salarial y Observaciones */}
              <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4 text-xs">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                    Descripción, Requisitos y Condiciones
                  </h3>
                  {(vacancy.salaryMin != null || vacancy.salaryMax != null) && (
                    <span className="px-2.5 py-1 rounded-lg bg-slate-100 text-slate-700 font-semibold text-[11px]">
                      Banda referencial:{' '}
                      {vacancy.salaryMin != null
                        ? formatMoneyByCurrency(vacancy.salaryMin, vacancy.currency)
                        : '—'}{' '}
                      –{' '}
                      {vacancy.salaryMax != null
                        ? formatMoneyByCurrency(vacancy.salaryMax, vacancy.currency)
                        : '—'}
                    </span>
                  )}
                </div>

                <div>
                  <span className="text-[11px] font-bold text-slate-700 block mb-1">
                    Descripción del puesto
                  </span>
                  <p className="text-slate-600 leading-relaxed whitespace-pre-line">
                    {vacancy.description}
                  </p>
                </div>

                <div className="pt-3 border-t border-slate-100">
                  <span className="text-[11px] font-bold text-slate-700 block mb-1">
                    Requisitos técnicos y experiencia
                  </span>
                  <p className="text-slate-600 leading-relaxed whitespace-pre-line">
                    {vacancy.requirements}
                  </p>
                </div>

                {vacancy.operationalNotes && (
                  <div className="p-3.5 rounded-xl bg-[#EEF2FF]/60 border border-indigo-200/70">
                    <span className="text-[10px] font-bold uppercase text-[#4F46E5] block mb-0.5">
                      Observaciones operativas de reclutamiento
                    </span>
                    <p className="text-slate-700 leading-relaxed">{vacancy.operationalNotes}</p>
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
                    Postulaciones Asociadas en PostgreSQL ({applications.length})
                  </h3>
                  <p className="text-[11px] text-slate-500 mt-0.5">
                    Gestión integrada con <code className="font-mono">candidates</code>,{' '}
                    <code className="font-mono">job_applications</code>,{' '}
                    <code className="font-mono">selection_stages</code> e{' '}
                    <code className="font-mono">interviews</code> (pendientes:{' '}
                    {applications.reduce(
                      (acc, a) =>
                        acc + (a.interviews?.filter((i) => i.isPendingExecution).length ?? 0),
                      0
                    )}{' '}
                    · realizadas:{' '}
                    {applications.reduce(
                      (acc, a) =>
                        acc + (a.interviews?.filter((i) => i.status === 'Completada').length ?? 0),
                      0
                    )}
                    ).
                  </p>
                </div>

                {(vacancy.status === 'Activa' || vacancy.status === 'EnEvaluacion') &&
                  onOpenCreateApplication && (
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
                      + Postular candidato
                    </button>
                  )}
              </div>

              {applications.length === 0 ? (
                <div className="p-5 rounded-xl bg-slate-50 border border-slate-200/80 text-center text-xs text-slate-500">
                  Esta vacante aún no registra postulaciones asociadas en{' '}
                  <code className="font-mono">job_applications</code>. Utilice{' '}
                  <strong>+ Postular candidato</strong> para vincular perfiles disponibles.
                </div>
              ) : (
                <div className="space-y-3">
                  {applications.map((app) => {
                    const stBadge = getStageBadgeStyle(app.stageCode);
                    const alBadge = getAlignmentBadgeStyle(app.alignmentDecision);

                    return (
                      <div
                        key={app.id}
                        className="p-4 rounded-2xl bg-slate-50/90 border border-slate-200/80 space-y-2.5 text-xs"
                      >
                        <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-2">
                          <div className="space-y-0.5">
                            <div className="flex flex-wrap items-center gap-2">
                              <span className="font-mono text-[10px] px-1.5 py-0.5 rounded bg-white border border-slate-200 text-slate-600">
                                {app.candidateCode}
                              </span>
                              <span className="font-bold text-slate-900">
                                {app.candidateFullName}
                              </span>
                              {app.isBaselineBti29 && (
                                <span className="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-sky-100 text-sky-800">
                                  Base BTI29
                                </span>
                              )}
                            </div>
                            <p className="text-[11px] text-slate-500">
                              {app.candidateHeadline || app.candidateEmail} · Postulación:{' '}
                              {formatCrDate(app.applicationDateCostaRica)} · Entrevistas:{' '}
                              {app.interviewsCount}
                            </p>
                            {app.candidateSkills && (
                              <p className="text-[11px] text-slate-600">
                                <strong>Competencias:</strong> {app.candidateSkills}
                              </p>
                            )}
                            {app.skillsEvaluation && (
                              <p className="text-[11px] text-slate-700">
                                <strong>Evaluación manual:</strong> {app.skillsEvaluation}
                              </p>
                            )}
                            {app.discardReason && (
                              <p className="text-[11px] text-rose-600 font-medium">
                                Motivo descarte: {app.discardReason}
                              </p>
                            )}
                          </div>

                          <span
                            className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-semibold border shrink-0 ${stBadge.pill}`}
                          >
                            <span className={`w-1.5 h-1.5 rounded-full ${stBadge.dot}`} />
                            {app.stageName} ({app.stageProgressPercentage}%)
                          </span>
                        </div>

                        <div className="flex flex-wrap items-center justify-between gap-2 pt-2 border-t border-slate-200/70">
                          <div className="flex flex-wrap items-center gap-2">
                            <span
                              className={`inline-flex items-center gap-1.5 px-2 py-0.5 rounded-full text-[10px] font-semibold border ${alBadge.pill}`}
                            >
                              <span className={`w-1.5 h-1.5 rounded-full ${alBadge.dot}`} />
                              {app.alignmentDecisionDisplayName}
                            </span>

                            {onNavigateToCandidate && (
                              <button
                                type="button"
                                onClick={() => onNavigateToCandidate(app.candidateId)}
                                className="text-[11px] font-semibold text-[#4F46E5] hover:underline"
                              >
                                Expediente candidato →
                              </button>
                            )}
                          </div>

                          <div className="flex flex-wrap items-center gap-1.5">
                            {onScheduleInterviewForApplication &&
                              app.status !== 'Contratado' && app.status !== 'Descartado' &&
                              (vacancy.status === 'Activa' || vacancy.status === 'EnEvaluacion') && (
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
                                app.status === 'OfertaPresentada') &&
                              (vacancy.status === 'Activa' || vacancy.status === 'EnEvaluacion') && (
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
                            {onManageApplication && (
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
                            )}
                          </div>
                        </div>

                        {/* Entrevistas del candidato postulado en esta vacante */}
                        <div className="pt-2 border-t border-slate-200/70 space-y-1.5">
                          <div className="flex items-center justify-between">
                            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">
                              Entrevistas en esta vacante ({app.interviews?.length ?? app.interviewsCount})
                            </span>
                            {app.interviews && app.interviews.length > 0 && (
                              <span className="text-[10px] text-slate-500">
                                Pendientes: {app.interviews.filter((i) => i.isPendingExecution).length} ·
                                Realizadas: {app.interviews.filter((i) => i.status === 'Completada').length}
                              </span>
                            )}
                          </div>
                          {!app.interviews || app.interviews.length === 0 ? (
                            <p className="text-[11px] text-slate-400 italic">
                              Sin entrevistas registradas para este candidato en la vacante.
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
                                      · {iv.interviewerName} · Resultado:{' '}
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

                        {/* Presentación al cliente y decisión asociada en esta vacante */}
                        {app.clientDecision && (
                          <div className="pt-2 border-t border-slate-200/70">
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
                                  Presentado:{' '}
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

          {activeTab === 'history' && (
            <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
              <div>
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Seguimiento e Historial Real (<code className="font-mono">audit_logs</code>)
                </h3>
                <p className="text-[11px] text-slate-500 mt-1 leading-relaxed">
                  {auditScopeNote}
                </p>
              </div>

              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs grid grid-cols-1 sm:grid-cols-3 gap-2">
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Creación registro
                  </span>
                  <span className="font-semibold text-slate-800">
                    {formatCrDateTime(vacancy.createdAtCostaRica)}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Última modificación
                  </span>
                  <span className="font-semibold text-slate-800">
                    {formatCrDateTime(vacancy.updatedAtCostaRica)}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Fecha cierre
                  </span>
                  <span className="font-semibold text-slate-800">
                    {formatCrDateTime(vacancy.closedAtCostaRica)}
                  </span>
                </div>
              </div>

              {auditTrail.length === 0 ? (
                <div className="p-4 rounded-xl bg-amber-50/70 border border-amber-200 text-xs text-amber-900">
                  Sin eventos interactivos adicionales en <code className="font-mono">audit_logs</code>{' '}
                  para <span className="font-mono font-semibold">{vacancy.jobCode}</span>. No se
                  simulan ni fabrican eventos históricos inexistentes.
                </div>
              ) : (
                <div className="space-y-2.5">
                  {auditTrail.map((log) => (
                    <div
                      key={log.id}
                      className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs space-y-1"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <span className="font-bold text-slate-900">{log.action}</span>
                        <span className="font-mono text-[11px] text-slate-500">
                          {formatCrDateTime(log.timestampCostaRica)}
                        </span>
                      </div>
                      {log.details && (
                        <p className="text-slate-600 leading-relaxed">{log.details}</p>
                      )}
                      <p className="text-[10px] text-slate-400">
                        Actor: {log.performedBy} ({log.actorType})
                      </p>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
