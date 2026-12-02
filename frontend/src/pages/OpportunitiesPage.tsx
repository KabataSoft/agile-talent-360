import React, { useCallback, useEffect, useState } from 'react';
import {
  CloseOpportunityLostPayload,
  CreateCommercialActivityPayload,
  CreateOpportunityPayload,
  OpportunityCard,
  OpportunityDetail,
  OpportunityFormCatalogs,
  OpportunityStageCode,
  OpportunityStageDefinition,
  UpdateCommercialActivityPayload,
  UpdateOpportunityPayload,
} from '../types/opportunities';
import {
  closeOpportunityAsLost,
  createCommercialActivity,
  createOpportunity,
  fetchOpportunities,
  fetchOpportunityCatalogs,
  fetchOpportunityDetail,
  transitionOpportunityStage,
  updateCommercialActivity,
  updateOpportunity,
} from '../services/opportunitiesApi';
import {
  ApiRequestError,
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { OpportunityFormModal } from '../components/opportunities/OpportunityFormModal';
import {
  formatMoneyByCurrency,
  OpportunityDetailDrawer,
} from '../components/opportunities/OpportunityDetailDrawer';

const FALLBACK_STAGES: OpportunityStageDefinition[] = [
  { code: 'Contacto', displayName: 'Contacto', sequenceOrder: 1, referenceProbability: 10, requiresAcceptedContract: false },
  { code: 'ReunionNecesidades', displayName: 'Reunión de Necesidades', sequenceOrder: 2, referenceProbability: 30, requiresAcceptedContract: false },
  { code: 'PropuestaEnviada', displayName: 'Propuesta Enviada', sequenceOrder: 3, referenceProbability: 60, requiresAcceptedContract: false },
  { code: 'Negociacion', displayName: 'Negociación', sequenceOrder: 4, referenceProbability: 80, requiresAcceptedContract: false },
  { code: 'ContratoFirmado', displayName: 'Contrato Firmado', sequenceOrder: 5, referenceProbability: 100, requiresAcceptedContract: true },
];

type ViewMode = 'kanban' | 'list';

function formatShortCrDate(iso: string): string {
  try {
    return new Date(iso).toLocaleDateString('es-CR', {
      month: 'short',
      day: '2-digit',
    });
  } catch {
    return iso;
  }
}

interface OpportunitiesPageProps {
  preselectedOpportunityIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onCreateContractFromOpportunity?: (opportunityId: number) => void;
  onOpenExistingContract?: (contractId: number) => void;
  onActivateServiceFromContract?: (contractId: number) => void;
  onOpenExistingService?: (serviceId: number) => void;
}

export const OpportunitiesPage: React.FC<OpportunitiesPageProps> = ({
  preselectedOpportunityIdToOpen,
  onConsumePreselection,
  onCreateContractFromOpportunity,
  onOpenExistingContract,
  onActivateServiceFromContract,
  onOpenExistingService,
}) => {
  // Catálogos y datos del tablero desde PostgreSQL
  const [catalogs, setCatalogs] = useState<OpportunityFormCatalogs | null>(null);
  const [opportunities, setOpportunities] = useState<OpportunityCard[]>([]);

  // KPIs separados por moneda
  const [openCount, setOpenCount] = useState(0);
  const [wonCount, setWonCount] = useState(0);
  const [lostCount, setLostCount] = useState(0);
  const [formalizedContractsCount, setFormalizedContractsCount] = useState(0);
  const [overdueActivitiesCount, setOverdueActivitiesCount] = useState(0);
  const [openPipelineCrc, setOpenPipelineCrc] = useState(0);
  const [openWeightedForecastCrc, setOpenWeightedForecastCrc] = useState(0);
  const [openPipelineUsd, setOpenPipelineUsd] = useState(0);
  const [openWeightedForecastUsd, setOpenWeightedForecastUsd] = useState(0);

  // Filtros y modo de visualización
  const [viewMode, setViewMode] = useState<ViewMode>('kanban');
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [selectedClientId, setSelectedClientId] = useState<string>('');
  const [selectedStatus, setSelectedStatus] = useState<string>('');
  const [selectedCurrency, setSelectedCurrency] = useState<string>('');
  const [onlyOverdueActivities, setOnlyOverdueActivities] = useState<boolean>(false);

  // Estados de carga, Drag & Drop y mensajes
  const [isLoading, setIsLoading] = useState(true);
  const [openingDetailId, setOpeningDetailId] = useState<number | null>(null);
  const [draggingOppId, setDraggingOppId] = useState<number | null>(null);
  const [dragOverStage, setDragOverStage] = useState<OpportunityStageCode | null>(null);
  const [movingOppId, setMovingOppId] = useState<number | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  // Reutilización de la protección de escritura demo del Bloque 2A
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Commercial.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);

  // Modales y panel lateral
  const [formModalMode, setFormModalMode] = useState<'create' | 'edit' | null>(null);
  const [editingOpportunity, setEditingOpportunity] = useState<OpportunityCard | null>(null);
  const [selectedDetail, setSelectedDetail] = useState<OpportunityDetail | null>(null);

  useEffect(() => {
    const t = setTimeout(() => setDebouncedSearch(searchInput), 250);
    return () => clearTimeout(t);
  }, [searchInput]);

  const syncAuthSession = useCallback(() => {
    setIsWriteAuthorized(hasActiveDemoWriteSession('Commercial.Write'));
    setOperatorRef(getActiveOperatorReference());
  }, []);

  const loadCatalogs = useCallback(async () => {
    try {
      const cat = await fetchOpportunityCatalogs();
      setCatalogs(cat);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudieron cargar los catálogos comerciales desde PostgreSQL.',
      });
    }
  }, []);

  const loadBoard = useCallback(async () => {
    setIsLoading(true);
    try {
      const res = await fetchOpportunities({
        search: debouncedSearch,
        clientId: selectedClientId ? Number(selectedClientId) : null,
        status: selectedStatus,
        currency: selectedCurrency,
        onlyOverdueActivities,
      });

      setOpportunities(res.items);
      setOpenCount(res.openCount);
      setWonCount(res.wonCount);
      setLostCount(res.lostCount);
      setFormalizedContractsCount(res.formalizedContractsCount);
      setOverdueActivitiesCount(res.overdueActivitiesCount);
      setOpenPipelineCrc(res.openPipelineCrc);
      setOpenWeightedForecastCrc(res.openWeightedForecastCrc);
      setOpenPipelineUsd(res.openPipelineUsd);
      setOpenWeightedForecastUsd(res.openWeightedForecastUsd);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message:
          err?.message || 'No se pudieron consultar las oportunidades comerciales en PostgreSQL.',
      });
    } finally {
      setIsLoading(false);
    }
  }, [debouncedSearch, selectedClientId, selectedStatus, selectedCurrency, onlyOverdueActivities]);

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadBoard();
  }, [loadBoard]);

  useEffect(() => {
    if (preselectedOpportunityIdToOpen) {
      const oppId = preselectedOpportunityIdToOpen;
      onConsumePreselection?.();
      fetchOpportunityDetail(oppId)
        .then((det) => setSelectedDetail(det))
        .catch(err => setBanner({ type: 'error', message: err?.message || 'No fue posible abrir la oportunidad.' }));
    }
  }, [preselectedOpportunityIdToOpen, onConsumePreselection]);

  const requireWriteAuthThen = (action: () => void) => {
    if (hasActiveDemoWriteSession('Commercial.Write')) {
      syncAuthSession();
      action();
    } else {
      setPendingPostAuthAction(() => action);
      setShowAuthModal(true);
    }
  };

  const handleOpenCreateModal = () => {
    requireWriteAuthThen(async () => {
      if (!catalogs) {
        await loadCatalogs();
      }
      setEditingOpportunity(null);
      setFormModalMode('create');
    });
  };

  const handleOpenDetail = async (id: number) => {
    setOpeningDetailId(id);
    try {
      const detail = await fetchOpportunityDetail(id);
      setSelectedDetail(detail);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudo cargar el expediente de la oportunidad.',
      });
    } finally {
      setOpeningDetailId(null);
    }
  };

  const handleSaveCreate = async (payload: CreateOpportunityPayload) => {
    try {
      const created = await createOpportunity(payload);
      setFormModalMode(null);
      await loadBoard();
      setSelectedDetail(created);
      setBanner({
        type: 'success',
        message: `Oportunidad «${created.opportunity.title}» registrada con código ${created.opportunity.opportunityCode}.`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const handleSaveEdit = async (id: number, payload: UpdateOpportunityPayload) => {
    try {
      const updated = await updateOpportunity(id, payload);
      setFormModalMode(null);
      setEditingOpportunity(null);
      if (selectedDetail?.opportunity.id === id) {
        setSelectedDetail(updated);
      }
      await loadBoard();
      setBanner({
        type: 'success',
        message: `Oportunidad «${updated.opportunity.title}» actualizada correctamente en PostgreSQL.`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const executeStageTransition = async (
    oppId: number,
    targetStage: OpportunityStageCode,
    notes?: string
  ) => {
    setMovingOppId(oppId);
    try {
      const updated = await transitionOpportunityStage(oppId, { targetStage, notes });
      if (selectedDetail?.opportunity.id === oppId) {
        setSelectedDetail(updated);
      }
      await loadBoard();
      setBanner({
        type: 'success',
        message: `Oportunidad ${updated.opportunity.opportunityCode} avanzada a «${updated.opportunity.stageDisplayName}» (${updated.opportunity.probability}%).`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
        setShowAuthModal(true);
      }
      setBanner({
        type: 'error',
        message:
          err?.message || 'El servidor rechazó el cambio de etapa comercial.',
      });
      throw err;
    } finally {
      setMovingOppId(null);
    }
  };

  const handleKanbanDrop = (targetStage: OpportunityStageCode) => {
    const draggedId = draggingOppId;
    setDraggingOppId(null);
    setDragOverStage(null);

    if (!draggedId) return;
    const card = opportunities.find((o) => o.id === draggedId);
    if (!card || card.stage === targetStage) return;

    requireWriteAuthThen(() => {
      executeStageTransition(
        draggedId,
        targetStage,
        `Movimiento desde tablero Kanban (${card.stageDisplayName} -> ${targetStage}).`
      ).catch(() => {
        // El banner superior ya informa la regla validada por el backend
      });
    });
  };

  const handleCloseLostInDrawer = async (payload: CloseOpportunityLostPayload) => {
    if (!selectedDetail) return;
    try {
      const updated = await closeOpportunityAsLost(selectedDetail.opportunity.id, payload);
      setSelectedDetail(updated);
      await loadBoard();
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const handleCreateActivityInDrawer = async (payload: CreateCommercialActivityPayload) => {
    if (!selectedDetail) return;
    try {
      await createCommercialActivity(selectedDetail.opportunity.id, payload);
      const refreshed = await fetchOpportunityDetail(selectedDetail.opportunity.id);
      setSelectedDetail(refreshed);
      await loadBoard();
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const handleUpdateActivityInDrawer = async (
    activityId: number,
    payload: UpdateCommercialActivityPayload
  ) => {
    if (!selectedDetail) return;
    try {
      await updateCommercialActivity(selectedDetail.opportunity.id, activityId, payload);
      const refreshed = await fetchOpportunityDetail(selectedDetail.opportunity.id);
      setSelectedDetail(refreshed);
      await loadBoard();
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const clearFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setSelectedClientId('');
    setSelectedStatus('');
    setSelectedCurrency('');
    setOnlyOverdueActivities(false);
  };

  const hasActiveFilters =
    Boolean(searchInput.trim()) ||
    Boolean(selectedClientId) ||
    Boolean(selectedStatus) ||
    Boolean(selectedCurrency) ||
    onlyOverdueActivities;

  const stages = catalogs?.stageDefinitions ?? FALLBACK_STAGES;

  return (
    <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
      {/* 1. Fila Superior: 4 Tarjetas KPI (separando estrictamente CRC y USD) */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
        {/* KPI 1: Embudo de Oportunidades */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <circle cx="12" cy="12" r="10" />
                <circle cx="12" cy="12" r="6" />
                <circle cx="12" cy="12" r="2" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Oportunidades abiertas</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{openCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span className="text-emerald-600 font-semibold">{wonCount} ganadas</span>
            <span>{lostCount} perdidas</span>
          </div>
        </div>

        {/* KPI 2: Pipeline Abierto en Colones (CRC) */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#F5F3FF] text-[#8B5CF6] flex items-center justify-center font-bold text-xs">
              ₡
            </div>
            <span className="text-xs font-medium text-slate-500">Pipeline abierto (CRC)</span>
          </div>
          <div className="text-xl font-extrabold text-[#0D0E22] tracking-tight truncate">
            {formatMoneyByCurrency(openPipelineCrc, 'CRC')}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>Ponderado ref.:</span>
            <span className="font-semibold text-[#7C3AED]">
              {formatMoneyByCurrency(openWeightedForecastCrc, 'CRC')}
            </span>
          </div>
        </div>

        {/* KPI 3: Pipeline Abierto en Dólares (USD) */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EFF6FF] text-[#2563EB] flex items-center justify-center font-bold text-xs">
              $
            </div>
            <span className="text-xs font-medium text-slate-500">Pipeline abierto (USD)</span>
          </div>
          <div className="text-xl font-extrabold text-[#0D0E22] tracking-tight truncate">
            {formatMoneyByCurrency(openPipelineUsd, 'USD')}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>Ponderado ref.:</span>
            <span className="font-semibold text-[#2563EB]">
              {formatMoneyByCurrency(openWeightedForecastUsd, 'USD')}
            </span>
          </div>
        </div>

        {/* KPI 4: Actividades Vencidas y Contratos Formalizados */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div
              className={`w-8 h-8 rounded-xl flex items-center justify-center ${
                overdueActivitiesCount > 0
                  ? 'bg-rose-50 text-rose-600'
                  : 'bg-emerald-50 text-emerald-600'
              }`}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <rect x="3" y="4" width="18" height="18" rx="2" ry="2" />
                <line x1="16" y1="2" x2="16" y2="6" />
                <line x1="8" y1="2" x2="8" y2="6" />
                <line x1="3" y1="10" x2="21" y2="10" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Actividades vencidas</span>
          </div>
          <div
            className={`text-3xl font-extrabold tracking-tight ${
              overdueActivitiesCount > 0 ? 'text-rose-600' : 'text-[#0D0E22]'
            }`}
          >
            {overdueActivitiesCount}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>Contratos aceptados:</span>
            <span className="font-semibold text-emerald-700">{formalizedContractsCount}</span>
          </div>
        </div>
      </div>

      {/* 2. Barra de Control, Nota Académica de Probabilidades y Filtros */}
      <div className="bg-white rounded-2xl p-5 sm:p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 space-y-4">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2.5 flex-wrap">
              <h2 className="text-lg font-bold text-slate-900">
                Embudo de Oportunidades y Seguimiento Comercial
              </h2>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                Bloque 2B Operativo
              </span>
            </div>
            <p className="text-xs text-slate-500 mt-1">
              Gestión por etapas Kanban (10 % · 30 % · 60 % · 80 % · 100 % ref. académica), actividades de seguimiento y validación contractual en PostgreSQL.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {/* Selector Kanban vs Lista */}
            <div className="inline-flex rounded-xl bg-slate-100 p-1">
              <button
                type="button"
                onClick={() => setViewMode('kanban')}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                  viewMode === 'kanban'
                    ? 'bg-white text-[#4F46E5] shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Tablero Kanban
              </button>
              <button
                type="button"
                onClick={() => setViewMode('list')}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                  viewMode === 'list'
                    ? 'bg-white text-[#4F46E5] shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Vista Lista
              </button>
            </div>

            {/* Protección compartida de escritura */}
            {isWriteAuthorized ? (
              <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl bg-emerald-50 border border-emerald-200 text-xs text-emerald-800">
                <span className="w-2 h-2 rounded-full bg-emerald-500" />
                <span className="font-semibold">
                  Edición habilitada{operatorRef ? ` (${operatorRef})` : ''}
                </span>
                <button
                  type="button"
                  onClick={() => {
                    clearDemoWriteSession();
                    syncAuthSession();
                    setBanner({
                      type: 'success',
                      message: 'Sesión de escritura bloqueada en esta pestaña (modo solo lectura).',
                    });
                  }}
                  disabled
                  className="ml-1 text-[11px] underline text-emerald-700 hover:text-emerald-900 font-medium"
                >
                  Sesión individual
                </button>
              </div>
            ) : (
              <button
                type="button" disabled
                onClick={() => {
                  setPendingPostAuthAction(null);
                  setShowAuthModal(true);
                }}
                className="px-3.5 py-2 rounded-xl border border-slate-200 bg-slate-50 hover:bg-slate-100 text-xs font-semibold text-slate-700 flex items-center gap-2 transition-colors"
              >
                <svg className="w-3.5 h-3.5 text-[#6366F1]" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
                </svg>
                <span>Solo lectura · Sin permiso de escritura</span>
              </button>
            )}

            <button
              type="button"
              onClick={handleOpenCreateModal}
              disabled={!isWriteAuthorized}
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 transition-all flex items-center gap-1.5"
            >
              <span className="text-sm leading-none">+</span>
              <span>Nueva Oportunidad</span>
            </button>
          </div>
        </div>

        {/* Aviso metodológico sobre probabilidades de referencia y formalización */}
        <div className="px-3.5 py-2.5 rounded-xl bg-slate-50 border border-slate-200/80 text-[11px] text-slate-600 flex flex-wrap items-center justify-between gap-2">
          <span>
            <strong className="text-slate-800">Criterio académico de ponderación:</strong>{' '}
            Los porcentajes por etapa (<strong>10 %, 30 %, 60 %, 80 % y 100 %</strong>) son referencias normativas de avance del embudo comercial, no probabilidades predictivas estadísticas.
          </span>
          <span className="font-semibold text-[#4F46E5]">
            Arrastre tarjetas entre etapas · «Contrato Firmado» exige contrato aceptado
          </span>
        </div>

        {/* Banner de confirmaciones o bloqueos de negocio */}
        {banner && (
          <div
            role="status"
            className={`p-3.5 rounded-xl border text-xs font-medium flex items-center justify-between gap-3 ${
              banner.type === 'success'
                ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
                : 'bg-rose-50 border-rose-200 text-rose-700'
            }`}
          >
            <span>{banner.message}</span>
            <button
              type="button"
              onClick={() => setBanner(null)}
              className="text-slate-400 hover:text-slate-600 font-bold text-sm"
              aria-label="Cerrar aviso"
            >
              ×
            </button>
          </div>
        )}

        {/* Controles de búsqueda y filtros */}
        <div className="grid grid-cols-1 md:grid-cols-12 gap-3">
          <div className="md:col-span-4 relative">
            <svg
              className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2 pointer-events-none"
              fill="none"
              viewBox="0 0 24 24"
              stroke="currentColor"
              strokeWidth="2"
            >
              <path strokeLinecap="round" strokeLinejoin="round" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
            </svg>
            <input
              type="text"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Buscar por título, código, cliente o responsable..."
              aria-label="Buscar oportunidades"
              className="w-full pl-9 pr-8 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
            {searchInput && (
              <button
                type="button"
                onClick={() => setSearchInput('')}
                className="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 text-xs font-bold"
                aria-label="Limpiar búsqueda de oportunidades"
              >
                ×
              </button>
            )}
          </div>

          <div className="md:col-span-3">
            <select
              value={selectedClientId}
              onChange={(e) => setSelectedClientId(e.target.value)}
              aria-label="Filtrar por cliente"
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los clientes</option>
              {(catalogs?.activeClients ?? []).map((cl) => (
                <option key={cl.id} value={String(cl.id)}>
                  {cl.name} ({cl.clientCode})
                </option>
              ))}
            </select>
          </div>

          <div className="md:col-span-2">
            <select
              value={selectedStatus}
              onChange={(e) => setSelectedStatus(e.target.value)}
              aria-label="Filtrar por estado"
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los estados</option>
              <option value="Abierta">Abiertas</option>
              <option value="Ganada">Ganadas (Contrato)</option>
              <option value="Perdida">Perdidas</option>
            </select>
          </div>

          <div className="md:col-span-3 flex items-center justify-between md:justify-end gap-2">
            <select
              value={selectedCurrency}
              onChange={(e) => setSelectedCurrency(e.target.value)}
              aria-label="Filtrar por moneda"
              className="px-2.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">CRC + USD</option>
              <option value="CRC">Solo CRC (₡)</option>
              <option value="USD">Solo USD ($)</option>
            </select>

            <button
              type="button"
              onClick={() => setOnlyOverdueActivities((prev) => !prev)}
              className={`px-2.5 py-2 rounded-xl border text-xs font-semibold transition-colors whitespace-nowrap ${
                onlyOverdueActivities
                  ? 'bg-rose-50 border-rose-300 text-rose-700'
                  : 'bg-white border-slate-200 text-slate-600 hover:bg-slate-50'
              }`}
              title="Mostrar solo oportunidades con actividades comerciales vencidas"
            >
              Vencidas
            </button>

            {hasActiveFilters && (
              <button
                type="button"
                onClick={clearFilters}
                className="px-2 py-1.5 rounded-xl text-xs font-semibold text-[#6366F1] hover:bg-[#EEF2FF]"
              >
                Limpiar
              </button>
            )}

            <button
              type="button"
              onClick={loadBoard}
              disabled={isLoading}
              title="Recargar desde PostgreSQL"
              className="p-2 rounded-xl border border-slate-200 text-slate-500 hover:text-slate-800 hover:bg-slate-50"
            >
              <svg
                className={`w-4 h-4 ${isLoading ? 'animate-spin text-[#6366F1]' : ''}`}
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
                strokeWidth="2"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15"
                />
              </svg>
            </button>
          </div>
        </div>
      </div>

      {/* 3. Tablero Kanban de 5 Etapas o Vista Lista */}
      {isLoading ? (
        <div className="bg-white rounded-2xl p-12 border border-slate-100 text-center">
          <div className="inline-block w-6 h-6 border-2 border-[#6366F1] border-t-transparent rounded-full animate-spin mb-2" />
          <p className="text-xs text-slate-500 font-medium">
            Cargando oportunidades reales desde PostgreSQL...
          </p>
        </div>
      ) : viewMode === 'kanban' ? (
        <div className="overflow-x-auto pb-3">
          <div className="grid grid-cols-5 gap-3 min-w-[1020px] xl:min-w-0">
            {stages.map((stageDef) => {
              const colItems = opportunities.filter((o) => o.stage === stageDef.code);
              const activeItems = colItems.filter((o) => o.status !== 'Perdida');
              const colCrc = activeItems
                .filter((o) => o.currency === 'CRC')
                .reduce((acc, o) => acc + o.estimatedAmount, 0);
              const colUsd = activeItems
                .filter((o) => o.currency === 'USD')
                .reduce((acc, o) => acc + o.estimatedAmount, 0);

              const isDropTarget = dragOverStage === stageDef.code;

              return (
                <div
                  key={stageDef.code}
                  data-kanban-stage={stageDef.code}
                  onDragOver={(e) => {
                    e.preventDefault();
                    if (dragOverStage !== stageDef.code) {
                      setDragOverStage(stageDef.code);
                    }
                  }}
                  onDragLeave={() => {
                    if (dragOverStage === stageDef.code) {
                      setDragOverStage(null);
                    }
                  }}
                  onDrop={(e) => {
                    e.preventDefault();
                    handleKanbanDrop(stageDef.code);
                  }}
                  className={`rounded-2xl p-3.5 border transition-all flex flex-col min-h-[480px] ${
                    isDropTarget
                      ? 'bg-[#EEF2FF]/90 border-[#6366F1] ring-2 ring-[#6366F1]/30'
                      : stageDef.requiresAcceptedContract
                      ? 'bg-emerald-50/40 border-emerald-200/70'
                      : 'bg-slate-100/80 border-slate-200/80'
                  }`}
                >
                  {/* Cabecera de Columna Kanban */}
                  <div className="mb-3 pb-2.5 border-b border-slate-200/80">
                    <div className="flex items-center justify-between gap-2">
                      <div className="flex items-center gap-1.5 min-w-0">
                        <span
                          className={`w-2 h-2 rounded-full shrink-0 ${
                            stageDef.requiresAcceptedContract ? 'bg-emerald-500' : 'bg-[#6366F1]'
                          }`}
                        />
                        <h3 className="text-xs font-bold text-slate-900 truncate">
                          {stageDef.displayName}
                        </h3>
                      </div>

                      <div className="flex items-center gap-1 shrink-0">
                        <span
                          className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                            stageDef.requiresAcceptedContract
                              ? 'bg-emerald-100 text-emerald-800'
                              : 'bg-[#EEF2FF] text-[#4F46E5]'
                          }`}
                        >
                          {stageDef.referenceProbability}%
                        </span>
                        <span className="px-1.5 py-0.5 rounded-md bg-white text-slate-700 text-[10px] font-bold border border-slate-200">
                          {colItems.length}
                        </span>
                      </div>
                    </div>

                    {/* Subtotales separados por moneda */}
                    <div className="mt-1.5 flex flex-wrap items-center gap-x-2 gap-y-0.5 text-[10px] font-mono text-slate-500">
                      {colCrc > 0 && <span>{formatMoneyByCurrency(colCrc, 'CRC')}</span>}
                      {colUsd > 0 && <span>{formatMoneyByCurrency(colUsd, 'USD')}</span>}
                      {colCrc === 0 && colUsd === 0 && <span>Sin importe activo</span>}
                    </div>
                  </div>

                  {/* Tarjetas de la Columna */}
                  <div className="space-y-3 flex-1">
                    {colItems.length === 0 ? (
                      <div className="h-28 rounded-xl border border-dashed border-slate-300/80 flex items-center justify-center p-3 text-center">
                        <span className="text-[11px] text-slate-400">
                          {stageDef.requiresAcceptedContract
                            ? 'Solo oportunidades con contrato aceptado'
                            : 'Sin oportunidades en esta etapa'}
                        </span>
                      </div>
                    ) : (
                      colItems.map((card) => {
                        const isDraggable = card.status === 'Abierta';
                        const isMoving = movingOppId === card.id;

                        return (
                          <div
                            key={card.id}
                            data-opportunity-code={card.opportunityCode}
                            draggable={isDraggable && isWriteAuthorized}
                            onDragStart={() => {
                              if (isDraggable) setDraggingOppId(card.id);
                            }}
                            onDragEnd={() => {
                              setDraggingOppId(null);
                              setDragOverStage(null);
                            }}
                            onClick={() => handleOpenDetail(card.id)}
                            className={`bg-white rounded-xl p-3.5 border shadow-xs hover:shadow-md transition-all cursor-pointer space-y-2.5 ${
                              card.status === 'Perdida'
                                ? 'border-rose-200 opacity-75'
                                : card.status === 'Ganada'
                                ? 'border-emerald-200'
                                : 'border-slate-200/90 hover:border-[#6366F1]/60'
                            } ${isMoving ? 'opacity-50 pointer-events-none' : ''}`}
                          >
                            {/* Fila superior de tarjeta */}
                            <div className="flex items-center justify-between gap-1.5 flex-wrap">
                              <span className="font-mono text-[10px] text-slate-400 font-semibold">
                                {card.opportunityCode}
                              </span>

                              <div className="flex items-center gap-1">
                                {card.isContractAccepted && (
                                  <span className="px-1.5 py-0.5 rounded text-[9px] font-bold bg-emerald-50 text-emerald-700 border border-emerald-200">
                                    Contrato Aceptado
                                  </span>
                                )}
                                {card.status === 'Perdida' && (
                                  <span className="px-1.5 py-0.5 rounded text-[9px] font-bold bg-rose-50 text-rose-700 border border-rose-200">
                                    Perdida
                                  </span>
                                )}
                                {card.isSyntheticData && (
                                  <span className="px-1.5 py-0.5 rounded text-[9px] font-semibold bg-amber-50 text-amber-700 border border-amber-200/70">
                                    Simulado
                                  </span>
                                )}
                              </div>
                            </div>

                            {/* Título y Cliente */}
                            <div>
                              <h4 className="text-xs font-bold text-slate-900 leading-snug line-clamp-2">
                                {card.title}
                              </h4>
                              <p className="text-[11px] font-semibold text-[#4F46E5] mt-0.5 truncate">
                                {card.clientName}
                              </p>
                              <p className="text-[10px] text-slate-400 truncate">
                                {card.serviceName}
                              </p>
                            </div>

                            {/* Monto y Moneda */}
                            <div className="pt-2 border-t border-slate-100 flex items-center justify-between gap-2">
                              <span className="text-xs font-extrabold text-slate-900">
                                {formatMoneyByCurrency(card.estimatedAmount, card.currency)}
                              </span>
                              <span
                                className={`text-[10px] font-medium ${
                                  card.isExpectedCloseOverdue
                                    ? 'text-rose-600 font-bold'
                                    : 'text-slate-400'
                                }`}
                              >
                                Cierre: {formatShortCrDate(card.expectedCloseDateCostaRica)}
                              </span>
                            </div>

                            {/* Responsable */}
                            <div className="flex items-center justify-between text-[10px] text-slate-500">
                              <span className="truncate">
                                Resp.: <strong className="text-slate-700">{card.responsibleName}</strong>
                              </span>
                              {openingDetailId === card.id && (
                                <span className="text-[#6366F1] font-semibold">Abriendo...</span>
                              )}
                            </div>

                            {/* Actividad próxima o vencida */}
                            {card.nextActivity ? (
                              <div
                                className={`p-2 rounded-lg border text-[10px] leading-tight ${
                                  card.nextActivity.isOverdue
                                    ? 'bg-rose-50 border-rose-200 text-rose-800'
                                    : 'bg-slate-50 border-slate-200/70 text-slate-600'
                                }`}
                              >
                                <div className="flex items-center justify-between font-bold mb-0.5">
                                  <span>
                                    {card.nextActivity.isOverdue ? '⚠ Vencida · ' : 'Próxima · '}
                                    {card.nextActivity.activityType}
                                  </span>
                                  <span className="font-mono">
                                    {formatShortCrDate(card.nextActivity.scheduledAtCostaRica)}
                                  </span>
                                </div>
                                <p className="truncate">{card.nextActivity.description}</p>
                              </div>
                            ) : (
                              <div className="text-[10px] text-slate-400 italic">
                                Sin actividades pendientes
                              </div>
                            )}
                          </div>
                        );
                      })
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      ) : (
        /* Vista Lista / Tabla */
        <div className="bg-white rounded-2xl p-5 sm:p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 overflow-x-auto">
          {opportunities.length === 0 ? (
            <div className="py-10 text-center text-xs text-slate-500">
              No se encontraron oportunidades comerciales con los criterios actuales.
            </div>
          ) : (
            <table className="w-full text-left border-collapse min-w-[900px]">
              <thead>
                <tr className="border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-400">
                  <th className="py-3 pr-4">Oportunidad y Servicio</th>
                  <th className="py-3 px-3">Cliente</th>
                  <th className="py-3 px-3">Etapa y Ref.</th>
                  <th className="py-3 px-3">Importe</th>
                  <th className="py-3 px-3">Responsable</th>
                  <th className="py-3 px-3">Próxima Actividad</th>
                  <th className="py-3 pl-3 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {opportunities.map((opp) => (
                  <tr key={opp.id} className="hover:bg-slate-50/80 transition-colors">
                    <td className="py-3.5 pr-4">
                      <button
                        type="button"
                        onClick={() => handleOpenDetail(opp.id)}
                        className="font-bold text-slate-900 hover:text-[#6366F1] text-left"
                      >
                        {opp.title}
                      </button>
                      <div className="text-[11px] text-slate-400 font-mono">
                        {opp.opportunityCode} · {opp.serviceName}
                      </div>
                    </td>
                    <td className="py-3.5 px-3">
                      <span className="font-semibold text-slate-800 block">{opp.clientName}</span>
                      <span className="text-[11px] text-slate-400 font-mono">{opp.clientCode}</span>
                    </td>
                    <td className="py-3.5 px-3">
                      <span className="px-2.5 py-0.5 rounded-full bg-[#EEF2FF] text-[#4F46E5] text-[11px] font-semibold">
                        {opp.stageDisplayName} ({opp.probability}%)
                      </span>
                      <span className="block text-[10px] text-slate-400 mt-0.5">
                        Estado: {opp.status}
                      </span>
                    </td>
                    <td className="py-3.5 px-3 font-bold text-slate-900 whitespace-nowrap">
                      {formatMoneyByCurrency(opp.estimatedAmount, opp.currency)}
                    </td>
                    <td className="py-3.5 px-3 text-slate-700">{opp.responsibleName}</td>
                    <td className="py-3.5 px-3">
                      {opp.nextActivity ? (
                        <span
                          className={`text-[11px] font-medium ${
                            opp.nextActivity.isOverdue ? 'text-rose-600 font-bold' : 'text-slate-600'
                          }`}
                        >
                          {opp.nextActivity.activityType}: {opp.nextActivity.description}
                        </span>
                      ) : (
                        <span className="text-[11px] text-slate-400 italic">Sin pendientes</span>
                      )}
                    </td>
                    <td className="py-3.5 pl-3 text-right">
                      <button
                        type="button"
                        onClick={() => handleOpenDetail(opp.id)}
                        className="px-3 py-1.5 rounded-lg bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 font-semibold text-[11px]"
                      >
                        Gestionar
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      )}

      {/* Pie informativo */}
      <div className="text-center py-1">
        <p className="text-[11px] text-slate-400">
          <span className="font-semibold text-slate-500">CRM Comercial PostgreSQL:</span>{' '}
          Tablas <code className="font-mono">commercial_opportunities</code>,{' '}
          <code className="font-mono">commercial_activities</code> y{' '}
          <code className="font-mono">opportunity_stage_histories</code> sincronizadas con auditoría transaccional.
        </p>
      </div>

      {/* Modal compartido de autorización de escritura demo */}
      {showAuthModal && (
        <DemoWriteAuthModal
          onAuthorized={() => {
            setShowAuthModal(false);
            syncAuthSession();
            const pending = pendingPostAuthAction;
            setPendingPostAuthAction(null);
            if (pending) {
              pending();
            } else {
              setBanner({
                type: 'success',
                message: 'Edición habilitada correctamente en la pestaña actual.',
              });
            }
          }}
          onClose={() => {
            setShowAuthModal(false);
            setPendingPostAuthAction(null);
          }}
        />
      )}

      {/* Modal Crear / Editar Oportunidad */}
      {formModalMode && catalogs && (
        <OpportunityFormModal
          mode={formModalMode}
          catalogs={catalogs}
          initialOpportunity={formModalMode === 'edit' ? editingOpportunity : null}
          onSaveCreate={handleSaveCreate}
          onSaveEdit={handleSaveEdit}
          onClose={() => {
            setFormModalMode(null);
            setEditingOpportunity(null);
          }}
        />
      )}

      {/* Panel Lateral de Detalle, Actividades e Historial de Etapas */}
      {selectedDetail && (
        <OpportunityDetailDrawer
          detail={selectedDetail}
          stageDefinitions={stages}
          isWriteAuthorized={isWriteAuthorized}
          onRequireWriteAuth={() => {
            setPendingPostAuthAction(null);
            setShowAuthModal(true);
          }}
          onEditOpportunity={() => {
            setEditingOpportunity(selectedDetail.opportunity);
            setFormModalMode('edit');
          }}
          onTransitionStage={(target, notes) =>
            executeStageTransition(selectedDetail.opportunity.id, target, notes)
          }
          onCloseLost={handleCloseLostInDrawer}
          onCreateActivity={handleCreateActivityInDrawer}
          onUpdateActivity={handleUpdateActivityInDrawer}
          onCreateContractFromOpportunity={onCreateContractFromOpportunity}
          onOpenExistingContract={onOpenExistingContract}
          onActivateServiceFromContract={
            onActivateServiceFromContract
              ? (ctrId) => {
                  setSelectedDetail(null);
                  onActivateServiceFromContract(ctrId);
                }
              : undefined
          }
          onOpenExistingService={
            onOpenExistingService
              ? (svcId) => {
                  setSelectedDetail(null);
                  onOpenExistingService(svcId);
                }
              : undefined
          }
          onClose={() => setSelectedDetail(null)}
        />
      )}
    </div>
  );
};
