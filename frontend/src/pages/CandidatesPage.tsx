import React, { useCallback, useEffect, useState } from 'react';
import {
  ApplicationItem,
  CandidateDetail,
  CandidateFormCatalogs,
  CandidateListItem,
  CreateApplicationPayload,
  CreateCandidatePayload,
  EvaluateApplicationProfilePayload,
  TransitionApplicationStagePayload,
  UpdateCandidatePayload,
} from '../types/candidates';
import {
  createApplication,
  createCandidate,
  evaluateApplicationProfile,
  fetchCandidateCatalogs,
  fetchCandidateDetail,
  fetchCandidates,
  transitionApplicationStage,
  updateCandidate,
} from '../services/candidatesApi';
import {
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { CandidateFormModal } from '../components/candidates/CandidateFormModal';
import { CreateApplicationModal } from '../components/candidates/CreateApplicationModal';
import {
  ApplicationEvaluationAndStageModal,
  EvaluatableApplicationTarget,
} from '../components/candidates/ApplicationEvaluationAndStageModal';
import { CandidateDetailDrawer } from '../components/candidates/CandidateDetailDrawer';
import { formatMoneyByCurrency } from '../components/opportunities/OpportunityDetailDrawer';

interface CandidatesPageProps {
  preselectedCandidateIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onNavigateToVacancy?: (vacancyId: number) => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToInterview?: (interviewId: number) => void;
  onScheduleInterviewForApplication?: (applicationId: number) => void;
  onNavigateToClientDecision?: (decisionId: number) => void;
  onPresentFinalistForApplication?: (applicationId: number) => void;
}

export const CandidatesPage: React.FC<CandidatesPageProps> = ({
  preselectedCandidateIdToOpen,
  onConsumePreselection,
  onNavigateToVacancy,
  onNavigateToClient,
  onNavigateToInterview,
  onScheduleInterviewForApplication,
  onNavigateToClientDecision,
  onPresentFinalistForApplication,
}) => {
  const [catalogs, setCatalogs] = useState<CandidateFormCatalogs | null>(null);
  const [candidates, setCandidates] = useState<CandidateListItem[]>([]);

  // Paginación y métricas desde PostgreSQL
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalFilteredCount, setTotalFilteredCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [totalCount, setTotalCount] = useState(0);
  const [availableCount, setAvailableCount] = useState(0);
  const [unavailableCount, setUnavailableCount] = useState(0);
  const [withActiveProcessesCount, setWithActiveProcessesCount] = useState(0);
  const [shortlistedCount, setShortlistedCount] = useState(0);
  const [hiredCount, setHiredCount] = useState(0);
  const [totalApplicationsCount, setTotalApplicationsCount] = useState(0);
  const [baselineBti29Count, setBaselineBti29Count] = useState(0);

  // Filtros
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [availabilityFilter, setAvailabilityFilter] = useState<string>('all');
  const [stageFilter, setStageFilter] = useState<string>('');
  const [locationFilter, setLocationFilter] = useState<string>('');
  const [currencyFilter, setCurrencyFilter] = useState<string>('');
  const [onlyActiveProcesses, setOnlyActiveProcesses] = useState<boolean>(false);

  // Estados UI
  const [isLoading, setIsLoading] = useState(true);
  const [openingDetailId, setOpeningDetailId] = useState<number | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(
    null
  );

  // Protección temporal de escritura existente
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Recruitment.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);

  // Modales y expediente
  const [candidateModalMode, setCandidateModalMode] = useState<'create' | 'edit' | null>(null);
  const [editingCandidate, setEditingCandidate] = useState<CandidateListItem | null>(null);
  const [selectedDetail, setSelectedDetail] = useState<CandidateDetail | null>(null);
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
      const data = await fetchCandidateCatalogs();
      setCatalogs(data);
      return data;
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'Error al cargar catálogos de candidatos y etapas.',
      });
      return null;
    }
  }, []);

  const loadCandidates = useCallback(async () => {
    setIsLoading(true);
    try {
      const isAvailParam =
        availabilityFilter === 'available'
          ? true
          : availabilityFilter === 'unavailable'
          ? false
          : null;

      const response = await fetchCandidates({
        search: debouncedSearch,
        isAvailable: isAvailParam,
        location: locationFilter,
        stageCode: stageFilter,
        currency: currencyFilter,
        onlyWithActiveProcesses: onlyActiveProcesses,
        page,
        pageSize,
      });

      setCandidates(response.items);
      setTotalFilteredCount(response.totalFilteredCount);
      setTotalPages(response.totalPages);
      setTotalCount(response.totalCount);
      setAvailableCount(response.availableCount);
      setUnavailableCount(response.unavailableCount);
      setWithActiveProcessesCount(response.withActiveProcessesCount);
      setShortlistedCount(response.shortlistedCount);
      setHiredCount(response.hiredCount);
      setTotalApplicationsCount(response.totalApplicationsCount);
      setBaselineBti29Count(response.baselineBti29Count);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No fue posible consultar el directorio de candidatos.',
      });
    } finally {
      setIsLoading(false);
    }
  }, [
    debouncedSearch,
    availabilityFilter,
    locationFilter,
    stageFilter,
    currencyFilter,
    onlyActiveProcesses,
    page,
    pageSize,
  ]);

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadCandidates();
  }, [loadCandidates]);

  const handleOpenDetail = useCallback(async (candidateId: number) => {
    setOpeningDetailId(candidateId);
    try {
      const detail = await fetchCandidateDetail(candidateId);
      setSelectedDetail(detail);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No fue posible abrir el expediente del candidato.',
      });
    } finally {
      setOpeningDetailId(null);
    }
  }, []);

  useEffect(() => {
    if (preselectedCandidateIdToOpen) {
      handleOpenDetail(preselectedCandidateIdToOpen);
      onConsumePreselection?.();
    }
  }, [preselectedCandidateIdToOpen, handleOpenDetail, onConsumePreselection]);

  const handleCreateCandidate = async (payload: CreateCandidatePayload) => {
    const created = await createCandidate(payload);
    await Promise.all([loadCandidates(), loadCatalogs()]);
    setSelectedDetail(created);
    setBanner({
      type: 'success',
      message: `Candidato ${created.candidate.candidateCode} («${created.candidate.fullName}») registrado en PostgreSQL.`,
    });
  };

  const handleUpdateCandidate = async (id: number, payload: UpdateCandidatePayload) => {
    const updated = await updateCandidate(id, payload);
    await Promise.all([loadCandidates(), loadCatalogs()]);
    setSelectedDetail(updated);
    setBanner({
      type: 'success',
      message: `Perfil de ${updated.candidate.candidateCode} actualizado correctamente.`,
    });
  };

  const handleCreateApplication = async (payload: CreateApplicationPayload) => {
    const app = await createApplication(payload);
    await Promise.all([loadCandidates(), loadCatalogs()]);
    if (selectedDetail && selectedDetail.candidate.id === payload.candidateId) {
      const refreshed = await fetchCandidateDetail(payload.candidateId);
      setSelectedDetail(refreshed);
    }
    setBanner({
      type: 'success',
      message: `Postulación registrada en ${app.jobCode} («${app.jobTitle}») en etapa «${app.stageName}».`,
    });
  };

  const handleSaveEvaluation = async (
    applicationId: number,
    payload: EvaluateApplicationProfilePayload
  ) => {
    const updatedApp = await evaluateApplicationProfile(applicationId, payload);
    if (selectedDetail) {
      const refreshed = await fetchCandidateDetail(selectedDetail.candidate.id);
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
    await loadCandidates();
  };

  const handleTransitionStage = async (
    applicationId: number,
    payload: TransitionApplicationStagePayload
  ) => {
    const updatedApp = await transitionApplicationStage(applicationId, payload);
    if (selectedDetail) {
      const refreshed = await fetchCandidateDetail(selectedDetail.candidate.id);
      setSelectedDetail(refreshed);
    }
    await loadCandidates();
    setBanner({
      type: 'success',
      message: `Postulación en ${updatedApp.jobCode} avanzada a «${updatedApp.stageName}» (${updatedApp.stageProgressPercentage}%).`,
    });
  };

  const mapApplicationToTarget = (app: ApplicationItem): EvaluatableApplicationTarget => ({
    id: app.id,
    jobCode: app.jobCode,
    jobTitle: app.jobTitle,
    clientName: app.clientName,
    jobRequirements: app.jobRequirements,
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

  const clearFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setAvailabilityFilter('all');
    setStageFilter('');
    setLocationFilter('');
    setCurrencyFilter('');
    setOnlyActiveProcesses(false);
    setPage(1);
  };

  const hasActiveFilters = Boolean(
    searchInput ||
      availabilityFilter !== 'all' ||
      stageFilter ||
      locationFilter ||
      currencyFilter ||
      onlyActiveProcesses
  );

  return (
    <div className="space-y-6">
      {/* Cabecera */}
      <div className="bg-white rounded-2xl p-6 border border-slate-200/80 shadow-xs flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div className="space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <span className="px-2.5 py-0.5 rounded-full text-[11px] font-bold bg-[#EEF2FF] text-[#4F46E5] border border-indigo-200">
              Procesos de Talento · Candidatos
            </span>
            <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-emerald-50 text-emerald-700 border border-emerald-200 inline-flex items-center gap-1.5">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-500" />
              PostgreSQL 16 · Multi-postulación y Evaluación Manual
            </span>
          </div>
          <h1 className="text-xl sm:text-2xl font-bold text-slate-900 tracking-tight">
            Directorio de Candidatos, Postulaciones y Evaluación de Perfiles
          </h1>
          <p className="text-xs sm:text-sm text-slate-500 max-w-3xl">
            Base empresarial de talento conectada a <code className="font-mono">candidates</code>,{' '}
            <code className="font-mono">job_applications</code> y{' '}
            <code className="font-mono">selection_stages</code> ({baselineBti29Count} perfiles de la
            línea base académica BTI29 preservados).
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
                setEditingCandidate(null);
                setCandidateModalMode('create');
              })
            }
            className="px-4 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 transition-all"
          >
            + Nuevo Candidato
          </button>
        </div>
      </div>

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

      {/* KPIs Reales desde PostgreSQL */}
      <div className="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-5 gap-3.5">
        <button
          type="button"
          onClick={clearFilters}
          className="text-left bg-white rounded-2xl p-4 border border-slate-200/80 shadow-xs hover:border-indigo-300 transition-all"
        >
          <span className="text-[11px] font-semibold text-slate-500 block">
            Candidatos registrados
          </span>
          <p className="text-2xl font-bold text-slate-900 mt-1">{totalCount}</p>
          <span className="text-[11px] text-slate-400">
            {totalApplicationsCount} postulaciones totales
          </span>
        </button>

        <button
          type="button"
          onClick={() => {
            setAvailabilityFilter(availabilityFilter === 'available' ? 'all' : 'available');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            availabilityFilter === 'available'
              ? 'border-emerald-400 ring-2 ring-emerald-100'
              : 'border-slate-200/80 hover:border-emerald-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-emerald-500" />
            Disponibles
          </span>
          <p className="text-2xl font-bold text-emerald-700 mt-1">{availableCount}</p>
          <span className="text-[11px] text-slate-400">
            {unavailableCount} no disponible(s)
          </span>
        </button>

        <button
          type="button"
          onClick={() => {
            setOnlyActiveProcesses(!onlyActiveProcesses);
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            onlyActiveProcesses
              ? 'border-[#6366F1] ring-2 ring-indigo-100'
              : 'border-slate-200/80 hover:border-indigo-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-[#6366F1]" />
            En procesos activos
          </span>
          <p className="text-2xl font-bold text-[#4F46E5] mt-1">{withActiveProcessesCount}</p>
          <span className="text-[11px] text-slate-400">Con etapas abiertas</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setStageFilter(stageFilter === 'TernaFinal' ? '' : 'TernaFinal');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            stageFilter === 'TernaFinal'
              ? 'border-indigo-400 ring-2 ring-indigo-100'
              : 'border-slate-200/80 hover:border-indigo-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-violet-500" />
            En Terna / Oferta
          </span>
          <p className="text-2xl font-bold text-violet-700 mt-1">{shortlistedCount}</p>
          <span className="text-[11px] text-slate-400">Finalistas ante cliente</span>
        </button>

        <button
          type="button"
          onClick={() => {
            setStageFilter(stageFilter === 'Contratado' ? '' : 'Contratado');
            setPage(1);
          }}
          className={`text-left bg-white rounded-2xl p-4 border shadow-xs transition-all ${
            stageFilter === 'Contratado'
              ? 'border-slate-400 ring-2 ring-slate-100'
              : 'border-slate-200/80 hover:border-slate-300'
          }`}
        >
          <span className="text-[11px] font-semibold text-slate-500 inline-flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-slate-600" />
            Contratados
          </span>
          <p className="text-2xl font-bold text-slate-800 mt-1">{hiredCount}</p>
          <span className="text-[11px] text-slate-400">Colocaciones efectivas</span>
        </button>
      </div>

      {/* Búsqueda por nombre, código y competencias + Filtros */}
      <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-6 gap-3">
          <div className="xl:col-span-2">
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Buscar por nombre, código o competencias
            </label>
            <input
              type="text"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Ej. CAN-..., Sofía, Inglés C1, Incoterms, ISO 13485..."
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Disponibilidad
            </label>
            <select
              value={availabilityFilter}
              onChange={(e) => {
                setAvailabilityFilter(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
            >
              <option value="all">Todos los estados</option>
              <option value="available">Disponible</option>
              <option value="unavailable">No disponible</option>
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Etapa de postulación
            </label>
            <select
              value={stageFilter}
              onChange={(e) => {
                setStageFilter(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
            >
              <option value="">Cualquier etapa</option>
              {catalogs?.selectionStages.map((st) => (
                <option key={st.id} value={st.stageCode}>
                  {st.stageName}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Ubicación
            </label>
            <select
              value={locationFilter}
              onChange={(e) => {
                setLocationFilter(e.target.value);
                setPage(1);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
            >
              <option value="">Todas las ubicaciones</option>
              {catalogs?.locations.map((loc) => (
                <option key={loc} value={loc}>
                  {loc}
                </option>
              ))}
            </select>
          </div>

          <div className="flex items-end gap-2">
            <div className="flex-1">
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Moneda salarial
              </label>
              <select
                value={currencyFilter}
                onChange={(e) => {
                  setCurrencyFilter(e.target.value);
                  setPage(1);
                }}
                className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
              >
                <option value="">CRC / USD</option>
                <option value="CRC">CRC (₡)</option>
                <option value="USD">USD ($)</option>
              </select>
            </div>

            {hasActiveFilters && (
              <button
                type="button"
                onClick={clearFilters}
                className="px-3 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-100 shrink-0"
              >
                Limpiar
              </button>
            )}
          </div>
        </div>
      </div>

      {/* Tabla Empresarial de Candidatos */}
      <div className="bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden">
        <div className="px-5 py-3.5 border-b border-slate-100 flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
          <span>
            Mostrando <strong className="text-slate-800">{candidates.length}</strong> de{' '}
            <strong className="text-slate-800">{totalFilteredCount}</strong> candidato(s)
          </span>
          <span>Fuente real: PostgreSQL 16 (<code className="font-mono">candidates</code>)</span>
        </div>

        {isLoading ? (
          <div className="p-10 text-center text-xs text-slate-500">
            Consultando directorio de candidatos y postulaciones desde PostgreSQL...
          </div>
        ) : candidates.length === 0 ? (
          <div className="p-10 text-center space-y-2">
            <p className="text-sm font-bold text-slate-700">
              No se encontraron candidatos con los filtros seleccionados.
            </p>
            <p className="text-xs text-slate-500">
              Limpie los criterios o registre un nuevo perfil en el directorio.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="bg-slate-50/80 border-b border-slate-200/80 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="py-3 px-4">Candidato / Especialidad</th>
                  <th className="py-3 px-4">Competencias Clave</th>
                  <th className="py-3 px-4">Estado / Expectativa</th>
                  <th className="py-3 px-4">Vacantes Postuladas</th>
                  <th className="py-3 px-4 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {candidates.map((cand) => (
                  <tr key={cand.id} className="hover:bg-slate-50/80 transition-colors">
                    <td className="py-3.5 px-4">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <span className="font-mono text-[11px] font-semibold text-[#4F46E5]">
                          {cand.candidateCode}
                        </span>
                        {cand.isBaselineBti29 ? (
                          <span className="text-[10px] px-1.5 py-0.5 rounded bg-sky-50 text-sky-700 border border-sky-200 font-semibold">
                            BTI29
                          </span>
                        ) : (
                          cand.isSyntheticData && (
                            <span className="text-[10px] px-1.5 py-0.5 rounded bg-amber-50 text-amber-800 border border-amber-200 font-semibold">
                              Simulado
                            </span>
                          )
                        )}
                      </div>
                      <p className="font-bold text-slate-900 mt-0.5">{cand.fullName}</p>
                      <p className="text-[11px] text-slate-500">
                        {cand.headline || cand.email} · {cand.location}
                      </p>
                    </td>

                    <td className="py-3.5 px-4 max-w-xs">
                      <div className="flex flex-wrap gap-1">
                        {cand.skillsList.slice(0, 4).map((sk, idx) => (
                          <span
                            key={idx}
                            className="px-2 py-0.5 rounded-md bg-slate-100 text-slate-700 text-[10px] font-medium"
                          >
                            {sk}
                          </span>
                        ))}
                        {cand.skillsList.length > 4 && (
                          <span className="text-[10px] text-slate-400 font-semibold">
                            +{cand.skillsList.length - 4}
                          </span>
                        )}
                      </div>
                    </td>

                    <td className="py-3.5 px-4">
                      <span
                        className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold border ${
                          cand.isAvailable
                            ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                            : 'bg-slate-100 text-slate-600 border-slate-300'
                        }`}
                      >
                        <span
                          className={`w-1.5 h-1.5 rounded-full ${
                            cand.isAvailable ? 'bg-emerald-500' : 'bg-slate-400'
                          }`}
                        />
                        {cand.availabilityDisplayName}
                      </span>
                      <p className="text-[11px] text-slate-500 mt-1 font-medium">
                        {cand.expectedSalary != null
                          ? formatMoneyByCurrency(
                              cand.expectedSalary,
                              cand.expectedSalaryCurrency
                            )
                          : 'Salario a convenir'}
                      </p>
                    </td>

                    <td className="py-3.5 px-4">
                      {cand.totalApplicationsCount === 0 ? (
                        <span className="text-[11px] text-slate-400">Sin postulaciones</span>
                      ) : (
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="font-bold text-slate-900">
                              {cand.totalApplicationsCount}{' '}
                              {cand.totalApplicationsCount === 1 ? 'vacante' : 'vacantes'}
                            </span>
                            <span className="text-[11px] text-[#4F46E5] font-semibold">
                              ({cand.highestProgressPercentage}% máx.)
                            </span>
                          </div>
                          <p className="font-mono text-[10px] text-slate-500 mt-0.5">
                            {cand.appliedJobCodes.join(', ')}
                          </p>
                        </div>
                      )}
                    </td>

                    <td className="py-3.5 px-4 text-right">
                      <button
                        type="button"
                        onClick={() => handleOpenDetail(cand.id)}
                        disabled={openingDetailId === cand.id}
                        className="px-3 py-1.5 rounded-xl bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 font-semibold text-xs transition-colors"
                      >
                        {openingDetailId === cand.id ? 'Abriendo...' : 'Expediente →'}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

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

      {/* Modal de creación/edición de candidato */}
      {candidateModalMode && (
        <CandidateFormModal
          mode={candidateModalMode}
          initialCandidate={editingCandidate}
          onSaveCreate={handleCreateCandidate}
          onSaveUpdate={handleUpdateCandidate}
          onClose={() => {
            setCandidateModalMode(null);
            setEditingCandidate(null);
          }}
        />
      )}

      {/* Expediente lateral del candidato */}
      {selectedDetail && (
        <CandidateDetailDrawer
          detail={selectedDetail}
          isWriteAuthorized={isWriteAuthorized}
          onRequireWriteAuth={() => setShowAuthModal(true)}
          onEditCandidate={() => {
            setEditingCandidate(selectedDetail.candidate);
            setCandidateModalMode('edit');
          }}
          onOpenCreateApplication={() => setShowCreateAppModal(true)}
          onManageApplication={(app) => setEvalModalTarget(mapApplicationToTarget(app))}
          onNavigateToVacancy={onNavigateToVacancy}
          onNavigateToClient={onNavigateToClient}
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

      {/* Modal para asociar este candidato a una vacante abierta */}
      {showCreateAppModal && selectedDetail && catalogs && (
        <CreateApplicationModal
          openVacancies={catalogs.openVacancies}
          availableCandidates={[selectedDetail.candidate]}
          recruiters={catalogs.recruiters}
          alignmentDecisions={catalogs.alignmentDecisions}
          fixedCandidate={selectedDetail.candidate}
          existingVacancyIdsOnCandidate={selectedDetail.applications.map(
            (a) => a.jobPositionId
          )}
          onSubmitApplication={handleCreateApplication}
          onClose={() => setShowCreateAppModal(false)}
        />
      )}

      {/* Modal de Evaluación Manual y Etapa de Selección */}
      {evalModalTarget && catalogs && (
        <ApplicationEvaluationAndStageModal
          target={evalModalTarget}
          selectionStages={catalogs.selectionStages}
          alignmentDecisions={catalogs.alignmentDecisions}
          recruiters={catalogs.recruiters}
          onSaveEvaluation={handleSaveEvaluation}
          onTransitionStage={handleTransitionStage}
          onClose={() => setEvalModalTarget(null)}
        />
      )}

      {/* Protección temporal de escritura */}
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
