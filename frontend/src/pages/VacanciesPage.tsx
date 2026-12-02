import React, { useCallback, useEffect, useState } from 'react';
import {
  CreateVacancyPayload,
  RecruiterWorkloadItem,
  ReopenVacancyPayload,
  TransitionVacancyStatusPayload,
  UpdateVacancyPayload,
  VacancyDetail,
  VacancyFormCatalogs,
  VacancyListItem,
} from '../types/vacancies';
import {
  createVacancy,
  fetchVacancies,
  fetchVacancyCatalogs,
  fetchVacancyDetail,
  reopenVacancy,
  transitionVacancyStatus,
  updateVacancy,
} from '../services/vacanciesApi';
import {
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { VacancyFormModal } from '../components/vacancies/VacancyFormModal';
import {
  getVacancyPriorityStyle,
  getVacancyStatusStyle,
  VacancyDetailDrawer,
} from '../components/vacancies/VacancyDetailDrawer';
import {
  CandidateFormCatalogs,
  CandidateListItem,
  CreateApplicationPayload,
  EvaluateApplicationProfilePayload,
  TransitionApplicationStagePayload,
} from '../types/candidates';
import {
  createApplication,
  evaluateApplicationProfile,
  fetchCandidateCatalogs,
  fetchCandidates,
  transitionApplicationStage,
} from '../services/candidatesApi';
import { CreateApplicationModal } from '../components/candidates/CreateApplicationModal';
import {
  ApplicationEvaluationAndStageModal,
  EvaluatableApplicationTarget,
} from '../components/candidates/ApplicationEvaluationAndStageModal';
import { VacancyApplicationSummary } from '../types/vacancies';

interface VacanciesPageProps {
  preselectedServiceIdForCreate?: number | null;
  preselectedVacancyIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onNavigateToCandidate?: (candidateId: number) => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToService?: (serviceId: number) => void;
  onNavigateToContract?: (contractId: number) => void;
  onNavigateToInterview?: (interviewId: number) => void;
  onScheduleInterviewForApplication?: (applicationId: number) => void;
  onNavigateToClientDecision?: (decisionId: number) => void;
  onPresentFinalistForApplication?: (applicationId: number) => void;
}

function formatDateShortCr(iso?: string | null): string {
  if (!iso) return 'Sin definir';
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

export const VacanciesPage: React.FC<VacanciesPageProps> = ({
  preselectedServiceIdForCreate,
  preselectedVacancyIdToOpen,
  onConsumePreselection,
  onNavigateToCandidate,
  onNavigateToClient,
  onNavigateToService,
  onNavigateToContract,
  onNavigateToInterview,
  onScheduleInterviewForApplication,
  onNavigateToClientDecision,
  onPresentFinalistForApplication,
}) => {
  const [catalogs, setCatalogs] = useState<VacancyFormCatalogs | null>(null);
  const [vacancies, setVacancies] = useState<VacancyListItem[]>([]);
  const [recruiterWorkloads, setRecruiterWorkloads] = useState<RecruiterWorkloadItem[]>([]);

  // Paginación y métricas reales desde PostgreSQL
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalFilteredCount, setTotalFilteredCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [totalCount, setTotalCount] = useState(0);
  const [draftCount, setDraftCount] = useState(0);
  const [activeCount, setActiveCount] = useState(0);
  const [inEvaluationCount, setInEvaluationCount] = useState(0);
  const [closedCount, setClosedCount] = useState(0);
  const [cancelledCount, setCancelledCount] = useState(0);
  const [overdueCount, setOverdueCount] = useState(0);
  const [dueSoonCount, setDueSoonCount] = useState(0);
  const [totalApplicationsCount, setTotalApplicationsCount] = useState(0);
  const [baselineBti29Count, setBaselineBti29Count] = useState(0);

  // Filtros
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [selectedClientId, setSelectedClientId] = useState<string>('');
  const [selectedStatus, setSelectedStatus] = useState<string>('');
  const [selectedPriority, setSelectedPriority] = useState<string>('');
  const [selectedResponsibleId, setSelectedResponsibleId] = useState<string>('');
  const [openedFrom, setOpenedFrom] = useState<string>('');
  const [openedTo, setOpenedTo] = useState<string>('');
  const [targetFrom, setTargetFrom] = useState<string>('');
  const [targetTo, setTargetTo] = useState<string>('');
  const [scheduleAlert, setScheduleAlert] = useState<string>('all');

  // Estados de interfaz
  const [isLoading, setIsLoading] = useState(true);
  const [openingDetailId, setOpeningDetailId] = useState<number | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(
    null
  );

  // Protección temporal de escritura reutilizada
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Recruitment.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);

  // Modales y expediente lateral
  const [modalMode, setModalMode] = useState<'create' | 'edit' | null>(null);
  const [createServicePreselectId, setCreateServicePreselectId] = useState<number | null>(null);
  const [editingVacancy, setEditingVacancy] = useState<VacancyListItem | null>(null);
  const [selectedDetail, setSelectedDetail] = useState<VacancyDetail | null>(null);

  // Integración Bloque 4B: postulaciones, etapas y evaluación manual desde el expediente de vacante
  const [candidateCatalogs, setCandidateCatalogs] = useState<CandidateFormCatalogs | null>(null);
  const [availableCandidates, setAvailableCandidates] = useState<CandidateListItem[]>([]);
  const [showCreateAppModal, setShowCreateAppModal] = useState(false);
  const [evalModalTarget, setEvalModalTarget] = useState<EvaluatableApplicationTarget | null>(
    null
  );

  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(searchInput);
      setPage(1);
    }, 250);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const syncAuthSession = useCallback(() => {
    setIsWriteAuthorized(hasActiveDemoWriteSession('Recruitment.Write'));
    setOperatorRef(getActiveOperatorReference());
  }, []);

  const requireWriteOrRun = useCallback((action: () => void) => {
    if (hasActiveDemoWriteSession('Recruitment.Write')) {
      action();
    } else {
      setPendingPostAuthAction(() => action);
      setShowAuthModal(true);
    }
  }, []);

  const loadCatalogs = useCallback(async () => {
    try {
      const data = await fetchVacancyCatalogs();
      setCatalogs(data);
      return data;
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'Error al cargar catálogos de vacantes y responsables.',
      });
      return null;
    }
  }, []);

  const loadVacancies = useCallback(async () => {
    setIsLoading(true);
    try {
      const response = await fetchVacancies({
        search: debouncedSearch,
        clientId: selectedClientId ? Number(selectedClientId) : null,
        status: selectedStatus,
        priority: selectedPriority,
        responsibleTeamMemberId: selectedResponsibleId ? Number(selectedResponsibleId) : null,
        openedFrom,
        openedTo,
        targetFrom,
        targetTo,
        scheduleAlert,
        page,
        pageSize,
      });

      setVacancies(response.items);
      setTotalFilteredCount(response.totalFilteredCount);
      setTotalPages(response.totalPages);
      setTotalCount(response.totalCount);
      setDraftCount(response.draftCount);
      setActiveCount(response.activeCount);
      setInEvaluationCount(response.inEvaluationCount);
      setClosedCount(response.closedCount);
      setCancelledCount(response.cancelledCount);
      setOverdueCount(response.overdueCount);
      setDueSoonCount(response.dueSoonCount);
      setTotalApplicationsCount(response.totalApplicationsCount);
      setBaselineBti29Count(response.baselineBti29Count);
      setRecruiterWorkloads(response.recruiterWorkloads);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No fue posible consultar las vacantes desde PostgreSQL.',
      });
    } finally {
      setIsLoading(false);
    }
  }, [
    debouncedSearch,
    selectedClientId,
    selectedStatus,
    selectedPriority,
    selectedResponsibleId,
    openedFrom,
    openedTo,
    targetFrom,
    targetTo,
    scheduleAlert,
    page,
    pageSize,
  ]);

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadVacancies();
  }, [loadVacancies]);

  const handleOpenDetail = useCallback(async (vacancyId: number) => {
    setOpeningDetailId(vacancyId);
    try {
      const detail = await fetchVacancyDetail(vacancyId);
      setSelectedDetail(detail);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No fue posible abrir el expediente de la vacante.',
      });
    } finally {
      setOpeningDetailId(null);
    }
  }, []);

  // Preselecciones desde Servicios o Clientes
  useEffect(() => {
    if (preselectedVacancyIdToOpen) {
      handleOpenDetail(preselectedVacancyIdToOpen);
      onConsumePreselection?.();
    } else if (preselectedServiceIdForCreate) {
      requireWriteOrRun(() => {
        setCreateServicePreselectId(preselectedServiceIdForCreate);
        setEditingVacancy(null);
        setModalMode('create');
      });
      onConsumePreselection?.();
    }
  }, [
    preselectedVacancyIdToOpen,
    preselectedServiceIdForCreate,
    handleOpenDetail,
    onConsumePreselection,
    requireWriteOrRun,
  ]);

  const handleCreateSubmit = async (payload: CreateVacancyPayload) => {
    const created = await createVacancy(payload);
    await Promise.all([loadVacancies(), loadCatalogs()]);
    setSelectedDetail(created);
    setBanner({
      type: 'success',
      message: `Vacante ${created.vacancy.jobCode} («${created.vacancy.title}») registrada en PostgreSQL y vinculada al servicio ${created.vacancy.serviceCode}.`,
    });
  };

  const handleUpdateSubmit = async (id: number, payload: UpdateVacancyPayload) => {
    const updated = await updateVacancy(id, payload);
    await Promise.all([loadVacancies(), loadCatalogs()]);
    setSelectedDetail(updated);
    setBanner({
      type: 'success',
      message: `Vacante ${updated.vacancy.jobCode} actualizada y auditada correctamente.`,
    });
  };

  const handleTransitionStatus = async (payload: TransitionVacancyStatusPayload) => {
    if (!selectedDetail) return;
    const updated = await transitionVacancyStatus(selectedDetail.vacancy.id, payload);
    setSelectedDetail(updated);
    await Promise.all([loadVacancies(), loadCatalogs()]);
  };

  const handleReopenVacancy = async (payload: ReopenVacancyPayload) => {
    if (!selectedDetail) return;
    const reopened = await reopenVacancy(selectedDetail.vacancy.id, payload);
    setSelectedDetail(reopened);
    await Promise.all([loadVacancies(), loadCatalogs()]);
  };

  const ensureCandidateIntegrationCatalogs = async () => {
    const [catData, candList] = await Promise.all([
      fetchCandidateCatalogs(),
      fetchCandidates({ isAvailable: true, page: 1, pageSize: 100 }),
    ]);
    setCandidateCatalogs(catData);
    setAvailableCandidates(candList.items);
  };

  const handleOpenPostulateFromVacancy = async () => {
    await ensureCandidateIntegrationCatalogs();
    setShowCreateAppModal(true);
  };

  const handleOpenEvaluateFromVacancy = async (app: VacancyApplicationSummary) => {
    if (!selectedDetail) return;
    if (!candidateCatalogs) {
      await ensureCandidateIntegrationCatalogs();
    }
    setEvalModalTarget({
      id: app.id,
      jobCode: selectedDetail.vacancy.jobCode,
      jobTitle: selectedDetail.vacancy.title,
      clientName: selectedDetail.vacancy.clientName,
      jobRequirements: selectedDetail.vacancy.requirements,
      candidateCode: app.candidateCode,
      candidateFullName: app.candidateFullName,
      candidateHeadline: app.candidateHeadline,
      candidateSkills: app.candidateSkills,
      status: app.status,
      stageName: app.stageName,
      stageProgressPercentage: app.stageProgressPercentage,
      isTerminalStage: app.isTerminalStage,
      allowedNextStageCodes: app.allowedNextStageCodes,
      alignmentDecision: app.alignmentDecision,
      alignmentDecisionDisplayName: app.alignmentDecisionDisplayName,
      reviewedByName: app.reviewedByName,
      reviewedAtDate: app.reviewedAtDate,
      experienceNotes: app.experienceNotes,
      skillsEvaluation: app.skillsEvaluation,
      observations: app.observations,
      discardReason: app.discardReason,
      stageHistories: app.stageHistories,
    });
  };

  const handleCreateApplicationFromVacancy = async (payload: CreateApplicationPayload) => {
    const createdApp = await createApplication(payload);
    await loadVacancies();
    if (selectedDetail) {
      const refreshed = await fetchVacancyDetail(selectedDetail.vacancy.id);
      setSelectedDetail(refreshed);
    }
    setBanner({
      type: 'success',
      message: `Candidato ${createdApp.candidateCode} («${createdApp.candidateFullName}») asociado a la vacante ${createdApp.jobCode}.`,
    });
  };

  const handleSaveEvaluationFromVacancy = async (
    applicationId: number,
    payload: EvaluateApplicationProfilePayload
  ) => {
    const updatedApp = await evaluateApplicationProfile(applicationId, payload);
    if (selectedDetail) {
      const refreshed = await fetchVacancyDetail(selectedDetail.vacancy.id);
      setSelectedDetail(refreshed);
    }
    setEvalModalTarget((prev) =>
      prev && prev.id === applicationId
        ? {
            ...prev,
            alignmentDecision: updatedApp.alignmentDecision,
            alignmentDecisionDisplayName: updatedApp.alignmentDecisionDisplayName,
            reviewedByName: updatedApp.reviewedByName,
            reviewedAtDate: updatedApp.reviewedAtDate,
            experienceNotes: updatedApp.experienceNotes,
            skillsEvaluation: updatedApp.skillsEvaluation,
            observations: updatedApp.observations,
          }
        : prev
    );
  };

  const handleTransitionStageFromVacancy = async (
    applicationId: number,
    payload: TransitionApplicationStagePayload
  ) => {
    const updatedApp = await transitionApplicationStage(applicationId, payload);
    await loadVacancies();
    if (selectedDetail) {
      const refreshed = await fetchVacancyDetail(selectedDetail.vacancy.id);
      setSelectedDetail(refreshed);
    }
    setBanner({
      type: 'success',
      message: `Postulación de ${updatedApp.candidateFullName} avanzada a «${updatedApp.stageName}» (${updatedApp.stageProgressPercentage}%).`,
    });
  };

  const clearAllFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setSelectedClientId('');
    setSelectedStatus('');
    setSelectedPriority('');
    setSelectedResponsibleId('');
    setOpenedFrom('');
    setOpenedTo('');
    setTargetFrom('');
    setTargetTo('');
    setScheduleAlert('all');
    setPage(1);
  };

  const hasActiveFilters = Boolean(
    searchInput ||
      selectedClientId ||
      selectedStatus ||
      selectedPriority ||
      selectedResponsibleId ||
      openedFrom ||
      openedTo ||
      targetFrom ||
      targetTo ||
      scheduleAlert !== 'all'
  );

  return (
    <div className="space-y-6">
      {/* Cabecera del Módulo Procesos de Talento -> Vacantes */}
      <div className="bg-white rounded-2xl p-6 border border-slate-200/80 shadow-xs flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div className="space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <span className="px-2.5 py-0.5 rounded-full text-[11px] font-bold bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200">
              Procesos de Talento · Vacantes
            </span>
            <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-emerald-50 text-emerald-700 border border-emerald-200 inline-flex items-center gap-1.5">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-500" />
              PostgreSQL en vivo · Costa Rica (UTC-6)
            </span>
          </div>
          <h1 className="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">
            Gestión de Vacantes y Responsables de Reclutamiento
          </h1>
          <p className="text-xs sm:text-sm text-slate-500 max-w-3xl">
            Flujo operativo: Cliente → Contrato aceptado → Servicio activado → Vacante →
            Responsable → Seguimiento. Convive sobre la misma base PostgreSQL con el Reporte
            Gerencial de Vacantes en Metabase ({baselineBti29Count} posiciones base conservadas).
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5 shrink-0">
          {isWriteAuthorized ? (
            <div className="flex items-center gap-2 px-3 py-2 rounded-xl bg-emerald-50 border border-emerald-200 text-xs text-emerald-800">
              <span className="w-2 h-2 rounded-full bg-emerald-500" />
              <span>
                Escritura activa: <strong>{operatorRef}</strong>
              </span>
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
              className="px-3.5 py-2 rounded-xl border border-amber-200 bg-amber-50 text-amber-800 text-xs font-semibold hover:bg-amber-100 transition-colors"
            >
              Solo lectura · Sin permiso de escritura
            </button>
          )}

          <button
            type="button"
            onClick={() =>
              requireWriteOrRun(() => {
                setCreateServicePreselectId(null);
                setEditingVacancy(null);
                setModalMode('create');
              })
            }
            className="px-4 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 transition-all flex items-center gap-2"
          >
            <span>+ Nueva Vacante</span>
          </button>
        </div>
      </div>

      {/* Notificación superior */}
      {banner && (
        <div
          role="status"
          className={`p-4 rounded-2xl border text-xs font-medium flex items-center justify-between gap-3 ${
            banner.type === 'success'
              ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
              : 'bg-rose-50 border-rose-200 text-rose-700'
          }`}
        >
          <span>{banner.message}</span>
          <button
            type="button"
            onClick={() => setBanner(null)}
            className="text-slate-400 hover:text-slate-700 font-bold text-sm"
          >
            ×
          </button>
        </div>
      )}

      {/* Tarjetas de Indicadores Reales (Estados y Plazos) */}
      <div className="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-6 gap-3.5">
        <button
          type="button"
          onClick={() => {
            setSelectedStatus('');
            setScheduleAlert('all');
            setPage(1);
          }}
          className="text-left bg-white rounded-2xl p-4 border border-slate-200/80 shadow-xs hover:border-indigo-300 transition-all"
        >
          <span className="text-[11px] font-semibold text-slate-500 block">
            Total vacantes
          </span>
          <p className="text-2xl font-bold text-slate-900 mt-1">{totalCount}</p>
          <span className="text-[11px] text-slate-400">
            {totalApplicationsCount} postulaciones · {draftCount} borrador
          </span>
        </button>

        <button
          type="button"
          onClick={() => {
            setSelectedStatus(selectedStatus === 'Activa' ? '' : 'Activa');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            selectedStatus === 'Activa'
              ? 'border-emerald-400 ring-2 ring-emerald-100'
              : 'border-slate-200/80 hover:border-emerald-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-emerald-500" />
            Activas
          </span>
          <p className="text-2xl font-bold text-emerald-700 mt-1">{activeCount}</p>
          <span className="text-[11px] text-slate-400">Búsqueda abierta</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setSelectedStatus(selectedStatus === 'EnEvaluacion' ? '' : 'EnEvaluacion');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            selectedStatus === 'EnEvaluacion'
              ? 'border-[#6366F1] ring-2 ring-indigo-100'
              : 'border-slate-200/80 hover:border-indigo-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-[#6366F1]" />
            En evaluación
          </span>
          <p className="text-2xl font-bold text-[#4F46E5] mt-1">{inEvaluationCount}</p>
          <span className="text-[11px] text-slate-400">Entrevistas y terna</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setSelectedStatus(selectedStatus === 'Cerrada' ? '' : 'Cerrada');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            selectedStatus === 'Cerrada'
              ? 'border-slate-400 ring-2 ring-slate-100'
              : 'border-slate-200/80 hover:border-slate-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-slate-500" />
            Cerradas
          </span>
          <p className="text-2xl font-bold text-slate-800 mt-1">{closedCount}</p>
          <span className="text-[11px] text-slate-400">Cobertura completada</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setSelectedStatus(selectedStatus === 'Cancelada' ? '' : 'Cancelada');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            selectedStatus === 'Cancelada'
              ? 'border-rose-400 ring-2 ring-rose-100'
              : 'border-slate-200/80 hover:border-rose-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-rose-500" />
            Canceladas
          </span>
          <p className="text-2xl font-bold text-rose-700 mt-1">{cancelledCount}</p>
          <span className="text-[11px] text-slate-400">Suspendidas / sin cubrir</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setScheduleAlert(scheduleAlert === 'urgent' ? 'all' : 'urgent');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            scheduleAlert !== 'all'
              ? 'border-amber-400 ring-2 ring-amber-100'
              : 'border-slate-200/80 hover:border-amber-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-amber-500" />
            Atrasadas / Próximas
          </span>
          <p className="text-2xl font-bold text-amber-700 mt-1">
            {overdueCount} / {dueSoonCount}
          </p>
          <span className="text-[11px] text-slate-400">
            {overdueCount} vencida(s) · {dueSoonCount} ≤ 7 días
          </span>
        </button>
      </div>

      {/* Carga Operativa por Reclutador (team_members) */}
      <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              Carga Operativa por Responsable de Reclutamiento (<code className="font-mono">team_members</code>)
            </h2>
            <p className="text-[11px] text-slate-500">
              Seleccione un integrante para filtrar sus vacantes asignadas.
            </p>
          </div>
          {selectedResponsibleId && (
            <button
              type="button"
              onClick={() => {
                setSelectedResponsibleId('');
                setPage(1);
              }}
              className="text-xs font-semibold text-[#4F46E5] hover:underline"
            >
              Mostrar todo el equipo
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3">
          {recruiterWorkloads.map((rec) => {
            const isSelected = selectedResponsibleId === String(rec.teamMemberId);
            return (
              <button
                key={rec.teamMemberId}
                type="button"
                onClick={() => {
                  setSelectedResponsibleId(isSelected ? '' : String(rec.teamMemberId));
                  setPage(1);
                }}
                className={`text-left p-3.5 rounded-xl border transition-all ${
                  isSelected
                    ? 'bg-[#EEF2FF]/80 border-[#6366F1] ring-2 ring-indigo-100'
                    : 'bg-slate-50/70 border-slate-200/80 hover:border-indigo-300 hover:bg-white'
                }`}
              >
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="text-xs font-bold text-slate-900">{rec.fullName}</p>
                    <p className="text-[11px] text-slate-500">{rec.roleTitle}</p>
                  </div>
                  <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200">
                    {rec.openLoadCount} abiertas
                  </span>
                </div>

                <div className="flex flex-wrap items-center gap-2 mt-2.5 pt-2 border-t border-slate-200/70 text-[11px] text-slate-600">
                  <span>Activas: <strong>{rec.activeCount}</strong></span>
                  <span>·</span>
                  <span>En eval.: <strong>{rec.inEvaluationCount}</strong></span>
                  <span>·</span>
                  <span>Total: <strong>{rec.totalAssignedCount}</strong></span>
                  {rec.overdueCount > 0 && (
                    <span className="ml-auto text-rose-600 font-semibold">
                      {rec.overdueCount} atraso
                    </span>
                  )}
                </div>
              </button>
            );
          })}
        </div>
      </div>

      {/* Barra de Búsqueda y Filtros Operativos */}
      <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-6 gap-3">
          <div className="xl:col-span-2">
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Buscar vacante
            </label>
            <input
              type="text"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Código VAC-..., puesto, cliente, servicio o responsable..."
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Cliente
            </label>
            <select
              value={selectedClientId}
              onChange={(e) => {
                setSelectedClientId(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los clientes</option>
              {catalogs?.clients.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Estado
            </label>
            <select
              value={selectedStatus}
              onChange={(e) => {
                setSelectedStatus(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los estados</option>
              {catalogs?.statuses.map((s) => (
                <option key={s.code} value={s.code}>
                  {s.displayName}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Prioridad
            </label>
            <select
              value={selectedPriority}
              onChange={(e) => {
                setSelectedPriority(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todas las prioridades</option>
              {catalogs?.priorities.map((p) => (
                <option key={p.code} value={p.code}>
                  {p.displayName}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Responsable
            </label>
            <select
              value={selectedResponsibleId}
              onChange={(e) => {
                setSelectedResponsibleId(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los reclutadores</option>
              {recruiterWorkloads.map((r) => (
                <option key={r.teamMemberId} value={r.teamMemberId}>
                  {r.fullName}
                </option>
              ))}
            </select>
          </div>
        </div>

        {/* Segunda fila de filtros: Rangos de fecha de apertura, fecha límite y alertas de plazo */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 pt-2 border-t border-slate-100">
          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Apertura desde (CR)
            </label>
            <input
              type="date"
              value={openedFrom}
              onChange={(e) => {
                setOpenedFrom(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-xs text-slate-800"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Apertura hasta (CR)
            </label>
            <input
              type="date"
              value={openedTo}
              onChange={(e) => {
                setOpenedTo(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-xs text-slate-800"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Fecha límite desde
            </label>
            <input
              type="date"
              value={targetFrom}
              onChange={(e) => {
                setTargetFrom(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-xs text-slate-800"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Fecha límite hasta
            </label>
            <input
              type="date"
              value={targetTo}
              onChange={(e) => {
                setTargetTo(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-1.5 rounded-xl border border-slate-200 text-xs text-slate-800"
            />
          </div>

          <div className="flex items-end gap-2">
            <div className="flex-1">
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Seguimiento plazos
              </label>
              <select
                value={scheduleAlert}
                onChange={(e) => {
                  setScheduleAlert(e.target.value);
                  setPage(1);
                }}
                className="w-full px-3 py-1.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
              >
                <option value="all">Todas las vacantes</option>
                <option value="overdue">Solo atrasadas</option>
                <option value="dueSoon">Próximas a vencer (≤ 7 días)</option>
                <option value="urgent">Atrasadas o próximas a vencer</option>
              </select>
            </div>

            {hasActiveFilters && (
              <button
                type="button"
                onClick={clearAllFilters}
                className="px-3 py-1.5 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-100 shrink-0"
              >
                Limpiar
              </button>
            )}
          </div>
        </div>
      </div>

      {/* Tabla Empresarial de Vacantes */}
      <div className="bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden">
        <div className="px-5 py-3.5 border-b border-slate-100 flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
          <span>
            Mostrando <strong className="text-slate-800">{vacancies.length}</strong> de{' '}
            <strong className="text-slate-800">{totalFilteredCount}</strong> vacante(s)
          </span>
          <span>Fuente única: PostgreSQL 16 (<code className="font-mono">job_positions</code>)</span>
        </div>

        {isLoading ? (
          <div className="p-10 text-center text-xs text-slate-500">
            Consultando vacantes y postulaciones desde PostgreSQL...
          </div>
        ) : vacancies.length === 0 ? (
          <div className="p-10 text-center space-y-2">
            <p className="text-sm font-bold text-slate-700">
              No se encontraron vacantes con los criterios actuales.
            </p>
            <p className="text-xs text-slate-500">
              Ajuste los filtros de cliente, estado, prioridad o fechas para visualizar más
              posiciones.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="bg-slate-50/80 border-b border-slate-200/80 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="py-3 px-4">Vacante / Puesto</th>
                  <th className="py-3 px-4">Cliente & Servicio</th>
                  <th className="py-3 px-4">Responsable</th>
                  <th className="py-3 px-4">Prioridad / Estado</th>
                  <th className="py-3 px-4">Plazos (CR)</th>
                  <th className="py-3 px-4">Postulaciones</th>
                  <th className="py-3 px-4 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {vacancies.map((vac) => {
                  const stStyle = getVacancyStatusStyle(vac.status);
                  const prStyle = getVacancyPriorityStyle(vac.priority);

                  return (
                    <tr
                      key={vac.id}
                      className="hover:bg-slate-50/80 transition-colors"
                    >
                      <td className="py-3.5 px-4">
                        <div className="flex items-center gap-2">
                          <span className="font-mono text-[11px] font-semibold text-[#4F46E5]">
                            {vac.jobCode}
                          </span>
                          <span className="text-[10px] px-1.5 py-0.5 rounded bg-slate-100 text-slate-600 font-semibold">
                            {vac.plazasCount} {vac.plazasCount === 1 ? 'plaza' : 'plazas'}
                          </span>
                        </div>
                        <p className="font-bold text-slate-900 mt-0.5">{vac.title}</p>
                        <p className="text-[11px] text-slate-400">{vac.location}</p>
                      </td>

                      <td className="py-3.5 px-4">
                        <p className="font-semibold text-slate-800">{vac.clientName}</p>
                        {vac.serviceCode ? (
                          <p className="text-[11px] text-[#4F46E5] font-mono">
                            {vac.serviceCode}
                            {vac.contractNumber ? ` · ${vac.contractNumber}` : ''}
                          </p>
                        ) : (
                          <p className="text-[11px] text-slate-400">
                            Línea base BTI29 (sin orden)
                          </p>
                        )}
                      </td>

                      <td className="py-3.5 px-4">
                        <p className="font-medium text-slate-800">{vac.responsibleName}</p>
                        <p className="text-[11px] text-slate-400">
                          {vac.responsibleRoleTitle || 'Reclutamiento'}
                        </p>
                      </td>

                      <td className="py-3.5 px-4">
                        <div className="flex flex-col items-start gap-1.5">
                          <span
                            className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold border ${stStyle.pill}`}
                          >
                            <span className={`w-1.5 h-1.5 rounded-full ${stStyle.dot}`} />
                            {vac.statusDisplayName}
                          </span>
                          <span
                            className={`inline-flex items-center gap-1.5 px-2 py-0.5 rounded-full text-[10px] font-semibold border ${prStyle.pill}`}
                          >
                            <span className={`w-1.5 h-1.5 rounded-full ${prStyle.dot}`} />
                            {vac.priorityDisplayName}
                          </span>
                        </div>
                      </td>

                      <td className="py-3.5 px-4">
                        <p className="text-slate-700">
                          Apertura: <strong>{formatDateShortCr(vac.openedAtCostaRica)}</strong>
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Meta: {formatDateShortCr(vac.targetFillDateCostaRica)}
                        </p>
                        {vac.isOverdue ? (
                          <span className="inline-flex items-center gap-1 mt-1 px-2 py-0.5 rounded bg-rose-50 text-rose-700 border border-rose-200 text-[10px] font-bold">
                            <span className="w-1.5 h-1.5 rounded-full bg-rose-500" />
                            Atrasada ({vac.overdueDays} d)
                          </span>
                        ) : vac.isDueSoon ? (
                          <span className="inline-flex items-center gap-1 mt-1 px-2 py-0.5 rounded bg-amber-50 text-amber-800 border border-amber-200 text-[10px] font-bold">
                            <span className="w-1.5 h-1.5 rounded-full bg-amber-500" />
                            Vence en {vac.remainingDays} d
                          </span>
                        ) : (
                          <span className="text-[10px] text-slate-400">
                            {vac.elapsedDays} d transcurridos
                          </span>
                        )}
                      </td>

                      <td className="py-3.5 px-4">
                        <div className="flex items-center gap-2">
                          <span className="font-bold text-slate-900">
                            {vac.applicationsCount}
                          </span>
                          <span className="text-[11px] text-slate-500">
                            ({vac.progressPercentage}%)
                          </span>
                        </div>
                        <div className="w-24 h-1.5 bg-slate-100 rounded-full overflow-hidden mt-1">
                          <div
                            className="h-full bg-gradient-to-r from-[#6366F1] to-[#7C3AED]"
                            style={{ width: `${Math.min(100, Math.max(0, vac.progressPercentage))}%` }}
                          />
                        </div>
                      </td>

                      <td className="py-3.5 px-4 text-right">
                        <button
                          type="button"
                          onClick={() => handleOpenDetail(vac.id)}
                          disabled={openingDetailId === vac.id}
                          className="px-3 py-1.5 rounded-xl bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 font-semibold text-xs transition-colors"
                        >
                          {openingDetailId === vac.id ? 'Abriendo...' : 'Expediente →'}
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        {/* Paginación */}
        {totalPages > 1 && (
          <div className="px-5 py-3.5 border-t border-slate-100 flex items-center justify-between text-xs">
            <span className="text-slate-500">
              Página <strong>{page}</strong> de <strong>{totalPages}</strong>
            </span>
            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="px-3 py-1.5 rounded-xl border border-slate-200 bg-white font-semibold text-slate-700 disabled:opacity-40 hover:bg-slate-50"
              >
                Anterior
              </button>
              <button
                type="button"
                disabled={page >= totalPages}
                onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                className="px-3 py-1.5 rounded-xl border border-slate-200 bg-white font-semibold text-slate-700 disabled:opacity-40 hover:bg-slate-50"
              >
                Siguiente
              </button>
            </div>
          </div>
        )}
      </div>

      {/* Modal de creación o edición */}
      {modalMode && catalogs && (
        <VacancyFormModal
          mode={modalMode}
          catalogs={catalogs}
          initialVacancy={editingVacancy}
          preselectedServiceId={createServicePreselectId}
          onSaveCreate={handleCreateSubmit}
          onSaveUpdate={handleUpdateSubmit}
          onClose={() => {
            setModalMode(null);
            setEditingVacancy(null);
            setCreateServicePreselectId(null);
          }}
        />
      )}

      {/* Panel lateral de Expediente de Vacante */}
      {selectedDetail && (
        <VacancyDetailDrawer
          detail={selectedDetail}
          statusDefinitions={catalogs?.statuses ?? []}
          isWriteAuthorized={isWriteAuthorized}
          onRequireWriteAuth={() => setShowAuthModal(true)}
          onEditVacancy={() => {
            setEditingVacancy(selectedDetail.vacancy);
            setModalMode('edit');
          }}
          onTransitionStatus={handleTransitionStatus}
          onReopenVacancy={handleReopenVacancy}
          onOpenCreateApplication={handleOpenPostulateFromVacancy}
          onManageApplication={handleOpenEvaluateFromVacancy}
          onNavigateToCandidate={
            onNavigateToCandidate
              ? (candId) => {
                  setSelectedDetail(null);
                  onNavigateToCandidate(candId);
                }
              : undefined
          }
          onNavigateToClient={onNavigateToClient}
          onNavigateToService={onNavigateToService}
          onNavigateToContract={onNavigateToContract}
          onNavigateToInterview={
            onNavigateToInterview
              ? (ivId) => {
                  setSelectedDetail(null);
                  onNavigateToInterview(ivId);
                }
              : undefined
          }
          onScheduleInterviewForApplication={
            onScheduleInterviewForApplication
              ? (appId) => {
                  setSelectedDetail(null);
                  onScheduleInterviewForApplication(appId);
                }
              : undefined
          }
          onNavigateToClientDecision={
            onNavigateToClientDecision
              ? (decId) => {
                  setSelectedDetail(null);
                  onNavigateToClientDecision(decId);
                }
              : undefined
          }
          onPresentFinalistForApplication={
            onPresentFinalistForApplication
              ? (appId) => {
                  setSelectedDetail(null);
                  onPresentFinalistForApplication(appId);
                }
              : undefined
          }
          onClose={() => setSelectedDetail(null)}
        />
      )}

      {/* Modal integrado Bloque 4B: Postular candidato desde el expediente de la vacante */}
      {showCreateAppModal && selectedDetail && candidateCatalogs && (
        <CreateApplicationModal
          openVacancies={candidateCatalogs.openVacancies}
          availableCandidates={availableCandidates}
          recruiters={candidateCatalogs.recruiters}
          alignmentDecisions={candidateCatalogs.alignmentDecisions}
          fixedVacancyId={selectedDetail.vacancy.id}
          existingCandidateIdsOnVacancy={selectedDetail.applications.map(
            (a) => a.candidateId
          )}
          onSubmitApplication={handleCreateApplicationFromVacancy}
          onClose={() => setShowCreateAppModal(false)}
        />
      )}

      {/* Modal integrado Bloque 4B: Evaluación manual y etapa de postulación */}
      {evalModalTarget && candidateCatalogs && (
        <ApplicationEvaluationAndStageModal
          target={evalModalTarget}
          selectionStages={candidateCatalogs.selectionStages}
          alignmentDecisions={candidateCatalogs.alignmentDecisions}
          recruiters={candidateCatalogs.recruiters}
          onSaveEvaluation={handleSaveEvaluationFromVacancy}
          onTransitionStage={handleTransitionStageFromVacancy}
          onClose={() => setEvalModalTarget(null)}
        />
      )}

      {/* Modal reutilizado de autorización temporal de escritura */}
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
