import React, { useCallback, useEffect, useState } from 'react';
import {
  cancelInterview,
  fetchInterviewCatalogs,
  fetchInterviewDetail,
  fetchInterviews,
  recordInterviewResult,
  rescheduleInterview,
  scheduleInterview,
  updateInterview,
} from '../services/interviewsApi';
import {
  CancelInterviewPayload,
  InterviewDetail,
  InterviewFormCatalogs,
  InterviewListItem,
  InterviewsListResponse,
  RecordInterviewResultPayload,
  RescheduleInterviewPayload,
  ScheduleInterviewPayload,
  UpdateInterviewPayload,
} from '../types/interviews';
import {
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { InterviewScheduleModal } from '../components/interviews/InterviewScheduleModal';
import {
  InterviewOperationsModal,
  InterviewOperationType,
} from '../components/interviews/InterviewOperationsModal';
import { InterviewDetailDrawer } from '../components/interviews/InterviewDetailDrawer';
import { formatCostaRicaDateTime } from '../components/interviews/costaRicaDateFormat';

interface InterviewsPageProps {
  preselectedInterviewId?: number | null;
  onClearPreselectedInterview?: () => void;
  preselectedScheduleApplicationId?: number | null;
  onClearPreselectedScheduleApplication?: () => void;
  onOpenCandidate?: (candidateId: number) => void;
  onOpenVacancy?: (vacancyId: number) => void;
  onOpenClient?: (clientId: number) => void;
}

function getRowStatusBadge(item: InterviewListItem): string {
  if (item.isNoShow) return 'bg-orange-100 text-orange-800 border-orange-200';
  if (item.status === 'Completada') return 'bg-emerald-100 text-emerald-800 border-emerald-200';
  if (item.status === 'Cancelada') return 'bg-rose-100 text-rose-800 border-rose-200';
  if (item.isOverduePending) return 'bg-amber-100 text-amber-800 border-amber-300';
  if (item.status === 'Reprogramada') return 'bg-violet-100 text-violet-800 border-violet-200';
  return 'bg-indigo-100 text-indigo-800 border-indigo-200';
}

export const InterviewsPage: React.FC<InterviewsPageProps> = ({
  preselectedInterviewId,
  onClearPreselectedInterview,
  preselectedScheduleApplicationId,
  onClearPreselectedScheduleApplication,
  onOpenCandidate,
  onOpenVacancy,
  onOpenClient,
}) => {
  const [catalogs, setCatalogs] = useState<InterviewFormCatalogs | null>(null);
  const [listData, setListData] = useState<InterviewsListResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  // Filters
  const [searchInput, setSearchInput] = useState('');
  const [appliedSearch, setAppliedSearch] = useState('');
  const [timeView, setTimeView] = useState<
    'all' | 'upcoming' | 'pending' | 'overdue' | 'completed'
  >('all');
  const [statusFilter, setStatusFilter] = useState('');
  const [modalityFilter, setModalityFilter] = useState('');
  const [interviewerFilter, setInterviewerFilter] = useState('');
  const [scheduledFrom, setScheduledFrom] = useState('');
  const [scheduledTo, setScheduledTo] = useState('');
  const [page, setPage] = useState(1);

  // Expediente lateral
  const [selectedInterviewId, setSelectedInterviewId] = useState<number | null>(null);
  const [interviewDetail, setInterviewDetail] = useState<InterviewDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Modales de operación
  const [scheduleModalState, setScheduleModalState] = useState<{
    open: boolean;
    mode: 'create' | 'edit';
    preselectedAppId?: number | null;
    editingInterview?: InterviewListItem | null;
  }>({ open: false, mode: 'create' });

  const [operationModalState, setOperationModalState] = useState<{
    open: boolean;
    operation: InterviewOperationType;
    interview: InterviewListItem;
  } | null>(null);

  // Protección temporal de escritura reutilizada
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

  const requireWriteUnlock = useCallback((action: () => void) => {
    if (hasActiveDemoWriteSession('Recruitment.Write')) {
      action();
    } else {
      setPendingPostAuthAction(() => action);
      setShowAuthModal(true);
    }
  }, []);

  const loadCatalogs = useCallback(async () => {
    try {
      const cat = await fetchInterviewCatalogs();
      setCatalogs(cat);
    } catch (err: any) {
      setErrorMsg(err?.message || 'Error al cargar catálogos de entrevistas.');
    }
  }, []);

  const loadInterviews = useCallback(async () => {
    setLoading(true);
    setErrorMsg(null);
    try {
      const res = await fetchInterviews({
        search: appliedSearch || undefined,
        timeView: timeView === 'all' ? undefined : timeView,
        status: statusFilter || undefined,
        modality: modalityFilter || undefined,
        interviewer: interviewerFilter || undefined,
        scheduledFrom: scheduledFrom || undefined,
        scheduledTo: scheduledTo || undefined,
        page,
        pageSize: 25,
      });
      setListData(res);
    } catch (err: any) {
      setErrorMsg(err?.message || 'Error al consultar entrevistas desde PostgreSQL.');
    } finally {
      setLoading(false);
    }
  }, [
    appliedSearch,
    timeView,
    statusFilter,
    modalityFilter,
    interviewerFilter,
    scheduledFrom,
    scheduledTo,
    page,
  ]);

  const openInterviewDetail = useCallback(async (id: number) => {
    setSelectedInterviewId(id);
    setDetailLoading(true);
    try {
      const detail = await fetchInterviewDetail(id);
      setInterviewDetail(detail);
    } catch (err: any) {
      setErrorMsg(err?.message || 'No fue posible abrir el expediente de la entrevista.');
    } finally {
      setDetailLoading(false);
    }
  }, []);

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadInterviews();
  }, [loadInterviews]);

  useEffect(() => {
    if (preselectedInterviewId) {
      openInterviewDetail(preselectedInterviewId);
      onClearPreselectedInterview?.();
    }
  }, [preselectedInterviewId, openInterviewDetail, onClearPreselectedInterview]);

  useEffect(() => {
    if (preselectedScheduleApplicationId && catalogs) {
      requireWriteUnlock(() => {
        setScheduleModalState({
          open: true,
          mode: 'create',
          preselectedAppId: preselectedScheduleApplicationId,
        });
      });
      onClearPreselectedScheduleApplication?.();
    }
  }, [
    preselectedScheduleApplicationId,
    catalogs,
    requireWriteUnlock,
    onClearPreselectedScheduleApplication,
  ]);

  const refreshAllAfterMutation = async (focusInterviewId?: number) => {
    await Promise.all([loadInterviews(), loadCatalogs()]);
    const idToReload = focusInterviewId ?? selectedInterviewId;
    if (idToReload) {
      const detail = await fetchInterviewDetail(idToReload);
      setSelectedInterviewId(idToReload);
      setInterviewDetail(detail);
    }
  };

  const handleAuthErrorIfNeeded = (err: any) => {
    if (err?.status === 401 || err?.status === 403) {
      clearDemoWriteSession();
      syncAuthSession();
      setShowAuthModal(true);
    }
  };

  const handleSchedule = async (payload: ScheduleInterviewPayload) => {
    try {
      const created = await scheduleInterview(payload);
      await refreshAllAfterMutation(created.interview.id);
      showToast(
        `Entrevista INT-${String(created.interview.id).padStart(4, '0')} (Ronda #${
          created.interview.roundNumber
        }) programada y auditada en PostgreSQL.`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleUpdate = async (id: number, payload: UpdateInterviewPayload) => {
    try {
      const updated = await updateInterview(id, payload);
      await refreshAllAfterMutation(updated.interview.id);
      showToast(
        `Entrevista INT-${String(updated.interview.id).padStart(4, '0')} actualizada.`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleReschedule = async (id: number, payload: RescheduleInterviewPayload) => {
    try {
      const updated = await rescheduleInterview(id, payload);
      await refreshAllAfterMutation(updated.interview.id);
      showToast(
        `Entrevista INT-${String(updated.interview.id).padStart(4, '0')} reprogramada con trazabilidad.`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleCancel = async (id: number, payload: CancelInterviewPayload) => {
    try {
      const updated = await cancelInterview(id, payload);
      await refreshAllAfterMutation(updated.interview.id);
      showToast(
        updated.interview.isNoShow
          ? `Incumplimiento «No asistió» registrado en INT-${String(
              updated.interview.id
            ).padStart(4, '0')}.`
          : `Entrevista INT-${String(updated.interview.id).padStart(
              4,
              '0'
            )} cancelada y auditada.`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleRecordResult = async (id: number, payload: RecordInterviewResultPayload) => {
    try {
      const updated = await recordInterviewResult(id, payload);
      await refreshAllAfterMutation(updated.interview.id);
      showToast(
        `Resultado humano registrado en INT-${String(updated.interview.id).padStart(
          4,
          '0'
        )} (${updated.interview.resultOutcomeDisplayName}).`
      );
    } catch (err: any) {
      handleAuthErrorIfNeeded(err);
      throw err;
    }
  };

  const handleClearFilters = () => {
    setSearchInput('');
    setAppliedSearch('');
    setTimeView('all');
    setStatusFilter('');
    setModalityFilter('');
    setInterviewerFilter('');
    setScheduledFrom('');
    setScheduledTo('');
    setPage(1);
  };

  const hasActiveFilters = Boolean(
    appliedSearch ||
      timeView !== 'all' ||
      statusFilter ||
      modalityFilter ||
      interviewerFilter ||
      scheduledFrom ||
      scheduledTo
  );

  return (
    <div className="space-y-6">
      {/* Encabezado Ejecutivo del Módulo */}
      <div className="bg-white rounded-2xl border border-slate-200/90 p-6 shadow-sm flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div>
          <div className="flex flex-wrap items-center gap-2 mb-1.5">
            <span className="px-2.5 py-0.5 rounded-full bg-[#EEF2FF] text-[#4F46E5] text-[11px] font-bold uppercase tracking-wider border border-indigo-200/80">
              Procesos de Talento · Bloque 4C.1
            </span>
            <span className="text-xs text-slate-400 font-medium">
              Postulación → Entrevista · Horario Costa Rica (UTC-6)
            </span>
          </div>
          <h1 className="text-2xl font-extrabold tracking-tight text-slate-900">
            Gestión Funcional de Entrevistas
          </h1>
          <p className="text-xs text-slate-500 mt-1 max-w-3xl">
            Programación por postulación, múltiples rondas, reprogramaciones auditadas, control de
            asistencia, evaluación humana manual y trazabilidad conectada con Vacantes y Candidatos.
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
            onClick={() => loadInterviews()}
            className="px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs font-semibold text-slate-700 hover:bg-slate-50 transition-colors"
          >
            Actualizar datos
          </button>
          <button
            type="button"
            onClick={() =>
              requireWriteUnlock(() =>
                setScheduleModalState({ open: true, mode: 'create', preselectedAppId: null })
              )
            }
            className="px-4 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 transition-opacity"
          >
            + Programar Entrevista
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
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
          {errorMsg}
        </div>
      )}

      {/* Tarjetas de Indicadores Reales desde PostgreSQL */}
      <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3.5">
        <button
          type="button"
          onClick={() => {
            setTimeView('all');
            setStatusFilter('');
            setPage(1);
          }}
          className={`text-left p-4 rounded-2xl border transition-all bg-white shadow-sm ${
            timeView === 'all' && !statusFilter
              ? 'border-[#6366F1] ring-2 ring-[#6366F1]/15'
              : 'border-slate-200/90 hover:border-slate-300'
          }`}
        >
          <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
            Total Registradas
          </span>
          <span className="text-2xl font-extrabold text-slate-900 mt-1 block">
            {listData?.totalCount ?? '—'}
          </span>
          <span className="text-[11px] text-slate-500 mt-0.5 block">
            Pendientes: {listData?.pendingTotalCount ?? 0}
          </span>
        </button>

        <button
          type="button"
          onClick={() => {
            setTimeView('upcoming');
            setStatusFilter('');
            setPage(1);
          }}
          className={`text-left p-4 rounded-2xl border transition-all bg-white shadow-sm ${
            timeView === 'upcoming'
              ? 'border-[#6366F1] ring-2 ring-[#6366F1]/15'
              : 'border-slate-200/90 hover:border-slate-300'
          }`}
        >
          <span className="text-[10px] font-bold uppercase tracking-wider text-indigo-600 block">
            Próximas Citas
          </span>
          <span className="text-2xl font-extrabold text-indigo-700 mt-1 block">
            {listData?.upcomingCount ?? '—'}
          </span>
          <span className="text-[11px] text-slate-500 mt-0.5 block">En agenda futura</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setTimeView('overdue');
            setStatusFilter('');
            setPage(1);
          }}
          className={`text-left p-4 rounded-2xl border transition-all bg-white shadow-sm ${
            timeView === 'overdue'
              ? 'border-amber-500 ring-2 ring-amber-500/15'
              : 'border-slate-200/90 hover:border-slate-300'
          }`}
        >
          <span className="text-[10px] font-bold uppercase tracking-wider text-amber-600 block">
            Vencidas / Sin Realizar
          </span>
          <span className="text-2xl font-extrabold text-amber-700 mt-1 block">
            {listData?.overduePendingCount ?? '—'}
          </span>
          <span className="text-[11px] text-slate-500 mt-0.5 block">Requieren seguimiento</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setTimeView('completed');
            setStatusFilter('');
            setPage(1);
          }}
          className={`text-left p-4 rounded-2xl border transition-all bg-white shadow-sm ${
            timeView === 'completed'
              ? 'border-emerald-500 ring-2 ring-emerald-500/15'
              : 'border-slate-200/90 hover:border-slate-300'
          }`}
        >
          <span className="text-[10px] font-bold uppercase tracking-wider text-emerald-600 block">
            Realizadas
          </span>
          <span className="text-2xl font-extrabold text-emerald-700 mt-1 block">
            {listData?.completedCount ?? '—'}
          </span>
          <span className="text-[11px] text-slate-500 mt-0.5 block">
            {(listData?.temporalAnomalyCount ?? 0) > 0
              ? `Válidas BPM: ${listData?.bpmValidCompletedCount ?? 0} · ${listData?.temporalAnomalyCount} excl. hist.`
              : 'Con dictamen manual'}
          </span>
        </button>

        <button
          type="button"
          onClick={() => {
            setTimeView('all');
            setStatusFilter('Reprogramada');
            setPage(1);
          }}
          className={`text-left p-4 rounded-2xl border transition-all bg-white shadow-sm ${
            statusFilter === 'Reprogramada'
              ? 'border-violet-500 ring-2 ring-violet-500/15'
              : 'border-slate-200/90 hover:border-slate-300'
          }`}
        >
          <span className="text-[10px] font-bold uppercase tracking-wider text-violet-600 block">
            Reprogramadas
          </span>
          <span className="text-2xl font-extrabold text-violet-700 mt-1 block">
            {listData?.rescheduledCount ?? '—'}
          </span>
          <span className="text-[11px] text-slate-500 mt-0.5 block">Activas reagendadas</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setTimeView('all');
            setStatusFilter(
              (listData?.noShowCount ?? 0) > 0 && statusFilter !== 'NoAsistio'
                ? 'NoAsistio'
                : 'Cancelada'
            );
            setPage(1);
          }}
          className={`text-left p-4 rounded-2xl border transition-all bg-white shadow-sm ${
            statusFilter === 'Cancelada' || statusFilter === 'NoAsistio'
              ? 'border-rose-500 ring-2 ring-rose-500/15'
              : 'border-slate-200/90 hover:border-slate-300'
          }`}
        >
          <span className="text-[10px] font-bold uppercase tracking-wider text-rose-600 block">
            Canceladas / No asistió
          </span>
          <span className="text-2xl font-extrabold text-rose-700 mt-1 block">
            {(listData?.cancelledCount ?? 0) + (listData?.noShowCount ?? 0)}
          </span>
          <span className="text-[11px] text-slate-500 mt-0.5 block">
            Cancel.: {listData?.cancelledCount ?? 0} · No asistió: {listData?.noShowCount ?? 0}
          </span>
        </button>
      </div>

      {/* Pestañas Operativas + Filtros */}
      <div className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="inline-flex flex-wrap rounded-xl bg-slate-100 p-1 gap-1">
            {[
              { id: 'all', label: 'Todas' },
              { id: 'upcoming', label: 'Próximas' },
              { id: 'pending', label: 'Pendientes' },
              { id: 'overdue', label: 'Vencidas / No realizadas' },
              { id: 'completed', label: 'Realizadas' },
            ].map((tab) => (
              <button
                key={tab.id}
                type="button"
                onClick={() => {
                  setTimeView(tab.id as any);
                  setPage(1);
                }}
                className={`px-3 py-1.5 rounded-lg text-xs font-bold transition-all ${
                  timeView === tab.id
                    ? 'bg-white text-[#4F46E5] shadow-sm'
                    : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          {hasActiveFilters && (
            <button
              type="button"
              onClick={handleClearFilters}
              className="text-xs font-semibold text-[#4F46E5] hover:underline"
            >
              Limpiar filtros activos
            </button>
          )}
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault();
            setAppliedSearch(searchInput.trim());
            setPage(1);
          }}
          className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-6 gap-3 text-xs"
        >
          <div className="lg:col-span-2 flex gap-2">
            <input
              type="text"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Buscar por candidato, vacante o empresa cliente..."
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
            <button
              type="submit"
              className="px-3.5 py-2 rounded-xl bg-slate-900 text-white font-semibold hover:bg-slate-800 shrink-0"
            >
              Buscar
            </button>
          </div>

          <select
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            aria-label="Filtrar por estado"
            className="px-3 py-2 rounded-xl border border-slate-200 bg-white text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
          >
            <option value="">Todos los estados</option>
            {(catalogs?.statuses ?? []).map((st) => (
              <option key={st.code} value={st.code}>
                {st.displayName}
              </option>
            ))}
          </select>

          <select
            value={modalityFilter}
            onChange={(e) => {
              setModalityFilter(e.target.value);
              setPage(1);
            }}
            aria-label="Filtrar por modalidad"
            className="px-3 py-2 rounded-xl border border-slate-200 bg-white text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
          >
            <option value="">Todas las modalidades</option>
            {(catalogs?.modalities ?? []).map((m) => (
              <option key={m.code} value={m.code}>
                {m.displayName}
              </option>
            ))}
          </select>

          <select
            value={interviewerFilter}
            onChange={(e) => {
              setInterviewerFilter(e.target.value);
              setPage(1);
            }}
            aria-label="Filtrar por responsable"
            className="px-3 py-2 rounded-xl border border-slate-200 bg-white text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
          >
            <option value="">Todos los responsables</option>
            {(catalogs?.interviewers ?? []).map((m) => (
              <option key={m.fullName} value={m.fullName}>
                {m.fullName}
              </option>
            ))}
          </select>

          <div className="flex items-center gap-1.5">
            <input
              type="date"
              value={scheduledFrom}
              onChange={(e) => {
                setScheduledFrom(e.target.value);
                setPage(1);
              }}
              title="Desde fecha (CR)"
              className="w-1/2 px-2 py-2 rounded-xl border border-slate-200 text-slate-700 font-mono text-[11px]"
            />
            <input
              type="date"
              value={scheduledTo}
              onChange={(e) => {
                setScheduledTo(e.target.value);
                setPage(1);
              }}
              title="Hasta fecha (CR)"
              className="w-1/2 px-2 py-2 rounded-xl border border-slate-200 text-slate-700 font-mono text-[11px]"
            />
          </div>
        </form>
      </div>

      {/* Tabla Principal de Entrevistas */}
      <div className="bg-white rounded-2xl border border-slate-200/90 shadow-sm overflow-hidden">
        {loading ? (
          <div className="p-12 text-center text-slate-500 text-sm">
            Consultando entrevistas en PostgreSQL...
          </div>
        ) : !listData || listData.items.length === 0 ? (
          <div className="p-12 text-center space-y-2">
            <p className="text-sm font-bold text-slate-800">
              No se encontraron entrevistas con los criterios actuales
            </p>
            <p className="text-xs text-slate-500">
              Ajuste los filtros o programe una nueva entrevista vinculada a una postulación activa.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-slate-50 border-b border-slate-200 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="py-3.5 px-4">Ronda / Entrevista</th>
                  <th className="py-3.5 px-4">Candidato</th>
                  <th className="py-3.5 px-4">Vacante y Cliente</th>
                  <th className="py-3.5 px-4">Fechas (Costa Rica) / Modalidad</th>
                  <th className="py-3.5 px-4">Responsable</th>
                  <th className="py-3.5 px-4">Estado / Resultado</th>
                  <th className="py-3.5 px-4 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {listData.items.map((item) => (
                  <tr
                    key={item.id}
                    onClick={() => openInterviewDetail(item.id)}
                    className="hover:bg-indigo-50/35 transition-colors cursor-pointer"
                  >
                    <td className="py-3.5 px-4 align-top">
                      <div className="flex items-center gap-1.5">
                        <span className="font-mono font-bold text-slate-900">
                          INT-{String(item.id).padStart(4, '0')}
                        </span>
                        <span className="px-1.5 py-0.5 rounded bg-slate-100 text-slate-700 font-mono text-[10px] font-bold">
                          R#{item.roundNumber}
                        </span>
                        {item.isSyntheticData && (
                          <span className="px-1.5 py-0.5 rounded bg-amber-50 text-amber-700 border border-amber-200 text-[9px] font-bold">
                            Simulado
                          </span>
                        )}
                      </div>
                      <p className="font-semibold text-slate-700 mt-0.5">{item.interviewType}</p>
                    </td>

                    <td className="py-3.5 px-4 align-top">
                      <p className="font-bold text-slate-900">{item.candidateFullName}</p>
                      <p className="font-mono text-[11px] text-slate-500">
                        {item.candidateCode} · Post. #{item.jobApplicationId}
                      </p>
                    </td>

                    <td className="py-3.5 px-4 align-top">
                      <p className="font-bold text-slate-900">
                        {item.jobCode} · {item.jobTitle}
                      </p>
                      <p className="text-[11px] text-slate-500">
                        {item.clientName} · Etapa: {item.applicationStageName}
                      </p>
                    </td>

                    <td className="py-3.5 px-4 align-top space-y-1">
                      <div>
                        <span className="text-[10px] font-bold uppercase tracking-wide text-slate-400 block">
                          Programada
                        </span>
                        <p className="font-bold text-slate-800">
                          {formatCostaRicaDateTime(item.scheduledAtCostaRica)}
                        </p>
                      </div>
                      {item.completedAtCostaRica && (
                        <div>
                          <span className="text-[10px] font-bold uppercase tracking-wide text-emerald-700 block">
                            Realizada efectiva
                          </span>
                          <p
                            className={`font-semibold ${
                              item.hasTemporalAnomaly ? 'text-amber-800' : 'text-emerald-800'
                            }`}
                          >
                            {formatCostaRicaDateTime(item.completedAtCostaRica)}
                          </p>
                        </div>
                      )}
                      <p className="text-[11px] text-slate-500">
                        {item.modalityDisplayName}
                        {item.locationOrLinkDetail ? ` · ${item.locationOrLinkDetail}` : ''}
                      </p>
                    </td>

                    <td className="py-3.5 px-4 align-top">
                      <p className="font-semibold text-slate-800">{item.interviewerName}</p>
                    </td>

                    <td className="py-3.5 px-4 align-top">
                      <span
                        className={`inline-flex px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${getRowStatusBadge(
                          item
                        )}`}
                      >
                        {item.statusDisplayName}
                        {item.isOverduePending ? ' · Vencida' : ''}
                      </span>
                      <p className="text-[11px] text-slate-500 mt-1">
                        {item.resultOutcomeDisplayName || 'Pendiente'}
                      </p>
                      {item.hasTemporalAnomaly && (
                        <span
                          title={item.temporalAnomalyDetail || undefined}
                          className="inline-flex mt-1.5 px-2 py-0.5 rounded-md bg-amber-50 text-amber-800 border border-amber-300 text-[10px] font-bold"
                        >
                          Anomalía histórica · Excluida BPM
                        </span>
                      )}
                    </td>

                    <td
                      className="py-3.5 px-4 align-top text-right"
                      onClick={(e) => e.stopPropagation()}
                    >
                      <div className="inline-flex flex-wrap justify-end gap-1.5">
                        {item.isEditable && (
                          <>
                            <button
                              type="button"
                              onClick={() =>
                                requireWriteUnlock(() =>
                                  setOperationModalState({
                                    open: true,
                                    operation: 'result',
                                    interview: item,
                                  })
                                )
                              }
                              className="px-2.5 py-1 rounded-lg bg-[#EEF2FF] text-[#4F46E5] font-bold hover:bg-indigo-100"
                            >
                              Realizar
                            </button>
                            <button
                              type="button"
                              onClick={() =>
                                requireWriteUnlock(() =>
                                  setOperationModalState({
                                    open: true,
                                    operation: 'reschedule',
                                    interview: item,
                                  })
                                )
                              }
                              className="px-2.5 py-1 rounded-lg bg-amber-50 text-amber-800 font-semibold hover:bg-amber-100"
                            >
                              Reprog.
                            </button>
                            <button
                              type="button"
                              onClick={() =>
                                requireWriteUnlock(() =>
                                  setOperationModalState({
                                    open: true,
                                    operation: 'cancel',
                                    interview: item,
                                  })
                                )
                              }
                              className="px-2.5 py-1 rounded-lg bg-rose-50 text-rose-700 font-semibold hover:bg-rose-100"
                            >
                              Cancelar
                            </button>
                          </>
                        )}
                        <button
                          type="button"
                          onClick={() => openInterviewDetail(item.id)}
                          className="px-2.5 py-1 rounded-lg border border-slate-200 text-slate-700 font-semibold hover:bg-slate-50"
                        >
                          Expediente
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Expediente lateral */}
      {(selectedInterviewId !== null || detailLoading) && (
        <InterviewDetailDrawer
          detail={interviewDetail}
          loading={detailLoading}
          onClose={() => {
            setSelectedInterviewId(null);
            setInterviewDetail(null);
          }}
          onEditPending={(interview) =>
            requireWriteUnlock(() =>
              setScheduleModalState({
                open: true,
                mode: 'edit',
                editingInterview: interview,
              })
            )
          }
          onScheduleNewRound={(appId) =>
            requireWriteUnlock(() =>
              setScheduleModalState({
                open: true,
                mode: 'create',
                preselectedAppId: appId,
              })
            )
          }
          onOpenOperation={(interview, op) =>
            requireWriteUnlock(() =>
              setOperationModalState({
                open: true,
                operation: op,
                interview,
              })
            )
          }
          onSelectOtherInterview={(otherId) => openInterviewDetail(otherId)}
          onOpenCandidate={onOpenCandidate}
          onOpenVacancy={onOpenVacancy}
          onOpenClient={onOpenClient}
        />
      )}

      {/* Modal Programación / Edición */}
      {scheduleModalState.open && catalogs && (
        <InterviewScheduleModal
          mode={scheduleModalState.mode}
          eligibleApplications={catalogs.eligibleApplications}
          interviewers={catalogs.interviewers}
          interviewTypes={catalogs.interviewTypes}
          modalities={catalogs.modalities}
          preselectedApplicationId={scheduleModalState.preselectedAppId}
          editingInterview={scheduleModalState.editingInterview}
          onSchedule={handleSchedule}
          onUpdate={handleUpdate}
          onClose={() => setScheduleModalState({ open: false, mode: 'create' })}
        />
      )}

      {/* Modal Reprogramación / Cancelación / Resultado */}
      {operationModalState?.open && catalogs && (
        <InterviewOperationsModal
          operation={operationModalState.operation}
          interview={operationModalState.interview}
          interviewers={catalogs.interviewers}
          modalities={catalogs.modalities}
          resultOutcomes={catalogs.completionOutcomes}
          cancellationOutcomes={catalogs.cancellationTypes}
          onReschedule={handleReschedule}
          onCancel={handleCancel}
          onRecordResult={handleRecordResult}
          onSwitchOperation={(nextOp) =>
            setOperationModalState((prev) => (prev ? { ...prev, operation: nextOp } : null))
          }
          onClose={() => setOperationModalState(null)}
        />
      )}

      {/* Protección de Escritura Temporal Reutilizada */}
      {showAuthModal && (
        <DemoWriteAuthModal
          onAuthorized={() => {
            setShowAuthModal(false);
            syncAuthSession();
            if (pendingPostAuthAction) {
              const fn = pendingPostAuthAction;
              setPendingPostAuthAction(null);
              fn();
            }
          }}
          onClose={() => {
            setShowAuthModal(false);
            setPendingPostAuthAction(null);
          }}
        />
      )}
    </div>
  );
};
