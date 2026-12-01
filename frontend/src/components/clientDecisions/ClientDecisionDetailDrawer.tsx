import React, { useState } from 'react';
import { ClientDecisionDetail, ClientDecisionListItem } from '../../types/clientDecisions';
import { ClientDecisionOperationType } from './ClientDecisionOperationsModal';
import {
  formatCostaRicaDateTime,
  formatCostaRicaDateTimeLong,
} from '../interviews/costaRicaDateFormat';

interface ClientDecisionDetailDrawerProps {
  detail: ClientDecisionDetail | null;
  loading: boolean;
  onClose: () => void;
  onTriggerOperation: (
    operation: ClientDecisionOperationType,
    decision: ClientDecisionListItem
  ) => void;
  onOpenClient?: (clientId: number) => void;
  onOpenVacancy?: (vacancyId: number) => void;
  onOpenCandidate?: (candidateId: number) => void;
  onOpenInterview?: (interviewId: number) => void;
}

type DrawerTab =
  | 'resumen'
  | 'presentacion'
  | 'decision'
  | 'seguimiento'
  | 'bpm'
  | 'auditoria';

export function getSlaBadgeClasses(slaAlertCode: string): string {
  switch (slaAlertCode) {
    case 'Vencido':
      return 'bg-rose-100 text-rose-800 border-rose-200';
    case 'ProximoAVencer':
      return 'bg-amber-100 text-amber-800 border-amber-300';
    case 'EnPlazo':
      return 'bg-sky-100 text-sky-800 border-sky-200';
    case 'RespondidoEnPlazo':
      return 'bg-emerald-100 text-emerald-800 border-emerald-200';
    case 'RespondidoFueraDePlazo':
      return 'bg-orange-100 text-orange-800 border-orange-200';
    default:
      return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}

export function getOutcomeBadgeClasses(outcomeCode: string): string {
  switch (outcomeCode) {
    case 'Aceptado':
      return 'bg-emerald-100 text-emerald-800 border-emerald-200';
    case 'Rechazado':
      return 'bg-rose-100 text-rose-800 border-rose-200';
    case 'SolicitaInformacion':
    case 'SolicitaEvaluacion':
    case 'EnEspera':
      return 'bg-violet-100 text-violet-800 border-violet-200';
    case 'CanceladoRetirado':
      return 'bg-slate-200 text-slate-800 border-slate-300';
    default:
      return 'bg-indigo-100 text-indigo-800 border-indigo-200';
  }
}

export const ClientDecisionDetailDrawer: React.FC<ClientDecisionDetailDrawerProps> = ({
  detail,
  loading,
  onClose,
  onTriggerOperation,
  onOpenClient,
  onOpenVacancy,
  onOpenCandidate,
  onOpenInterview,
}) => {
  const [activeTab, setActiveTab] = useState<DrawerTab>('resumen');

  if (!detail && !loading) return null;

  const decision = detail?.decision;
  const timings = detail?.observedTimings;

  return (
    <div className="fixed inset-0 z-40 flex justify-end bg-slate-900/45 backdrop-blur-[2px]">
      <div className="bg-white w-full max-w-3xl h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Encabezado del expediente */}
        <div className="px-6 py-5 bg-gradient-to-r from-[#0F172A] via-[#1E293B] to-[#312E81] text-white shrink-0">
          {loading || !decision ? (
            <div className="py-4 text-xs text-slate-300">
              Cargando expediente de seguimiento desde PostgreSQL...
            </div>
          ) : (
            <>
              <div className="flex items-start justify-between gap-4">
                <div className="space-y-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="px-2.5 py-0.5 rounded-full bg-indigo-500/30 border border-indigo-300/30 text-[11px] font-bold uppercase tracking-wider text-indigo-100">
                      {decision.decisionCode}
                    </span>
                    <span
                      className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${getOutcomeBadgeClasses(
                        decision.outcomeCode
                      )}`}
                    >
                      {decision.outcomeDisplayName}
                    </span>
                    <span
                      className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${getSlaBadgeClasses(
                        decision.slaAlertCode
                      )}`}
                    >
                      {decision.slaAlertDisplayName}
                    </span>
                    {decision.isBaselineBti29 && (
                      <span className="px-2 py-0.5 rounded-full bg-cyan-500/25 border border-cyan-300/30 text-[10px] font-bold text-cyan-100">
                        Línea base BTI29
                      </span>
                    )}
                    {decision.isSyntheticData && (
                      <span className="px-2 py-0.5 rounded-full bg-slate-700/80 border border-slate-500 text-[10px] font-semibold text-slate-200">
                        Dato sintético
                      </span>
                    )}
                  </div>

                  <h2 className="text-xl font-extrabold tracking-tight text-white">
                    {decision.candidateFullName}{' '}
                    <span className="text-slate-300 font-semibold text-sm">
                      ({decision.candidateCode})
                    </span>
                  </h2>
                  <p className="text-xs text-slate-300">
                    Postulación #{decision.jobApplicationId} →{' '}
                    <span className="font-semibold text-white">
                      {decision.jobCode} · {decision.jobTitle}
                    </span>{' '}
                    · Cliente: <span className="font-semibold text-cyan-200">{decision.clientName}</span>
                  </p>
                </div>

                <button
                  type="button"
                  onClick={onClose}
                  className="px-2.5 py-1.5 rounded-lg bg-white/10 hover:bg-white/20 text-white text-xs font-bold"
                >
                  Cerrar ✕
                </button>
              </div>

              {/* Barra de navegación cruzada y acciones operativas */}
              <div className="mt-4 pt-3 border-t border-white/15 flex flex-wrap items-center justify-between gap-2">
                <div className="flex flex-wrap items-center gap-1.5">
                  {onOpenClient && (
                    <button
                      type="button"
                      onClick={() => onOpenClient(decision.clientId)}
                      className="px-2.5 py-1 rounded-lg bg-white/10 hover:bg-white/20 text-[11px] font-semibold text-slate-100"
                    >
                      Ir a Cliente ({decision.clientCode})
                    </button>
                  )}
                  {onOpenVacancy && (
                    <button
                      type="button"
                      onClick={() => onOpenVacancy(decision.jobPositionId)}
                      className="px-2.5 py-1 rounded-lg bg-white/10 hover:bg-white/20 text-[11px] font-semibold text-slate-100"
                    >
                      Ir a Vacante ({decision.jobCode})
                    </button>
                  )}
                  {onOpenCandidate && (
                    <button
                      type="button"
                      onClick={() => onOpenCandidate(decision.candidateId)}
                      className="px-2.5 py-1 rounded-lg bg-white/10 hover:bg-white/20 text-[11px] font-semibold text-slate-100"
                    >
                      Ficha Candidato / Postulación #{decision.jobApplicationId}
                    </button>
                  )}
                </div>

                <div className="flex flex-wrap items-center gap-1.5">
                  <button
                    type="button"
                    onClick={() => onTriggerOperation('followup', decision)}
                    className="px-3 py-1.5 rounded-lg bg-white/15 hover:bg-white/25 text-white text-xs font-bold"
                  >
                    + Seguimiento
                  </button>
                  {!decision.isDefinitiveDecision && (
                    <button
                      type="button"
                      onClick={() => onTriggerOperation('deadline', decision)}
                      className="px-3 py-1.5 rounded-lg bg-amber-500/25 hover:bg-amber-500/35 border border-amber-300/30 text-amber-100 text-xs font-bold"
                    >
                      Fecha compromiso
                    </button>
                  )}
                  <button
                    type="button"
                    onClick={() => onTriggerOperation('decision', decision)}
                    className="px-3 py-1.5 rounded-lg bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95"
                  >
                    {decision.isDefinitiveDecision
                      ? 'Rectificar decisión'
                      : 'Registrar decisión cliente'}
                  </button>
                </div>
              </div>
            </>
          )}
        </div>

        {/* Pestañas del expediente */}
        {decision && (
          <div className="px-6 bg-slate-50 border-b border-slate-200 flex items-center gap-1 overflow-x-auto shrink-0">
            {(
              [
                { id: 'resumen', label: 'Resumen del caso' },
                { id: 'presentacion', label: 'Presentación' },
                { id: 'decision', label: 'Decisión del cliente' },
                {
                  id: 'seguimiento',
                  label: `Seguimientos (${detail?.followUpTimeline.length ?? 0})`,
                },
                { id: 'bpm', label: 'Tiempos BPM' },
                { id: 'auditoria', label: `Auditoría (${detail?.auditTrail.length ?? 0})` },
              ] as { id: DrawerTab; label: string }[]
            ).map((tab) => (
              <button
                key={tab.id}
                type="button"
                onClick={() => setActiveTab(tab.id)}
                className={`px-3 py-3 text-xs font-bold border-b-2 whitespace-nowrap transition-colors ${
                  activeTab === tab.id
                    ? 'border-indigo-600 text-indigo-700'
                    : 'border-transparent text-slate-500 hover:text-slate-800'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>
        )}

        {/* Contenido scrollable */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-slate-50/40">
          {decision && decision.hasTemporalAnomaly && (
            <div className="p-4 rounded-xl bg-amber-50 border border-amber-300 text-amber-950 text-xs space-y-1">
              <p className="font-bold">
                Anomalía temporal histórica identificada ({decision.temporalAnomalyCode})
              </p>
              <p>{decision.temporalAnomalySummary}</p>
            </div>
          )}

          {decision && activeTab === 'resumen' && (
            <div className="space-y-5">
              {/* Trazabilidad diferenciada de las 6 instancias del proceso */}
              <div className="bg-white rounded-xl border border-slate-200 p-4 space-y-3">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Separación Formal de Instancias del Proceso
                </h3>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-3 text-xs">
                  <div className="p-3 rounded-lg bg-slate-50 border border-slate-200/80">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      1. Evaluación interna del reclutador
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.applicationAlignmentDisplayName}
                    </span>
                    <span className="text-[11px] text-slate-500">
                      Revisor: {decision.applicationReviewedBy || 'Equipo Agile Talent'}
                    </span>
                  </div>

                  <div className="p-3 rounded-lg bg-slate-50 border border-slate-200/80">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      2. Recomendación de entrevistas ({detail?.relatedInterviews.length ?? 0})
                    </span>
                    {detail?.relatedInterviews.length ? (
                      <div className="mt-0.5 space-y-1">
                        {detail.relatedInterviews.slice(0, 2).map((iv) => (
                          <div
                            key={iv.id}
                            className="flex items-center justify-between gap-2 text-[11px]"
                          >
                            <span className="font-semibold text-slate-800">
                              INT-{String(iv.id).padStart(4, '0')} · {iv.resultOutcomeDisplayName}
                            </span>
                            {onOpenInterview && (
                              <button
                                type="button"
                                onClick={() => onOpenInterview(iv.id)}
                                className="text-indigo-600 font-bold hover:underline"
                              >
                                Ver
                              </button>
                            )}
                          </div>
                        ))}
                      </div>
                    ) : (
                      <span className="text-slate-500 block mt-0.5">
                        Sin entrevistas registradas en esta postulación
                      </span>
                    )}
                  </div>

                  <div className="p-3 rounded-lg bg-indigo-50/50 border border-indigo-200/70">
                    <span className="text-[10px] font-bold uppercase text-indigo-500 block">
                      3. Presentación al cliente
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {formatCostaRicaDateTime(decision.presentedAtUtc)}
                    </span>
                    <span className="text-[11px] text-slate-600">
                      Coordinó: {decision.responsibleName} ({decision.presentationChannelDisplayName})
                    </span>
                  </div>

                  <div className="p-3 rounded-lg bg-indigo-50/50 border border-indigo-200/70">
                    <span className="text-[10px] font-bold uppercase text-indigo-500 block">
                      4. Decisión formal comunicada por el cliente
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.outcomeDisplayName}
                    </span>
                    <span className="text-[11px] text-slate-600">
                      {decision.decisionDateUtc
                        ? `Respondido: ${formatCostaRicaDateTime(decision.decisionDateUtc)}`
                        : `Límite SLA: ${formatCostaRicaDateTime(decision.decisionDeadlineUtc)}`}
                    </span>
                  </div>

                  <div className="p-3 rounded-lg bg-slate-50 border border-slate-200/80">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      5. Etapa administrativa de la postulación
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.applicationStatusDisplayName} (
                      {decision.applicationProgressPercentage}%)
                    </span>
                    <span className="text-[11px] text-slate-500">
                      Postulación #{decision.jobApplicationId}
                    </span>
                  </div>

                  <div className="p-3 rounded-lg bg-slate-50 border border-slate-200/80">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      6. Estado de vacante y cierre formal
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      Vacante {decision.jobStatusDisplayName}
                    </span>
                    <span className="text-[11px] text-slate-500">
                      La contratación y el cierre de vacante son actos formales separados.
                    </span>
                  </div>
                </div>
              </div>

              {/* Próxima acción y vencimiento */}
              <div className="bg-white rounded-xl border border-slate-200 p-4 grid grid-cols-1 md:grid-cols-3 gap-4 text-xs">
                <div>
                  <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                    Tiempo de espera observado
                  </span>
                  <span className="text-sm font-extrabold text-slate-900 block mt-1">
                    {decision.observedWaitDisplay}
                  </span>
                  <span className="text-[11px] text-slate-500 block">
                    {decision.deadlineVarianceDisplay}
                  </span>
                </div>
                <div className="md:col-span-2">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                    Próxima acción de seguimiento
                  </span>
                  <span className="font-bold text-slate-900 block mt-1">
                    {decision.nextAction}
                  </span>
                  <span className="text-[11px] text-slate-500 block mt-0.5">
                    Responsable interno: {decision.responsibleName}
                  </span>
                </div>
              </div>

              {/* Entrevistas relacionadas */}
              <div className="bg-white rounded-xl border border-slate-200 p-4 space-y-3">
                <div className="flex items-center justify-between">
                  <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                    Entrevistas Relacionadas de la Postulación #{decision.jobApplicationId}
                  </h3>
                  <span className="text-[11px] text-slate-400">
                    Una entrevista favorable respalda la presentación, no sustituye al cliente
                  </span>
                </div>

                {detail?.relatedInterviews.length ? (
                  <div className="space-y-2">
                    {detail.relatedInterviews.map((iv) => (
                      <div
                        key={iv.id}
                        className="p-3 rounded-xl bg-slate-50 border border-slate-200 flex flex-wrap items-center justify-between gap-2 text-xs"
                      >
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="font-bold text-slate-900">
                              INT-{String(iv.id).padStart(4, '0')} · {iv.interviewType}
                            </span>
                            <span className="px-2 py-0.5 rounded-full bg-white border border-slate-200 text-[10px] font-semibold text-slate-700">
                              {iv.statusDisplayName}
                            </span>
                            <span className="px-2 py-0.5 rounded-full bg-indigo-50 border border-indigo-200 text-[10px] font-semibold text-indigo-800">
                              {iv.resultOutcomeDisplayName}
                            </span>
                            {iv.hasTemporalAnomaly && (
                              <span className="px-2 py-0.5 rounded-full bg-amber-100 border border-amber-300 text-[10px] font-bold text-amber-900">
                                Excluida de BPM
                              </span>
                            )}
                          </div>
                          <p className="text-[11px] text-slate-500 mt-1">
                            Programada: {formatCostaRicaDateTime(iv.scheduledAtCostaRica)}
                            {iv.completedAtCostaRica
                              ? ` · Realizada: ${formatCostaRicaDateTime(iv.completedAtCostaRica)}`
                              : ''}{' '}
                            · Entrevistador: {iv.interviewerName}
                          </p>
                        </div>

                        {onOpenInterview && (
                          <button
                            type="button"
                            onClick={() => onOpenInterview(iv.id)}
                            className="px-3 py-1.5 rounded-lg border border-indigo-200 bg-white text-indigo-700 text-xs font-bold hover:bg-indigo-50"
                          >
                            Abrir entrevista
                          </button>
                        )}
                      </div>
                    ))}
                  </div>
                ) : (
                  <p className="text-xs text-slate-500">
                    No existen entrevistas registradas para esta postulación.
                  </p>
                )}
              </div>
            </div>
          )}

          {decision && activeTab === 'presentacion' && (
            <div className="bg-white rounded-xl border border-slate-200 p-5 space-y-4 text-xs">
              <h3 className="text-sm font-bold text-slate-900">
                Expediente de Presentación al Cliente
              </h3>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Empresa cliente receptora
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {decision.clientName} ({decision.clientCode})
                  </span>
                  <span className="text-slate-500">{decision.clientIndustry}</span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Vacante y servicio
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {decision.jobCode} — {decision.jobTitle}
                  </span>
                  <span className="text-slate-500">
                    {decision.serviceCode
                      ? `Servicio contratado: ${decision.serviceCode}`
                      : 'Vinculada al cliente'}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Fecha y hora de presentación (Costa Rica)
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {formatCostaRicaDateTimeLong(decision.presentedAtUtc)}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Fecha límite esperada de respuesta
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {formatCostaRicaDateTimeLong(decision.decisionDeadlineUtc)}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Responsable interno de coordinación
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {decision.responsibleName}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Medio de presentación
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {decision.presentationChannelDisplayName}
                  </span>
                </div>
              </div>

              <div className="pt-3 border-t border-slate-100">
                <span className="text-[10px] font-bold uppercase text-slate-400 block mb-1">
                  Resumen de la presentación enviada al cliente
                </span>
                <p className="p-3 rounded-lg bg-slate-50 border border-slate-200 text-slate-800 whitespace-pre-wrap">
                  {decision.presentationSummary || 'Sin resumen adicional registrado.'}
                </p>
              </div>

              {decision.internalNotes && (
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block mb-1">
                    Observaciones internas
                  </span>
                  <p className="p-3 rounded-lg bg-amber-50/50 border border-amber-200/70 text-slate-800">
                    {decision.internalNotes}
                  </p>
                </div>
              )}
            </div>
          )}

          {decision && activeTab === 'decision' && (
            <div className="bg-white rounded-xl border border-slate-200 p-5 space-y-4 text-xs">
              <div className="flex items-center justify-between gap-2">
                <h3 className="text-sm font-bold text-slate-900">
                  Decisión Formal Comunicada por el Cliente
                </h3>
                <span
                  className={`px-2.5 py-1 rounded-full font-bold border ${getOutcomeBadgeClasses(
                    decision.outcomeCode
                  )}`}
                >
                  {decision.outcomeDisplayName}
                </span>
              </div>

              {decision.isPendingResponse && !decision.decisionDateUtc ? (
                <div className="p-4 rounded-xl bg-indigo-50/70 border border-indigo-200 text-indigo-950 space-y-2">
                  <p className="font-bold">Pendiente de pronunciamiento formal del cliente</p>
                  <p>
                    El sistema no asume aprobaciones automáticas. Cuando el representante de{' '}
                    <span className="font-semibold">{decision.clientName}</span> comunique su
                    respuesta, regístrela manualmente indicando fecha efectiva, medio y motivo.
                  </p>
                  <button
                    type="button"
                    onClick={() => onTriggerOperation('decision', decision)}
                    className="mt-1 px-3.5 py-2 rounded-lg bg-indigo-600 text-white font-bold hover:bg-indigo-700"
                  >
                    Registrar respuesta ahora
                  </button>
                </div>
              ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Resultado funcional (Código BD: {decision.decisionStatus})
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.outcomeDisplayName}
                    </span>
                  </div>
                  <div>
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Fecha efectiva de respuesta (Costa Rica)
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.decisionDateUtc
                        ? formatCostaRicaDateTimeLong(decision.decisionDateUtc)
                        : 'Sin datos suficientes'}
                    </span>
                  </div>
                  <div>
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Representante del cliente que comunicó
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.decidedByContact || 'No especificado en la comunicación'}
                    </span>
                  </div>
                  <div>
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Medio de respuesta · Registrado por
                    </span>
                    <span className="font-bold text-slate-900 block mt-0.5">
                      {decision.responseChannelDisplayName || 'No especificado'} ·{' '}
                      {decision.recordedByName || decision.responsibleName}
                    </span>
                  </div>
                </div>
              )}

              {decision.decisionReason && (
                <div className="pt-3 border-t border-slate-100">
                  <span className="text-[10px] font-bold uppercase text-slate-400 block mb-1">
                    Motivo u observaciones de la decisión
                  </span>
                  <p className="p-3 rounded-lg bg-slate-50 border border-slate-200 text-slate-800 whitespace-pre-wrap">
                    {decision.decisionReason}
                  </p>
                </div>
              )}

              <div>
                <span className="text-[10px] font-bold uppercase text-slate-400 block mb-1">
                  Próximo paso acordado
                </span>
                <p className="font-semibold text-slate-900">{decision.nextAction}</p>
              </div>
            </div>
          )}

          {decision && activeTab === 'seguimiento' && (
            <div className="space-y-4">
              <div className="bg-white rounded-xl border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-3 text-xs">
                <div>
                  <h3 className="text-sm font-bold text-slate-900">
                    Historial Persistido de Acciones y Compromisos
                  </h3>
                  <p className="text-slate-500">
                    Cada contacto, recordatorio o ajuste de plazo queda registrado permanentemente
                    en PostgreSQL con cálculo de intervalo entre gestiones.
                  </p>
                </div>
                <button
                  type="button"
                  onClick={() => onTriggerOperation('followup', decision)}
                  className="px-3.5 py-2 rounded-xl bg-indigo-600 text-white font-bold hover:bg-indigo-700"
                >
                  + Registrar seguimiento
                </button>
              </div>

              {detail?.followUpTimeline.length ? (
                <div className="space-y-3">
                  {detail.followUpTimeline.map((entry) => (
                    <div
                      key={entry.auditLogId}
                      className="bg-white rounded-xl border border-slate-200 p-4 text-xs space-y-2"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex items-center gap-2">
                          <span className="px-2.5 py-0.5 rounded-full bg-indigo-50 border border-indigo-200 text-indigo-800 font-bold">
                            {entry.actionTypeDisplayName}
                          </span>
                          <span className="text-slate-500">
                            Por <span className="font-semibold text-slate-800">{entry.performedBy}</span>
                          </span>
                          {entry.communicationChannel && (
                            <span className="text-slate-400">· {entry.communicationChannel}</span>
                          )}
                        </div>
                        <span className="font-semibold text-slate-700">
                          {formatCostaRicaDateTime(entry.occurredAtUtc)}
                        </span>
                      </div>

                      <p className="text-slate-800">{entry.notes}</p>

                      <div className="flex flex-wrap items-center justify-between gap-2 pt-2 border-t border-slate-100 text-[11px] text-slate-500">
                        <span>
                          Intervalo desde gestión previa:{' '}
                          <strong className="text-slate-700">
                            {entry.intervalSincePreviousDisplay}
                          </strong>
                        </span>
                        {entry.newDeadlineCostaRica && (
                          <span className="text-amber-800 font-semibold">
                            Nuevo compromiso: {entry.newDeadlineCostaRica}
                          </span>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              ) : (
                <div className="bg-white rounded-xl border border-slate-200 p-6 text-center text-xs text-slate-500">
                  Aún no se han registrado gestiones adicionales posteriores a la presentación
                  inicial ({formatCostaRicaDateTime(decision.presentedAtUtc)}).
                </div>
              )}
            </div>
          )}

          {decision && timings && activeTab === 'bpm' && (
            <div className="space-y-4 text-xs">
              <div className="bg-white rounded-xl border border-slate-200 p-5 space-y-4">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h3 className="text-sm font-bold text-slate-900">
                      Medición de Tiempos Reales Observados (BPM)
                    </h3>
                    <p className="text-slate-500">
                      Cálculos efectuados exclusivamente con marcas UTC reales en PostgreSQL.
                    </p>
                  </div>
                  <span
                    className={`px-2.5 py-1 rounded-full font-bold border ${
                      timings.isValidForBpmAverages
                        ? 'bg-emerald-50 text-emerald-800 border-emerald-200'
                        : 'bg-amber-50 text-amber-900 border-amber-300'
                    }`}
                  >
                    {timings.isValidForBpmAverages
                      ? 'Válido para promedios BPM'
                      : 'No incluido en promedio de respuesta'}
                  </span>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Presentación → Respuesta del cliente
                    </span>
                    <span className="text-base font-extrabold text-slate-900 block mt-1">
                      {timings.presentationToResponseDisplay}
                    </span>
                    {timings.presentationToResponseMinutes !== null &&
                      timings.presentationToResponseMinutes !== undefined && (
                        <span className="text-[11px] text-slate-500">
                          Exacto: {timings.presentationToResponseMinutes} min
                        </span>
                      )}
                  </div>

                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Tiempo transcurrido en espera pendiente
                    </span>
                    <span className="text-base font-extrabold text-slate-900 block mt-1">
                      {timings.pendingElapsedDisplay}
                    </span>
                  </div>

                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Atraso respecto a la fecha límite SLA
                    </span>
                    <span
                      className={`text-base font-extrabold block mt-1 ${
                        (timings.overdueMinutes ?? 0) > 0 ? 'text-rose-700' : 'text-slate-900'
                      }`}
                    >
                      {timings.overdueDisplay}
                    </span>
                  </div>

                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Última entrevista válida → Presentación al cliente
                    </span>
                    <span className="text-base font-extrabold text-slate-900 block mt-1">
                      {timings.interviewToPresentationDisplay}
                    </span>
                    {timings.referenceCompletedInterviewCode && (
                      <span className="text-[11px] text-slate-500 block">
                        Referencia: {timings.referenceCompletedInterviewCode} (
                        {formatCostaRicaDateTime(timings.referenceCompletedInterviewAtUtc)})
                      </span>
                    )}
                  </div>
                </div>

                <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <span className="text-[10px] font-bold uppercase text-slate-400 block">
                      Tiempo promedio entre acciones de seguimiento ({timings.followUpIntervalsCount}{' '}
                      intervalos)
                    </span>
                    <span className="text-sm font-bold text-slate-900">
                      {timings.averageFollowUpIntervalDisplay}
                    </span>
                  </div>
                  <span className="text-[11px] text-slate-600 max-w-md">
                    {timings.bpmValidityExplanation}
                  </span>
                </div>

                {timings.excludedAnomalousInterviewsNote && (
                  <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-200 text-amber-950">
                    <span className="font-bold">Protección de métricas BPM:</span>{' '}
                    {timings.excludedAnomalousInterviewsNote}
                  </div>
                )}
              </div>
            </div>
          )}

          {decision && activeTab === 'auditoria' && (
            <div className="space-y-4 text-xs">
              {/* Historial de etapas de la postulación */}
              <div className="bg-white rounded-xl border border-slate-200 p-4 space-y-3">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Historial de Etapas de la Postulación #{decision.jobApplicationId}
                </h3>
                {detail?.applicationStageHistories.length ? (
                  <div className="space-y-2">
                    {detail.applicationStageHistories.map((h) => (
                      <div
                        key={h.id}
                        className="p-3 rounded-lg bg-slate-50 border border-slate-200 flex flex-wrap items-center justify-between gap-2"
                      >
                        <div>
                          <span className="font-bold text-slate-900">
                            {h.previousStatusDisplayName
                              ? `${h.previousStatusDisplayName} → `
                              : ''}
                            {h.newStatusDisplayName}
                          </span>
                          {h.notes && <p className="text-slate-600 mt-0.5">{h.notes}</p>}
                        </div>
                        <div className="text-right text-[11px] text-slate-500">
                          <span className="block font-semibold text-slate-700">
                            {h.changedAtCostaRica}
                          </span>
                          <span>Actor: {h.changedByActor}</span>
                        </div>
                      </div>
                    ))}
                  </div>
                ) : (
                  <p className="text-slate-500">Sin transiciones adicionales registradas.</p>
                )}
              </div>

              {/* Bitácora transaccional audit_logs */}
              <div className="bg-white rounded-xl border border-slate-200 p-4 space-y-3">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Bitácora Transaccional Inmutable (audit_logs · {decision.decisionCode})
                </h3>
                {detail?.auditTrail.length ? (
                  <div className="space-y-2">
                    {detail.auditTrail.map((log) => (
                      <div
                        key={log.id}
                        className="p-3 rounded-lg bg-slate-50 border border-slate-200 space-y-1"
                      >
                        <div className="flex flex-wrap items-center justify-between gap-2">
                          <span className="font-bold text-slate-900">
                            #{log.id} · {log.action}
                          </span>
                          <span className="text-[11px] font-semibold text-slate-600">
                            {formatCostaRicaDateTime(log.timestampUtc)}
                          </span>
                        </div>
                        <p className="text-[11px] text-slate-500">
                          Actor: <span className="font-semibold">{log.performedBy}</span> (
                          {log.actorType}) · Resultado: {log.result}
                        </p>
                        {log.details && (
                          <p className="text-[11px] text-slate-700 break-words">{log.details}</p>
                        )}
                      </div>
                    ))}
                  </div>
                ) : (
                  <p className="text-slate-500">
                    Registro semilla inicial BTI29 sin eventos posteriores en audit_logs.
                  </p>
                )}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
