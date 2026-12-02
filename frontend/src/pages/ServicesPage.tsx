import React, { useCallback, useEffect, useState } from 'react';
import {
  ActivateOrRegisterServicePayload,
  ServiceDetail,
  ServiceFormCatalogs,
  ServiceListItem,
  TransitionServiceStatusPayload,
  UpdateServiceOperationalInfoPayload,
} from '../types/services';
import {
  fetchServiceCatalogs,
  fetchServiceDetail,
  fetchServices,
  registerOrActivateService,
  transitionServiceStatus,
  updateServiceOperationalInfo,
} from '../services/servicesApi';
import {
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { ServiceActivationModal } from '../components/services/ServiceActivationModal';
import {
  getServiceStatusBadgeStyle,
  getServiceStatusShortLabel,
  ServiceDetailDrawer,
} from '../components/services/ServiceDetailDrawer';
import { formatMoneyByCurrency } from '../components/opportunities/OpportunityDetailDrawer';

interface ServicesPageProps {
  preselectedContractIdForActivation?: number | null;
  preselectedServiceIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToOpportunity?: (opportunityId: number) => void;
  onNavigateToContract?: (contractId: number) => void;
  onOpenVacancy?: (vacancyId: number) => void;
  onCreateVacancyForService?: (serviceId: number) => void;
  onOpenErpServiceEconomicDetail?: (serviceId: number) => void;
}

function formatDateShortCr(iso?: string | null): string {
  if (!iso) return 'Por definir';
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

export const ServicesPage: React.FC<ServicesPageProps> = ({
  preselectedContractIdForActivation,
  preselectedServiceIdToOpen,
  onConsumePreselection,
  onNavigateToClient,
  onNavigateToOpportunity,
  onNavigateToContract,
  onOpenVacancy,
  onCreateVacancyForService,
  onOpenErpServiceEconomicDetail,
}) => {
  const [catalogs, setCatalogs] = useState<ServiceFormCatalogs | null>(null);
  const [services, setServices] = useState<ServiceListItem[]>([]);
  const [activeView, setActiveView] = useState<'orders' | 'catalog'>('orders');

  // KPIs
  const [totalCount, setTotalCount] = useState(0);
  const [pendingActivationCount, setPendingActivationCount] = useState(0);
  const [activeCount, setActiveCount] = useState(0);
  const [inExecutionCount, setInExecutionCount] = useState(0);
  const [suspendedCount, setSuspendedCount] = useState(0);
  const [finishedCount, setFinishedCount] = useState(0);
  const [readyContractsCount, setReadyContractsCount] = useState(0);
  const [totalLinkedVacanciesCount, setTotalLinkedVacanciesCount] = useState(0);
  const [activeAmountCrc, setActiveAmountCrc] = useState(0);
  const [activeAmountUsd, setActiveAmountUsd] = useState(0);
  const [availableResponsibles, setAvailableResponsibles] = useState<string[]>([]);

  // Búsqueda y filtros solicitados (nombre/código/cliente + estado, responsable y contrato)
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [selectedStatus, setSelectedStatus] = useState<string>('');
  const [selectedResponsible, setSelectedResponsible] = useState<string>('');
  const [selectedContractId, setSelectedContractId] = useState<string>('');

  // Estados UI
  const [isLoading, setIsLoading] = useState(true);
  const [openingDetailId, setOpeningDetailId] = useState<number | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  // Protección temporal de escritura existente (sin mecanismo paralelo)
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Commercial.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);

  // Modales y panel lateral
  const [modalMode, setModalMode] = useState<'activate' | 'edit' | null>(null);
  const [activateContractId, setActivateContractId] = useState<number | null>(null);
  const [editingService, setEditingService] = useState<ServiceListItem | null>(null);
  const [selectedDetail, setSelectedDetail] = useState<ServiceDetail | null>(null);

  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(searchInput), 250);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const syncAuthSession = useCallback(() => {
    setIsWriteAuthorized(hasActiveDemoWriteSession('Commercial.Write'));
    setOperatorRef(getActiveOperatorReference());
  }, []);

  const loadCatalogs = useCallback(async () => {
    try {
      const data = await fetchServiceCatalogs();
      setCatalogs(data);
      return data;
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudieron cargar los catálogos operativos de servicios.',
      });
      return null;
    }
  }, []);

  const loadServices = useCallback(async () => {
    setIsLoading(true);
    try {
      const res = await fetchServices({
        search: debouncedSearch,
        status: selectedStatus,
        responsible: selectedResponsible,
        contractId: selectedContractId ? Number(selectedContractId) : null,
      });

      setServices(res.items);
      setTotalCount(res.totalCount);
      setPendingActivationCount(res.pendingActivationCount);
      setActiveCount(res.activeCount);
      setInExecutionCount(res.inExecutionCount);
      setSuspendedCount(res.suspendedCount);
      setFinishedCount(res.finishedCount);
      setReadyContractsCount(res.readyContractsCount);
      setTotalLinkedVacanciesCount(res.totalLinkedVacanciesCount);
      setActiveAmountCrc(res.activeAmountCrc);
      setActiveAmountUsd(res.activeAmountUsd);
      setAvailableResponsibles(res.availableResponsibles);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudieron consultar los servicios contratados desde PostgreSQL.',
      });
    } finally {
      setIsLoading(false);
    }
  }, [debouncedSearch, selectedStatus, selectedResponsible, selectedContractId]);

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadServices();
  }, [loadServices]);

  const requireWriteAuthThen = useCallback(
    (action: () => void) => {
      if (hasActiveDemoWriteSession('Commercial.Write')) {
        syncAuthSession();
        action();
      } else {
        setPendingPostAuthAction(() => action);
        setShowAuthModal(true);
      }
    },
    [syncAuthSession]
  );

  // Navegación entrante desde Contratos, Oportunidades o Clientes
  useEffect(() => {
    if (preselectedContractIdForActivation) {
      const ctrId = preselectedContractIdForActivation;
      onConsumePreselection?.();
      setActiveView('orders');
      requireWriteAuthThen(async () => {
        await loadCatalogs();
        setActivateContractId(ctrId);
        setEditingService(null);
        setModalMode('activate');
      });
    } else if (preselectedServiceIdToOpen) {
      const svcId = preselectedServiceIdToOpen;
      onConsumePreselection?.();
      setActiveView('orders');
      fetchServiceDetail(svcId)
        .then((det) => setSelectedDetail(det))
        .catch(err => setBanner({ type: 'error', message: err?.message || 'No fue posible abrir el servicio.' }));
    }
  }, [
    preselectedContractIdForActivation,
    preselectedServiceIdToOpen,
    onConsumePreselection,
    requireWriteAuthThen,
    loadCatalogs,
  ]);

  const handleOpenActivateModal = (contractIdToUse?: number) => {
    requireWriteAuthThen(async () => {
      await loadCatalogs();
      setActivateContractId(contractIdToUse ?? null);
      setEditingService(null);
      setModalMode('activate');
    });
  };

  const handleOpenDetail = async (id: number) => {
    setOpeningDetailId(id);
    try {
      const detail = await fetchServiceDetail(id);
      setSelectedDetail(detail);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudo cargar el expediente del servicio contratado.',
      });
    } finally {
      setOpeningDetailId(null);
    }
  };

  const handleSaveActivate = async (payload: ActivateOrRegisterServicePayload) => {
    const created = await registerOrActivateService(payload);
    setModalMode(null);
    setActivateContractId(null);
    await Promise.all([loadServices(), loadCatalogs()]);
    setSelectedDetail(created);
    setBanner({
      type: 'success',
      message: `Orden operativa ${created.service.serviceCode} (${getServiceStatusShortLabel(
        created.service.status
      )}) registrada para ${created.service.clientName} bajo el contrato ${
        created.service.contractNumber
      }.`,
    });
  };

  const handleSaveEdit = async (id: number, payload: UpdateServiceOperationalInfoPayload) => {
    const updated = await updateServiceOperationalInfo(id, payload);
    setModalMode(null);
    setEditingService(null);
    await Promise.all([loadServices(), loadCatalogs()]);
    setSelectedDetail(updated);
    setBanner({
      type: 'success',
      message: `Seguimiento operativo del servicio ${updated.service.serviceCode} actualizado en PostgreSQL.`,
    });
  };

  const handleTransitionStatus = async (payload: TransitionServiceStatusPayload) => {
    if (!selectedDetail) return;
    const updated = await transitionServiceStatus(selectedDetail.service.id, payload);
    setSelectedDetail(updated);
    await Promise.all([loadServices(), loadCatalogs()]);
  };

  const clearFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setSelectedStatus('');
    setSelectedResponsible('');
    setSelectedContractId('');
  };

  const hasActiveFilters =
    Boolean(searchInput.trim()) ||
    Boolean(selectedStatus) ||
    Boolean(selectedResponsible) ||
    Boolean(selectedContractId);

  const responsibleOptions = Array.from(
    new Set([
      ...(catalogs?.teamMembers.map((tm) => tm.fullName) ?? []),
      ...availableResponsibles,
    ])
  );

  return (
    <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
      {/* 1. Fila Superior: 4 Tarjetas KPI */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
        {/* KPI 1: Órdenes Operativas */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <rect x="3" y="3" width="7" height="7" rx="1.5" />
                <rect x="14" y="3" width="7" height="7" rx="1.5" />
                <rect x="14" y="14" width="7" height="7" rx="1.5" />
                <rect x="3" y="14" width="7" height="7" rx="1.5" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Servicios contratados</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{totalCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span className="text-emerald-600 font-semibold">
              {activeCount + inExecutionCount} activos / en ejecución
            </span>
            <span>{finishedCount} finalizados</span>
          </div>
        </div>

        {/* KPI 2: Contratos aceptados listos para activación */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#F5F3FF] text-[#7C3AED] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Listos para activar</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">
            {readyContractsCount}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>Contratos aceptados</span>
            <span className="font-semibold text-[#7C3AED]">
              {pendingActivationCount} en preparación
            </span>
          </div>
        </div>

        {/* KPI 3: Respaldo Contractual en Operación (CRC vs USD separados) */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold text-xs">
              ₡
            </div>
            <span className="text-xs font-medium text-slate-500">En operación activa (CRC)</span>
          </div>
          <div className="text-xl font-extrabold text-[#0D0E22] tracking-tight truncate">
            {formatMoneyByCurrency(activeAmountCrc, 'CRC')}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>En operación USD:</span>
            <span className="font-semibold text-slate-700">
              {formatMoneyByCurrency(activeAmountUsd, 'USD')}
            </span>
          </div>
        </div>

        {/* KPI 4: Seguimiento y Enlace Preparado con Vacantes */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EFF6FF] text-[#2563EB] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
                <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Vacantes vinculadas</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">
            {totalLinkedVacanciesCount}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>{suspendedCount} suspendidos</span>
            <span className="text-[#2563EB] font-semibold">vía ServiceId</span>
          </div>
        </div>
      </div>

      {/* 2. Contenedor Principal Unificado (Servicios Contratados + Catálogo Comercial) */}
      <div className="bg-white rounded-2xl p-5 sm:p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 space-y-5">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2.5 flex-wrap">
              <h2 className="text-lg font-bold text-slate-900">
                Servicios Contratados y Activación Operativa
              </h2>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                Bloque 3B Operativo
              </span>
            </div>
            <p className="text-xs text-slate-500 mt-1">
              Órdenes operativas activadas exclusivamente desde contratos comerciales aceptados, conectadas con Clientes, Oportunidades, Contratos y preparadas para Vacantes.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {/* Selector unificado entre Órdenes Operativas y Catálogo Comercial Base */}
            <div className="inline-flex rounded-xl bg-slate-100 p-1 border border-slate-200/80">
              <button
                type="button"
                onClick={() => setActiveView('orders')}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                  activeView === 'orders'
                    ? 'bg-white text-slate-900 shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Órdenes Contratadas ({totalCount})
              </button>
              <button
                type="button"
                onClick={() => setActiveView('catalog')}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                  activeView === 'catalog'
                    ? 'bg-white text-slate-900 shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Catálogo Base ({catalogs?.serviceCatalogItems.length ?? 4})
              </button>
            </div>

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
                      message: 'Sesión temporal de escritura bloqueada en esta pestaña (modo solo lectura).',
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
              onClick={() => handleOpenActivateModal()}
              disabled={!isWriteAuthorized}
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 transition-all flex items-center gap-1.5"
            >
              <span className="text-sm leading-none">+</span>
              <span>Activar Servicio desde Contrato</span>
            </button>
          </div>
        </div>

        {/* Guía de flujo empresarial */}
        <div className="px-3.5 py-2.5 rounded-xl bg-slate-50 border border-slate-200/80 text-[11px] text-slate-600 flex flex-wrap items-center justify-between gap-2">
          <span>
            <strong className="text-slate-800">Flujo empresarial conectado:</strong> Cliente → Oportunidad → Contrato Aceptado →{' '}
            <strong className="text-[#4F46E5]">Servicio Contratado (`services`)</strong> → Activación y Seguimiento Operativo.
          </span>
          <span className="text-slate-500">
            1 contrato aceptado = 1 orden operativa única (sin vacantes automáticas).
          </span>
        </div>

        {/* Avisos */}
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

        {/* Sugerencia rápida si existen contratos aceptados listos para activación */}
        {activeView === 'orders' &&
          catalogs &&
          catalogs.eligibleContracts.length > 0 && (
            <div className="p-4 rounded-2xl bg-[#EEF2FF]/65 border border-indigo-200/80 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div>
                <span className="font-bold text-[#4F46E5] block">
                  Contratos aceptados disponibles para activación operativa ({catalogs.eligibleContracts.length})
                </span>
                <span className="text-slate-600 text-[11px]">
                  {catalogs.eligibleContracts
                    .map((c) => `${c.contractNumber} (${c.clientName})`)
                    .join(' · ')}
                </span>
              </div>
              <button
                type="button"
                disabled={!isWriteAuthorized}
                onClick={() =>
                  handleOpenActivateModal(catalogs.eligibleContracts[0].contractId)
                }
                className="px-3.5 py-2 rounded-xl bg-white border border-indigo-300 text-[#4F46E5] hover:bg-indigo-50 font-semibold text-xs transition-colors"
              >
                Activar {catalogs.eligibleContracts[0].contractNumber} →
              </button>
            </div>
          )}

        {activeView === 'orders' ? (
          <>
            {/* Barra de Búsqueda y Filtros (Estado, Responsable, Contrato) */}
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
                  placeholder="Buscar por nombre, código SRV o cliente..."
                  aria-label="Buscar servicios contratados"
                  className="w-full pl-9 pr-8 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
                {searchInput && (
                  <button
                    type="button"
                    onClick={() => setSearchInput('')}
                    className="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 text-xs font-bold"
                  >
                    ×
                  </button>
                )}
              </div>

              <div className="md:col-span-2">
                <select
                  value={selectedStatus}
                  onChange={(e) => setSelectedStatus(e.target.value)}
                  aria-label="Filtrar por estado"
                  className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-700 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  <option value="">Todos los estados</option>
                  <option value="PendienteActivacion">En Preparación</option>
                  <option value="Activo">Activo</option>
                  <option value="EnEjecucion">En Ejecución</option>
                  <option value="Suspendido">Suspendido</option>
                  <option value="Finalizado">Finalizado</option>
                </select>
              </div>

              <div className="md:col-span-3">
                <select
                  value={selectedResponsible}
                  onChange={(e) => setSelectedResponsible(e.target.value)}
                  aria-label="Filtrar por responsable"
                  className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-700 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  <option value="">Todos los responsables</option>
                  {responsibleOptions.map((resp) => (
                    <option key={resp} value={resp}>
                      {resp}
                    </option>
                  ))}
                </select>
              </div>

              <div className="md:col-span-3 flex items-center gap-2">
                <select
                  value={selectedContractId}
                  onChange={(e) => setSelectedContractId(e.target.value)}
                  aria-label="Filtrar por contrato"
                  className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-700 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  <option value="">Todos los contratos</option>
                  {catalogs?.contracts.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.contractNumber} — {c.clientName}
                    </option>
                  ))}
                </select>

                {hasActiveFilters && (
                  <button
                    type="button"
                    onClick={clearFilters}
                    className="px-2.5 py-2 rounded-xl border border-slate-200 text-[11px] font-semibold text-slate-600 hover:bg-slate-50 shrink-0"
                  >
                    Limpiar
                  </button>
                )}
              </div>
            </div>

            {/* Tabla Empresarial de Servicios Contratados */}
            {isLoading ? (
              <div className="py-14 text-center text-xs text-slate-500">
                Consultando servicios contratados en PostgreSQL...
              </div>
            ) : services.length === 0 ? (
              <div className="py-12 px-6 rounded-2xl bg-slate-50 border border-slate-200/70 text-center space-y-2">
                <p className="text-sm font-bold text-slate-800">
                  {hasActiveFilters
                    ? 'No se encontraron servicios contratados con los filtros seleccionados.'
                    : 'Aún no hay servicios contratados registrados.'}
                </p>
                <p className="text-xs text-slate-500 max-w-lg mx-auto">
                  {hasActiveFilters
                    ? 'Pruebe limpiando los criterios de búsqueda o seleccione otro contrato.'
                    : 'Active una orden operativa a partir de un contrato comercial aceptado.'}
                </p>
              </div>
            ) : (
              <div className="overflow-x-auto rounded-2xl border border-slate-100">
                <table className="w-full text-left border-collapse">
                  <thead>
                    <tr className="bg-slate-50/90 border-b border-slate-200/80 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                      <th className="py-3.5 px-4">Orden / Servicio Contratado</th>
                      <th className="py-3.5 px-4">Empresa Cliente</th>
                      <th className="py-3.5 px-4">Contrato / Oportunidad</th>
                      <th className="py-3.5 px-4">Responsable Operativo</th>
                      <th className="py-3.5 px-4">Vigencia Prevista</th>
                      <th className="py-3.5 px-4">Estado</th>
                      <th className="py-3.5 px-4 text-right">Acciones</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 text-xs">
                    {services.map((svc) => (
                      <tr
                        key={svc.id}
                        className="hover:bg-slate-50/75 transition-colors group"
                      >
                        <td className="py-3.5 px-4 max-w-[260px]">
                          <div className="flex items-center gap-2 flex-wrap">
                            <span className="font-mono text-[11px] font-bold text-[#4F46E5]">
                              {svc.serviceCode}
                            </span>
                            <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-slate-100 text-slate-600">
                              {svc.catalogCode}
                            </span>
                            {svc.isSyntheticData && (
                              <span className="px-1.5 py-0.5 rounded text-[9.5px] font-semibold bg-amber-50 text-amber-700 border border-amber-200">
                                Simulado
                              </span>
                            )}
                          </div>
                          <p className="font-bold text-slate-900 mt-1 line-clamp-2">
                            {svc.description}
                          </p>
                          <p className="text-[11px] text-slate-500 mt-0.5">
                            {svc.catalogName} · {svc.linkedVacanciesCount} vacante(s) vinculada(s)
                          </p>
                        </td>

                        <td className="py-3.5 px-4">
                          {onNavigateToClient ? (
                            <button
                              type="button"
                              onClick={() => onNavigateToClient(svc.clientId)}
                              className="text-left group/link"
                            >
                              <span className="font-bold text-slate-900 group-hover/link:text-[#4F46E5] block">
                                {svc.clientName}
                              </span>
                              <span className="font-mono text-[11px] text-slate-400">
                                {svc.clientCode} · {svc.clientIndustry}
                              </span>
                            </button>
                          ) : (
                            <>
                              <span className="font-bold text-slate-900 block">{svc.clientName}</span>
                              <span className="font-mono text-[11px] text-slate-400">
                                {svc.clientCode}
                              </span>
                            </>
                          )}
                        </td>

                        <td className="py-3.5 px-4">
                          <div className="space-y-1">
                            {onNavigateToContract ? (
                              <button
                                type="button"
                                onClick={() => onNavigateToContract(svc.contractId)}
                                className="font-mono text-[11px] font-semibold text-emerald-700 hover:underline block"
                              >
                                {svc.contractNumber} (
                                {formatMoneyByCurrency(
                                  svc.contractAgreedAmount,
                                  svc.contractCurrency
                                )}
                                )
                              </button>
                            ) : (
                              <span className="font-mono text-[11px] font-semibold text-emerald-700 block">
                                {svc.contractNumber}
                              </span>
                            )}

                            {onNavigateToOpportunity ? (
                              <button
                                type="button"
                                onClick={() => onNavigateToOpportunity(svc.opportunityId)}
                                className="font-mono text-[11px] text-[#4F46E5] hover:underline block"
                              >
                                {svc.opportunityCode}
                              </button>
                            ) : (
                              <span className="font-mono text-[11px] text-slate-500 block">
                                {svc.opportunityCode}
                              </span>
                            )}
                          </div>
                        </td>

                        <td className="py-3.5 px-4">
                          <span className="font-semibold text-slate-800 block">
                            {svc.responsibleName}
                          </span>
                          {svc.responsibleRoleTitle && (
                            <span className="text-[11px] text-slate-400 block">
                              {svc.responsibleRoleTitle}
                            </span>
                          )}
                        </td>

                        <td className="py-3.5 px-4 whitespace-nowrap">
                          <span className="text-slate-800 font-medium block">
                            {formatDateShortCr(svc.startDateCostaRica)}
                          </span>
                          <span className="text-[11px] text-slate-500 block">
                            Fin prev.: {formatDateShortCr(svc.endDateCostaRica)}
                          </span>
                        </td>

                        <td className="py-3.5 px-4">
                          <span
                            className={`inline-flex items-center px-2.5 py-1 rounded-full text-[11px] font-semibold border ${getServiceStatusBadgeStyle(
                              svc.status
                            )}`}
                          >
                            {getServiceStatusShortLabel(svc.status)}
                          </span>
                        </td>

                        <td className="py-3.5 px-4 text-right whitespace-nowrap">
                          <button
                            type="button"
                            onClick={() => handleOpenDetail(svc.id)}
                            disabled={openingDetailId === svc.id}
                            className="px-3 py-1.5 rounded-xl bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 font-semibold text-xs transition-colors"
                          >
                            {openingDetailId === svc.id ? 'Abriendo...' : 'Expediente →'}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        ) : (
          /* Vista Secundaria Integrada: Catálogo Comercial Real desde PostgreSQL (service_catalog_items) */
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {(catalogs?.serviceCatalogItems ?? []).map((item) => (
              <div
                key={item.id}
                className="p-5 rounded-2xl bg-slate-50/80 border border-slate-200/80 flex flex-col justify-between gap-3"
              >
                <div>
                  <div className="flex items-center justify-between gap-2 flex-wrap">
                    <span className="font-mono text-[11px] font-bold px-2 py-0.5 rounded bg-white border border-slate-200 text-[#4F46E5]">
                      {item.code}
                    </span>
                    <span
                      className={`px-2.5 py-0.5 rounded-full text-[10px] font-semibold ${
                        item.isOperationalInCurrentPhase
                          ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                          : 'bg-slate-200/70 text-slate-600'
                      }`}
                    >
                      {item.isOperationalInCurrentPhase
                        ? 'Flujo Operativo Activo (Fase 2/3)'
                        : 'Catalogado para Ampliación'}
                    </span>
                  </div>
                  <h3 className="text-sm font-bold text-slate-900 mt-2">{item.name}</h3>
                  <p className="text-xs text-slate-600 mt-1 leading-relaxed">
                    {item.description || 'Línea oficial del catálogo comercial de Agile Talent Partner S.A.'}
                  </p>
                </div>
                <div className="pt-2.5 border-t border-slate-200/70 flex items-center justify-between text-[11px] text-slate-500">
                  <span>Órdenes operativas registradas en PostgreSQL:</span>
                  <span className="font-bold text-slate-900">{item.registeredOrdersCount}</span>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Modal de Protección Temporal de Escritura */}
      {showAuthModal && (
        <DemoWriteAuthModal
          onAuthorized={() => {
            syncAuthSession();
            setShowAuthModal(false);
            const next = pendingPostAuthAction;
            setPendingPostAuthAction(null);
            if (next) next();
          }}
          onClose={() => {
            setShowAuthModal(false);
            setPendingPostAuthAction(null);
          }}
        />
      )}

      {/* Modal de Activación desde Contrato o Edición Operativa */}
      {modalMode && catalogs && (
        <ServiceActivationModal
          mode={modalMode}
          catalogs={catalogs}
          preselectedContractId={activateContractId}
          initialService={editingService}
          onSaveActivate={handleSaveActivate}
          onSaveEdit={handleSaveEdit}
          onClose={() => {
            setModalMode(null);
            setActivateContractId(null);
            setEditingService(null);
          }}
        />
      )}

      {/* Panel Lateral de Detalle, Estados y Auditoría del Servicio */}
      {selectedDetail && (
        <ServiceDetailDrawer
          detail={selectedDetail}
          statusDefinitions={catalogs?.statusDefinitions ?? []}
          isWriteAuthorized={isWriteAuthorized}
          onRequireWriteAuth={() => {
            setPendingPostAuthAction(null);
            setShowAuthModal(true);
          }}
          onEditOperationalInfo={() => {
            setEditingService(selectedDetail.service);
            setModalMode('edit');
          }}
          onTransitionStatus={handleTransitionStatus}
          onNavigateToClient={
            onNavigateToClient
              ? (clientId) => {
                  setSelectedDetail(null);
                  onNavigateToClient(clientId);
                }
              : undefined
          }
          onNavigateToOpportunity={
            onNavigateToOpportunity
              ? (oppId) => {
                  setSelectedDetail(null);
                  onNavigateToOpportunity(oppId);
                }
              : undefined
          }
          onNavigateToContract={
            onNavigateToContract
              ? (ctrId) => {
                  setSelectedDetail(null);
                  onNavigateToContract(ctrId);
                }
              : undefined
          }
          onOpenVacancy={
            onOpenVacancy
              ? (vacId) => {
                  setSelectedDetail(null);
                  onOpenVacancy(vacId);
                }
              : undefined
          }
          onCreateVacancyForService={
            onCreateVacancyForService
              ? (svcId) => {
                  setSelectedDetail(null);
                  onCreateVacancyForService(svcId);
                }
              : undefined
          }
          onOpenErpServiceEconomicDetail={
            onOpenErpServiceEconomicDetail
              ? (svcId) => {
                  setSelectedDetail(null);
                  onOpenErpServiceEconomicDetail(svcId);
                }
              : undefined
          }
          onClose={() => setSelectedDetail(null)}
        />
      )}
    </div>
  );
};
