import React, { useCallback, useEffect, useState } from 'react';
import {
  AcceptContractPayload,
  ContractDetail,
  ContractFormCatalogs,
  ContractListItem,
  CreateContractPayload,
  UpdateContractPayload,
} from '../types/contracts';
import {
  acceptContract,
  createContract,
  fetchContractCatalogs,
  fetchContractDetail,
  fetchContracts,
  updateContract,
} from '../services/contractsApi';
import {
  ApiRequestError,
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { ContractFormModal } from '../components/contracts/ContractFormModal';
import { ContractAcceptanceModal } from '../components/contracts/ContractAcceptanceModal';
import { ContractDetailDrawer } from '../components/contracts/ContractDetailDrawer';
import { formatMoneyByCurrency } from '../components/opportunities/OpportunityDetailDrawer';

interface ContractsPageProps {
  preselectedOpportunityIdForCreate?: number | null;
  preselectedContractIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onNavigateToOpportunities?: (opportunityId?: number) => void;
  onNavigateToClients?: (clientId?: number) => void;
  onActivateServiceFromContract?: (contractId: number) => void;
  onOpenExistingService?: (serviceId: number) => void;
}

function formatDateShortCr(iso: string): string {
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

export const ContractsPage: React.FC<ContractsPageProps> = ({
  preselectedOpportunityIdForCreate,
  preselectedContractIdToOpen,
  onConsumePreselection,
  onNavigateToOpportunities,
  onNavigateToClients,
  onActivateServiceFromContract,
  onOpenExistingService,
}) => {
  const [catalogs, setCatalogs] = useState<ContractFormCatalogs | null>(null);
  const [contracts, setContracts] = useState<ContractListItem[]>([]);

  // KPIs separados estrictamente por moneda
  const [totalCount, setTotalCount] = useState(0);
  const [draftCount, setDraftCount] = useState(0);
  const [pendingAcceptanceCount, setPendingAcceptanceCount] = useState(0);
  const [acceptedCount, setAcceptedCount] = useState(0);
  const [readyForServiceActivationCount, setReadyForServiceActivationCount] = useState(0);
  const [acceptedAmountCrc, setAcceptedAmountCrc] = useState(0);
  const [pendingFormalizationAmountCrc, setPendingFormalizationAmountCrc] = useState(0);
  const [acceptedAmountUsd, setAcceptedAmountUsd] = useState(0);
  const [pendingFormalizationAmountUsd, setPendingFormalizationAmountUsd] = useState(0);

  // Filtros
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [selectedClientId, setSelectedClientId] = useState<string>('');
  const [selectedStatus, setSelectedStatus] = useState<string>('');
  const [selectedCurrency, setSelectedCurrency] = useState<string>('');

  // Estados UI
  const [isLoading, setIsLoading] = useState(true);
  const [openingDetailId, setOpeningDetailId] = useState<number | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  // Sesión compartida de protección de escritura demo
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Commercial.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);

  // Modales y paneles
  const [formModalMode, setFormModalMode] = useState<'create' | 'edit' | null>(null);
  const [createOpportunityId, setCreateOpportunityId] = useState<number | null>(null);
  const [editingContract, setEditingContract] = useState<ContractListItem | null>(null);
  const [selectedDetail, setSelectedDetail] = useState<ContractDetail | null>(null);
  const [acceptingDetail, setAcceptingDetail] = useState<ContractDetail | null>(null);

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
      const data = await fetchContractCatalogs();
      setCatalogs(data);
      return data;
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudieron cargar los catálogos contractuales.',
      });
      return null;
    }
  }, []);

  const loadContracts = useCallback(async () => {
    setIsLoading(true);
    try {
      const res = await fetchContracts({
        search: debouncedSearch,
        clientId: selectedClientId ? Number(selectedClientId) : null,
        status: selectedStatus,
        currency: selectedCurrency,
      });

      setContracts(res.items);
      setTotalCount(res.totalCount);
      setDraftCount(res.draftCount);
      setPendingAcceptanceCount(res.pendingAcceptanceCount);
      setAcceptedCount(res.acceptedCount);
      setReadyForServiceActivationCount(res.readyForServiceActivationCount);
      setAcceptedAmountCrc(res.acceptedAmountCrc);
      setPendingFormalizationAmountCrc(res.pendingFormalizationAmountCrc);
      setAcceptedAmountUsd(res.acceptedAmountUsd);
      setPendingFormalizationAmountUsd(res.pendingFormalizationAmountUsd);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudieron consultar los contratos desde PostgreSQL.',
      });
    } finally {
      setIsLoading(false);
    }
  }, [debouncedSearch, selectedClientId, selectedStatus, selectedCurrency]);

  useEffect(() => {
    loadCatalogs();
  }, [loadCatalogs]);

  useEffect(() => {
    loadContracts();
  }, [loadContracts]);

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

  // Manejar navegación entrante desde Oportunidades (crear contrato preseleccionado o abrir detalle)
  useEffect(() => {
    if (preselectedOpportunityIdForCreate) {
      const oppId = preselectedOpportunityIdForCreate;
      onConsumePreselection?.();
      requireWriteAuthThen(async () => {
        await loadCatalogs();
        setCreateOpportunityId(oppId);
        setEditingContract(null);
        setFormModalMode('create');
      });
    } else if (preselectedContractIdToOpen) {
      const ctrId = preselectedContractIdToOpen;
      onConsumePreselection?.();
      fetchContractDetail(ctrId)
        .then((det) => setSelectedDetail(det))
        .catch(err => setBanner({ type: 'error', message: err?.message || 'No fue posible abrir el contrato.' }));
    }
  }, [
    preselectedOpportunityIdForCreate,
    preselectedContractIdToOpen,
    onConsumePreselection,
    requireWriteAuthThen,
    loadCatalogs,
  ]);

  const handleOpenCreateModal = () => {
    requireWriteAuthThen(async () => {
      await loadCatalogs();
      setCreateOpportunityId(null);
      setEditingContract(null);
      setFormModalMode('create');
    });
  };

  const handleOpenDetail = async (id: number) => {
    setOpeningDetailId(id);
    try {
      const detail = await fetchContractDetail(id);
      setSelectedDetail(detail);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'No se pudo cargar el expediente del contrato.',
      });
    } finally {
      setOpeningDetailId(null);
    }
  };

  const handleOpenAcceptFromRow = (id: number) => {
    requireWriteAuthThen(async () => {
      setOpeningDetailId(id);
      try {
        const detail = await fetchContractDetail(id);
        setAcceptingDetail(detail);
      } catch (err: any) {
        setBanner({
          type: 'error',
          message: err?.message || 'No se pudo preparar la formalización del contrato.',
        });
      } finally {
        setOpeningDetailId(null);
      }
    });
  };

  const handleSaveCreate = async (payload: CreateContractPayload) => {
    try {
      const created = await createContract(payload);
      setFormModalMode(null);
      setCreateOpportunityId(null);
      await Promise.all([loadContracts(), loadCatalogs()]);
      setSelectedDetail(created);
      setBanner({
        type: 'success',
        message: `Contrato ${created.contract.contractNumber} registrado en estado «${created.contract.status}» (pendiente de aceptación del cliente).`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const handleSaveEdit = async (id: number, payload: UpdateContractPayload) => {
    try {
      const updated = await updateContract(id, payload);
      setFormModalMode(null);
      setEditingContract(null);
      if (selectedDetail?.contract.id === id) {
        setSelectedDetail(updated);
      }
      await Promise.all([loadContracts(), loadCatalogs()]);
      setBanner({
        type: 'success',
        message: `Contrato ${updated.contract.contractNumber} actualizado en PostgreSQL.`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSession();
      }
      throw err;
    }
  };

  const handleConfirmAccept = async (id: number, payload: AcceptContractPayload) => {
    try {
      const accepted = await acceptContract(id, payload);
      setAcceptingDetail(null);
      setSelectedDetail(accepted);
      await Promise.all([loadContracts(), loadCatalogs()]);
      setBanner({
        type: 'success',
        message: payload.advanceOpportunityToSigned
          ? `Contrato ${accepted.contract.contractNumber} formalizado y oportunidad ${accepted.contract.opportunityCode} avanzada a «Contrato Firmado (100 % · Ganada)».`
          : `Contrato ${accepted.contract.contractNumber} formalizado como Aceptado.`,
      });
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
  };

  const hasActiveFilters =
    Boolean(searchInput.trim()) ||
    Boolean(selectedClientId) ||
    Boolean(selectedStatus) ||
    Boolean(selectedCurrency);

  return (
    <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
      {/* 1. Fila Superior: 4 Tarjetas KPI (separando estrictamente CRC y USD) */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
        {/* KPI 1: Estado de Contratos */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Contratos registrados</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{totalCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span className="text-emerald-600 font-semibold">{acceptedCount} aceptados</span>
            <span>{draftCount + pendingAcceptanceCount} por formalizar</span>
          </div>
        </div>

        {/* KPI 2: Importes en Colones (CRC) */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold text-xs">
              ₡
            </div>
            <span className="text-xs font-medium text-slate-500">Aceptados (CRC)</span>
          </div>
          <div className="text-xl font-extrabold text-[#0D0E22] tracking-tight truncate">
            {formatMoneyByCurrency(acceptedAmountCrc, 'CRC')}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>En revisión CRC:</span>
            <span className="font-semibold text-slate-700">
              {formatMoneyByCurrency(pendingFormalizationAmountCrc, 'CRC')}
            </span>
          </div>
        </div>

        {/* KPI 3: Importes en Dólares (USD) */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EFF6FF] text-[#2563EB] flex items-center justify-center font-bold text-xs">
              $
            </div>
            <span className="text-xs font-medium text-slate-500">Aceptados (USD)</span>
          </div>
          <div className="text-xl font-extrabold text-[#0D0E22] tracking-tight truncate">
            {formatMoneyByCurrency(acceptedAmountUsd, 'USD')}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-500">
            <span>En revisión USD:</span>
            <span className="font-semibold text-slate-700">
              {formatMoneyByCurrency(pendingFormalizationAmountUsd, 'USD')}
            </span>
          </div>
        </div>

        {/* KPI 4: Preparación Bloque 3B (Servicios Operativos) */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#F5F3FF] text-[#7C3AED] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Listos para Servicio</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">
            {readyForServiceActivationCount}
          </div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-400">
            <span>Aceptados sin orden activa</span>
            <span className="font-semibold text-[#7C3AED]">Bloque 3B</span>
          </div>
        </div>
      </div>

      {/* 2. Contenedor Principal de Contratos y Formalización */}
      <div className="bg-white rounded-2xl p-5 sm:p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 space-y-5">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2.5 flex-wrap">
              <h2 className="text-lg font-bold text-slate-900">
                Gestión de Contratos Comerciales y Formalización
              </h2>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                Bloque 3A Operativo
              </span>
            </div>
            <p className="text-xs text-slate-500 mt-1">
              Formalización contractual vinculada 1:1 con oportunidades y clientes corporativos, habilitando el cierre comercial en «Contrato Firmado (100 %)».
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {isWriteAuthorized ? (
              <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl bg-emerald-50 border border-emerald-200 text-xs text-emerald-800">
                <span className="w-2 h-2 rounded-full bg-emerald-500" />
                <span className="font-semibold">
                  Edición habilitada{operatorRef ? ` (${operatorRef})` : ''}
                </span>
                <button
                  type="button" disabled
                  onClick={() => {
                    clearDemoWriteSession();
                    syncAuthSession();
                    setBanner({
                      type: 'success',
                      message: 'Sesión de escritura bloqueada en esta pestaña (modo solo lectura).',
                    });
                  }}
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
              <span>Nuevo Contrato Comercial</span>
            </button>
          </div>
        </div>

        {/* Flujo comercial guía */}
        <div className="px-3.5 py-2.5 rounded-xl bg-slate-50 border border-slate-200/80 text-[11px] text-slate-600 flex flex-wrap items-center justify-between gap-2">
          <span>
            <strong className="text-slate-800">Flujo verificable:</strong>{' '}
            Cliente → Oportunidad → Negociación → Contrato (Borrador / Pendiente) →{' '}
            <strong className="text-emerald-700">Aceptación Registrada (`IsAccepted = true`)</strong> → Oportunidad Ganada (100 %).
          </span>
          <span className="text-slate-500">
            Catálogo comercial (`service_catalog_items`) separado de la orden operativa (`services`).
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

        {/* Filtros de búsqueda */}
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
              placeholder="Buscar por número, título, cliente u oportunidad..."
              aria-label="Buscar contratos"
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

          <div className="md:col-span-3">
            <select
              value={selectedClientId}
              onChange={(e) => setSelectedClientId(e.target.value)}
              aria-label="Filtrar contratos por cliente"
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los clientes</option>
              {(catalogs?.clients ?? []).map((cl) => (
                <option key={cl.id} value={String(cl.id)}>
                  {cl.name} ({cl.clientCode})
                </option>
              ))}
            </select>
          </div>

          <div className="md:col-span-3">
            <select
              value={selectedStatus}
              onChange={(e) => setSelectedStatus(e.target.value)}
              aria-label="Filtrar contratos por estado"
              className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todos los estados</option>
              <option value="Borrador">Borrador</option>
              <option value="PendienteAceptacion">Pendiente de Aceptación</option>
              <option value="Aceptado">Aceptado (Formalizado)</option>
              <option value="Cancelado">Cancelado</option>
            </select>
          </div>

          <div className="md:col-span-2 flex items-center justify-between md:justify-end gap-2">
            <select
              value={selectedCurrency}
              onChange={(e) => setSelectedCurrency(e.target.value)}
              aria-label="Filtrar contratos por moneda"
              className="px-2.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">CRC + USD</option>
              <option value="CRC">CRC (₡)</option>
              <option value="USD">USD ($)</option>
            </select>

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
              onClick={loadContracts}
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

        {/* Tabla de Contratos */}
        {isLoading ? (
          <div className="py-12 text-center">
            <div className="inline-block w-6 h-6 border-2 border-[#6366F1] border-t-transparent rounded-full animate-spin mb-2" />
            <p className="text-xs text-slate-500 font-medium">
              Consultando contratos comerciales en PostgreSQL...
            </p>
          </div>
        ) : contracts.length === 0 ? (
          <div className="py-12 px-4 text-center rounded-2xl bg-slate-50 border border-dashed border-slate-200">
            <p className="text-sm font-bold text-slate-800">
              No se encontraron contratos con los filtros seleccionados
            </p>
            <p className="text-xs text-slate-500 mt-1">
              Puede registrar un nuevo contrato a partir de cualquier oportunidad comercial abierta.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto -mx-5 sm:-mx-6 px-5 sm:px-6">
            <table className="w-full text-left border-collapse min-w-[920px]">
              <thead>
                <tr className="border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-400">
                  <th className="py-3 pr-4">Contrato y Servicio Acordado</th>
                  <th className="py-3 px-3">Cliente y Oportunidad</th>
                  <th className="py-3 px-3">Importe y Tarifa</th>
                  <th className="py-3 px-3">Vigencia</th>
                  <th className="py-3 px-3">Formalización</th>
                  <th className="py-3 pl-3 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {contracts.map((ctr) => {
                  const canAccept =
                    !ctr.isAccepted &&
                    ctr.status !== 'Aceptado' &&
                    ctr.status !== 'Cancelado';

                  return (
                    <tr key={ctr.id} className="hover:bg-slate-50/80 transition-colors">
                      {/* Col 1: Contrato y servicio catálogo */}
                      <td className="py-3.5 pr-4">
                        <div className="flex items-center gap-2 flex-wrap">
                          <button
                            type="button"
                            onClick={() => handleOpenDetail(ctr.id)}
                            className="font-bold text-slate-900 hover:text-[#6366F1] text-left transition-colors"
                          >
                            {ctr.title}
                          </button>
                          {ctr.isSyntheticData && (
                            <span className="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-amber-50 text-amber-700 border border-amber-200/70">
                              Simulado
                            </span>
                          )}
                        </div>
                        <div className="text-[11px] text-slate-400 font-mono mt-0.5">
                          {ctr.contractNumber} · Catálogo: {ctr.serviceName} ({ctr.serviceCode})
                        </div>
                      </td>

                      {/* Col 2: Cliente y oportunidad */}
                      <td className="py-3.5 px-3">
                        <span className="font-semibold text-slate-800 block">
                          {ctr.clientName}
                        </span>
                        <span className="text-[11px] font-mono text-[#4F46E5] block">
                          {ctr.opportunityCode} · {ctr.opportunityStageDisplayName}
                        </span>
                      </td>

                      {/* Col 3: Importe y modalidad */}
                      <td className="py-3.5 px-3">
                        <span className="font-bold text-slate-900 block whitespace-nowrap">
                          {formatMoneyByCurrency(ctr.agreedAmount, ctr.currency)}
                        </span>
                        <span className="text-[11px] text-slate-400">{ctr.feeType}</span>
                      </td>

                      {/* Col 4: Vigencia */}
                      <td className="py-3.5 px-3 text-[11px] text-slate-600 whitespace-nowrap">
                        <div>Inicio: {formatDateShortCr(ctr.startDateCostaRica)}</div>
                        <div className="text-slate-400">
                          Fin: {ctr.endDateCostaRica ? formatDateShortCr(ctr.endDateCostaRica) : 'Abierta'}
                        </div>
                      </td>

                      {/* Col 5: Estado de formalización */}
                      <td className="py-3.5 px-3">
                        <span
                          className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                            ctr.isAccepted
                              ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                              : ctr.status === 'PendienteAceptacion'
                              ? 'bg-amber-50 text-amber-800 border border-amber-200'
                              : ctr.status === 'Cancelado'
                              ? 'bg-rose-50 text-rose-700 border border-rose-200'
                              : 'bg-slate-100 text-slate-700 border border-slate-200'
                          }`}
                        >
                          <span
                            className={`w-1.5 h-1.5 rounded-full ${
                              ctr.isAccepted
                                ? 'bg-emerald-500'
                                : ctr.status === 'PendienteAceptacion'
                                ? 'bg-amber-500'
                                : ctr.status === 'Cancelado'
                                ? 'bg-rose-500'
                                : 'bg-slate-400'
                            }`}
                          />
                          {ctr.isAccepted
                            ? 'Aceptado'
                            : ctr.status === 'PendienteAceptacion'
                            ? 'Pendiente Aceptación'
                            : ctr.status}
                        </span>
                        {ctr.isAccepted && ctr.acceptedByClientContact && (
                          <span className="block text-[10px] text-slate-400 mt-0.5 truncate max-w-[180px]">
                            Por: {ctr.acceptedByClientContact}
                          </span>
                        )}
                      </td>

                      {/* Col 6: Acciones */}
                      <td className="py-3.5 pl-3 text-right">
                        <div className="inline-flex items-center justify-end gap-1.5">
                          <button
                            type="button"
                            disabled={openingDetailId === ctr.id}
                            onClick={() => handleOpenDetail(ctr.id)}
                            className="px-2.5 py-1.5 rounded-lg bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 font-semibold text-[11px] transition-colors"
                          >
                            {openingDetailId === ctr.id ? '...' : 'Expediente'}
                          </button>

                          {canAccept && (
                            <button
                              type="button"
                              onClick={() => handleOpenAcceptFromRow(ctr.id)}
                              disabled={!isWriteAuthorized}
                              className="px-2.5 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white font-semibold text-[11px] transition-colors"
                            >
                              Aceptar
                            </button>
                          )}

                          {ctr.isAccepted && ctr.operationalServiceId && onOpenExistingService && (
                            <button
                              type="button"
                              onClick={() => onOpenExistingService(ctr.operationalServiceId!)}
                              className="px-2.5 py-1.5 rounded-lg bg-emerald-50 border border-emerald-200 text-emerald-800 hover:bg-emerald-100 font-semibold text-[11px] font-mono transition-colors"
                            >
                              {ctr.operationalServiceCode}
                            </button>
                          )}

                          {ctr.isAccepted && !ctr.operationalServiceId && onActivateServiceFromContract && (
                            <button
                              type="button"
                              onClick={() => onActivateServiceFromContract(ctr.id)}
                              disabled={!isWriteAuthorized}
                              className="px-2.5 py-1.5 rounded-lg bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white font-semibold text-[11px] shadow-xs hover:opacity-95 transition-all"
                            >
                              Activar Servicio
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <div className="text-center py-1">
        <p className="text-[11px] text-slate-400">
          <span className="font-semibold text-slate-500">Formalización Contractual PostgreSQL:</span>{' '}
          Tabla <code className="font-mono">contracts</code> con restricción{' '}
          <code className="font-mono">CK_contracts_acceptance_consistency</code> y bitácora{' '}
          <code className="font-mono">audit_logs</code>.
        </p>
      </div>

      {/* Modal compartido de autorización de escritura */}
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
                message: 'Edición habilitada en la pestaña actual.',
              });
            }
          }}
          onClose={() => {
            setShowAuthModal(false);
            setPendingPostAuthAction(null);
          }}
        />
      )}

      {/* Modal Crear / Editar Contrato */}
      {formModalMode && catalogs && (
        <ContractFormModal
          mode={formModalMode}
          catalogs={catalogs}
          preselectedOpportunityId={createOpportunityId}
          initialContract={formModalMode === 'edit' ? editingContract : null}
          onSaveCreate={handleSaveCreate}
          onSaveEdit={handleSaveEdit}
          onClose={() => {
            setFormModalMode(null);
            setCreateOpportunityId(null);
            setEditingContract(null);
          }}
        />
      )}

      {/* Modal Explícito de Aceptación Contractual */}
      {acceptingDetail && (
        <ContractAcceptanceModal
          contract={acceptingDetail.contract}
          clientContacts={acceptingDetail.clientContacts}
          onConfirmAccept={handleConfirmAccept}
          onClose={() => setAcceptingDetail(null)}
        />
      )}

      {/* Panel Lateral de Expediente del Contrato */}
      {selectedDetail && (
        <ContractDetailDrawer
          detail={selectedDetail}
          isWriteAuthorized={isWriteAuthorized}
          onRequireWriteAuth={() => {
            setPendingPostAuthAction(null);
            setShowAuthModal(true);
          }}
          onEditContract={() => {
            setEditingContract(selectedDetail.contract);
            setFormModalMode('edit');
          }}
          onOpenAcceptModal={() => setAcceptingDetail(selectedDetail)}
          onNavigateToOpportunity={
            onNavigateToOpportunities
              ? (oppId) => {
                  setSelectedDetail(null);
                  onNavigateToOpportunities(oppId);
                }
              : undefined
          }
          onNavigateToClient={
            onNavigateToClients
              ? (cliId) => {
                  setSelectedDetail(null);
                  onNavigateToClients(cliId);
                }
              : undefined
          }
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
