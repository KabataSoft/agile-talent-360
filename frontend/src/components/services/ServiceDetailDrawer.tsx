import React, { useState } from 'react';
import { hasPermission } from '../../services/auth';
import {
  ServiceDetail,
  ServiceStatusCode,
  ServiceStatusDefinition,
  TransitionServiceStatusPayload,
} from '../../types/services';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';

interface ServiceDetailDrawerProps {
  detail: ServiceDetail;
  statusDefinitions: ServiceStatusDefinition[];
  isWriteAuthorized: boolean;
  onRequireWriteAuth: () => void;
  onEditOperationalInfo: () => void;
  onTransitionStatus: (payload: TransitionServiceStatusPayload) => Promise<void>;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToOpportunity?: (opportunityId: number) => void;
  onNavigateToContract?: (contractId: number) => void;
  onOpenVacancy?: (vacancyId: number) => void;
  onCreateVacancyForService?: (serviceId: number) => void;
  onOpenErpServiceEconomicDetail?: (serviceId: number) => void;
  onClose: () => void;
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

export function getServiceStatusBadgeStyle(status: string): string {
  switch (status) {
    case 'Activo':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'EnEjecucion':
      return 'bg-[#EEF2FF] text-[#4F46E5] border-indigo-200';
    case 'PendienteActivacion':
      return 'bg-amber-50 text-amber-800 border-amber-200';
    case 'Suspendido':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    case 'Finalizado':
      return 'bg-slate-100 text-slate-700 border-slate-300';
    default:
      return 'bg-slate-100 text-slate-600 border-slate-200';
  }
}

export function getServiceStatusShortLabel(status: string): string {
  switch (status) {
    case 'PendienteActivacion':
      return 'En Preparación';
    case 'Activo':
      return 'Activo';
    case 'EnEjecucion':
      return 'En Ejecución';
    case 'Suspendido':
      return 'Suspendido';
    case 'Finalizado':
      return 'Finalizado';
    default:
      return status;
  }
}

export const ServiceDetailDrawer: React.FC<ServiceDetailDrawerProps> = ({
  detail,
  statusDefinitions,
  isWriteAuthorized,
  onRequireWriteAuth,
  onEditOperationalInfo,
  onTransitionStatus,
  onNavigateToClient,
  onNavigateToOpportunity,
  onNavigateToContract,
  onOpenVacancy,
  onCreateVacancyForService,
  onOpenErpServiceEconomicDetail,
  onClose,
}) => {
  const { service, clientContacts, linkedVacancies, auditTrail } = detail;

  const [targetStatus, setTargetStatus] = useState<ServiceStatusCode | ''>(
    service.allowedNextStatuses[0] ?? ''
  );
  const [transitionNotes, setTransitionNotes] = useState('');
  const [transitionSaving, setTransitionSaving] = useState(false);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null
  );

  React.useEffect(() => {
    setTargetStatus(service.allowedNextStatuses[0] ?? '');
    setTransitionNotes('');
  }, [service.id, service.status, service.allowedNextStatuses]);

  const requiresNotes =
    targetStatus === 'Suspendido' || targetStatus === 'Finalizado';

  const handleStatusSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    if (!targetStatus) {
      setFeedback({ type: 'error', text: 'Seleccione un estado destino válido.' });
      return;
    }
    if (requiresNotes && transitionNotes.trim().length < 5) {
      setFeedback({
        type: 'error',
        text: 'Debe ingresar una justificación o nota de cierre operativo (mínimo 5 caracteres).',
      });
      return;
    }

    setTransitionSaving(true);
    setFeedback(null);
    try {
      await onTransitionStatus({
        targetStatus,
        notes: transitionNotes.trim() || undefined,
      });
      setTransitionNotes('');
      setFeedback({
        type: 'success',
        text: `Estado del servicio actualizado a «${getServiceStatusShortLabel(targetStatus)}» y auditado en PostgreSQL.`,
      });
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'No se pudo actualizar el estado operativo del servicio.',
      });
    } finally {
      setTransitionSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-[#090A1A]/60 backdrop-blur-sm">
      <div className="bg-white w-full max-w-2xl h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Cabecera oscura corporativa */}
        <div className="p-6 bg-[#090A1A] text-white border-b border-slate-800 shrink-0">
          <div className="flex items-start justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-2 mb-1.5">
                <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300 border border-white/10">
                  {service.serviceCode}
                </span>
                <span
                  className={`px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                    service.status === 'Activo'
                      ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-400/30'
                      : service.status === 'EnEjecucion'
                      ? 'bg-[#6366F1]/30 text-indigo-200 border border-indigo-400/30'
                      : service.status === 'PendienteActivacion'
                      ? 'bg-amber-500/20 text-amber-200 border border-amber-400/30'
                      : service.status === 'Suspendido'
                      ? 'bg-rose-500/20 text-rose-300 border border-rose-400/30'
                      : 'bg-slate-600/40 text-slate-200 border border-slate-500/30'
                  }`}
                >
                  {service.statusDisplayName}
                </span>
                {service.isSyntheticData && (
                  <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                    Dato Simulado
                  </span>
                )}
              </div>

              <h2 className="text-lg sm:text-xl font-bold tracking-tight text-white">
                {service.description}
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                Cliente: <strong className="text-slate-200">{service.clientName}</strong> (
                {service.clientCode}) · Contrato:{' '}
                <span className="font-mono text-emerald-300">{service.contractNumber}</span> ·
                Catálogo: <span className="text-indigo-300">{service.catalogName}</span>
              </p>
              {onOpenErpServiceEconomicDetail && (
                <div className="mt-2.5">
                  <button
                    type="button"
                    onClick={() => onOpenErpServiceEconomicDetail(service.id)}
                    disabled={!hasPermission('Finance.Read')}
                    className="px-3 py-1.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95"
                  >
                    Ver expediente económico (ERP) ↗
                  </button>
                </div>
              )}
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar detalle del servicio"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>
        </div>

        {/* Cuerpo desplazable */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {!isWriteAuthorized && <p className="text-xs text-slate-600 bg-slate-100 rounded-xl p-3">Solo lectura · Sin permiso de escritura comercial.</p>}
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

          {/* 1. Ciclo de Vida Operativo y Transiciones Controladas */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div>
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Estado y Seguimiento Operativo
                </h4>
                <p className="text-[11px] text-slate-500 mt-0.5">
                  Preparación → Activación → Seguimiento en Ejecución → Finalización
                </p>
              </div>
              {service.status !== 'Finalizado' && (
                <button
                  type="button"
                  disabled={!isWriteAuthorized}
                  onClick={() => {
                    if (!isWriteAuthorized) {
                      onRequireWriteAuth();
                      return;
                    }
                    onEditOperationalInfo();
                  }}
                  className="px-3 py-1.5 rounded-xl border border-slate-200 text-xs font-semibold text-slate-700 hover:bg-slate-50 transition-colors"
                >
                  Editar Responsable / Cronograma
                </button>
              )}
            </div>

            {/* Indicador visual de etapas del dominio */}
            <div className="grid grid-cols-2 sm:grid-cols-5 gap-2">
              {(['PendienteActivacion', 'Activo', 'EnEjecucion', 'Suspendido', 'Finalizado'] as ServiceStatusCode[]).map(
                (st) => {
                  const isCurrent = service.status === st;
                  const def = statusDefinitions.find((d) => d.code === st);
                  return (
                    <div
                      key={st}
                      className={`px-2.5 py-2 rounded-xl border text-center text-[11px] transition-all ${
                        isCurrent
                          ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white border-transparent font-bold shadow-xs'
                          : 'bg-slate-50 text-slate-500 border-slate-200/70 font-medium'
                      }`}
                    >
                      <span className="block truncate">
                        {def?.operationalPhase || getServiceStatusShortLabel(st)}
                      </span>
                      <span
                        className={`block text-[9.5px] font-mono mt-0.5 truncate ${
                          isCurrent ? 'text-indigo-100' : 'text-slate-400'
                        }`}
                      >
                        {st}
                      </span>
                    </div>
                  );
                }
              )}
            </div>

            {service.allowedNextStatuses.length > 0 ? (
              <form
                onSubmit={handleStatusSubmit}
                className="p-4 rounded-xl bg-slate-50 border border-slate-200/80 space-y-3"
              >
                <div className="grid grid-cols-1 sm:grid-cols-12 gap-3 items-end">
                  <div className="sm:col-span-5">
                    <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                      Transición permitida desde «{getServiceStatusShortLabel(service.status)}»
                    </label>
                    <select
                      value={targetStatus}
                      disabled={!isWriteAuthorized}
                      onChange={(e) => setTargetStatus(e.target.value as ServiceStatusCode)}
                      className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                    >
                      {service.allowedNextStatuses.map((next) => (
                        <option key={next} value={next}>
                          {getServiceStatusShortLabel(next)} ({next})
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="sm:col-span-7">
                    <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                      Nota de seguimiento / justificación{' '}
                      {requiresNotes && <span className="text-rose-500">*</span>}
                    </label>
                    <input
                      type="text"
                      value={transitionNotes}
                      disabled={!isWriteAuthorized}
                      maxLength={220}
                      onChange={(e) => setTransitionNotes(e.target.value)}
                      placeholder={
                        requiresNotes
                          ? 'Obligatorio: indique motivo de suspensión o acta de cierre...'
                          : 'Opcional: registre avance operativo...'
                      }
                      className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                    />
                  </div>
                </div>

                <div className="flex justify-end">
                  <button
                    type="submit"
                    disabled={!isWriteAuthorized || transitionSaving}
                    className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 disabled:opacity-60"
                  >
                    {transitionSaving ? 'Aplicando cambio...' : 'Actualizar Estado Operativo'}
                  </button>
                </div>
              </form>
            ) : (
              <div className="p-3.5 rounded-xl bg-slate-100 border border-slate-200 text-xs text-slate-700">
                Esta prestación alcanzó el estado terminal <strong>Finalizado</strong>; su registro y auditoría permanecen cerrados para consulta histórica.
              </div>
            )}
          </div>

          {/* 2. Ficha Operativa y Fechas */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
            <div>
              <span className="text-slate-400 block mb-0.5">Responsable Operativo</span>
              <span className="font-bold text-slate-900 block">{service.responsibleName}</span>
              {service.responsibleRoleTitle && (
                <span className="text-[11px] text-slate-500">{service.responsibleRoleTitle}</span>
              )}
            </div>
            <div>
              <span className="text-slate-400 block mb-0.5">Servicio del Catálogo Comercial</span>
              <span className="font-bold text-slate-900 block">{service.catalogName}</span>
              <span className="font-mono text-[11px] text-[#4F46E5]">{service.catalogCode}</span>
            </div>
            <div>
              <span className="text-slate-400 block mb-0.5">Vigencia Operativa Prevista</span>
              <span className="font-semibold text-slate-800">
                {formatCrDate(service.startDateCostaRica)} → {formatCrDate(service.endDateCostaRica)}
              </span>
              {service.isEndDateOverdue && (
                <span className="block text-[11px] text-rose-600 font-semibold mt-0.5">
                  Plazo previsto vencido
                </span>
              )}
            </div>
            <div>
              <span className="text-slate-400 block mb-0.5">Respaldo Contractual Acordado</span>
              <span className="font-extrabold text-slate-900">
                {formatMoneyByCurrency(service.contractAgreedAmount, service.contractCurrency)}
              </span>
              <span className="block text-[11px] text-slate-500">{service.contractFeeType}</span>
            </div>
            <div className="sm:col-span-2">
              <span className="text-slate-400 block mb-0.5">Última Nota de Seguimiento Operativo</span>
              <p className="text-slate-700 whitespace-pre-line leading-relaxed">
                {service.operationalNotes ||
                  'Orden operativa vigente conforme al alcance contractual aceptado.'}
              </p>
            </div>
          </div>

          {/* 3. Trazabilidad Cruzada: Cliente -> Oportunidad -> Contrato -> Servicio */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
            <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              Relaciones Comerciales y Enlaces Directos
            </h4>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 text-xs">
              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-col justify-between gap-2">
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    1. Empresa Cliente
                  </span>
                  <p className="font-bold text-slate-900 mt-0.5">{service.clientName}</p>
                  <p className="font-mono text-[11px] text-slate-500">{service.clientCode}</p>
                </div>
                {onNavigateToClient && (
                  <button
                    type="button"
                    onClick={() => onNavigateToClient(service.clientId)}
                    className="text-left text-[11px] font-semibold text-[#4F46E5] hover:underline"
                  >
                    Abrir ficha del cliente →
                  </button>
                )}
              </div>

              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-col justify-between gap-2">
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    2. Oportunidad Original
                  </span>
                  <p className="font-bold text-slate-900 mt-0.5 line-clamp-2">
                    {service.opportunityTitle}
                  </p>
                  <p className="font-mono text-[11px] text-slate-500">
                    {service.opportunityCode} · {service.opportunityStatus}
                  </p>
                </div>
                {onNavigateToOpportunity && (
                  <button
                    type="button"
                    onClick={() => onNavigateToOpportunity(service.opportunityId)}
                    className="text-left text-[11px] font-semibold text-[#4F46E5] hover:underline"
                  >
                    Abrir oportunidad →
                  </button>
                )}
              </div>

              <div className="p-3.5 rounded-xl bg-emerald-50/70 border border-emerald-200/80 flex flex-col justify-between gap-2">
                <div>
                  <span className="text-[10px] font-bold uppercase text-emerald-700 block">
                    3. Contrato Aceptado
                  </span>
                  <p className="font-bold text-slate-900 mt-0.5 line-clamp-2">
                    {service.contractTitle}
                  </p>
                  <p className="font-mono text-[11px] text-emerald-800">{service.contractNumber}</p>
                </div>
                {onNavigateToContract && (
                  <button
                    type="button"
                    onClick={() => onNavigateToContract(service.contractId)}
                    className="text-left text-[11px] font-semibold text-emerald-800 hover:underline"
                  >
                    Abrir expediente contrato →
                  </button>
                )}
              </div>
            </div>

            {clientContacts.length > 0 && (
              <div className="pt-2 border-t border-slate-100 text-[11px] text-slate-600">
                <strong className="text-slate-800">Contacto principal del cliente:</strong>{' '}
                {clientContacts[0].fullName} ({clientContacts[0].jobTitle || 'Enlace corporativo'}) ·{' '}
                <span className="font-mono">{clientContacts[0].email}</span>
              </div>
            )}
          </div>

          {/* 4. Vacantes Operativas Asociadas (job_positions.ServiceId — Bloque 4A) */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                Vacantes Asociadas a esta Orden (<code className="font-mono">job_positions</code>:{' '}
                {linkedVacancies.length})
              </h4>
              {(service.status === 'Activo' || service.status === 'EnEjecucion') &&
              onCreateVacancyForService ? (
                <button
                  type="button"
                  onClick={() => onCreateVacancyForService(service.id)}
                  disabled={!hasPermission('Recruitment.Write')}
                  className="px-3 py-1 rounded-xl text-[11px] font-semibold bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200 hover:bg-indigo-100 transition-colors"
                >
                  + Abrir vacante para este servicio
                </button>
              ) : (
                <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                  Relación ServiceId activa
                </span>
              )}
            </div>

            {linkedVacancies.length === 0 ? (
              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs text-slate-600 leading-relaxed">
                <strong>Sin vacantes abiertas aún para este servicio.</strong> Desde el módulo{' '}
                <strong>Procesos de talento → Vacantes</strong> puede abrir posiciones operativas
                vinculadas a esta orden.
              </div>
            ) : (
              <div className="space-y-2">
                {linkedVacancies.map((vac) => (
                  <div
                    key={vac.id}
                    className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 flex items-center justify-between gap-3 text-xs"
                  >
                    <div>
                      <div className="flex items-center gap-2">
                        <span className="font-mono text-[10px] text-slate-500">{vac.jobCode}</span>
                        <span className="font-bold text-slate-900">{vac.title}</span>
                      </div>
                      <p className="text-[11px] text-slate-500 mt-0.5">
                        Prioridad: {vac.priority} · Plazas: {vac.plazasCount} · Reclutador:{' '}
                        {vac.responsibleName}
                      </p>
                    </div>
                    <div className="flex items-center gap-2 shrink-0">
                      <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#4F46E5]">
                        {vac.status === 'EnEvaluacion' ? 'En evaluación' : vac.status}
                      </span>
                      {onOpenVacancy && (
                        <button
                          type="button"
                          onClick={() => onOpenVacancy(vac.id)}
                          disabled={!hasPermission('Recruitment.Read')}
                          className="text-[11px] font-semibold text-[#4F46E5] hover:underline"
                        >
                          Ver →
                        </button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* 5. Bitácora Transaccional en audit_logs */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
            <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              Bitácora de Auditoría del Servicio ({auditTrail.length})
            </h4>
            {auditTrail.length === 0 ? (
              <p className="text-xs text-slate-400">
                Servicio registrado durante la carga controlada del escenario demostrativo inicial.
              </p>
            ) : (
              <div className="space-y-2.5">
                {auditTrail.map((entry) => (
                  <div
                    key={entry.id}
                    className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 text-xs space-y-1"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-bold text-slate-900">{entry.action}</span>
                      <span className="font-mono text-[11px] text-slate-400">
                        {formatCrDateTime(entry.timestampCostaRica)}
                      </span>
                    </div>
                    {entry.details && <p className="text-slate-600">{entry.details}</p>}
                    <p className="text-[11px] font-mono text-slate-400">
                      {entry.actorType}: {entry.performedBy}
                    </p>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
