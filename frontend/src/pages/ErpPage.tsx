import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  CreateServiceCostPayload,
  CreateServiceRevenuePayload,
  ErpCatalogsResponse,
  ErpCostEntry,
  ErpCostsListResponse,
  ErpCurrencyFinancialSummary,
  ErpOverviewResponse,
  ErpRevenueEntry,
  ErpRevenuesListResponse,
  ErpServiceEconomicDetail,
  RectifyServiceCostPayload,
  RectifyServiceRevenuePayload,
  UpdateRevenueCollectionStatusPayload,
} from '../types/erp';
import { ModuleId } from '../types/navigation';
import {
  fetchErpCatalogs,
  fetchErpCosts,
  fetchErpOverview,
  fetchErpRevenues,
  fetchErpServiceEconomicDetail,
  rectifyErpCost,
  rectifyErpRevenue,
  registerErpCost,
  registerErpRevenue,
  updateErpRevenueStatus,
} from '../services/erpApi';
import {
  clearDemoWriteSession,
  getActiveOperatorReference,
  hasActiveDemoWriteSession,
} from '../services/clientsApi';
import { DemoWriteAuthModal } from '../components/crm/DemoWriteAuthModal';
import {
  formatErpMargin,
  formatErpMoney,
  getCostNatureBadgeClass,
  getProfitabilityBadgeClass,
  getRevenueStatusBadgeClass,
} from '../components/erp/erpUiHelpers';
import { ErpRevenueModal, ErpRevenueModalMode } from '../components/erp/ErpRevenueModal';
import { ErpCostModal, ErpCostModalMode } from '../components/erp/ErpCostModal';
import { ErpServiceDetailDrawer } from '../components/erp/ErpServiceDetailDrawer';
import { getServiceStatusBadgeStyle } from '../components/services/ServiceDetailDrawer';

export type ErpSubView = 'resumen' | 'ingresos' | 'costos' | 'rentabilidad';

interface ErpPageProps {
  activeSubView?: ErpSubView;
  onSelectModule?: (module: ModuleId) => void;
  preselectedServiceIdToOpen?: number | null;
  onConsumePreselection?: () => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToOpportunity?: (opportunityId: number) => void;
  onNavigateToContract?: (contractId: number) => void;
  onNavigateToServiceOperational?: (serviceId: number) => void;
  onNavigateToVacancy?: (vacancyId: number) => void;
}

const CurrencySummaryBlock: React.FC<{
  title: string;
  accentClass: string;
  summary: ErpCurrencyFinancialSummary;
}> = ({ title, accentClass, summary }) => {
  const cur = summary.currency;
  return (
    <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-xs space-y-4">
      <div className="flex items-center justify-between border-b border-slate-100 pb-3">
        <div className="flex items-center gap-2.5">
          <span className={`px-2.5 py-1 rounded-lg text-xs font-bold ${accentClass}`}>
            {cur === 'CRC' ? '₡ CRC' : 'US$ USD'}
          </span>
          <div>
            <h3 className="text-sm font-bold text-slate-900">{title}</h3>
            <p className="text-[11px] text-slate-500">
              {summary.acceptedContractsCount} contrato(s) aceptado(s) · Sin mezclar con otra moneda
            </p>
          </div>
        </div>
        <span className="text-[11px] font-semibold text-slate-500">
          {summary.revenueEntriesCount} ing. ·{' '}
          {summary.estimatedCostEntriesCount + summary.realCostEntriesCount} cost.
        </span>
      </div>

      <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-xs">
        <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/80">
          <span className="text-[10px] uppercase tracking-wider text-slate-500 block">
            1. Valor contratado
          </span>
          <span className="text-sm font-bold text-slate-900 block mt-0.5">
            {formatErpMoney(summary.contractedValue, cur)}
          </span>
          <span className="text-[10px] text-slate-500">Acuerdo comercial aceptado</span>
        </div>

        <div className="p-3 rounded-xl bg-indigo-50/55 border border-indigo-100">
          <span className="text-[10px] uppercase tracking-wider text-indigo-700 block">
            2. Ingresos registrados
          </span>
          <span className="text-sm font-bold text-indigo-950 block mt-0.5">
            {formatErpMoney(summary.recognizedRevenue, cur)}
          </span>
          <span className="text-[10px] text-indigo-700/80">
            Cobrado: {formatErpMoney(summary.collectedRevenue, cur)}
          </span>
        </div>

        <div className="p-3 rounded-xl bg-cyan-50/60 border border-cyan-100">
          <span className="text-[10px] uppercase tracking-wider text-cyan-800 block">
            3. Costos reales
          </span>
          <span className="text-sm font-bold text-cyan-950 block mt-0.5">
            {formatErpMoney(summary.realCosts, cur)}
          </span>
          <span className="text-[10px] text-slate-500">
            Estimado: {formatErpMoney(summary.estimatedCosts, cur)}
          </span>
        </div>

        <div className="p-3 rounded-xl bg-emerald-50/60 border border-emerald-100">
          <span className="text-[10px] uppercase tracking-wider text-emerald-800 block">
            4. Resultado realizado
          </span>
          <span
            className={`text-sm font-bold block mt-0.5 ${
              summary.realizedResult < 0 ? 'text-rose-700' : 'text-emerald-900'
            }`}
          >
            {summary.hasSufficientDataForRealizedMargin || summary.realCosts > 0
              ? formatErpMoney(summary.realizedResult, cur)
              : 'Sin datos suficientes'}
          </span>
          <span className="text-[10px] text-emerald-800/80">
            Ingresos reconocidos − Costos reales
          </span>
        </div>

        <div className="p-3 rounded-xl bg-violet-50/60 border border-violet-100">
          <span className="text-[10px] uppercase tracking-wider text-violet-800 block">
            5. Margen realizado
          </span>
          <span className="text-sm font-bold text-violet-950 block mt-0.5">
            {formatErpMargin(
              summary.realizedMarginPercent,
              summary.hasSufficientDataForRealizedMargin
            )}
          </span>
          <span className="text-[10px] text-slate-500">
            Est.:{' '}
            {formatErpMargin(
              summary.estimatedMarginPercent,
              summary.hasSufficientDataForEstimatedMargin
            )}
          </span>
        </div>

        <div className="p-3 rounded-xl bg-amber-50/60 border border-amber-100">
          <span className="text-[10px] uppercase tracking-wider text-amber-800 block">
            6. Facturado por cobrar
          </span>
          <span className="text-sm font-bold text-amber-950 block mt-0.5">
            {formatErpMoney(summary.billedPendingCollectionRevenue, cur)}
          </span>
          <span className="text-[10px] text-slate-500">
            Facturado: {formatErpMoney(summary.billedRevenue, cur)}
          </span>
        </div>
      </div>
    </div>
  );
};

export const ErpPage: React.FC<ErpPageProps> = ({
  activeSubView = 'resumen',
  onSelectModule,
  preselectedServiceIdToOpen,
  onConsumePreselection,
  onNavigateToClient,
  onNavigateToOpportunity,
  onNavigateToContract,
  onNavigateToServiceOperational,
  onNavigateToVacancy,
}) => {
  const [currentTab, setCurrentTab] = useState<ErpSubView>(activeSubView);

  useEffect(() => {
    setCurrentTab(activeSubView);
  }, [activeSubView]);

  const handleSelectTab = (tab: ErpSubView) => {
    setCurrentTab(tab);
    if (onSelectModule) {
      const moduleMap: Record<ErpSubView, ModuleId> = {
        resumen: 'erp',
        ingresos: 'erp-ingresos',
        costos: 'erp-gastos',
        rentabilidad: 'erp-rentabilidad',
      };
      onSelectModule(moduleMap[tab]);
    }
  };

  // Protección de escritura existente
  const [isWriteAuthorized, setIsWriteAuthorized] = useState<boolean>(
    hasActiveDemoWriteSession('Finance.Write')
  );
  const [operatorRef, setOperatorRef] = useState<string | null>(getActiveOperatorReference());
  const [showWriteAuthModal, setShowWriteAuthModal] = useState(false);
  const [pendingWriteCallback, setPendingWriteCallback] = useState<(() => void) | null>(null);

  const ensureWriteAccess = (action: () => void) => {
    if (hasActiveDemoWriteSession('Finance.Write')) {
      setIsWriteAuthorized(true);
      setOperatorRef(getActiveOperatorReference());
      action();
    } else {
      setPendingWriteCallback(() => action);
      setShowWriteAuthModal(true);
    }
  };

  // Filtros compartidos
  const [search, setSearch] = useState('');
  const [clientId, setClientId] = useState<number | null>(null);
  const [contractId, setContractId] = useState<number | null>(null);
  const [serviceId, setServiceId] = useState<number | null>(null);
  const [responsible, setResponsible] = useState('');
  const [currency, setCurrency] = useState('');
  const [serviceStatus, setServiceStatus] = useState('');
  const [economicStatus, setEconomicStatus] = useState('');
  const [costNature, setCostNature] = useState('');
  const [costCategory, setCostCategory] = useState('');
  const [dateFrom, setDateFrom] = useState('');
  const [dateTo, setDateTo] = useState('');

  // Datos cargados desde PostgreSQL
  const [catalogs, setCatalogs] = useState<ErpCatalogsResponse | null>(null);
  const [overview, setOverview] = useState<ErpOverviewResponse | null>(null);
  const [revenuesList, setRevenuesList] = useState<ErpRevenuesListResponse | null>(null);
  const [costsList, setCostsList] = useState<ErpCostsListResponse | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [errorBanner, setErrorBanner] = useState<string | null>(null);
  const [feedbackBanner, setFeedbackBanner] = useState<string | null>(null);

  // Expediente económico (Drawer) y Modales
  const [selectedServiceDetail, setSelectedServiceDetail] =
    useState<ErpServiceEconomicDetail | null>(null);
  const [isLoadingDetail, setIsLoadingDetail] = useState(false);

  const [revenueModalState, setRevenueModalState] = useState<{
    isOpen: boolean;
    mode: ErpRevenueModalMode;
    preselectedServiceId?: number | null;
    targetRevenue?: ErpRevenueEntry | null;
  }>({ isOpen: false, mode: 'create' });

  const [costModalState, setCostModalState] = useState<{
    isOpen: boolean;
    mode: ErpCostModalMode;
    preselectedServiceId?: number | null;
    targetCost?: ErpCostEntry | null;
  }>({ isOpen: false, mode: 'create' });

  const loadAllErpData = useCallback(async () => {
    setIsLoading(true);
    setErrorBanner(null);
    try {
      const commonFilters = {
        search,
        clientId,
        contractId,
        serviceId,
        responsible,
        currency,
        serviceStatus,
        economicStatus,
        costNature,
        costCategory,
        dateFrom: dateFrom ? `${dateFrom}T00:00:00-06:00` : undefined,
        dateTo: dateTo ? `${dateTo}T23:59:59-06:00` : undefined,
      };

      const [cats, ov, revs, csts] = await Promise.all([
        fetchErpCatalogs(),
        fetchErpOverview(commonFilters),
        fetchErpRevenues(commonFilters),
        fetchErpCosts(commonFilters),
      ]);

      setCatalogs(cats);
      setOverview(ov);
      setRevenuesList(revs);
      setCostsList(csts);
    } catch (err) {
      setErrorBanner(
        err instanceof Error
          ? err.message
          : 'Error al consultar la información económica de Operación ERP.'
      );
    } finally {
      setIsLoading(false);
    }
  }, [
    search,
    clientId,
    contractId,
    serviceId,
    responsible,
    currency,
    serviceStatus,
    economicStatus,
    costNature,
    costCategory,
    dateFrom,
    dateTo,
  ]);

  useEffect(() => {
    loadAllErpData();
  }, [loadAllErpData]);

  const openServiceEconomicDrawer = useCallback(async (targetSvcId: number) => {
    setIsLoadingDetail(true);
    setErrorBanner(null);
    try {
      const detail = await fetchErpServiceEconomicDetail(targetSvcId);
      setSelectedServiceDetail(detail);
    } catch (err) {
      setErrorBanner(
        err instanceof Error
          ? err.message
          : 'No fue posible abrir el expediente económico del servicio.'
      );
    } finally {
      setIsLoadingDetail(false);
    }
  }, []);

  useEffect(() => {
    if (preselectedServiceIdToOpen && preselectedServiceIdToOpen > 0) {
      openServiceEconomicDrawer(preselectedServiceIdToOpen);
      onConsumePreselection?.();
    }
  }, [preselectedServiceIdToOpen, openServiceEconomicDrawer, onConsumePreselection]);

  const refreshAfterMutation = async (message: string, affectedServiceId?: number) => {
    setFeedbackBanner(message);
    await loadAllErpData();
    const drawerSvcId = affectedServiceId ?? selectedServiceDetail?.summary.serviceId;
    if (selectedServiceDetail && drawerSvcId) {
      const refreshedDetail = await fetchErpServiceEconomicDetail(drawerSvcId);
      setSelectedServiceDetail(refreshedDetail);
    }
  };

  const filteredContractsForSelect = useMemo(() => {
    if (!catalogs) return [];
    return clientId
      ? catalogs.contracts.filter((c) => c.clientId === clientId)
      : catalogs.contracts;
  }, [catalogs, clientId]);

  const filteredServicesForSelect = useMemo(() => {
    if (!catalogs) return [];
    return catalogs.eligibleServices.filter(
      (s) => (!clientId || s.clientId === clientId) && (!contractId || s.contractId === contractId)
    );
  }, [catalogs, clientId, contractId]);

  const clearFilters = () => {
    setSearch('');
    setClientId(null);
    setContractId(null);
    setServiceId(null);
    setResponsible('');
    setCurrency('');
    setServiceStatus('');
    setEconomicStatus('');
    setCostNature('');
    setCostCategory('');
    setDateFrom('');
    setDateTo('');
  };

  return (
    <div className="space-y-6">
      {/* Encabezado ejecutivo del módulo ERP */}
      <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-xs">
        <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
          <div className="space-y-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-bold bg-indigo-50 text-indigo-700 border border-indigo-200">
                Bloque 5 · Operación ERP
              </span>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-cyan-50 text-cyan-800 border border-cyan-200">
                Multimoneda estricta (CRC ₡ / USD US$)
              </span>
              {overview && (
                <span className="text-[11px] text-slate-500">
                  PostgreSQL en vivo · Zona horaria Costa Rica (UTC−6)
                </span>
              )}
            </div>
            <h1 className="text-xl sm:text-2xl font-bold text-slate-900">
              Operación ERP: Ingresos, Costos, Rentabilidad e Indicadores Gerenciales
            </h1>
            <p className="text-xs sm:text-sm text-slate-600 max-w-4xl">
              Control económico trazable desde el cliente y el contrato aceptado hasta cada
              servicio activo, diferenciando valor contratado, ingresos reconocidos, facturación,
              cobros reales y costos estimados frente a costos reales incurridos.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5 shrink-0">
            {isWriteAuthorized ? (
              <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl bg-emerald-50 border border-emerald-200 text-xs text-emerald-800">
                <span className="w-2 h-2 rounded-full bg-emerald-500" />
                <span className="font-semibold">Escritura activa ({operatorRef ?? 'Demo'})</span>
                <button
                  type="button" disabled
                  onClick={() => {
                    clearDemoWriteSession();
                    setIsWriteAuthorized(false);
                    setOperatorRef(null);
                  }}
                  className="text-[11px] underline text-emerald-900 hover:text-emerald-700 ml-1"
                >
                  Sesión individual
                </button>
              </div>
            ) : (
              <button
                type="button" disabled
                onClick={() => setShowWriteAuthModal(true)}
                className="px-3 py-2 rounded-xl border border-slate-300 bg-slate-50 text-xs font-semibold text-slate-700 hover:bg-slate-100"
              >
                Solo lectura · Sin permiso de escritura
              </button>
            )}

            <button
              type="button"
              disabled={!isWriteAuthorized}
              onClick={() =>
                ensureWriteAccess(() =>
                  setRevenueModalState({
                    isOpen: true,
                    mode: 'create',
                    preselectedServiceId: serviceId,
                  })
                )
              }
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95"
            >
              + Registrar ingreso
            </button>

            <button
              type="button"
              disabled={!isWriteAuthorized}
              onClick={() =>
                ensureWriteAccess(() =>
                  setCostModalState({
                    isOpen: true,
                    mode: 'create',
                    preselectedServiceId: serviceId,
                  })
                )
              }
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#0284C7] to-[#4F46E5] text-white text-xs font-semibold shadow-sm hover:opacity-95"
            >
              + Registrar costo
            </button>
          </div>
        </div>

        {/* Navegación interna sincronizada con Sidebar */}
        <div className="mt-5 pt-4 border-t border-slate-100 flex flex-wrap items-center gap-2">
          {(
            [
              { id: 'resumen', label: 'Panel general y servicios' },
              {
                id: 'ingresos',
                label: `Registro de ingresos (${revenuesList?.totalCount ?? 0})`,
              },
              {
                id: 'costos',
                label: `Costos operativos (${costsList?.totalCount ?? 0})`,
              },
              {
                id: 'rentabilidad',
                label: 'Rentabilidad por cliente e indicadores gerenciales',
              },
            ] as const
          ).map((tab) => (
            <button
              key={tab.id}
              type="button"
              onClick={() => handleSelectTab(tab.id)}
              className={`px-4 py-2 rounded-xl text-xs font-semibold transition-all ${
                currentTab === tab.id
                  ? 'bg-[#090A1A] text-white shadow-xs'
                  : 'bg-slate-100 text-slate-700 hover:bg-slate-200/80'
              }`}
            >
              {tab.label}
            </button>
          ))}
        </div>
      </div>

      {feedbackBanner && (
        <div className="p-3.5 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-900 text-xs font-medium flex items-center justify-between">
          <span>{feedbackBanner}</span>
          <button
            type="button"
            onClick={() => setFeedbackBanner(null)}
            className="text-emerald-700 font-bold px-2"
          >
            ✕
          </button>
        </div>
      )}

      {errorBanner && (
        <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-medium flex items-center justify-between">
          <span>{errorBanner}</span>
          <button
            type="button"
            onClick={() => setErrorBanner(null)}
            className="text-rose-700 font-bold px-2"
          >
            ✕
          </button>
        </div>
      )}

      {/* Barra de filtros integrados */}
      <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-3 text-xs">
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Búsqueda rápida
            </label>
            <input
              type="text"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Código, concepto, cliente, contrato..."
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Cliente</label>
            <select
              value={clientId ?? ''}
              onChange={(e) => {
                setClientId(e.target.value ? Number(e.target.value) : null);
                setContractId(null);
                setServiceId(null);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
            >
              <option value="">Todos los clientes</option>
              {(catalogs?.clients ?? []).map((cl) => (
                <option key={cl.id} value={cl.id}>
                  {cl.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Contrato</label>
            <select
              value={contractId ?? ''}
              onChange={(e) => {
                setContractId(e.target.value ? Number(e.target.value) : null);
                setServiceId(null);
              }}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
            >
              <option value="">Todos los contratos</option>
              {filteredContractsForSelect.map((ct) => (
                <option key={ct.id} value={ct.id}>
                  {ct.contractNumber} · {ct.currency}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Servicio</label>
            <select
              value={serviceId ?? ''}
              onChange={(e) => setServiceId(e.target.value ? Number(e.target.value) : null)}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
            >
              <option value="">Todos los servicios</option>
              {filteredServicesForSelect.map((sv) => (
                <option key={sv.serviceId} value={sv.serviceId}>
                  {sv.serviceCode} · {sv.catalogName}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Moneda</label>
            <select
              value={currency}
              onChange={(e) => setCurrency(e.target.value)}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
            >
              <option value="">CRC y USD (separados)</option>
              <option value="CRC">Solo CRC (₡)</option>
              <option value="USD">Solo USD (US$)</option>
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Responsable
            </label>
            <select
              value={responsible}
              onChange={(e) => setResponsible(e.target.value)}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
            >
              <option value="">Cualquier responsable</option>
              {(catalogs?.teamMembers ?? []).map((tm) => (
                <option key={tm.id} value={tm.fullName}>
                  {tm.fullName}
                </option>
              ))}
            </select>
          </div>

          {currentTab === 'ingresos' ? (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Estado económico
              </label>
              <select
                value={economicStatus}
                onChange={(e) => setEconomicStatus(e.target.value)}
                className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
              >
                <option value="">Todos los estados</option>
                {(catalogs?.revenueEconomicStatuses ?? []).map((st) => (
                  <option key={st.code} value={st.code}>
                    {st.label}
                  </option>
                ))}
              </select>
            </div>
          ) : currentTab === 'costos' ? (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Naturaleza del costo
              </label>
              <select
                value={costNature}
                onChange={(e) => setCostNature(e.target.value)}
                className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
              >
                <option value="">Estimados y Reales</option>
                <option value="Real">Solo Costo Real Registrado</option>
                <option value="Estimado">Solo Costo Estimado</option>
              </select>
            </div>
          ) : (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Estado del servicio
              </label>
              <select
                value={serviceStatus}
                onChange={(e) => setServiceStatus(e.target.value)}
                className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
              >
                <option value="">Todos los estados</option>
                <option value="Activo">Activo</option>
                <option value="EnEjecucion">En ejecución</option>
                <option value="PendienteActivacion">Pendiente de activación</option>
                <option value="Suspendido">Suspendido</option>
                <option value="Finalizado">Finalizado</option>
              </select>
            </div>
          )}

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Desde fecha efectiva
            </label>
            <input
              type="date"
              value={dateFrom}
              onChange={(e) => setDateFrom(e.target.value)}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Hasta fecha efectiva
            </label>
            <input
              type="date"
              value={dateTo}
              onChange={(e) => setDateTo(e.target.value)}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
            />
          </div>

          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={clearFilters}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-700 font-semibold hover:bg-slate-50"
            >
              Limpiar filtros
            </button>
          </div>
        </div>
      </div>

      {/* KPIs Multimoneda y Estado Operativo */}
      {overview && (
        <>
          <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs">
              <span className="text-[11px] font-semibold text-slate-500 block">
                Servicios activos / en ejecución
              </span>
              <span className="text-2xl font-bold text-slate-900 mt-1 block">
                {overview.activeServicesCount}
              </span>
              <span className="text-[11px] text-slate-500">
                De {overview.totalServicesCount} servicio(s) evaluado(s)
              </span>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs">
              <span className="text-[11px] font-semibold text-slate-500 block">
                Servicios con movimientos ERP
              </span>
              <span className="text-2xl font-bold text-indigo-700 mt-1 block">
                {overview.servicesWithMovementsCount}
              </span>
              <span className="text-[11px] text-slate-500">
                {overview.servicesWithoutMovementsCount} sin movimientos aún
              </span>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs">
              <span className="text-[11px] font-semibold text-slate-500 block">
                Servicios rentables (realizado)
              </span>
              <span className="text-2xl font-bold text-emerald-700 mt-1 block">
                {overview.profitableServicesCount}
              </span>
              <span className="text-[11px] text-slate-500">
                Con ingresos reconocidos &gt; costos reales
              </span>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs">
              <span className="text-[11px] font-semibold text-slate-500 block">
                Servicios con pérdida o desviación
              </span>
              <span
                className={`text-2xl font-bold mt-1 block ${
                  overview.lossOrDeviationServicesCount > 0 ? 'text-rose-700' : 'text-slate-800'
                }`}
              >
                {overview.lossOrDeviationServicesCount}
              </span>
              <span className="text-[11px] text-slate-500">
                Resultado negativo o sobrecosto vs. estimado
              </span>
            </div>
          </div>

          <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
            {currency !== 'USD' && (
              <CurrencySummaryBlock
                title="Posición económica en Colones Costarricenses"
                accentClass="bg-indigo-100 text-indigo-800 border border-indigo-200"
                summary={overview.crcSummary}
              />
            )}
            {currency !== 'CRC' && (
              <CurrencySummaryBlock
                title="Posición económica en Dólares Estadounidenses"
                accentClass="bg-cyan-100 text-cyan-900 border border-cyan-200"
                summary={overview.usdSummary}
              />
            )}
          </div>
        </>
      )}

      {isLoading && (
        <div className="bg-white rounded-2xl border border-slate-200 p-8 text-center text-sm text-slate-500">
          Cargando operaciones financieras desde PostgreSQL...
        </div>
      )}

      {!isLoading && overview && currentTab === 'resumen' && (
        <div className="bg-white rounded-2xl border border-slate-200 shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex flex-wrap items-center justify-between gap-2">
            <div>
              <h2 className="text-sm font-bold text-slate-900">
                Servicios contratados y resultados económicos ({overview.services.length})
              </h2>
              <p className="text-xs text-slate-500">
                Haga clic en «Expediente económico» para auditar ingresos, costos estimados vs.
                reales y trazabilidad contractual.
              </p>
            </div>
          </div>

          {overview.services.length === 0 ? (
            <div className="p-8 text-center text-xs text-slate-500">
              No se encontraron servicios que coincidan con los filtros seleccionados.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-[11px] text-slate-600">
                    <th className="py-3 px-4">Servicio / Cliente</th>
                    <th className="py-3 px-3">Contrato y Valor Contratado</th>
                    <th className="py-3 px-3 text-right">Ingresos reconocidos</th>
                    <th className="py-3 px-3 text-right">Costos (Est. / Real)</th>
                    <th className="py-3 px-3 text-right">Resultado y Margen Realizado</th>
                    <th className="py-3 px-3">Estado rentabilidad</th>
                    <th className="py-3 px-4 text-right">Acciones</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {overview.services.map((svc) => {
                    const cur = svc.contractCurrency;
                    return (
                      <tr key={svc.serviceId} className="hover:bg-slate-50/80 transition-colors">
                        <td className="py-3.5 px-4">
                          <div className="flex items-center gap-2">
                            <span className="font-bold text-slate-900">{svc.serviceCode}</span>
                            <span
                              className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getServiceStatusBadgeStyle(
                                svc.serviceStatus
                              )}`}
                            >
                              {svc.serviceStatusDisplayName}
                            </span>
                            {svc.isSyntheticData && (
                              <span className="px-1.5 py-0.5 rounded text-[9.5px] font-semibold bg-amber-50 text-amber-800 border border-amber-200">
                                Sintético
                              </span>
                            )}
                          </div>
                          <div className="font-semibold text-slate-800 mt-0.5">
                            {svc.catalogName}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            {svc.clientName} · Resp.: {svc.responsibleName}
                          </div>
                        </td>

                        <td className="py-3.5 px-3">
                          <div className="font-semibold text-slate-800">{svc.contractNumber}</div>
                          <div className="font-bold text-indigo-700">
                            {formatErpMoney(svc.contractAgreedAmount, cur)}
                          </div>
                          <div className="text-[10.5px] text-slate-500">{svc.feeType}</div>
                        </td>

                        <td className="py-3.5 px-3 text-right">
                          <div className="font-bold text-slate-900">
                            {formatErpMoney(
                              svc.comparableRecognizedRevenue ??
                                (cur === 'CRC'
                                  ? svc.recognizedRevenueCrc
                                  : svc.recognizedRevenueUsd),
                              cur
                            )}
                          </div>
                          <div className="text-[10.5px] text-emerald-700">
                            Cobrado:{' '}
                            {formatErpMoney(
                              svc.comparableCollectedRevenue ??
                                (cur === 'CRC'
                                  ? svc.collectedRevenueCrc
                                  : svc.collectedRevenueUsd),
                              cur
                            )}
                          </div>
                          {(svc.comparablePendingCollection ??
                            (cur === 'CRC'
                              ? svc.pendingCollectionCrc
                              : svc.pendingCollectionUsd)) > 0 && (
                            <div className="text-[10.5px] text-amber-700">
                              Por cobrar:{' '}
                              {formatErpMoney(
                                svc.comparablePendingCollection ??
                                  (cur === 'CRC'
                                    ? svc.pendingCollectionCrc
                                    : svc.pendingCollectionUsd),
                                cur
                              )}
                            </div>
                          )}
                        </td>

                        <td className="py-3.5 px-3 text-right">
                          <div className="font-bold text-cyan-900">
                            Real:{' '}
                            {formatErpMoney(
                              svc.comparableRealCosts ??
                                (cur === 'CRC' ? svc.realCostsCrc : svc.realCostsUsd),
                              cur
                            )}
                          </div>
                          <div className="text-[10.5px] text-amber-800">
                            Est.:{' '}
                            {formatErpMoney(
                              svc.comparableEstimatedCosts ??
                                (cur === 'CRC' ? svc.estimatedCostsCrc : svc.estimatedCostsUsd),
                              cur
                            )}
                          </div>
                        </td>

                        <td className="py-3.5 px-3 text-right">
                          {svc.isComparableInContractCurrency &&
                          svc.realizedResult !== null &&
                          svc.realizedResult !== undefined ? (
                            <>
                              <div
                                className={`font-bold ${
                                  svc.realizedResult < 0 ? 'text-rose-700' : 'text-emerald-800'
                                }`}
                              >
                                {formatErpMoney(svc.realizedResult, cur)}
                              </div>
                              <div className="text-[11px] font-semibold text-slate-600">
                                Margen:{' '}
                                {formatErpMargin(
                                  svc.realizedMarginPercent,
                                  svc.hasSufficientDataForRealizedMargin
                                )}
                              </div>
                            </>
                          ) : (
                            <span className="text-[11px] text-slate-500">
                              Sin datos suficientes
                            </span>
                          )}
                        </td>

                        <td className="py-3.5 px-3">
                          <span
                            className={`inline-block px-2.5 py-1 rounded-full text-[10.5px] font-semibold border ${getProfitabilityBadgeClass(
                              svc.profitabilityStatusCode
                            )}`}
                          >
                            {svc.profitabilityStatusLabel}
                          </span>
                        </td>

                        <td className="py-3.5 px-4 text-right">
                          <div className="inline-flex flex-wrap justify-end gap-1.5">
                            <button
                              type="button"
                              onClick={() => openServiceEconomicDrawer(svc.serviceId)}
                              disabled={isLoadingDetail}
                              className="px-2.5 py-1.5 rounded-lg bg-indigo-50 text-indigo-700 border border-indigo-200 font-semibold hover:bg-indigo-100"
                            >
                              Expediente económico
                            </button>
                            {svc.isContractAccepted && (
                              <>
                                <button
                                  type="button"
                                  disabled={!isWriteAuthorized}
                                  onClick={() =>
                                    ensureWriteAccess(() =>
                                      setRevenueModalState({
                                        isOpen: true,
                                        mode: 'create',
                                        preselectedServiceId: svc.serviceId,
                                      })
                                    )
                                  }
                                  className="px-2 py-1.5 rounded-lg border border-slate-300 text-slate-700 font-semibold hover:bg-slate-100"
                                  title="Registrar ingreso para este servicio"
                                >
                                  + Ingreso
                                </button>
                                <button
                                  type="button"
                                  disabled={!isWriteAuthorized}
                                  onClick={() =>
                                    ensureWriteAccess(() =>
                                      setCostModalState({
                                        isOpen: true,
                                        mode: 'create',
                                        preselectedServiceId: svc.serviceId,
                                      })
                                    )
                                  }
                                  className="px-2 py-1.5 rounded-lg border border-slate-300 text-slate-700 font-semibold hover:bg-slate-100"
                                  title="Registrar costo operativo para este servicio"
                                >
                                  + Costo
                                </button>
                              </>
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
      )}

      {!isLoading && revenuesList && currentTab === 'ingresos' && (
        <div className="bg-white rounded-2xl border border-slate-200 shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="text-sm font-bold text-slate-900">
                Libro de ingresos registrados por servicio ({revenuesList.totalCount})
              </h2>
              <p className="text-xs text-slate-500">
                Reconocido CRC: {formatErpMoney(revenuesList.totalRecognizedCrc, 'CRC')} (Cobrado:{' '}
                {formatErpMoney(revenuesList.totalCollectedCrc, 'CRC')}) · Reconocido USD:{' '}
                {formatErpMoney(revenuesList.totalRecognizedUsd, 'USD')} (Cobrado:{' '}
                {formatErpMoney(revenuesList.totalCollectedUsd, 'USD')})
              </p>
            </div>
            <button
              type="button"
              disabled={!isWriteAuthorized}
              onClick={() =>
                ensureWriteAccess(() =>
                  setRevenueModalState({
                    isOpen: true,
                    mode: 'create',
                    preselectedServiceId: serviceId,
                  })
                )
              }
              className="px-3.5 py-2 rounded-xl bg-indigo-600 text-white text-xs font-semibold hover:bg-indigo-700"
            >
              + Nuevo ingreso
            </button>
          </div>

          {revenuesList.items.length === 0 ? (
            <div className="p-8 text-center text-xs text-slate-500">
              Aún no existen ingresos registrados para los criterios actuales. Los contratos
              aceptados se mantienen como Valor Contratado hasta que se registre formalmente una
              operación de ingreso.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-[11px] text-slate-600">
                    <th className="py-3 px-4">Código / Fecha efectiva CR</th>
                    <th className="py-3 px-3">Servicio / Cliente / Contrato</th>
                    <th className="py-3 px-3">Concepto y Respaldo</th>
                    <th className="py-3 px-3">Estado económico</th>
                    <th className="py-3 px-3 text-right">Monto / Cobrado</th>
                    <th className="py-3 px-4 text-right">Acciones</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {revenuesList.items.map((rev) => (
                    <tr key={rev.id} className="hover:bg-slate-50/80">
                      <td className="py-3 px-4">
                        <div className="font-bold text-slate-900">{rev.revenueCode}</div>
                        <div className="text-[11px] text-slate-500">
                          {rev.effectiveDateNaturalCr}
                        </div>
                        <div className="text-[10.5px] text-slate-500">
                          Por: {rev.recordedByName}
                        </div>
                      </td>
                      <td className="py-3 px-3">
                        <button
                          type="button"
                          onClick={() => openServiceEconomicDrawer(rev.serviceId)}
                          className="font-bold text-indigo-700 hover:underline"
                        >
                          {rev.serviceCode}
                        </button>
                        <div className="font-medium text-slate-800">{rev.clientName}</div>
                        <div className="text-[11px] text-slate-500">{rev.contractNumber}</div>
                      </td>
                      <td className="py-3 px-3 max-w-xs">
                        <div className="font-medium text-slate-800">{rev.concept}</div>
                        {rev.documentReference && (
                          <div className="text-[11px] text-slate-500">
                            Doc.: {rev.documentReference}
                          </div>
                        )}
                        {rev.entryType === 'AjusteRectificativo' && (
                          <div className="text-[10.5px] text-amber-800 font-semibold mt-0.5">
                            Ajusta a {rev.adjustmentOfRevenueCode}: {rev.adjustmentReason}
                          </div>
                        )}
                      </td>
                      <td className="py-3 px-3">
                        <span
                          className={`inline-block px-2.5 py-0.5 rounded-full text-[10.5px] font-semibold border ${getRevenueStatusBadgeClass(
                            rev.economicStatus
                          )}`}
                        >
                          {rev.economicStatusLabel}
                        </span>
                      </td>
                      <td className="py-3 px-3 text-right">
                        <div className="font-bold text-slate-900">
                          {formatErpMoney(rev.amount, rev.currency)}
                        </div>
                        <div className="text-[10.5px] text-emerald-700">
                          Cobrado: {formatErpMoney(rev.collectedAmount, rev.currency)}
                        </div>
                      </td>
                      <td className="py-3 px-4 text-right">
                        {rev.economicStatus !== 'Anulado' && rev.entryType === 'Registro' && (
                          <div className="inline-flex flex-wrap justify-end gap-1.5">
                            <button
                              type="button"
                              disabled={!isWriteAuthorized}
                              onClick={() =>
                                ensureWriteAccess(() =>
                                  setRevenueModalState({
                                    isOpen: true,
                                    mode: 'status',
                                    targetRevenue: rev,
                                  })
                                )
                              }
                              className="px-2.5 py-1 rounded-lg border border-slate-300 text-slate-700 font-semibold hover:bg-slate-100"
                            >
                              Cobro / Factura
                            </button>
                            <button
                              type="button"
                              disabled={!isWriteAuthorized}
                              onClick={() =>
                                ensureWriteAccess(() =>
                                  setRevenueModalState({
                                    isOpen: true,
                                    mode: 'rectify',
                                    targetRevenue: rev,
                                  })
                                )
                              }
                              className="px-2.5 py-1 rounded-lg bg-amber-50 border border-amber-300 text-amber-900 font-semibold hover:bg-amber-100"
                            >
                              Rectificar
                            </button>
                          </div>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {!isLoading && costsList && currentTab === 'costos' && (
        <div className="bg-white rounded-2xl border border-slate-200 shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="text-sm font-bold text-slate-900">
                Costos operativos por servicio ({costsList.totalCount})
              </h2>
              <p className="text-xs text-slate-500">
                CRC Real: {formatErpMoney(costsList.totalRealCrc, 'CRC')} (Est.:{' '}
                {formatErpMoney(costsList.totalEstimatedCrc, 'CRC')}) · USD Real:{' '}
                {formatErpMoney(costsList.totalRealUsd, 'USD')} (Est.:{' '}
                {formatErpMoney(costsList.totalEstimatedUsd, 'USD')})
              </p>
            </div>
            <button
              type="button"
              disabled={!isWriteAuthorized}
              onClick={() =>
                ensureWriteAccess(() =>
                  setCostModalState({
                    isOpen: true,
                    mode: 'create',
                    preselectedServiceId: serviceId,
                  })
                )
              }
              className="px-3.5 py-2 rounded-xl bg-cyan-600 text-white text-xs font-semibold hover:bg-cyan-700"
            >
              + Nuevo costo
            </button>
          </div>

          {costsList.items.length === 0 ? (
            <div className="p-8 text-center text-xs text-slate-500">
              No existen costos operativos registrados para los filtros seleccionados.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-[11px] text-slate-600">
                    <th className="py-3 px-4">Código / Fecha efectiva CR</th>
                    <th className="py-3 px-3">Servicio / Cliente</th>
                    <th className="py-3 px-3">Naturaleza y Categoría</th>
                    <th className="py-3 px-3">Concepto y Horas</th>
                    <th className="py-3 px-3 text-right">Importe</th>
                    <th className="py-3 px-4 text-right">Acciones</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {costsList.items.map((cost) => (
                    <tr key={cost.id} className="hover:bg-slate-50/80">
                      <td className="py-3 px-4">
                        <div className="font-bold text-slate-900">{cost.costCode}</div>
                        <div className="text-[11px] text-slate-500">
                          {cost.effectiveDateNaturalCr}
                        </div>
                        <div className="text-[10.5px] text-slate-500">
                          Por: {cost.recordedByName}
                        </div>
                      </td>
                      <td className="py-3 px-3">
                        <button
                          type="button"
                          onClick={() => openServiceEconomicDrawer(cost.serviceId)}
                          className="font-bold text-indigo-700 hover:underline"
                        >
                          {cost.serviceCode}
                        </button>
                        <div className="font-medium text-slate-800">{cost.clientName}</div>
                        <div className="text-[11px] text-slate-500">{cost.contractNumber}</div>
                      </td>
                      <td className="py-3 px-3">
                        <span
                          className={`inline-block px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getCostNatureBadgeClass(
                            cost.costNature
                          )}`}
                        >
                          {cost.costNatureLabel}
                        </span>
                        <div className="text-[11px] font-medium text-slate-700 mt-1">
                          {cost.costCategoryLabel}
                        </div>
                      </td>
                      <td className="py-3 px-3 max-w-xs">
                        <div className="font-medium text-slate-800">{cost.concept}</div>
                        {cost.hoursWorked && cost.hourlyRate && (
                          <div className="text-[11px] text-slate-500">
                            {cost.hoursWorked} h × {formatErpMoney(cost.hourlyRate, cost.currency)}
                            /h
                          </div>
                        )}
                        {cost.entryType === 'AjusteRectificativo' && (
                          <div className="text-[10.5px] text-amber-800 font-semibold mt-0.5">
                            Rectifica a {cost.adjustmentOfCostCode}: {cost.adjustmentReason}
                          </div>
                        )}
                      </td>
                      <td className="py-3 px-3 text-right font-bold text-slate-900">
                        {formatErpMoney(cost.amount, cost.currency)}
                      </td>
                      <td className="py-3 px-4 text-right">
                        {cost.entryType === 'Registro' && (
                          <button
                            type="button"
                            disabled={!isWriteAuthorized}
                            onClick={() =>
                              ensureWriteAccess(() =>
                                setCostModalState({
                                  isOpen: true,
                                  mode: 'rectify',
                                  targetCost: cost,
                                })
                              )
                            }
                            className="px-2.5 py-1 rounded-lg bg-amber-50 border border-amber-300 text-amber-900 font-semibold hover:bg-amber-100"
                          >
                            Rectificar
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {!isLoading && overview && currentTab === 'rentabilidad' && (
        <div className="space-y-6">
          {/* Rentabilidad por Cliente y Contratos */}
          <div className="bg-white rounded-2xl border border-slate-200 shadow-xs overflow-hidden">
            <div className="px-5 py-4 border-b border-slate-200">
              <h2 className="text-sm font-bold text-slate-900">
                Rentabilidad consolidada por empresa cliente ({overview.clientProfitability.length})
              </h2>
              <p className="text-xs text-slate-500">
                Totales separados estrictamente en CRC y USD para preservar la integridad contable.
              </p>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-[11px] text-slate-600">
                    <th className="py-3 px-4">Cliente / Industria</th>
                    <th className="py-3 px-3 text-center">Contratos / Servicios</th>
                    <th className="py-3 px-3 text-right">Posición en CRC (₡)</th>
                    <th className="py-3 px-3 text-right">Margen Realizado CRC</th>
                    <th className="py-3 px-3 text-right">Posición en USD (US$)</th>
                    <th className="py-3 px-4 text-right">Margen Realizado USD</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {overview.clientProfitability.map((row) => (
                    <tr key={row.clientId} className="hover:bg-slate-50/70">
                      <td className="py-3.5 px-4">
                        <button
                          type="button"
                          onClick={() => onNavigateToClient?.(row.clientId)}
                          className="font-bold text-indigo-700 hover:underline text-left"
                        >
                          {row.clientName}
                        </button>
                        <div className="text-[11px] text-slate-500">
                          {row.clientCode} · {row.industry}
                        </div>
                      </td>
                      <td className="py-3.5 px-3 text-center">
                        <span className="font-bold text-slate-800">
                          {row.acceptedContractsCount} contrato(s)
                        </span>
                        <div className="text-[11px] text-slate-500">
                          {row.activeServicesCount} activo(s) / {row.totalServicesCount} total
                        </div>
                      </td>
                      <td className="py-3.5 px-3 text-right">
                        <div className="text-[11px] text-slate-600">
                          Contratado: <strong>{formatErpMoney(row.crc.contractedValue, 'CRC')}</strong>
                        </div>
                        <div className="text-[11px] text-indigo-800">
                          Ingreso: {formatErpMoney(row.crc.recognizedRevenue, 'CRC')} · Costo:{' '}
                          {formatErpMoney(row.crc.realCosts, 'CRC')}
                        </div>
                        <div className="font-bold text-slate-900">
                          Resultado: {formatErpMoney(row.crc.realizedResult, 'CRC')}
                        </div>
                      </td>
                      <td className="py-3.5 px-3 text-right font-bold text-emerald-800">
                        {formatErpMargin(
                          row.crc.realizedMarginPercent,
                          row.crc.hasSufficientDataForRealizedMargin
                        )}
                      </td>
                      <td className="py-3.5 px-3 text-right">
                        <div className="text-[11px] text-slate-600">
                          Contratado: <strong>{formatErpMoney(row.usd.contractedValue, 'USD')}</strong>
                        </div>
                        <div className="text-[11px] text-cyan-900">
                          Ingreso: {formatErpMoney(row.usd.recognizedRevenue, 'USD')} · Costo:{' '}
                          {formatErpMoney(row.usd.realCosts, 'USD')}
                        </div>
                        <div className="font-bold text-slate-900">
                          Resultado: {formatErpMoney(row.usd.realizedResult, 'USD')}
                        </div>
                      </td>
                      <td className="py-3.5 px-4 text-right font-bold text-cyan-800">
                        {formatErpMargin(
                          row.usd.realizedMarginPercent,
                          row.usd.hasSufficientDataForRealizedMargin
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          {/* Separación de familias de KPIs Gerenciales + Propuesta Inicio & Metabase (Sección 12) */}
          <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-4 text-xs">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
              <span className="text-[10px] font-bold uppercase tracking-wider text-violet-700">
                1. KPIs Comerciales (Reales)
              </span>
              <div className="flex justify-between">
                <span className="text-slate-600">Oportunidades abiertas:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.openOpportunitiesCount}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Oportunidades ganadas:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.wonOpportunitiesCount}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Contratos aceptados:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.acceptedContractsCount}
                </span>
              </div>
              <div className="pt-1 border-t border-slate-100 text-[11px] text-slate-600">
                Pronóstico ponderado:{' '}
                <strong>
                  {formatErpMoney(overview.executiveIndicators.weightedPipelineCrc, 'CRC')}
                </strong>{' '}
                |{' '}
                <strong>
                  {formatErpMoney(overview.executiveIndicators.weightedPipelineUsd, 'USD')}
                </strong>
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
              <span className="text-[10px] font-bold uppercase tracking-wider text-indigo-700">
                2. KPIs Operativos (Reales)
              </span>
              <div className="flex justify-between">
                <span className="text-slate-600">Servicios activos:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.activeServicesCount}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Vacantes abiertas/eval.:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.openVacanciesCount}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Postulaciones en proceso:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.activeApplicationsCount}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Contrataciones cerradas:</span>
                <span className="font-bold text-emerald-700">
                  {overview.executiveIndicators.hiredApplicationsCount}
                </span>
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
              <span className="text-[10px] font-bold uppercase tracking-wider text-emerald-700">
                3. KPIs Económicos (ERP)
              </span>
              <div className="flex justify-between">
                <span className="text-slate-600">Contratado CRC:</span>
                <span className="font-bold">
                  {formatErpMoney(overview.executiveIndicators.contractedValueCrc, 'CRC')}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Resultado real CRC:</span>
                <span className="font-bold text-emerald-800">
                  {formatErpMoney(overview.executiveIndicators.realizedResultCrc, 'CRC')}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Contratado USD:</span>
                <span className="font-bold">
                  {formatErpMoney(overview.executiveIndicators.contractedValueUsd, 'USD')}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Resultado real USD:</span>
                <span className="font-bold text-cyan-900">
                  {formatErpMoney(overview.executiveIndicators.realizedResultUsd, 'USD')}
                </span>
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
              <span className="text-[10px] font-bold uppercase tracking-wider text-amber-700">
                4. KPIs BPM (Observados vs. Bizagi)
              </span>
              <div className="flex justify-between">
                <span className="text-slate-600">Decisiones cliente pend.:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.pendingClientDecisionsCount} (
                  {overview.executiveIndicators.overdueClientDecisionsCount} venc.)
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Espera real cliente:</span>
                <span className="font-bold">
                  {overview.executiveIndicators.observedAvgClientDecisionWaitMinutes !== null &&
                  overview.executiveIndicators.observedAvgClientDecisionWaitMinutes !== undefined
                    ? `${overview.executiveIndicators.observedAvgClientDecisionWaitMinutes} min`
                    : 'Sin datos suficientes'}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-600">Anomalías excluidas:</span>
                <span className="font-bold text-amber-800">
                  {overview.executiveIndicators.excludedTemporalAnomaliesCount} (incl. INT-0003)
                </span>
              </div>
              <div className="text-[10.5px] text-slate-500 pt-1 border-t border-slate-100">
                Ref. diseño académico Bizagi aislada:{' '}
                <strong>{overview.executiveIndicators.academicBizagiTargetMinutes} min</strong>
              </div>
            </div>
          </div>

          <div className="bg-white rounded-2xl border border-slate-200 shadow-xs overflow-hidden">
            <div className="px-5 py-4 border-b border-slate-200">
              <h3 className="text-sm font-bold text-slate-900">
                Gobernanza de Indicadores: Propuesta de sustitución de Inicio y publicación en
                Metabase
              </h3>
              <p className="text-xs text-slate-500">
                Mapeo verificable entre las tarjetas estáticas de Fase 1 en «Inicio», sus fuentes
                reales persistidas en PostgreSQL y su disponibilidad para Metabase sin alterar los
                reportes originales de BTI29.
              </p>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-[11px] text-slate-600">
                    <th className="py-2.5 px-4">Familia</th>
                    <th className="py-2.5 px-3">Indicador gerencial</th>
                    <th className="py-2.5 px-3">Estado actual en Inicio</th>
                    <th className="py-2.5 px-3">Valor real observado hoy</th>
                    <th className="py-2.5 px-3">Destino propuesto</th>
                    <th className="py-2.5 px-4">Garantía sobre línea base BTI29</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {overview.executiveIndicators.governanceProposals.map((item, idx) => (
                    <tr key={idx} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4 font-bold text-indigo-700">{item.family}</td>
                      <td className="py-3 px-3 font-semibold text-slate-900">
                        {item.indicatorName}
                      </td>
                      <td className="py-3 px-3 text-slate-600">{item.currentDashboardState}</td>
                      <td className="py-3 px-3 font-bold text-emerald-800">
                        {item.currentObservedValue}
                      </td>
                      <td className="py-3 px-3 text-slate-700">{item.targetDestination}</td>
                      <td className="py-3 px-4 text-[11px] text-slate-600">
                        {item.bti29SafetyNote}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* Drawer de Expediente Económico del Servicio */}
      {selectedServiceDetail && (
        <ErpServiceDetailDrawer
          detail={selectedServiceDetail}
          onRegisterRevenue={(svcId) =>
            ensureWriteAccess(() =>
              setRevenueModalState({
                isOpen: true,
                mode: 'create',
                preselectedServiceId: svcId,
              })
            )
          }
          onUpdateRevenueStatus={(entry) =>
            ensureWriteAccess(() =>
              setRevenueModalState({
                isOpen: true,
                mode: 'status',
                targetRevenue: entry,
              })
            )
          }
          onRectifyRevenue={(entry) =>
            ensureWriteAccess(() =>
              setRevenueModalState({
                isOpen: true,
                mode: 'rectify',
                targetRevenue: entry,
              })
            )
          }
          onRegisterCost={(svcId) =>
            ensureWriteAccess(() =>
              setCostModalState({
                isOpen: true,
                mode: 'create',
                preselectedServiceId: svcId,
              })
            )
          }
          onRectifyCost={(entry) =>
            ensureWriteAccess(() =>
              setCostModalState({
                isOpen: true,
                mode: 'rectify',
                targetCost: entry,
              })
            )
          }
          onNavigateToClient={onNavigateToClient}
          onNavigateToOpportunity={onNavigateToOpportunity}
          onNavigateToContract={onNavigateToContract}
          onNavigateToServiceOperational={onNavigateToServiceOperational}
          onNavigateToVacancy={onNavigateToVacancy}
          onClose={() => setSelectedServiceDetail(null)}
        />
      )}

      {/* Modal de Ingresos */}
      {revenueModalState.isOpen && catalogs && (
        <ErpRevenueModal
          mode={revenueModalState.mode}
          catalogs={catalogs}
          preselectedServiceId={revenueModalState.preselectedServiceId}
          targetRevenue={revenueModalState.targetRevenue}
          onSubmitCreate={async (payload: CreateServiceRevenuePayload) => {
            const created = await registerErpRevenue(payload);
            setRevenueModalState({ isOpen: false, mode: 'create' });
            await refreshAfterMutation(
              `Ingreso ${created.revenueCode} registrado correctamente en PostgreSQL (${formatErpMoney(
                created.amount,
                created.currency
              )}).`,
              created.serviceId
            );
          }}
          onSubmitStatusUpdate={async (
            revId: number,
            payload: UpdateRevenueCollectionStatusPayload
          ) => {
            const updated = await updateErpRevenueStatus(revId, payload);
            setRevenueModalState({ isOpen: false, mode: 'create' });
            await refreshAfterMutation(
              `Estado económico de ${updated.revenueCode} actualizado a «${updated.economicStatusLabel}».`,
              updated.serviceId
            );
          }}
          onSubmitRectification={async (
            revId: number,
            payload: RectifyServiceRevenuePayload
          ) => {
            const adj = await rectifyErpRevenue(revId, payload);
            setRevenueModalState({ isOpen: false, mode: 'create' });
            await refreshAfterMutation(
              `Ajuste rectificativo ${adj.revenueCode} registrado con trazabilidad en auditoría.`,
              adj.serviceId
            );
          }}
          onClose={() => setRevenueModalState({ isOpen: false, mode: 'create' })}
        />
      )}

      {/* Modal de Costos */}
      {costModalState.isOpen && catalogs && (
        <ErpCostModal
          mode={costModalState.mode}
          catalogs={catalogs}
          preselectedServiceId={costModalState.preselectedServiceId}
          targetCost={costModalState.targetCost}
          onSubmitCreate={async (payload: CreateServiceCostPayload) => {
            const created = await registerErpCost(payload);
            setCostModalState({ isOpen: false, mode: 'create' });
            await refreshAfterMutation(
              `Costo ${created.costCode} (${created.costNatureLabel}) registrado en PostgreSQL (${formatErpMoney(
                created.amount,
                created.currency
              )}).`,
              created.serviceId
            );
          }}
          onSubmitRectification={async (costId: number, payload: RectifyServiceCostPayload) => {
            const adj = await rectifyErpCost(costId, payload);
            setCostModalState({ isOpen: false, mode: 'create' });
            await refreshAfterMutation(
              `Ajuste rectificativo de costo ${adj.costCode} registrado con auditoría.`,
              adj.serviceId
            );
          }}
          onClose={() => setCostModalState({ isOpen: false, mode: 'create' })}
        />
      )}

      {/* Modal de Protección de Escritura Demo */}
      {showWriteAuthModal && (
        <DemoWriteAuthModal
          onAuthorized={() => {
            setShowWriteAuthModal(false);
            setIsWriteAuthorized(true);
            setOperatorRef(getActiveOperatorReference());
            if (pendingWriteCallback) {
              const fn = pendingWriteCallback;
              setPendingWriteCallback(null);
              fn();
            }
          }}
          onClose={() => {
            setShowWriteAuthModal(false);
            setPendingWriteCallback(null);
          }}
        />
      )}
    </div>
  );
};
