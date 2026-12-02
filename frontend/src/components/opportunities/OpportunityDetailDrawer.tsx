import React, { useState } from 'react';
import {
  CloseOpportunityLostPayload,
  CommercialActivityItem,
  CreateCommercialActivityPayload,
  CurrencyCode,
  OpportunityDetail,
  OpportunityStageCode,
  OpportunityStageDefinition,
  UpdateCommercialActivityPayload,
} from '../../types/opportunities';

interface OpportunityDetailDrawerProps {
  detail: OpportunityDetail;
  stageDefinitions: OpportunityStageDefinition[];
  isWriteAuthorized: boolean;
  onRequireWriteAuth: () => void;
  onEditOpportunity: () => void;
  onTransitionStage: (targetStage: OpportunityStageCode, notes?: string) => Promise<void>;
  onCloseLost: (payload: CloseOpportunityLostPayload) => Promise<void>;
  onCreateActivity: (payload: CreateCommercialActivityPayload) => Promise<void>;
  onUpdateActivity: (activityId: number, payload: UpdateCommercialActivityPayload) => Promise<void>;
  onCreateContractFromOpportunity?: (opportunityId: number) => void;
  onOpenExistingContract?: (contractId: number) => void;
  onActivateServiceFromContract?: (contractId: number) => void;
  onOpenExistingService?: (serviceId: number) => void;
  onClose: () => void;
}

type DrawerTab = 'summary' | 'activities' | 'history';

export function formatMoneyByCurrency(amount: number, currency: CurrencyCode | string): string {
  if (currency === 'USD') {
    return `${new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(amount)} USD`;
  }
  return `₡${new Intl.NumberFormat('es-CR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount)} CRC`;
}

function formatDateTimeCr(iso: string): string {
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

function formatDateCr(iso: string): string {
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

function toDateTimeLocalInput(iso?: string | null): string {
  if (!iso) {
    const tomorrow = new Date(Date.now() + 24 * 60 * 60 * 1000);
    return tomorrow.toISOString().slice(0, 16);
  }
  // iso viene con zona Costa Rica ej. 2026-11-30T10:00:00-06:00 -> tomamos primeros 16 caracteres locales
  return iso.slice(0, 16);
}

const ACTIVITY_TYPES = ['Llamada', 'Reunión', 'Correo', 'Tarea'];

export const OpportunityDetailDrawer: React.FC<OpportunityDetailDrawerProps> = ({
  detail,
  stageDefinitions,
  isWriteAuthorized,
  onRequireWriteAuth,
  onEditOpportunity,
  onTransitionStage,
  onCloseLost,
  onCreateActivity,
  onUpdateActivity,
  onCreateContractFromOpportunity,
  onOpenExistingContract,
  onActivateServiceFromContract,
  onOpenExistingService,
  onClose,
}) => {
  const { opportunity, clientContacts, contractSummary, activities, stageHistories } = detail;

  const [activeTab, setActiveTab] = useState<DrawerTab>('summary');
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null
  );

  // Transición de etapa desde el panel
  const [targetStage, setTargetStage] = useState<OpportunityStageCode>(opportunity.stage);
  const [stageNotes, setStageNotes] = useState('');
  const [stageSaving, setStageSaving] = useState(false);

  // Cierre como perdida
  const [showLostForm, setShowLostForm] = useState(false);
  const [lossReason, setLossReason] = useState('');
  const [lostSaving, setLostSaving] = useState(false);

  // Formulario de actividades comerciales
  const [showActivityForm, setShowActivityForm] = useState(false);
  const [editingActivity, setEditingActivity] = useState<CommercialActivityItem | null>(null);
  const [activityType, setActivityType] = useState<string>('Llamada');
  const [activityDesc, setActivityDesc] = useState<string>('');
  const [activityOutcome, setActivityOutcome] = useState<string>('');
  const [activityScheduledAt, setActivityScheduledAt] = useState<string>(() =>
    toDateTimeLocalInput(null)
  );
  const [activityResponsible, setActivityResponsible] = useState<string>(
    opportunity.responsibleName
  );
  const [activityIsCompleted, setActivityIsCompleted] = useState<boolean>(false);
  const [activitySaving, setActivitySaving] = useState(false);

  const overdueCount = activities.filter((a) => a.isOverdue).length;
  const pendingCount = activities.filter((a) => !a.isCompleted).length;
  const completedCount = activities.filter((a) => a.isCompleted).length;

  const handleStageSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    if (targetStage === opportunity.stage) {
      setFeedback({ type: 'error', text: 'Seleccione una etapa distinta a la etapa actual.' });
      return;
    }

    setStageSaving(true);
    setFeedback(null);
    try {
      await onTransitionStage(targetStage, stageNotes.trim() || undefined);
      setStageNotes('');
      setFeedback({
        type: 'success',
        text: 'Etapa comercial actualizada y registrada en opportunity_stage_histories.',
      });
    } catch (err: any) {
      setTargetStage(opportunity.stage);
      setFeedback({
        type: 'error',
        text: err?.message || 'No se pudo cambiar la etapa de la oportunidad.',
      });
    } finally {
      setStageSaving(false);
    }
  };

  const handleLostSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    if (lossReason.trim().length < 5) {
      setFeedback({
        type: 'error',
        text: 'Especifique el motivo de pérdida con al menos 5 caracteres.',
      });
      return;
    }

    setLostSaving(true);
    setFeedback(null);
    try {
      await onCloseLost({ lossReason: lossReason.trim() });
      setShowLostForm(false);
      setLossReason('');
      setFeedback({
        type: 'success',
        text: 'Oportunidad cerrada formalmente como Perdida con motivo registrado.',
      });
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'No fue posible cerrar la oportunidad como perdida.',
      });
    } finally {
      setLostSaving(false);
    }
  };

  const openNewActivityForm = () => {
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    setEditingActivity(null);
    setActivityType('Llamada');
    setActivityDesc('');
    setActivityOutcome('');
    setActivityScheduledAt(toDateTimeLocalInput(null));
    setActivityResponsible(opportunity.responsibleName);
    setActivityIsCompleted(false);
    setFeedback(null);
    setShowActivityForm(true);
  };

  const openEditActivityForm = (act: CommercialActivityItem, markCompletedDefault = false) => {
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    setEditingActivity(act);
    setActivityType(act.activityType);
    setActivityDesc(act.description);
    setActivityOutcome(act.outcome ?? '');
    setActivityScheduledAt(toDateTimeLocalInput(act.scheduledAtCostaRica));
    setActivityResponsible(act.responsibleName);
    setActivityIsCompleted(markCompletedDefault ? true : act.isCompleted);
    setFeedback(null);
    setShowActivityForm(true);
  };

  const handleActivitySubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);

    if (activityDesc.trim().length < 3) {
      setFeedback({
        type: 'error',
        text: 'La descripción de la actividad debe tener al menos 3 caracteres.',
      });
      return;
    }
    if (!activityScheduledAt) {
      setFeedback({ type: 'error', text: 'Indique la fecha y hora programada.' });
      return;
    }

    // Interpretar el datetime-local en zona horaria oficial de Costa Rica (-06:00)
    const scheduledIsoCr =
      activityScheduledAt.length === 16
        ? `${activityScheduledAt}:00-06:00`
        : `${activityScheduledAt}-06:00`;

    setActivitySaving(true);
    try {
      if (editingActivity) {
        await onUpdateActivity(editingActivity.id, {
          activityType,
          description: activityDesc.trim(),
          outcome: activityOutcome.trim() || undefined,
          scheduledAt: scheduledIsoCr,
          responsibleName: activityResponsible.trim(),
          isCompleted: activityIsCompleted,
        });
        setFeedback({
          type: 'success',
          text: 'Actividad comercial actualizada en PostgreSQL.',
        });
      } else {
        await onCreateActivity({
          activityType,
          description: activityDesc.trim(),
          outcome: activityOutcome.trim() || undefined,
          scheduledAt: scheduledIsoCr,
          responsibleName: activityResponsible.trim(),
          isCompleted: activityIsCompleted,
          isSyntheticData: opportunity.isSyntheticData,
        });
        setFeedback({
          type: 'success',
          text: 'Nueva actividad de seguimiento registrada en commercial_activities.',
        });
      }
      setShowActivityForm(false);
      setEditingActivity(null);
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'Error al guardar la actividad comercial.',
      });
    } finally {
      setActivitySaving(false);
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
                  {opportunity.opportunityCode}
                </span>
                <span
                  className={`px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                    opportunity.status === 'Ganada'
                      ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-400/30'
                      : opportunity.status === 'Perdida'
                      ? 'bg-rose-500/20 text-rose-300 border border-rose-400/30'
                      : 'bg-indigo-500/20 text-indigo-200 border border-indigo-400/30'
                  }`}
                >
                  {opportunity.status === 'Ganada'
                    ? 'Ganada · Contrato Formalizado'
                    : opportunity.status === 'Perdida'
                    ? 'Cerrada · Perdida'
                    : `Abierta · ${opportunity.stageDisplayName} (${opportunity.probability}%)`}
                </span>
                {opportunity.isSyntheticData && (
                  <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                    Dato Simulado
                  </span>
                )}
              </div>

              <h2 className="text-lg sm:text-xl font-bold tracking-tight text-white">
                {opportunity.title}
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                Cliente: <strong className="text-slate-200">{opportunity.clientName}</strong> ({opportunity.clientCode}) · {opportunity.serviceName}
              </p>
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar detalle de oportunidad"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>

          {/* Pestañas del panel */}
          <div className="flex flex-wrap items-center gap-2 mt-5">
            <button
              type="button"
              onClick={() => setActiveTab('summary')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all ${
                activeTab === 'summary'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-300 hover:text-white hover:bg-white/5'
              }`}
            >
              Resumen y Etapa
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('activities')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
                activeTab === 'activities'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-300 hover:text-white hover:bg-white/5'
              }`}
            >
              <span>Actividades Comerciales</span>
              <span className="px-1.5 py-0.2 rounded-full bg-white/15 text-[10px]">
                {activities.length}
              </span>
              {overdueCount > 0 && (
                <span className="px-1.5 py-0.2 rounded-full bg-rose-500 text-white text-[10px] font-bold">
                  {overdueCount} venc.
                </span>
              )}
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('history')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
                activeTab === 'history'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-300 hover:text-white hover:bg-white/5'
              }`}
            >
              <span>Historial de Etapas</span>
              <span className="px-1.5 py-0.2 rounded-full bg-white/15 text-[10px]">
                {stageHistories.length}
              </span>
            </button>
          </div>
        </div>

        {/* Contenido desplazable */}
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

          {/* TAB 1: RESUMEN, FORMALIZACIÓN Y CAMBIO DE ETAPA */}
          {activeTab === 'summary' && (
            <div className="space-y-4">
              {/* Resumen económico y operativo */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
                <div>
                  <span className="text-slate-400 block mb-0.5">Monto Estimado ({opportunity.currency})</span>
                  <span className="text-base font-extrabold text-slate-900">
                    {formatMoneyByCurrency(opportunity.estimatedAmount, opportunity.currency)}
                  </span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">
                    Pronóstico Ponderado Ref. ({opportunity.probability}%)
                  </span>
                  <span className="text-base font-bold text-[#6366F1]">
                    {formatMoneyByCurrency(opportunity.weightedForecastAmount, opportunity.currency)}
                  </span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Ejecutivo Responsable</span>
                  <span className="font-semibold text-slate-900">{opportunity.responsibleName}</span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Fecha Prevista de Cierre</span>
                  <span
                    className={`font-semibold ${
                      opportunity.isExpectedCloseOverdue ? 'text-rose-600' : 'text-slate-900'
                    }`}
                  >
                    {formatDateCr(opportunity.expectedCloseDateCostaRica)}
                    {opportunity.isExpectedCloseOverdue ? ' · Plazo vencido' : ''}
                  </span>
                </div>
                <div className="sm:col-span-2">
                  <span className="text-slate-400 block mb-0.5">Observaciones Comerciales</span>
                  <p className="text-slate-700 whitespace-pre-line leading-relaxed">
                    {opportunity.notes || 'Sin observaciones adicionales registradas.'}
                  </p>
                </div>
                {opportunity.status === 'Perdida' && opportunity.lossReason && (
                  <div className="sm:col-span-2 p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-800">
                    <span className="font-bold block mb-0.5">Motivo de cierre como Perdida:</span>
                    <span>{opportunity.lossReason}</span>
                  </div>
                )}
              </div>

              {/* Estado de Contrato Vinculado (Separación Oportunidad vs Contrato Formalizado) */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2.5">
                  Estado de Formalización Contractual
                </h4>
                {contractSummary ? (
                  <div className="p-3.5 rounded-xl bg-emerald-50/70 border border-emerald-200 flex flex-wrap items-center justify-between gap-3 text-xs">
                    <div>
                      <span className="font-mono text-[11px] text-emerald-800 font-bold block">
                        {contractSummary.contractNumber}
                      </span>
                      <span className="font-bold text-slate-900">{contractSummary.title}</span>
                      <span className="block text-[11px] text-emerald-700 mt-0.5">
                        Estado: <strong>{contractSummary.status}</strong>
                        {contractSummary.isAccepted && contractSummary.acceptedByClientContact
                          ? ` · Aceptado por ${contractSummary.acceptedByClientContact}`
                          : ' · Pendiente de aceptación del cliente'}
                      </span>
                    </div>
                    <div className="flex items-center gap-2.5">
                      <span className="font-bold text-slate-900 whitespace-nowrap">
                        {formatMoneyByCurrency(contractSummary.agreedAmount, contractSummary.currency)}
                      </span>
                      {onOpenExistingContract && (
                        <button
                          type="button"
                          onClick={() => onOpenExistingContract(contractSummary.id)}
                          className="px-3 py-1.5 rounded-lg bg-white border border-emerald-300 text-emerald-800 hover:bg-emerald-100 font-semibold text-[11px] transition-colors"
                        >
                          Ver Contrato →
                        </button>
                      )}
                    </div>
                  </div>
                ) : (
                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs text-slate-600 leading-relaxed flex flex-wrap items-center justify-between gap-3">
                    <div className="flex-1 min-w-[220px]">
                      <strong className="text-slate-800">Sin contrato formalizado todavía.</strong> La oportunidad puede avanzar hasta <em>Negociación (80 %)</em>; el paso a <em>Contrato Firmado (100 %)</em> exige un contrato aceptado y registrado, sin generarse automáticamente.
                    </div>
                    {opportunity.status === 'Abierta' && onCreateContractFromOpportunity && (
                      <button
                        type="button"
                        onClick={() => onCreateContractFromOpportunity(opportunity.id)}
                        disabled={!isWriteAuthorized}
                        className="px-3.5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white font-semibold text-xs shadow-sm hover:opacity-95 whitespace-nowrap transition-all"
                      >
                        Generar Contrato Comercial →
                      </button>
                    )}
                  </div>
                )}
              </div>

              {/* Estado de Orden de Servicio Contratado (Bloque 3B) */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2.5">
                  Servicio Contratado y Ejecución Operativa
                </h4>
                {detail.serviceSummary ? (
                  <div className="p-3.5 rounded-xl bg-[#EEF2FF]/70 border border-indigo-200 flex flex-wrap items-center justify-between gap-3 text-xs">
                    <div>
                      <span className="font-mono text-[11px] text-[#4F46E5] font-bold block">
                        {detail.serviceSummary.serviceCode} · {detail.serviceSummary.statusDisplayName}
                      </span>
                      <span className="font-bold text-slate-900">
                        {detail.serviceSummary.description}
                      </span>
                      <span className="block text-[11px] text-slate-600 mt-0.5">
                        Responsable operativo: <strong>{detail.serviceSummary.responsibleName}</strong> · Inicio:{' '}
                        {formatDateCr(detail.serviceSummary.startDateCostaRica)}
                      </span>
                    </div>
                    {onOpenExistingService && (
                      <button
                        type="button"
                        onClick={() => onOpenExistingService(detail.serviceSummary!.id)}
                        className="px-3 py-1.5 rounded-lg bg-white border border-indigo-300 text-[#4F46E5] hover:bg-indigo-100 font-semibold text-[11px] transition-colors"
                      >
                        Ver Servicio →
                      </button>
                    )}
                  </div>
                ) : contractSummary?.isAccepted ? (
                  <div className="p-3.5 rounded-xl bg-amber-50/70 border border-amber-200 flex flex-wrap items-center justify-between gap-3 text-xs text-amber-900">
                    <div className="flex-1 min-w-[220px]">
                      <strong>Contrato aceptado listo para activación operativa.</strong> Puede registrar y activar la prestación de servicio correspondiente a {contractSummary.contractNumber}.
                    </div>
                    {onActivateServiceFromContract && (
                      <button
                        type="button"
                        onClick={() => onActivateServiceFromContract(contractSummary.id)}
                        disabled={!isWriteAuthorized}
                        className="px-3.5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white font-semibold text-xs shadow-sm hover:opacity-95 whitespace-nowrap transition-all"
                      >
                        Activar Servicio Contratado →
                      </button>
                    )}
                  </div>
                ) : (
                  <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs text-slate-500">
                    La orden operativa de servicio (<code className="font-mono">services</code>) se habilita una vez que el contrato comercial haya sido aceptado por el cliente.
                  </div>
                )}
              </div>

              {/* Contactos de la empresa cliente */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2.5">
                  Contactos Asociados del Cliente ({clientContacts.length})
                </h4>
                {clientContacts.length === 0 ? (
                  <p className="text-xs text-slate-400">
                    La empresa cliente aún no tiene contactos activos registrados.
                  </p>
                ) : (
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                    {clientContacts.map((ct) => (
                      <div
                        key={ct.id}
                        className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 text-xs"
                      >
                        <div className="flex items-center gap-1.5">
                          <span className="font-bold text-slate-900">{ct.fullName}</span>
                          {ct.isPrimary && (
                            <span className="px-1.5 py-0.2 rounded-full bg-[#EEF2FF] text-[#6366F1] text-[10px] font-semibold">
                              Principal
                            </span>
                          )}
                        </div>
                        <span className="block text-[11px] text-slate-500">
                          {ct.jobTitle || 'Contacto corporativo'}
                        </span>
                        <span className="block text-[11px] font-mono text-slate-600 mt-0.5">
                          {ct.email}
                        </span>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Gestión de Etapa y Acciones (solo si está Abierta) */}
              {opportunity.status === 'Abierta' && (
                <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-4">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <h4 className="text-xs font-bold text-slate-900">
                        Transición de Etapa Comercial
                      </h4>
                      <p className="text-[11px] text-slate-500">
                        Persiste el cambio en PostgreSQL y registra el historial comercial y de auditoría.
                      </p>
                    </div>

                    <div className="flex items-center gap-2">
                      <button
                        type="button"
                        disabled={!isWriteAuthorized}
                        onClick={() => {
                          if (!isWriteAuthorized) {
                            onRequireWriteAuth();
                            return;
                          }
                          onEditOpportunity();
                        }}
                        className="px-3 py-1.5 rounded-xl bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 text-xs font-semibold transition-colors"
                      >
                        Editar Oportunidad
                      </button>

                      <button
                        type="button"
                        disabled={!isWriteAuthorized}
                        onClick={() => {
                          if (!isWriteAuthorized) {
                            onRequireWriteAuth();
                            return;
                          }
                          setShowLostForm((prev) => !prev);
                        }}
                        className="px-3 py-1.5 rounded-xl border border-rose-200 text-rose-600 hover:bg-rose-50 text-xs font-semibold transition-colors"
                      >
                        Cerrar como Perdida
                      </button>
                    </div>
                  </div>

                  <form onSubmit={handleStageSubmit} className="grid grid-cols-1 sm:grid-cols-12 gap-2.5 pt-2 border-t border-slate-100">
                    <div className="sm:col-span-5">
                      <select
                        value={targetStage}
                        disabled={!isWriteAuthorized}
                        onChange={(e) => setTargetStage(e.target.value as OpportunityStageCode)}
                        aria-label="Etapa comercial destino"
                        className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      >
                        {stageDefinitions.map((st) => (
                          <option key={st.code} value={st.code}>
                            {st.sequenceOrder}. {st.displayName} ({st.referenceProbability}%)
                          </option>
                        ))}
                      </select>
                    </div>
                    <div className="sm:col-span-5">
                      <input
                        type="text"
                        maxLength={300}
                        value={stageNotes}
                        disabled={!isWriteAuthorized}
                        onChange={(e) => setStageNotes(e.target.value)}
                        placeholder="Nota del avance de etapa (opcional)"
                        className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div className="sm:col-span-2">
                      <button
                        type="submit"
                        disabled={!isWriteAuthorized || stageSaving}
                        className="w-full px-3 py-2 rounded-xl bg-[#6366F1] hover:bg-[#4F46E5] text-white text-xs font-semibold disabled:opacity-60 transition-colors"
                      >
                        {stageSaving ? '...' : 'Aplicar'}
                      </button>
                    </div>
                  </form>

                  {showLostForm && (
                    <form
                      onSubmit={handleLostSubmit}
                      className="p-4 rounded-xl bg-rose-50/70 border border-rose-200 space-y-3"
                    >
                      <label className="block text-xs font-bold text-rose-900">
                        Motivo de pérdida de la oportunidad <span className="text-rose-600">*</span>
                      </label>
                      <input
                        type="text"
                        required
                        maxLength={500}
                        value={lossReason}
                        onChange={(e) => setLossReason(e.target.value)}
                        placeholder="Ej: Cliente pospuso contratación para el siguiente semestre"
                        className="w-full px-3 py-2 rounded-xl border border-rose-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-rose-400"
                      />
                      <div className="flex items-center justify-end gap-2">
                        <button
                          type="button"
                          onClick={() => setShowLostForm(false)}
                          className="px-3 py-1.5 rounded-lg text-xs font-semibold text-slate-600 hover:bg-white"
                        >
                          Cancelar
                        </button>
                        <button
                          type="submit"
                          disabled={!isWriteAuthorized || lostSaving}
                          className="px-3.5 py-1.5 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold disabled:opacity-60"
                        >
                          {lostSaving ? 'Cerrando...' : 'Confirmar Cierre Perdida'}
                        </button>
                      </div>
                    </form>
                  )}
                </div>
              )}
            </div>
          )}

          {/* TAB 2: ACTIVIDADES DE SEGUIMIENTO COMERCIAL */}
          {activeTab === 'activities' && (
            <div className="space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2 text-xs">
                  <span className="px-2.5 py-1 rounded-xl bg-white border border-slate-200 font-semibold text-slate-700">
                    Pendientes: {pendingCount}
                  </span>
                  <span
                    className={`px-2.5 py-1 rounded-xl border font-semibold ${
                      overdueCount > 0
                        ? 'bg-rose-50 border-rose-200 text-rose-700'
                        : 'bg-white border-slate-200 text-slate-500'
                    }`}
                  >
                    Vencidas: {overdueCount}
                  </span>
                  <span className="px-2.5 py-1 rounded-xl bg-emerald-50 border border-emerald-200 font-semibold text-emerald-700">
                    Completadas: {completedCount}
                  </span>
                </div>

                <button
                  type="button"
                  onClick={openNewActivityForm}
                  disabled={!isWriteAuthorized}
                  className="px-3.5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 transition-all"
                >
                  + Programar Actividad
                </button>
              </div>

              {showActivityForm && (
                <form
                  onSubmit={handleActivitySubmit}
                  className="bg-white rounded-2xl p-5 border border-indigo-200 shadow-sm space-y-3.5"
                >
                  <div className="flex items-center justify-between">
                    <h5 className="text-xs font-bold text-slate-900">
                      {editingActivity
                        ? `Actualizar Actividad (${editingActivity.activityType})`
                        : 'Nueva Actividad de Seguimiento CRM'}
                    </h5>
                    <button
                      type="button"
                      onClick={() => {
                        setShowActivityForm(false);
                        setEditingActivity(null);
                      }}
                      className="text-xs text-slate-400 hover:text-slate-600"
                    >
                      Cancelar
                    </button>
                  </div>

                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Tipo <span className="text-rose-500">*</span>
                      </label>
                      <select
                        value={activityType}
                        onChange={(e) => setActivityType(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 bg-white text-xs text-slate-900"
                      >
                        {ACTIVITY_TYPES.map((t) => (
                          <option key={t} value={t}>
                            {t}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Fecha y hora (CR) <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="datetime-local"
                        required
                        value={activityScheduledAt}
                        onChange={(e) => setActivityScheduledAt(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900"
                      />
                    </div>

                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Responsable <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="text"
                        required
                        maxLength={150}
                        value={activityResponsible}
                        onChange={(e) => setActivityResponsible(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900"
                      />
                    </div>

                    <div className="sm:col-span-3">
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Objetivo / Descripción <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="text"
                        required
                        maxLength={380}
                        value={activityDesc}
                        onChange={(e) => setActivityDesc(e.target.value)}
                        placeholder="Ej: Reunión para revisar perfil técnico y condiciones de garantía"
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900"
                      />
                    </div>

                    <div className="sm:col-span-3">
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Resultado / Acuerdo obtenido (al ejecutar la actividad)
                      </label>
                      <input
                        type="text"
                        maxLength={100}
                        value={activityOutcome}
                        onChange={(e) => setActivityOutcome(e.target.value)}
                        placeholder="Ej: Cliente aprobó propuesta técnica; solicita borrador contractual"
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900"
                      />
                    </div>
                  </div>

                  <div className="pt-2 border-t border-slate-100 flex items-center justify-between">
                    <label className="flex items-center gap-2 text-xs font-semibold text-slate-700 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={activityIsCompleted}
                        onChange={(e) => setActivityIsCompleted(e.target.checked)}
                        className="rounded border-slate-300 text-[#6366F1] focus:ring-[#6366F1]"
                      />
                      <span>Marcar actividad como Completada</span>
                    </label>

                    <button
                      type="submit"
                      disabled={!isWriteAuthorized || activitySaving}
                      className="px-4 py-1.5 rounded-xl bg-[#6366F1] hover:bg-[#4F46E5] text-white text-xs font-semibold disabled:opacity-60"
                    >
                      {activitySaving
                        ? 'Guardando...'
                        : editingActivity
                        ? 'Guardar Actividad'
                        : 'Registrar Actividad'}
                    </button>
                  </div>
                </form>
              )}

              {activities.length === 0 ? (
                <div className="bg-white rounded-2xl p-8 border border-slate-100 text-center text-xs text-slate-500">
                  No se han registrado llamadas, reuniones, correos ni tareas para esta oportunidad.
                </div>
              ) : (
                <div className="space-y-2.5">
                  {activities.map((act) => (
                    <div
                      key={act.id}
                      className={`bg-white rounded-2xl p-4 border shadow-xs flex flex-col sm:flex-row sm:items-center justify-between gap-3 ${
                        act.isOverdue
                          ? 'border-rose-200 bg-rose-50/40'
                          : act.isCompleted
                          ? 'border-slate-100 opacity-90'
                          : 'border-slate-200'
                      }`}
                    >
                      <div className="space-y-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="px-2 py-0.5 rounded-lg bg-[#EEF2FF] text-[#4F46E5] text-[10px] font-bold uppercase">
                            {act.activityType}
                          </span>
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                              act.status === 'Completada'
                                ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                                : act.status === 'Vencida'
                                ? 'bg-rose-100 text-rose-700 border border-rose-200'
                                : 'bg-amber-50 text-amber-700 border border-amber-200'
                            }`}
                          >
                            {act.status}
                          </span>
                          <span className="text-[11px] font-mono text-slate-500">
                            Prog.: {formatDateTimeCr(act.scheduledAtCostaRica)}
                          </span>
                        </div>

                        <p className="text-xs font-bold text-slate-900">{act.description}</p>

                        {act.outcome && (
                          <p className="text-xs text-emerald-800 bg-emerald-50/80 border border-emerald-100 rounded-lg px-2.5 py-1">
                            <strong>Resultado:</strong> {act.outcome}
                          </p>
                        )}

                        <p className="text-[11px] text-slate-400">
                          Responsable: <strong className="text-slate-600">{act.responsibleName}</strong>
                          {act.completedAtCostaRica
                            ? ` · Completada: ${formatDateTimeCr(act.completedAtCostaRica)}`
                            : ''}
                        </p>
                      </div>

                      <div className="flex items-center gap-1.5 shrink-0">
                        {!act.isCompleted && (
                          <button
                            type="button"
                            onClick={() => openEditActivityForm(act, true)}
                            disabled={!isWriteAuthorized}
                            className="px-2.5 py-1.5 rounded-lg bg-emerald-50 text-emerald-700 border border-emerald-200 hover:bg-emerald-100 text-[11px] font-semibold"
                          >
                            Completar
                          </button>
                        )}
                        <button
                          type="button"
                          onClick={() => openEditActivityForm(act, false)}
                          disabled={!isWriteAuthorized}
                          className="px-2.5 py-1.5 rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-50 text-[11px] font-semibold"
                        >
                          Editar
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          {/* TAB 3: HISTORIAL INMUTABLE DE CAMBIOS DE ETAPA */}
          {activeTab === 'history' && (
            <div className="space-y-3">
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-3">
                  Trazabilidad de Etapas Comerciales ({stageHistories.length})
                </h4>
                {stageHistories.length === 0 ? (
                  <p className="text-xs text-slate-400">Sin movimientos de etapa registrados.</p>
                ) : (
                  <div className="space-y-3">
                    {stageHistories.map((h) => (
                      <div
                        key={h.id}
                        className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/70 text-xs space-y-1"
                      >
                        <div className="flex flex-wrap items-center justify-between gap-2">
                          <div className="flex items-center gap-1.5 font-bold text-slate-900">
                            {h.previousStageDisplayName ? (
                              <>
                                <span className="text-slate-500 font-medium">
                                  {h.previousStageDisplayName}
                                </span>
                                <span className="text-[#6366F1]">→</span>
                                <span>{h.newStageDisplayName}</span>
                              </>
                            ) : (
                              <span>Apertura en {h.newStageDisplayName}</span>
                            )}
                            <span className="px-2 py-0.2 rounded-full bg-[#EEF2FF] text-[#6366F1] text-[10px]">
                              {h.newProbability}% ref.
                            </span>
                          </div>
                          <span className="font-mono text-[11px] text-slate-400">
                            {formatDateTimeCr(h.changedAtCostaRica)}
                          </span>
                        </div>
                        {h.notes && <p className="text-slate-700">{h.notes}</p>}
                        <p className="text-[11px] font-mono text-slate-400">
                          Actor: {h.changedByActor}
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
