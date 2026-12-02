import React, { useState, useEffect, useCallback } from 'react';
import {
  ClientDetail,
  ClientListItem,
  CreateClientContactPayload,
  CreateClientPayload,
  UpdateClientContactPayload,
  UpdateClientPayload,
} from '../types/crm';
import {
  ApiRequestError,
  clearDemoWriteSession,
  createClient,
  createClientContact,
  fetchClientDetail,
  fetchClients,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
  updateClient,
  updateClientContact,
  updateClientStatus,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import { ClientFormModal } from '../components/crm/ClientFormModal';
import { ClientDetailDrawer } from '../components/crm/ClientDetailDrawer';

type StatusFilter = 'all' | 'active' | 'inactive';

interface CrmPageProps {
  preselectedClientIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onOpenContract?: (contractId: number) => void;
  onOpenService?: (serviceId: number) => void;
}

export const CrmPage: React.FC<CrmPageProps> = ({
  preselectedClientIdToOpen,
  onConsumePreselection,
  onOpenContract,
  onOpenService,
}) => {
  // Datos principales desde PostgreSQL
  const [clients, setClients] = useState<ClientListItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [activeCount, setActiveCount] = useState(0);
  const [inactiveCount, setInactiveCount] = useState(0);
  const [totalContactsCount, setTotalContactsCount] = useState(0);
  const [availableIndustries, setAvailableIndustries] = useState<string[]>([]);

  // Filtros de búsqueda
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [selectedIndustry, setSelectedIndustry] = useState('');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('all');

  // Estados de carga y mensajes
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingDetailId, setIsLoadingDetailId] = useState<number | null>(null);
  const [statusToggleId, setStatusToggleId] = useState<number | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  // Estado de autorización de escritura en modo demo
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(() =>
    hasActiveDemoWriteSession('Commercial.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string>(() => getActiveOperatorReference());
  const [showAuthModal, setShowAuthModal] = useState(false);
  const [pendingPostAuthAction, setPendingPostAuthAction] = useState<(() => void) | null>(null);

  // Modales y paneles laterales
  const [formModalMode, setFormModalMode] = useState<'create' | 'edit' | null>(null);
  const [editingClientDetail, setEditingClientDetail] = useState<ClientDetail | null>(null);
  const [selectedClientDetail, setSelectedClientDetail] = useState<ClientDetail | null>(null);

  // Debounce de búsqueda (250 ms)
  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(searchInput);
    }, 250);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const syncAuthSessionState = useCallback(() => {
    setIsWriteAuthorized(hasActiveDemoWriteSession('Commercial.Write'));
    setOperatorRef(getActiveOperatorReference());
  }, []);

  const loadClients = useCallback(async () => {
    setIsLoading(true);
    try {
      const isActiveParam =
        statusFilter === 'all' ? null : statusFilter === 'active' ? true : false;

      const response = await fetchClients({
        search: debouncedSearch,
        industry: selectedIndustry,
        isActive: isActiveParam,
      });

      setClients(response.items);
      setTotalCount(response.totalCount);
      setActiveCount(response.activeCount);
      setInactiveCount(response.inactiveCount);
      setTotalContactsCount(response.totalContactsCount);
      setAvailableIndustries(response.availableIndustries);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message:
          err?.message ||
          'No se pudo consultar el directorio de clientes desde PostgreSQL.',
      });
    } finally {
      setIsLoading(false);
    }
  }, [debouncedSearch, selectedIndustry, statusFilter]);

  useEffect(() => {
    loadClients();
  }, [loadClients]);

  useEffect(() => {
    if (preselectedClientIdToOpen) {
      const cliId = preselectedClientIdToOpen;
      onConsumePreselection?.();
      fetchClientDetail(cliId)
        .then((det) => setSelectedClientDetail(det))
        .catch(err => setBanner({ type: 'error', message: err?.message || 'No fue posible abrir el cliente.' }));
    }
  }, [preselectedClientIdToOpen, onConsumePreselection]);

  const requireWriteAuthThen = (action: () => void) => {
    if (hasActiveDemoWriteSession('Commercial.Write')) {
      syncAuthSessionState();
      action();
    } else {
      setPendingPostAuthAction(() => action);
      setShowAuthModal(true);
    }
  };

  const handleOpenCreateModal = () => {
    requireWriteAuthThen(() => {
      setEditingClientDetail(null);
      setFormModalMode('create');
    });
  };

  const handleOpenDetail = async (clientId: number) => {
    setIsLoadingDetailId(clientId);
    setBanner(null);
    try {
      const detail = await fetchClientDetail(clientId);
      setSelectedClientDetail(detail);
    } catch (err: any) {
      setBanner({
        type: 'error',
        message: err?.message || 'Error al cargar el expediente detallado del cliente.',
      });
    } finally {
      setIsLoadingDetailId(null);
    }
  };

  const handleOpenEditFromRow = (clientId: number) => {
    requireWriteAuthThen(async () => {
      setIsLoadingDetailId(clientId);
      setBanner(null);
      try {
        const detail = await fetchClientDetail(clientId);
        setEditingClientDetail(detail);
        setFormModalMode('edit');
      } catch (err: any) {
        setBanner({
          type: 'error',
          message: err?.message || 'No se pudo cargar la información del cliente para editar.',
        });
      } finally {
        setIsLoadingDetailId(null);
      }
    });
  };

  const handleToggleStatusFromRow = (client: ClientListItem) => {
    requireWriteAuthThen(async () => {
      setStatusToggleId(client.id);
      setBanner(null);
      try {
        const updated = await updateClientStatus(client.id, !client.isActive);
        if (selectedClientDetail?.id === client.id) {
          setSelectedClientDetail(updated);
        }
        await loadClients();
        setBanner({
          type: 'success',
          message: updated.isActive
            ? `La empresa «${updated.name}» (${updated.clientCode}) fue reactivada correctamente.`
            : `La empresa «${updated.name}» (${updated.clientCode}) fue desactivada correctamente.`,
        });
      } catch (err: any) {
        if (err instanceof ApiRequestError && err.status === 401) {
          syncAuthSessionState();
          setShowAuthModal(true);
        }
        setBanner({
          type: 'error',
          message: err?.message || 'No se pudo cambiar el estado del cliente.',
        });
      } finally {
        setStatusToggleId(null);
      }
    });
  };

  const handleSaveCreateClient = async (payload: CreateClientPayload) => {
    try {
      const created = await createClient(payload);
      setFormModalMode(null);
      await loadClients();
      setSelectedClientDetail(created);
      setBanner({
        type: 'success',
        message: `Empresa «${created.name}» registrada en PostgreSQL con código ${created.clientCode}.`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSessionState();
      }
      throw err;
    }
  };

  const handleSaveEditClient = async (id: number, payload: UpdateClientPayload) => {
    try {
      const updated = await updateClient(id, payload);
      setFormModalMode(null);
      setEditingClientDetail(null);
      if (selectedClientDetail?.id === id) {
        setSelectedClientDetail(updated);
      }
      await loadClients();
      setBanner({
        type: 'success',
        message: `Información corporativa de «${updated.name}» actualizada en PostgreSQL.`,
      });
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSessionState();
      }
      throw err;
    }
  };

  const handleToggleStatusInDrawer = async (nextActive: boolean) => {
    if (!selectedClientDetail) return;
    try {
      const updated = await updateClientStatus(selectedClientDetail.id, nextActive);
      setSelectedClientDetail(updated);
      await loadClients();
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSessionState();
      }
      throw err;
    }
  };

  const handleCreateContactInDrawer = async (payload: CreateClientContactPayload) => {
    if (!selectedClientDetail) return;
    try {
      await createClientContact(selectedClientDetail.id, payload);
      const refreshedDetail = await fetchClientDetail(selectedClientDetail.id);
      setSelectedClientDetail(refreshedDetail);
      await loadClients();
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSessionState();
      }
      throw err;
    }
  };

  const handleUpdateContactInDrawer = async (
    contactId: number,
    payload: UpdateClientContactPayload
  ) => {
    if (!selectedClientDetail) return;
    try {
      await updateClientContact(selectedClientDetail.id, contactId, payload);
      const refreshedDetail = await fetchClientDetail(selectedClientDetail.id);
      setSelectedClientDetail(refreshedDetail);
      await loadClients();
    } catch (err: any) {
      if (err instanceof ApiRequestError && err.status === 401) {
        syncAuthSessionState();
      }
      throw err;
    }
  };

  const clearAllFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setSelectedIndustry('');
    setStatusFilter('all');
  };

  const hasActiveFilters =
    Boolean(searchInput.trim()) || Boolean(selectedIndustry) || statusFilter !== 'all';

  return (
    <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
      {/* 1. Fila Superior: 4 Tarjetas KPI de Clientes y Contactos desde PostgreSQL */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
        {/* KPI 1: Total Empresas */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Clientes registrados</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{totalCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-400">
            <span>Tabla <code className="font-mono text-slate-500">clients</code></span>
            <span className="font-semibold text-[#6366F1]">PostgreSQL 16</span>
          </div>
        </div>

        {/* KPI 2: Clientes Activos */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-emerald-50 text-emerald-600 flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Cuentas activas</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{activeCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px]">
            <span className="text-emerald-600 font-semibold">Habilitadas para operación</span>
            <span className="text-slate-400">
              {totalCount > 0 ? `${Math.round((activeCount / totalCount) * 100)}%` : '0%'}
            </span>
          </div>
        </div>

        {/* KPI 3: Contactos Asociados */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#F5F3FF] text-[#8B5CF6] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Contactos activos</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{totalContactsCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-400">
            <span>Tabla <code className="font-mono text-slate-500">client_contacts</code></span>
            <span className="text-[#8B5CF6] font-semibold">Enlaces RR. HH.</span>
          </div>
        </div>

        {/* KPI 4: Cuentas Inactivas */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EFF6FF] text-[#3B82F6] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Clientes inactivos</span>
          </div>
          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">{inactiveCount}</div>
          <div className="mt-2.5 flex items-center justify-between text-[11px] text-slate-400">
            <span>Historial preservado</span>
            <span className="font-semibold text-slate-500">FK RESTRICT</span>
          </div>
        </div>
      </div>

      {/* 2. Barra de Control CRM + Estado de Seguridad de Escritura */}
      <div className="bg-white rounded-2xl p-5 sm:p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 space-y-5">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2.5 flex-wrap">
              <h2 className="text-lg font-bold text-slate-900">
                Directorio Corporativo de Clientes (CRM)
              </h2>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                Bloque 2A Operativo
              </span>
            </div>
            <p className="text-xs text-slate-500 mt-1">
              Gestión comercial de empresas contratantes, contactos asociados e historial vinculado a vacantes y contratos.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {/* Indicador y control de Protección de Escritura Demo */}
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
                    syncAuthSessionState();
                    setBanner({
                      type: 'success',
                      message: 'Sesión de escritura bloqueada en esta pestaña (modo solo lectura activo).',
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
              <span>Nueva Empresa Cliente</span>
            </button>
          </div>
        </div>

        {/* Mensajes de confirmación o error */}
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

        {/* Controles de Búsqueda y Filtros */}
        <div className="grid grid-cols-1 md:grid-cols-12 gap-3 pt-1">
          {/* Búsqueda libre */}
          <div className="md:col-span-5 relative">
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
              placeholder="Buscar por nombre, código, cédula jurídica, ciudad o correo..."
              aria-label="Buscar clientes"
              className="w-full pl-9 pr-8 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 placeholder:text-slate-400 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
            {searchInput && (
              <button
                type="button"
                onClick={() => setSearchInput('')}
                className="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 text-xs font-bold"
                aria-label="Limpiar texto de búsqueda"
              >
                ×
              </button>
            )}
          </div>

          {/* Filtro por industria */}
          <div className="md:col-span-3">
            <select
              value={selectedIndustry}
              onChange={(e) => setSelectedIndustry(e.target.value)}
              aria-label="Filtrar por industria"
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            >
              <option value="">Todas las industrias</option>
              {availableIndustries.map((industry) => (
                <option key={industry} value={industry}>
                  {industry}
                </option>
              ))}
            </select>
          </div>

          {/* Filtro por estado + Actualizar */}
          <div className="md:col-span-4 flex items-center justify-between md:justify-end gap-2">
            <div className="inline-flex rounded-xl bg-slate-100 p-1">
              <button
                type="button"
                onClick={() => setStatusFilter('all')}
                className={`px-2.5 py-1 rounded-lg text-xs font-semibold transition-all ${
                  statusFilter === 'all'
                    ? 'bg-white text-slate-900 shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Todos
              </button>
              <button
                type="button"
                onClick={() => setStatusFilter('active')}
                className={`px-2.5 py-1 rounded-lg text-xs font-semibold transition-all ${
                  statusFilter === 'active'
                    ? 'bg-white text-emerald-700 shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Activos
              </button>
              <button
                type="button"
                onClick={() => setStatusFilter('inactive')}
                className={`px-2.5 py-1 rounded-lg text-xs font-semibold transition-all ${
                  statusFilter === 'inactive'
                    ? 'bg-white text-slate-700 shadow-xs'
                    : 'text-slate-500 hover:text-slate-800'
                }`}
              >
                Inactivos
              </button>
            </div>

            {hasActiveFilters && (
              <button
                type="button"
                onClick={clearAllFilters}
                className="px-2.5 py-1.5 rounded-xl text-xs font-semibold text-[#6366F1] hover:bg-[#EEF2FF] transition-colors"
              >
                Limpiar
              </button>
            )}

            <button
              type="button"
              onClick={loadClients}
              disabled={isLoading}
              title="Recargar desde PostgreSQL"
              className="p-2 rounded-xl border border-slate-200 text-slate-500 hover:text-slate-800 hover:bg-slate-50 transition-colors"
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

        {/* Tabla Principal de Clientes */}
        {isLoading ? (
          <div className="py-12 text-center">
            <div className="inline-block w-6 h-6 border-2 border-[#6366F1] border-t-transparent rounded-full animate-spin mb-2" />
            <p className="text-xs text-slate-500 font-medium">
              Consultando registros reales en PostgreSQL...
            </p>
          </div>
        ) : clients.length === 0 ? (
          <div className="py-12 px-4 text-center rounded-2xl bg-slate-50 border border-dashed border-slate-200">
            <p className="text-sm font-bold text-slate-800">
              No se encontraron empresas clientes con los criterios seleccionados
            </p>
            <p className="text-xs text-slate-500 mt-1">
              Pruebe ajustando los filtros de búsqueda o registre una nueva empresa cliente.
            </p>
            {hasActiveFilters && (
              <button
                type="button"
                onClick={clearAllFilters}
                className="mt-3 px-4 py-1.5 rounded-xl bg-white border border-slate-200 text-xs font-semibold text-[#6366F1] hover:bg-slate-50"
              >
                Mostrar todos los clientes
              </button>
            )}
          </div>
        ) : (
          <div className="overflow-x-auto -mx-5 sm:-mx-6 px-5 sm:px-6">
            <table className="w-full text-left border-collapse min-w-[820px]">
              <thead>
                <tr className="border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-400">
                  <th className="py-3 pr-4">Empresa Cliente</th>
                  <th className="py-3 px-3">Industria y Ubicación</th>
                  <th className="py-3 px-3">Contacto Principal</th>
                  <th className="py-3 px-3 text-center">Actividad</th>
                  <th className="py-3 px-3">Estado</th>
                  <th className="py-3 pl-3 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {clients.map((client) => (
                  <tr
                    key={client.id}
                    className={`group transition-colors hover:bg-slate-50/80 ${
                      !client.isActive ? 'opacity-75' : ''
                    }`}
                  >
                    {/* Columna 1: Empresa + Código + Cédula */}
                    <td className="py-3.5 pr-4">
                      <div className="flex items-start gap-3">
                        <div className="w-9 h-9 rounded-xl bg-[#EEF2FF] text-[#6366F1] font-bold text-xs flex items-center justify-center shrink-0 mt-0.5">
                          {client.name.slice(0, 2).toUpperCase()}
                        </div>
                        <div>
                          <div className="flex items-center gap-2 flex-wrap">
                            <button
                              type="button"
                              onClick={() => handleOpenDetail(client.id)}
                              className="font-bold text-slate-900 hover:text-[#6366F1] text-left transition-colors"
                            >
                              {client.name}
                            </button>
                            {client.isSyntheticData && (
                              <span className="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-amber-50 text-amber-700 border border-amber-200/70">
                                Simulado
                              </span>
                            )}
                          </div>
                          <div className="flex items-center gap-2 text-[11px] text-slate-400 mt-0.5 font-mono">
                            <span>{client.clientCode}</span>
                            <span>·</span>
                            <span>ID: {client.taxId}</span>
                          </div>
                        </div>
                      </div>
                    </td>

                    {/* Columna 2: Industria + Ciudad */}
                    <td className="py-3.5 px-3">
                      <span className="font-semibold text-slate-800 block">{client.industry}</span>
                      <span className="text-[11px] text-slate-400">
                        {client.city}, {client.country}
                      </span>
                    </td>

                    {/* Columna 3: Contacto Principal */}
                    <td className="py-3.5 px-3">
                      {client.primaryContactName ? (
                        <div>
                          <div className="flex items-center gap-1.5">
                            <span className="font-semibold text-slate-800">
                              {client.primaryContactName}
                            </span>
                            {client.contactsCount > 1 && (
                              <span className="px-1.5 py-0.2 rounded-full bg-slate-100 text-slate-600 text-[10px] font-semibold">
                                +{client.contactsCount - 1}
                              </span>
                            )}
                          </div>
                          <span className="text-[11px] font-mono text-slate-400 block">
                            {client.primaryContactEmail}
                          </span>
                        </div>
                      ) : (
                        <span className="text-[11px] text-slate-400 italic">
                          Sin contacto activo ({client.contactsCount})
                        </span>
                      )}
                    </td>

                    {/* Columna 4: Resumen comercial / vacantes */}
                    <td className="py-3.5 px-3 text-center">
                      <div className="inline-flex items-center gap-2">
                        <span
                          title="Vacantes asociadas en job_positions"
                          className="px-2 py-0.5 rounded-lg bg-[#EFF6FF] text-[#2563EB] font-semibold text-[11px]"
                        >
                          {client.vacanciesCount} vac.
                        </span>
                        <span
                          title="Oportunidades comerciales registradas"
                          className="px-2 py-0.5 rounded-lg bg-[#F5F3FF] text-[#7C3AED] font-semibold text-[11px]"
                        >
                          {client.opportunitiesCount} op.
                        </span>
                      </div>
                    </td>

                    {/* Columna 5: Estado */}
                    <td className="py-3.5 px-3">
                      <span
                        className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                          client.isActive
                            ? 'bg-emerald-50 text-emerald-700 border border-emerald-200/70'
                            : 'bg-slate-100 text-slate-600 border border-slate-200'
                        }`}
                      >
                        <span
                          className={`w-1.5 h-1.5 rounded-full ${
                            client.isActive ? 'bg-emerald-500' : 'bg-slate-400'
                          }`}
                        />
                        {client.isActive ? 'Activo' : 'Inactivo'}
                      </span>
                    </td>

                    {/* Columna 6: Acciones */}
                    <td className="py-3.5 pl-3 text-right">
                      <div className="inline-flex items-center justify-end gap-1.5">
                        <button
                          type="button"
                          disabled={isLoadingDetailId === client.id}
                          onClick={() => handleOpenDetail(client.id)}
                          className="px-2.5 py-1.5 rounded-lg bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 font-semibold text-[11px] transition-colors"
                        >
                          {isLoadingDetailId === client.id ? 'Abriendo...' : 'Detalle / Contactos'}
                        </button>

                        <button
                          type="button"
                          onClick={() => handleOpenEditFromRow(client.id)}
                          disabled={!isWriteAuthorized}
                          className="px-2.5 py-1.5 rounded-lg border border-slate-200 text-slate-600 hover:bg-slate-100 font-semibold text-[11px] transition-colors"
                        >
                          Editar
                        </button>

                        <button
                          type="button"
                          disabled={!isWriteAuthorized || statusToggleId === client.id}
                          onClick={() => handleToggleStatusFromRow(client)}
                          className={`px-2.5 py-1.5 rounded-lg border font-semibold text-[11px] transition-colors ${
                            client.isActive
                              ? 'border-rose-200 text-rose-600 hover:bg-rose-50'
                              : 'border-emerald-200 text-emerald-700 hover:bg-emerald-50'
                          }`}
                        >
                          {statusToggleId === client.id
                            ? '...'
                            : client.isActive
                            ? 'Desactivar'
                            : 'Activar'}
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

      {/* Nota de Arquitectura y Coexistencia BTI33 / BTI29 */}
      <div className="text-center py-1">
        <p className="text-[11px] text-slate-400">
          <span className="font-semibold text-slate-500">Persistencia Oficial PostgreSQL:</span>{' '}
          Operaciones conectadas a <code className="font-mono">agile_talent_360_db</code> con auditoría transaccional y protección de escritura local.
        </p>
      </div>

      {/* Modal de Autorización de Escritura Demo */}
      {showAuthModal && (
        <DemoWriteAuthModal
          onAuthorized={() => {
            setShowAuthModal(false);
            syncAuthSessionState();
            const nextAction = pendingPostAuthAction;
            setPendingPostAuthAction(null);
            if (nextAction) {
              nextAction();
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

      {/* Modal Crear / Editar Cliente */}
      {formModalMode && (
        <ClientFormModal
          mode={formModalMode}
          initialClient={formModalMode === 'edit' ? editingClientDetail : null}
          suggestedIndustries={availableIndustries}
          onSaveCreate={handleSaveCreateClient}
          onSaveEdit={handleSaveEditClient}
          onClose={() => {
            setFormModalMode(null);
            setEditingClientDetail(null);
          }}
        />
      )}

      {/* Drawer Lateral de Detalle, Contactos e Historial Comercial */}
      {selectedClientDetail && (
        <ClientDetailDrawer
          client={selectedClientDetail}
          isWriteAuthorized={isWriteAuthorized}
          onRequireWriteAuth={() => {
            setPendingPostAuthAction(null);
            setShowAuthModal(true);
          }}
          onEditClient={() => {
            setEditingClientDetail(selectedClientDetail);
            setFormModalMode('edit');
          }}
          onToggleClientStatus={handleToggleStatusInDrawer}
          onCreateContact={handleCreateContactInDrawer}
          onUpdateContact={handleUpdateContactInDrawer}
          onOpenContract={
            onOpenContract
              ? (ctrId) => {
                  setSelectedClientDetail(null);
                  onOpenContract(ctrId);
                }
              : undefined
          }
          onOpenService={
            onOpenService
              ? (svcId) => {
                  setSelectedClientDetail(null);
                  onOpenService(svcId);
                }
              : undefined
          }
          onClose={() => setSelectedClientDetail(null)}
        />
      )}
    </div>
  );
};
