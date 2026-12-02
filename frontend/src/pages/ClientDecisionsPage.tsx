import React, { useCallback, useEffect, useState } from 'react';
import {
  fetchClientDecisionCatalogs,
  fetchClientDecisionDetail,
  fetchClientDecisions,
  presentFinalist,
  recordClientDecisionResponse,
  recordClientFollowUpAction,
  updateClientCommitmentDeadline,
} from '../services/clientDecisionsApi';
import {
  ClientDecisionDetail,
  ClientDecisionFormCatalogs,
  ClientDecisionListItem,
  ClientDecisionsListResponse,
  PresentFinalistPayload,
  RecordClientDecisionResponsePayload,
  RecordClientFollowUpActionPayload,
  UpdateCommitmentDeadlinePayload,
} from '../types/clientDecisions';
import {
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { PresentFinalistModal } from '../components/clientDecisions/PresentFinalistModal';
import {
  ClientDecisionOperationsModal,
  ClientDecisionOperationType,
} from '../components/clientDecisions/ClientDecisionOperationsModal';
import {
  ClientDecisionDetailDrawer,
  getOutcomeBadgeClasses,
  getSlaBadgeClasses,
} from '../components/clientDecisions/ClientDecisionDetailDrawer';
import { formatCostaRicaDateTime } from '../components/interviews/costaRicaDateFormat';

interface ClientDecisionsPageProps {
  preselectedDecisionId?: number | null;
  onClearPreselectedDecision?: () => void;
  preselectedPresentApplicationId?: number | null;
  onClearPreselectedPresentApplication?: () => void;
  onOpenClient?: (clientId: number) => void;
  onOpenVacancy?: (vacancyId: number) => void;
  onOpenCandidate?: (candidateId: number) => void;
  onOpenInterview?: (interviewId: number) => void;
}

export const ClientDecisionsPage: React.FC<ClientDecisionsPageProps> = ({
  preselectedDecisionId,
  onClearPreselectedDecision,
  preselectedPresentApplicationId,
  onClearPreselectedPresentApplication,
  onOpenClient,
  onOpenVacancy,
  onOpenCandidate,
  onOpenInterview,
}) => {
  const [catalogs, setCatalogs] = useState<ClientDecisionFormCatalogs | null>(null);
  const [listData, setListData] = useState<ClientDecisionsListResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  // Filtros y ordenamiento
  const [searchInput, setSearchInput] = useState('');
  const [appliedSearch, setAppliedSearch] = useState('');
  const [clientFilter, setClientFilter] = useState<number | null>(null);
  const [vacancyFilter, setVacancyFilter] = useState<number | null>(null);
  const [responsibleFilter, setResponsibleFilter] = useState('');
  const [outcomeFilter, setOutcomeFilter] = useState('');
  const [slaView, setSlaView] = useState<
    'all' | 'pending' | 'overdue' | 'due_soon' | 'responded' | 'requires_followup'
  >('all');
  const [presentedFrom, setPresentedFrom] = useState('');
  const [presentedTo, setPresentedTo] = useState('');
  const [sortBy, setSortBy] = useState<
    'deadline_asc' | 'deadline_desc' | 'presented_desc' | 'presented_asc' | 'wait_desc' | 'client_asc'
  >('deadline_asc');
  const [dueSoonThresholdHours, setDueSoonThresholdHours] = useState<number>(24);
  const [page, setPage] = useState(1);

  // Sección discreta de comparación académica vs. operación
  const [showAcademicComparison, setShowAcademicComparison] = useState<boolean>(true);

  // Drawer de expediente
  const [selectedDecisionId, setSelectedDecisionId] = useState<number | null>(null);
  const [decisionDetail, setDecisionDetail] = useState<ClientDecisionDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Modales operativos
  const [presentModalState, setPresentModalState] = useState<{
    open: boolean;
    preselectedAppId?: number | null;
  }>({ open: false });

  const [operationModalState, setOperationModalState] = useState<{
    open: boolean;
    operation: ClientDecisionOperationType;
    decision: ClientDecisionListItem;
  } | null>(null);

  // Protección de escritura en entorno demo
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Recruitment.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);
  const [toastMessage, setToastMessage] = useState<string | null>(null);

  const syncAuthSession = useCallback(() => {
    setIsWriteAuthorized(hasActiveDemoWriteSession('Recruitment.Write'));
    setOperatorRef(getActiveOperatorReference());
  }, []);

  const showToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => {
      setToastMessage((prev) => (prev === msg ? null : prev));
    }, 4500);
  };

  const requireWriteUnlock = (action: () => void) => {
    if (hasActiveDemoWriteSession('Recruitment.Write')) {
      syncAuthSession();
      action();
      return;
    }
    setPendingPostAuthAction(() => action);
    setShowAuthModal(true);
  };

  const handleAuthErrorIfNeeded = (err: any) => {
    const msg = String(err?.message || '');
    if (msg.includes('403') || msg.toLowerCase().includes('clave temporal')) {
      clearDemoWriteSession();
      syncAuthSession();
      setShowAuthModal(true);
    }
  };

  const loadCatalogs = useCallback(async () => {
    try {
      const cat = await fetchClientDecisionCatalogs();
      setCatalogs(cat);
    } catch (err: any) {
      setErrorMsg(err?.message || 'Error al cargar catálogos de decisiones del cliente.');
    }
  }, []);

  const loadDecisions = useCallback(async () => {
    setLoading(true);
    setErrorMsg(null);
    try {
      const res = await fetchClientDecisions({
        search: appliedSearch || undefined,
        clientId: clientFilter,
        jobPositionId: vacancyFilter,
        responsible: responsibleFilter || undefined,
        outcomeCode: outcomeFilter || undefined,
        slaView,
        presentedFrom: presentedFrom || undefined,
        presentedTo: presentedTo || undefined,
        sortBy,
        dueSoonThresholdHours,
        page,
        pageSize: 10,
      });
      setListData(res);
    } catch (err: any) {
      setErrorMsg(err?.message || 'No fue posible consultar el seguimiento de decisiones.');
    } finally {
      setLoading(false);
    }
  }, [
    appliedSearch,
    clientFilter,
    vacancyFilter,
    responsibleFilter,
    outcomeFilter,
    slaView,
    presentedFrom,
    presentedTo,
    sortBy,
    dueSoonThresholdHours,
    page,
  ]);

  const openDecisionDrawer = useCallback(
    async (id: number) => {
      setSelectedDecisionId(id);
      setDetailLoading(true);
      try {
        const detail = await fetchClientDecisionDetail(id, dueSoonThresholdHours);
        setDecisionDetail(detail);
      } catch (err: any) {
        setErrorMsg(err?.message || 'Error al abrir el expediente de seguimiento.');
      } finally {
        setDetailLoading(false);
      }
    },
    [dueSoonThresholdHours]
  );

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadDecisions();
  }, [loadDecisions]);

  // Preselección desde otros módulos (Vacantes / Candidatos)
  useEffect(() => {
    if (preselectedDecisionId) {
      openDecisionDrawer(preselectedDecisionId);
      onClearPreselectedDecision?.();
    }
  }, [preselectedDecisionId, openDecisionDrawer, onClearPreselectedDecision]);

  useEffect(() => {
    if (preselectedPresentApplicationId && catalogs) {
      const existing = catalogs.eligibleApplications.find(
        (a) =>
          a.jobApplicationId === preselectedPresentApplicationId && a.existingClientDecisionId
      );
      if (existing?.existingClientDecisionId) {
        openDecisionDrawer(existing.existingClientDecisionId);
      } else {
        requireWriteUnlock(() =>
          setPresentModalState({
            open: true,
            preselectedAppId: preselectedPresentApplicationId,
          })
        );
      }
      onClearPreselectedPresentApplication?.();
    }
  }, [
    preselectedPresentApplicationId,
    catalogs,
    openDecisionDrawer,
    onClearPreselectedPresentApplication,
  ]);

  const refreshAllAfterMutation = async (openId?: number) => {
    await Promise.all([loadCatalogs(), loadDecisions()]);
    if (openId) {
      await openDecisionDrawer(openId);
    } else if (selectedDecisionId) {
      await openDecisionDrawer(selectedDecisionId);
    }
  };

  const handlePresentFinalist = async (payload: PresentFinalistPayload) => {
    try {
      const created = await presentFinalist(payload);
      await refreshAllAfterMutation(created.decision.id);
      showToast(
        `Presentación ${created.decision.decisionCode} registrada para ${created.decision.candidateFullName} (${created.decision.clientName}).`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleRecordDecision = async (
    id: number,
    payload: RecordClientDecisionResponsePayload
  ) => {
    try {
      const updated = await recordClientDecisionResponse(id, payload);
      await refreshAllAfterMutation(updated.decision.id);
      showToast(
        `Decisión formal registrada en ${updated.decision.decisionCode}: ${updated.decision.outcomeDisplayName}.`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleUpdateDeadline = async (
    id: number,
    payload: UpdateCommitmentDeadlinePayload
  ) => {
    try {
      const updated = await updateClientCommitmentDeadline(id, payload);
      await refreshAllAfterMutation(updated.decision.id);
      showToast(
        `Fecha compromiso actualizada en ${updated.decision.decisionCode} con respaldo en auditoría.`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleRecordFollowUp = async (
    id: number,
    payload: RecordClientFollowUpActionPayload
  ) => {
    try {
      const updated = await recordClientFollowUpAction(id, payload);
      await refreshAllAfterMutation(updated.decision.id);
      showToast(`Acción de seguimiento registrada en ${updated.decision.decisionCode}.`);
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleClearFilters = () => {
    setSearchInput('');
    setAppliedSearch('');
    setClientFilter(null);
    setVacancyFilter(null);
    setResponsibleFilter('');
    setOutcomeFilter('');
    setSlaView('all');
    setPresentedFrom('');
    setPresentedTo('');
    setSortBy('deadline_asc');
    setPage(1);
  };

  const hasActiveFilters = Boolean(
    appliedSearch ||
      clientFilter ||
      vacancyFilter ||
      responsibleFilter ||
      outcomeFilter ||
      slaView !== 'all' ||
      presentedFrom ||
      presentedTo
  );

  const summary = listData?.bpmSummary;
  const academic = summary?.academicComparison;

  return (
    <div className="space-y-6">
      {/* Encabezado Ejecutivo del Módulo */}
      <div className="bg-white rounded-2xl border border-slate-200/90 p-6 shadow-sm flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div>
          <div className="flex flex-wrap items-center gap-2 mb-1.5">
            <span className="px-2.5 py-0.5 rounded-full bg-[#EEF2FF] text-[#4F46E5] text-[11px] font-bold uppercase tracking-wider border border-indigo-200/80">
              Procesos de Talento · Bloque 4C.2
            </span>
            <span className="text-xs text-slate-400 font-medium">
              Finalistas → Cliente → Seguimiento BPM · Horario Costa Rica (UTC-6)
            </span>
          </div>
          <h1 className="text-2xl font-extrabold tracking-tight text-slate-900">
            Decisiones del Cliente y Seguimiento BPM
          </h1>
          <p className="text-xs text-slate-500 mt-1 max-w-3xl">
            Presentación formal de candidatos finalistas por postulación, control de plazos SLA,
            registro auditado del pronunciamiento del cliente y medición de tiempos reales
            observados.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          {isWriteAuthorized ? (
            <div className="inline-flex items-center gap-2 px-3 py-2 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs">
              <span className="w-2 h-2 rounded-full bg-emerald-500" />
              <span className="font-semibold">Escritura activa ({operatorRef})</span>
              <button
                type="button"
                disabled
                onClick={() => {
                  clearDemoWriteSession();
                  syncAuthSession();
                }}
                className="ml-1 text-[11px] font-bold text-emerald-900 underline hover:no-underline"
              >
                Sesión individual
              </button>
            </div>
          ) : (
            <button
              type="button"
              disabled
              onClick={() => setShowAuthModal(true)}
              className="px-3.5 py-2.5 rounded-xl border border-amber-200 bg-amber-50 text-amber-800 text-xs font-semibold hover:bg-amber-100 transition-colors"
            >
              Solo lectura · Sin permiso de escritura
            </button>
          )}

          <button
            type="button"
            onClick={() => loadDecisions()}
            className="px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs font-semibold text-slate-700 hover:bg-slate-50 transition-colors"
          >
            Actualizar datos
          </button>

          <button
            type="button"
            onClick={() =>
              requireWriteUnlock(() =>
                setPresentModalState({ open: true, preselectedAppId: null })
              )
            }
            className="px-4 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 transition-opacity"
          >
            + Presentar Finalista al Cliente
          </button>
        </div>
      </div>

      {toastMessage && (
        <div className="p-3.5 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs font-semibold flex items-center justify-between">
          <span>{toastMessage}</span>
          <button
            type="button"
            onClick={() => setToastMessage(null)}
            className="text-emerald-600 hover:text-emerald-900 font-bold ml-4"
          >
            ✕
          </button>
        </div>
      )}

      {errorMsg && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-medium">
          {errorMsg}
        </div>
      )}

      {/* 6 Indicadores Funcionales calculados desde PostgreSQL */}
      {summary && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6 gap-3.5">
          <button
            type="button"
            onClick={() => {
              setSlaView('all');
              setPage(1);
            }}
            className={`text-left p-4 rounded-2xl border bg-white shadow-xs transition-all ${
              slaView === 'all'
                ? 'border-indigo-400 ring-2 ring-indigo-500/15'
                : 'border-slate-200/90 hover:border-slate-300'
            }`}
          >
            <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400 block">
              Finalistas presentados
            </span>
            <span className="text-2xl font-extrabold text-slate-900 block mt-1">
              {summary.totalPresentedFinalists}
            </span>
            <span className="text-[11px] text-slate-500 block mt-1">
              Base BTI29: {summary.baselineBti29DecisionsCount} · Sintéticos:{' '}
              {summary.syntheticRecordsCount}
            </span>
          </button>

          <button
            type="button"
            onClick={() => {
              setSlaView('pending');
              setPage(1);
            }}
            className={`text-left p-4 rounded-2xl border bg-white shadow-xs transition-all ${
              slaView === 'pending'
                ? 'border-indigo-400 ring-2 ring-indigo-500/15'
                : 'border-slate-200/90 hover:border-slate-300'
            }`}
          >
            <span className="text-[11px] font-bold uppercase tracking-wider text-indigo-500 block">
              Decisiones pendientes
            </span>
            <span className="text-2xl font-extrabold text-indigo-700 block mt-1">
              {summary.pendingDecisionsCount}
            </span>
            <span className="text-[11px] text-slate-500 block mt-1">
              En plazo: {summary.onTimePendingCount} · Próx. vencer: {summary.dueSoonPendingCount}
            </span>
          </button>

          <button
            type="button"
            onClick={() => {
              setSlaView('responded');
              setPage(1);
            }}
            className={`text-left p-4 rounded-2xl border bg-white shadow-xs transition-all ${
              slaView === 'responded'
                ? 'border-emerald-400 ring-2 ring-emerald-500/15'
                : 'border-slate-200/90 hover:border-slate-300'
            }`}
          >
            <span className="text-[11px] font-bold uppercase tracking-wider text-emerald-600 block">
              Respuestas recibidas
            </span>
            <span className="text-2xl font-extrabold text-emerald-700 block mt-1">
              {summary.respondedDecisionsCount}
            </span>
            <span className="text-[11px] text-slate-500 block mt-1">
              Aprob.: {summary.approvedDecisionsCount} · Rech.: {summary.rejectedDecisionsCount} ·
              En plazo: {summary.respondedWithinDeadlineCount}
            </span>
          </button>

          <button
            type="button"
            onClick={() => {
              setSlaView('overdue');
              setPage(1);
            }}
            className={`text-left p-4 rounded-2xl border bg-white shadow-xs transition-all ${
              slaView === 'overdue'
                ? 'border-rose-400 ring-2 ring-rose-500/15'
                : 'border-slate-200/90 hover:border-slate-300'
            }`}
          >
            <span className="text-[11px] font-bold uppercase tracking-wider text-rose-600 block">
              Decisiones vencidas
            </span>
            <span className="text-2xl font-extrabold text-rose-700 block mt-1">
              {summary.overduePendingCount}
            </span>
            <span className="text-[11px] text-slate-500 block mt-1">
              Superaron fecha límite SLA sin respuesta
            </span>
          </button>

          <div className="p-4 rounded-2xl border border-slate-200/90 bg-white shadow-xs">
            <span className="text-[11px] font-bold uppercase tracking-wider text-cyan-700 block">
              Promedio respuesta válido
            </span>
            <span className="text-lg font-extrabold text-slate-900 block mt-1 leading-tight">
              {summary.averageValidResponseDisplay}
            </span>
            <span className="text-[11px] text-slate-500 block mt-1">
              Muestras válidas: {summary.validObservedResponseSamplesCount}
              {summary.excludedTemporalAnomalyCount > 0
                ? ` · Excluidas: ${summary.excludedTemporalAnomalyCount}`
                : ''}
            </span>
          </div>

          <button
            type="button"
            onClick={() => {
              setSlaView('requires_followup');
              setPage(1);
            }}
            className={`text-left p-4 rounded-2xl border bg-white shadow-xs transition-all ${
              slaView === 'requires_followup'
                ? 'border-amber-400 ring-2 ring-amber-500/15'
                : 'border-slate-200/90 hover:border-slate-300'
            }`}
          >
            <span className="text-[11px] font-bold uppercase tracking-wider text-amber-600 block">
              Requieren seguimiento
            </span>
            <span className="text-2xl font-extrabold text-amber-700 block mt-1">
              {summary.casesRequiringFollowUpCount}
            </span>
            <span className="text-[11px] text-slate-500 block mt-1">
              Vencidas, próx. a vencer ({summary.dueSoonThresholdHours}h) o solicita info/eval.
            </span>
          </button>
        </div>
      )}

      {/* Sección informativa discreta: Comparación Académica Bizagi vs. Operación Medida */}
      {academic && summary && (
        <div className="bg-white rounded-2xl border border-slate-200/90 shadow-xs overflow-hidden">
          <div className="px-5 py-3.5 bg-gradient-to-r from-slate-50 via-indigo-50/40 to-cyan-50/40 border-b border-slate-200/80 flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-2">
              <span className="px-2 py-0.5 rounded-md bg-slate-900 text-white text-[10px] font-bold uppercase tracking-wider">
                Referencia Metodológica BPM
              </span>
              <span className="text-xs font-bold text-slate-800">
                Rediseño propuesto en Bizagi (metas académicas) vs. Operación medida en Agile
                Talent 360
              </span>
            </div>
            <button
              type="button"
              onClick={() => setShowAcademicComparison((prev) => !prev)}
              className="text-xs font-semibold text-indigo-700 hover:underline"
            >
              {showAcademicComparison ? 'Contraer comparativa' : 'Ver comparativa BPM'}
            </button>
          </div>

          {showAcademicComparison && (
            <div className="p-5 space-y-3 text-xs">
              <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
                {/* Columna 1: Estimaciones académicas Bizagi */}
                <div className="p-4 rounded-xl bg-slate-50 border border-slate-200/90 space-y-2">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-[11px] font-extrabold uppercase tracking-wider text-slate-700">
                      1. Rediseño propuesto en Bizagi (Estimación Académica)
                    </span>
                    <span className="px-2 py-0.5 rounded-full bg-slate-200 text-slate-700 text-[10px] font-semibold">
                      No es resultado operativo
                    </span>
                  </div>
                  <p className="text-[11px] text-slate-500">{academic.sourceReference}</p>
                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-1">
                    <div className="p-2.5 rounded-lg bg-white border border-slate-200">
                      <span className="text-[10px] font-semibold text-slate-400 block">
                        Espera decisión cliente
                      </span>
                      <span className="font-bold text-slate-900">
                        {academic.academicAsIsClientDecisionWaitMinutes.toLocaleString('es-CR')} →{' '}
                        {academic.academicToBeClientDecisionWaitMinutes.toLocaleString('es-CR')} min
                      </span>
                      <span className="text-[10px] text-slate-500 block">Meta teórica (24h → 8h)</span>
                    </div>
                    <div className="p-2.5 rounded-lg bg-white border border-slate-200">
                      <span className="text-[10px] font-semibold text-slate-400 block">
                        Coord. entrevistas
                      </span>
                      <span className="font-bold text-slate-900">
                        {academic.academicAsIsInterviewCoordinationWaitMinutes} →{' '}
                        {academic.academicToBeInterviewCoordinationWaitMinutes} min
                      </span>
                      <span className="text-[10px] text-slate-500 block">Estimación Taller 2</span>
                    </div>
                    <div className="p-2.5 rounded-lg bg-white border border-slate-200">
                      <span className="text-[10px] font-semibold text-slate-400 block">
                        Ciclo total estimado
                      </span>
                      <span className="font-bold text-slate-900">
                        {academic.academicAsIsTotalCycleMinutes.toLocaleString('es-CR')} →{' '}
                        {academic.academicToBeTotalCycleMinutes.toLocaleString('es-CR')} min
                      </span>
                      <span className="text-[10px] text-slate-500 block">
                        Reducción teórica ≈ {academic.academicExpectedReductionPercent}%
                      </span>
                    </div>
                  </div>
                </div>

                {/* Columna 2: Resultados medidos con registros reales PostgreSQL */}
                <div className="p-4 rounded-xl bg-indigo-50/45 border border-indigo-200/80 space-y-2">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-[11px] font-extrabold uppercase tracking-wider text-indigo-900">
                      2. Agile Talent 360 (Resultados Medidos en PostgreSQL)
                    </span>
                    <span className="px-2 py-0.5 rounded-full bg-indigo-100 text-indigo-800 text-[10px] font-bold">
                      Datos del sistema
                    </span>
                  </div>
                  <p className="text-[11px] text-slate-600">
                    Calculado únicamente con marcas UTC válidas registradas; las anomalías
                    temporales históricas (como INT-0003) quedan excluidas.
                  </p>
                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-1">
                    <div className="p-2.5 rounded-lg bg-white border border-indigo-200/70">
                      <span className="text-[10px] font-semibold text-slate-400 block">
                        Espera observada decisión
                      </span>
                      <span className="font-bold text-slate-900">
                        {academic.observedAverageClientDecisionWaitDisplay}
                      </span>
                      <span className="text-[10px] text-slate-500 block">
                        n = {academic.observedValidClientDecisionSamples} respuestas válidas
                      </span>
                    </div>
                    <div className="p-2.5 rounded-lg bg-white border border-indigo-200/70">
                      <span className="text-[10px] font-semibold text-slate-400 block">
                        Entrevista → Presentación
                      </span>
                      <span className="font-bold text-slate-900">
                        {summary.averageInterviewToPresentationDisplay}
                      </span>
                      <span className="text-[10px] text-slate-500 block">
                        n = {summary.validInterviewToPresentationSamplesCount} casos con entrevista
                        válida
                      </span>
                    </div>
                    <div className="p-2.5 rounded-lg bg-white border border-indigo-200/70">
                      <span className="text-[10px] font-semibold text-slate-400 block">
                        Composición de muestra
                      </span>
                      <span className="font-bold text-slate-900">
                        Pend.: {academic.observedPendingClientDecisionsCount} · Venc.:{' '}
                        {academic.observedOverdueClientDecisionsCount}
                      </span>
                      <span className="text-[10px] text-slate-500 block">
                        Sintéticos en muestra: {academic.syntheticDecisionsIncludedInSampleCount}
                      </span>
                    </div>
                  </div>
                </div>
              </div>

              <p className="text-[11px] text-slate-500 italic">
                Nota metodológica: {academic.methodologicalDisclaimer}
              </p>
            </div>
          )}
        </div>
      )}

      {/* Barra de Búsqueda, Filtros, Umbral Configurable y Ordenamiento */}
      <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-xs space-y-4">
        <div className="flex flex-col lg:flex-row gap-3">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              setAppliedSearch(searchInput.trim());
              setPage(1);
            }}
            className="flex-1 flex gap-2"
          >
            <input
              type="text"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Buscar por empresa cliente, vacante, candidato finalista, responsable o código DEC-0001..."
              className="flex-1 px-3.5 py-2 rounded-xl border border-slate-200 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
            />
            <button
              type="submit"
              className="px-4 py-2 rounded-xl bg-slate-900 text-white text-xs font-semibold hover:bg-slate-800"
            >
              Buscar
            </button>
          </form>

          {/* Vistas rápidas SLA */}
          <div className="flex flex-wrap items-center gap-1.5">
            {(
              [
                { id: 'all', label: 'Todas' },
                { id: 'pending', label: 'Pendientes' },
                { id: 'overdue', label: 'Vencidas' },
                { id: 'due_soon', label: 'Próx. a vencer' },
                { id: 'responded', label: 'Respondidas' },
              ] as const
            ).map((v) => (
              <button
                key={v.id}
                type="button"
                onClick={() => {
                  setSlaView(v.id);
                  setPage(1);
                }}
                className={`px-3 py-1.5 rounded-xl text-xs font-semibold border transition-colors ${
                  slaView === v.id
                    ? 'bg-indigo-600 text-white border-indigo-600'
                    : 'bg-slate-50 text-slate-600 border-slate-200 hover:bg-slate-100'
                }`}
              >
                {v.label}
              </button>
            ))}
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-6 gap-3">
          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-400 mb-1">
              Empresa cliente
            </label>
            <select
              value={clientFilter ?? ''}
              onChange={(e) => {
                setClientFilter(e.target.value ? Number(e.target.value) : null);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white"
            >
              <option value="">Todas las empresas</option>
              {catalogs?.clients.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-400 mb-1">
              Vacante
            </label>
            <select
              value={vacancyFilter ?? ''}
              onChange={(e) => {
                setVacancyFilter(e.target.value ? Number(e.target.value) : null);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white"
            >
              <option value="">Todas las vacantes</option>
              {catalogs?.vacancies.map((v) => (
                <option key={v.id} value={v.id}>
                  {v.jobCode} · {v.title}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-400 mb-1">
              Estado / Resultado
            </label>
            <select
              value={outcomeFilter}
              onChange={(e) => {
                setOutcomeFilter(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white"
            >
              <option value="">Todos los estados</option>
              {catalogs?.outcomes.map((o) => (
                <option key={o.code} value={o.code}>
                  {o.displayName}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-400 mb-1">
              Responsable interno
            </label>
            <select
              value={responsibleFilter}
              onChange={(e) => {
                setResponsibleFilter(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white"
            >
              <option value="">Todo el equipo</option>
              {catalogs?.responsibles.map((r) => (
                <option key={r.teamMemberId} value={r.fullName}>
                  {r.fullName}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-400 mb-1">
              Ordenar por
            </label>
            <select
              value={sortBy}
              onChange={(e) => setSortBy(e.target.value as any)}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white"
            >
              <option value="deadline_asc">Vencimiento más próximo</option>
              <option value="deadline_desc">Vencimiento más lejano</option>
              <option value="presented_desc">Presentación más reciente</option>
              <option value="presented_asc">Presentación más antigua</option>
              <option value="wait_desc">Mayor espera acumulada</option>
              <option value="client_asc">Empresa cliente (A–Z)</option>
            </select>
          </div>

          <div>
            <label
              className="block text-[10px] font-bold uppercase text-slate-400 mb-1"
              title="Umbral operativo configurable para alerta «Próximo a vencer»"
            >
              Umbral «Próx. vencer»
            </label>
            <select
              value={dueSoonThresholdHours}
              onChange={(e) => setDueSoonThresholdHours(Number(e.target.value))}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white"
            >
              <option value={12}>12 horas (configurable)</option>
              <option value={24}>24 horas (por defecto)</option>
              <option value={48}>48 horas (configurable)</option>
              <option value={72}>72 horas (configurable)</option>
            </select>
          </div>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-3 pt-1 border-t border-slate-100 text-xs">
          <div className="flex flex-wrap items-center gap-3">
            <div className="flex items-center gap-1.5">
              <span className="text-[11px] font-semibold text-slate-500">Presentado desde:</span>
              <input
                type="date"
                value={presentedFrom}
                onChange={(e) => {
                  setPresentedFrom(e.target.value);
                  setPage(1);
                }}
                className="px-2.5 py-1 rounded-lg border border-slate-200 text-xs"
              />
            </div>
            <div className="flex items-center gap-1.5">
              <span className="text-[11px] font-semibold text-slate-500">hasta:</span>
              <input
                type="date"
                value={presentedTo}
                onChange={(e) => {
                  setPresentedTo(e.target.value);
                  setPage(1);
                }}
                className="px-2.5 py-1 rounded-lg border border-slate-200 text-xs"
              />
            </div>
          </div>

          <div className="flex items-center gap-3">
            <span className="text-[11px] text-slate-400">
              Alerta «Próximo a vencer» parametrizada a {dueSoonThresholdHours}h previas al plazo
              (parámetro operativo configurable).
            </span>
            {hasActiveFilters && (
              <button
                type="button"
                onClick={handleClearFilters}
                className="text-xs font-bold text-indigo-600 hover:underline"
              >
                Limpiar filtros
              </button>
            )}
          </div>
        </div>
      </div>

      {/* Tabla Central de Seguimiento de Decisiones del Cliente */}
      <div className="bg-white rounded-2xl border border-slate-200/90 shadow-sm overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200/80 flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 className="text-sm font-extrabold text-slate-900">
              Expedientes de Presentación y Decisión por Postulación
            </h2>
            <p className="text-xs text-slate-500">
              Mostrando {listData?.items.length ?? 0} de {listData?.totalFilteredCount ?? 0}{' '}
              seguimientos registrados en PostgreSQL.
            </p>
          </div>
        </div>

        {loading ? (
          <div className="p-10 text-center text-xs text-slate-500">
            Consultando presentaciones de finalistas y plazos SLA...
          </div>
        ) : !listData?.items.length ? (
          <div className="p-10 text-center space-y-3">
            <p className="text-sm font-bold text-slate-800">
              No se encontraron seguimientos con los criterios actuales.
            </p>
            <p className="text-xs text-slate-500 max-w-lg mx-auto">
              Puede ajustar los filtros o presentar formalmente un candidato finalista vinculado a
              una postulación elegible.
            </p>
            {hasActiveFilters && (
              <button
                type="button"
                onClick={handleClearFilters}
                className="px-3.5 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-700 hover:bg-slate-50"
              >
                Ver todos los registros
              </button>
            )}
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="bg-slate-50/90 border-b border-slate-200 text-[10px] font-extrabold uppercase tracking-wider text-slate-500">
                  <th className="py-3.5 px-4">Cliente y Vacante</th>
                  <th className="py-3.5 px-4">Candidato Finalista · Postulación</th>
                  <th className="py-3.5 px-4">Presentación y Responsable</th>
                  <th className="py-3.5 px-4">Fecha Límite e Indicador SLA</th>
                  <th className="py-3.5 px-4">Estado Decisión · Respuesta</th>
                  <th className="py-3.5 px-4">Espera Observada y Próxima Acción</th>
                  <th className="py-3.5 px-4 text-right">Gestión</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {listData.items.map((item) => (
                  <tr
                    key={item.id}
                    className={`transition-colors hover:bg-slate-50/80 ${
                      item.isOverdue ? 'bg-rose-50/25' : ''
                    }`}
                  >
                    {/* Empresa cliente + Vacante */}
                    <td className="py-3.5 px-4 align-top">
                      <div className="flex items-center gap-1.5">
                        <span className="font-bold text-indigo-700 text-[11px]">
                          {item.decisionCode}
                        </span>
                        {item.isBaselineBti29 && (
                          <span className="px-1.5 py-0.5 rounded bg-cyan-50 border border-cyan-200 text-[9px] font-bold text-cyan-800">
                            BTI29
                          </span>
                        )}
                        {item.isSyntheticData && (
                          <span className="px-1.5 py-0.5 rounded bg-slate-100 border border-slate-200 text-[9px] font-semibold text-slate-600">
                            Sintético
                          </span>
                        )}
                      </div>
                      <button
                        type="button"
                        onClick={() =>
                          onOpenClient ? onOpenClient(item.clientId) : openDecisionDrawer(item.id)
                        }
                        className="font-bold text-slate-900 hover:text-indigo-700 block mt-0.5 text-left"
                      >
                        {item.clientName}
                      </button>
                      <button
                        type="button"
                        onClick={() =>
                          onOpenVacancy
                            ? onOpenVacancy(item.jobPositionId)
                            : openDecisionDrawer(item.id)
                        }
                        className="text-[11px] text-slate-600 hover:text-indigo-600 block text-left"
                      >
                        {item.jobCode} · {item.jobTitle}
                      </button>
                    </td>

                    {/* Candidato finalista + Postulación */}
                    <td className="py-3.5 px-4 align-top">
                      <button
                        type="button"
                        onClick={() =>
                          onOpenCandidate
                            ? onOpenCandidate(item.candidateId)
                            : openDecisionDrawer(item.id)
                        }
                        className="font-bold text-slate-900 hover:text-indigo-700 block text-left"
                      >
                        {item.candidateFullName}
                      </button>
                      <span className="text-[11px] text-slate-500 block">
                        {item.candidateCode} · Postulación #{item.jobApplicationId}
                      </span>
                      <span className="inline-block mt-1 px-2 py-0.5 rounded-full bg-slate-100 border border-slate-200 text-[10px] font-semibold text-slate-700">
                        Etapa: {item.applicationStatusDisplayName}
                      </span>
                    </td>

                    {/* Fecha presentación + Responsable interno */}
                    <td className="py-3.5 px-4 align-top">
                      <span className="font-semibold text-slate-900 block">
                        {formatCostaRicaDateTime(item.presentedAtUtc)}
                      </span>
                      <span className="text-[11px] text-slate-600 block mt-0.5">
                        Resp.: <span className="font-medium">{item.responsibleName}</span>
                      </span>
                      <span className="text-[10px] text-slate-400 block">
                        Vía {item.presentationChannelDisplayName}
                      </span>
                    </td>

                    {/* Fecha límite + Indicador vencimiento */}
                    <td className="py-3.5 px-4 align-top">
                      <span className="font-semibold text-slate-900 block">
                        {formatCostaRicaDateTime(item.decisionDeadlineUtc)}
                      </span>
                      <span
                        className={`inline-block mt-1 px-2 py-0.5 rounded-full text-[10px] font-bold border ${getSlaBadgeClasses(
                          item.slaAlertCode
                        )}`}
                      >
                        {item.slaAlertDisplayName}
                      </span>
                      <span className="text-[10px] text-slate-500 block mt-0.5">
                        {item.deadlineVarianceDisplay}
                      </span>
                    </td>

                    {/* Estado de la decisión + Fecha efectiva de respuesta */}
                    <td className="py-3.5 px-4 align-top">
                      <span
                        className={`inline-block px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${getOutcomeBadgeClasses(
                          item.outcomeCode
                        )}`}
                      >
                        {item.outcomeDisplayName}
                      </span>
                      {item.decisionDateUtc ? (
                        <span className="text-[11px] text-slate-700 font-medium block mt-1">
                          Resp.: {formatCostaRicaDateTime(item.decisionDateUtc)}
                        </span>
                      ) : (
                        <span className="text-[11px] text-slate-400 block mt-1">
                          Sin respuesta registrada
                        </span>
                      )}
                      {item.decidedByContact && (
                        <span className="text-[10px] text-slate-500 block">
                          Contacto: {item.decidedByContact}
                        </span>
                      )}
                    </td>

                    {/* Tiempo de espera observado + Próxima acción */}
                    <td className="py-3.5 px-4 align-top max-w-xs">
                      <span className="font-extrabold text-slate-900 block">
                        {item.observedWaitDisplay}
                      </span>
                      <span className="text-[11px] text-slate-600 line-clamp-2 block mt-0.5">
                        {item.nextAction}
                      </span>
                      {item.hasTemporalAnomaly && (
                        <span className="inline-block mt-1 px-2 py-0.5 rounded bg-amber-100 border border-amber-300 text-[10px] font-bold text-amber-900">
                          Anomalía excluida BPM
                        </span>
                      )}
                    </td>

                    {/* Acciones rápidas */}
                    <td className="py-3.5 px-4 align-top text-right whitespace-nowrap">
                      <div className="inline-flex flex-col items-end gap-1.5">
                        <button
                          type="button"
                          onClick={() => openDecisionDrawer(item.id)}
                          className="px-3 py-1.5 rounded-lg bg-slate-900 text-white text-[11px] font-bold hover:bg-slate-800"
                        >
                          Expediente
                        </button>
                        <div className="flex items-center gap-1">
                          <button
                            type="button"
                            onClick={() =>
                              requireWriteUnlock(() =>
                                setOperationModalState({
                                  open: true,
                                  operation: 'decision',
                                  decision: item,
                                })
                              )
                            }
                            className="px-2.5 py-1 rounded-lg border border-indigo-200 bg-indigo-50 text-indigo-800 text-[10px] font-bold hover:bg-indigo-100"
                          >
                            {item.isDefinitiveDecision ? 'Rectificar' : 'Decisión'}
                          </button>
                          <button
                            type="button"
                            onClick={() =>
                              requireWriteUnlock(() =>
                                setOperationModalState({
                                  open: true,
                                  operation: 'followup',
                                  decision: item,
                                })
                              )
                            }
                            className="px-2.5 py-1 rounded-lg border border-slate-200 bg-white text-slate-700 text-[10px] font-semibold hover:bg-slate-50"
                          >
                            Seguimiento ({item.followUpActionsCount})
                          </button>
                        </div>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {/* Paginación */}
        {listData && listData.totalPages > 1 && (
          <div className="px-6 py-3.5 bg-slate-50 border-t border-slate-200 flex items-center justify-between text-xs">
            <span className="text-slate-500">
              Página {listData.page} de {listData.totalPages} ({listData.totalFilteredCount}{' '}
              registros)
            </span>
            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="px-3 py-1.5 rounded-lg border border-slate-200 bg-white font-semibold disabled:opacity-40"
              >
                Anterior
              </button>
              <button
                type="button"
                disabled={page >= listData.totalPages}
                onClick={() => setPage((p) => p + 1)}
                className="px-3 py-1.5 rounded-lg border border-slate-200 bg-white font-semibold disabled:opacity-40"
              >
                Siguiente
              </button>
            </div>
          </div>
        )}
      </div>

      {/* Expediente lateral detallado */}
      {selectedDecisionId !== null && (
        <ClientDecisionDetailDrawer
          detail={decisionDetail}
          loading={detailLoading}
          onClose={() => {
            setSelectedDecisionId(null);
            setDecisionDetail(null);
          }}
          onTriggerOperation={(op, dec) =>
            requireWriteUnlock(() =>
              setOperationModalState({ open: true, operation: op, decision: dec })
            )
          }
          onOpenClient={onOpenClient}
          onOpenVacancy={onOpenVacancy}
          onOpenCandidate={onOpenCandidate}
          onOpenInterview={onOpenInterview}
        />
      )}

      {/* Modal: Presentar Finalista */}
      {presentModalState.open && catalogs && (
        <PresentFinalistModal
          eligibleApplications={catalogs.eligibleApplications}
          responsibles={catalogs.responsibles}
          communicationChannels={catalogs.communicationChannels}
          preselectedApplicationId={presentModalState.preselectedAppId}
          defaultOperatorRef={operatorRef}
          onPresent={handlePresentFinalist}
          onClose={() => setPresentModalState({ open: false, preselectedAppId: null })}
        />
      )}

      {/* Modal: Registrar Decisión / Actualizar Plazo / Registrar Seguimiento */}
      {operationModalState?.open && catalogs && (
        <ClientDecisionOperationsModal
          operation={operationModalState.operation}
          decision={operationModalState.decision}
          outcomes={catalogs.outcomes}
          communicationChannels={catalogs.communicationChannels}
          followUpActions={catalogs.followUpActions}
          responsibles={catalogs.responsibles}
          clients={catalogs.clients}
          defaultOperatorRef={operatorRef}
          onRecordDecision={handleRecordDecision}
          onUpdateDeadline={handleUpdateDeadline}
          onRecordFollowUp={handleRecordFollowUp}
          onSwitchOperation={(nextOp) =>
            setOperationModalState((prev) => (prev ? { ...prev, operation: nextOp } : null))
          }
          onClose={() => setOperationModalState(null)}
        />
      )}

      {/* Modal de Clave Temporal de Escritura */}
      {showAuthModal && (
        <DemoWriteAuthModal
          onClose={() => {
            setShowAuthModal(false);
            setPendingPostAuthAction(null);
          }}
          onAuthorized={() => {
            syncAuthSession();
            setShowAuthModal(false);
            if (pendingPostAuthAction) {
              const fn = pendingPostAuthAction;
              setPendingPostAuthAction(null);
              fn();
            }
          }}
        />
      )}
    </div>
  );
};
