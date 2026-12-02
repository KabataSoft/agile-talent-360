import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { hasPermission } from '../services/auth';
import {
  formatErpMargin,
  formatErpMoney,
  getProfitabilityBadgeClass,
} from '../components/erp/erpUiHelpers';
import {
  downloadReportCsv,
  fetchClientDecisionsBpmReport,
  fetchCommercialReport,
  fetchEconomicErpReport,
  fetchInterviewsSelectionReport,
  fetchReportsCatalog,
  fetchVacanciesRecruitmentReport,
} from '../services/reportsApi';
import { DashboardEntityTargetType } from '../types/dashboard';
import { ErpCurrencyFinancialSummary } from '../types/erp';
import { ModuleId } from '../types/navigation';
import {
  ClientDecisionsBpmReportResponse,
  CommercialReportResponse,
  CsvDownloadSummary,
  EconomicErpReportResponse,
  InterviewsSelectionReportResponse,
  ReportDataComposition,
  ReportFamilyDescriptor,
  ReportFamilyKey,
  ReportFilterKey,
  ReportFilterState,
  ReportOriginLink,
  ReportPagination,
  ReportsCatalogResponse,
  VacanciesRecruitmentReportResponse,
} from '../types/reports';

interface ReportsPageProps {
  onNavigateToModule: (module: ModuleId) => void;
  onNavigateToEntity: (
    module: ModuleId,
    entityType?: DashboardEntityTargetType | null,
    entityId?: number | null
  ) => void;
}

const INITIAL_FILTERS: ReportFilterState = {
  search: '',
  clientId: '',
  serviceId: '',
  contractId: '',
  jobPositionId: '',
  responsible: '',
  status: '',
  priority: '',
  currency: '',
  dateFrom: '',
  dateTo: '',
  page: 1,
  pageSize: 15,
};

function getOpportunityStatusBadge(code?: string | null): string {
  switch (code) {
    case 'Ganada':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'Abierta':
      return 'bg-sky-50 text-sky-700 border-sky-200';
    case 'Perdida':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    default:
      return 'bg-slate-100 text-slate-600 border-slate-200';
  }
}

function getVacancyStatusBadge(code: string): string {
  switch (code) {
    case 'Activa':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'EnEvaluacion':
      return 'bg-violet-50 text-violet-700 border-violet-200';
    case 'Cerrada':
      return 'bg-slate-100 text-slate-700 border-slate-300';
    case 'Cancelada':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    default:
      return 'bg-amber-50 text-amber-800 border-amber-200';
  }
}

function getPriorityBadge(code: string): string {
  switch (code) {
    case 'Critica':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    case 'Alta':
      return 'bg-amber-50 text-amber-800 border-amber-200';
    case 'Media':
      return 'bg-sky-50 text-sky-700 border-sky-200';
    default:
      return 'bg-slate-100 text-slate-600 border-slate-200';
  }
}

function getInterviewStatusBadge(code: string, isOverdue: boolean): string {
  if (isOverdue) {
    return 'bg-rose-50 text-rose-700 border-rose-200';
  }
  switch (code) {
    case 'Completada':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'Programada':
      return 'bg-sky-50 text-sky-700 border-sky-200';
    case 'Reprogramada':
      return 'bg-amber-50 text-amber-800 border-amber-200';
    case 'NoAsistio':
    case 'Cancelada':
      return 'bg-slate-100 text-slate-700 border-slate-300';
    default:
      return 'bg-slate-100 text-slate-600 border-slate-200';
  }
}

function getDecisionBadge(outcomeCode: string, isOverdue: boolean): string {
  if (isOverdue) {
    return 'bg-rose-50 text-rose-700 border-rose-200';
  }
  switch (outcomeCode) {
    case 'Aceptado':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'Rechazado':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    case 'SolicitaInformacion':
    case 'SolicitaEvaluacion':
    case 'EnEspera':
      return 'bg-amber-50 text-amber-800 border-amber-200';
    case 'Pendiente':
      return 'bg-sky-50 text-sky-700 border-sky-200';
    default:
      return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}

const SyntheticTag: React.FC<{ isSynthetic: boolean }> = ({ isSynthetic }) =>
  isSynthetic ? (
    <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-medium bg-amber-50 text-amber-800 border border-amber-200">
      Sintético Demo
    </span>
  ) : (
    <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-medium bg-emerald-50 text-emerald-700 border border-emerald-200">
      Operativo
    </span>
  );

const OriginLinksCell: React.FC<{
  primary: ReportOriginLink;
  related: ReportOriginLink[];
  onNavigate: (link: ReportOriginLink) => void;
}> = ({ primary, related, onNavigate }) => (
  <div className="flex flex-col items-end gap-1.5">
    <button
      type="button"
      onClick={() => onNavigate(primary)}
      data-testid={`origin-primary-${primary.entityType}-${primary.entityId}`}
      className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-semibold bg-violet-50 text-violet-700 border border-violet-200 hover:bg-violet-100 transition-colors"
    >
      <span>{primary.actionLabel}</span>
      <span aria-hidden="true">→</span>
    </button>
    {related.length > 0 && (
      <div className="flex flex-wrap justify-end gap-1">
        {related.map((rel) => (
          <button
            key={`${rel.entityType}-${rel.entityId}`}
            type="button"
            onClick={() => onNavigate(rel)}
            className="text-[11px] font-medium text-sky-700 hover:text-sky-900 underline decoration-sky-300 underline-offset-2 px-1"
          >
            {rel.entityCode}
          </button>
        ))}
      </div>
    )}
  </div>
);

const PaginationBar: React.FC<{
  pagination: ReportPagination;
  onPageChange: (nextPage: number) => void;
  onPageSizeChange: (nextSize: number) => void;
}> = ({ pagination, onPageChange, onPageSizeChange }) => (
  <div
    data-testid="report-pagination-bar"
    className="px-5 py-3.5 bg-slate-50/80 border-t border-slate-200 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 text-xs text-slate-600"
  >
    <div className="flex items-center gap-3">
      <span>
        Mostrando página{' '}
        <strong className="text-slate-900">{pagination.page}</strong> de{' '}
        <strong className="text-slate-900">{pagination.totalPages}</strong> ·{' '}
        <strong className="text-slate-900">{pagination.totalFilteredCount}</strong>{' '}
        registro(s) filtrados en PostgreSQL
      </span>
      <span className="hidden md:inline text-slate-400">|</span>
      <span className="hidden md:inline text-slate-500">
        La exportación CSV descarga los {pagination.totalFilteredCount} registro(s) filtrados completos.
      </span>
    </div>
    <div className="flex items-center gap-2">
      <label className="flex items-center gap-1.5 text-slate-600">
        <span>Filas:</span>
        <select
          aria-label="Filas por página"
          value={pagination.pageSize}
          onChange={(e) => onPageSizeChange(Number(e.target.value))}
          className="rounded-lg border border-slate-300 bg-white px-2 py-1 text-xs font-medium text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
        >
          {[5, 15, 30, 50].map((sz) => (
            <option key={sz} value={sz}>
              {sz}
            </option>
          ))}
        </select>
      </label>
      <button
        type="button"
        disabled={!pagination.hasPreviousPage}
        onClick={() => onPageChange(pagination.page - 1)}
        className="px-2.5 py-1 rounded-lg border border-slate-300 bg-white font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-40 disabled:cursor-not-allowed"
      >
        Anterior
      </button>
      <button
        type="button"
        disabled={!pagination.hasNextPage}
        onClick={() => onPageChange(pagination.page + 1)}
        className="px-2.5 py-1 rounded-lg border border-slate-300 bg-white font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-40 disabled:cursor-not-allowed"
      >
        Siguiente
      </button>
    </div>
  </div>
);

const ErpCurrencySummaryPanel: React.FC<{
  title: string;
  accentBorderClass: string;
  summary: ErpCurrencyFinancialSummary;
}> = ({ title, accentBorderClass, summary }) => {
  const cur = summary.currency;
  return (
    <div className={`bg-white rounded-2xl border ${accentBorderClass} p-5 shadow-sm`}>
      <div className="flex items-center justify-between mb-3">
        <div>
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">
            Moneda estricta sin conversión automática
          </span>
          <h3 className="text-base font-bold text-slate-900">{title}</h3>
        </div>
        <span className="px-2.5 py-1 rounded-lg text-xs font-bold bg-slate-900 text-white">
          {cur} · {summary.acceptedContractsCount} contrato(s) aceptado(s)
        </span>
      </div>
      <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-xs">
        <div className="p-2.5 rounded-xl bg-slate-50 border border-slate-200/80">
          <div className="text-slate-500">Valor contratado</div>
          <div className="text-sm font-bold text-slate-900 tabular-nums mt-0.5">
            {formatErpMoney(summary.contractedValue, cur)}
          </div>
        </div>
        <div className="p-2.5 rounded-xl bg-violet-50/50 border border-violet-200/70">
          <div className="text-slate-600">Ingresos registrados</div>
          <div className="text-sm font-bold text-violet-900 tabular-nums mt-0.5">
            {formatErpMoney(summary.recognizedRevenue, cur)}
          </div>
          <div className="text-[10px] text-slate-500">No equivale a cobro recibido</div>
        </div>
        <div className="p-2.5 rounded-xl bg-indigo-50/50 border border-indigo-200/70">
          <div className="text-slate-600">Ingresos facturados</div>
          <div className="text-sm font-bold text-indigo-900 tabular-nums mt-0.5">
            {formatErpMoney(summary.billedRevenue, cur)}
          </div>
        </div>
        <div className="p-2.5 rounded-xl bg-emerald-50/60 border border-emerald-200/80">
          <div className="text-emerald-800">Cobros recibidos</div>
          <div className="text-sm font-bold text-emerald-900 tabular-nums mt-0.5">
            {formatErpMoney(summary.collectedRevenue, cur)}
          </div>
        </div>
        <div className="p-2.5 rounded-xl bg-amber-50/60 border border-amber-200/80">
          <div className="text-amber-800">Pendiente de cobro</div>
          <div className="text-sm font-bold text-amber-900 tabular-nums mt-0.5">
            {formatErpMoney(summary.pendingToCollectRevenue, cur)}
          </div>
          <div className="text-[10px] text-amber-700">
            Facturado por cobrar: {formatErpMoney(summary.billedPendingCollectionRevenue, cur)}
          </div>
        </div>
        <div className="p-2.5 rounded-xl bg-slate-50 border border-slate-200/80">
          <div className="text-slate-500">Costos estimados vs. reales</div>
          <div className="text-xs font-semibold text-slate-700 tabular-nums mt-0.5">
            Est.: {formatErpMoney(summary.estimatedCosts, cur)}
          </div>
          <div className="text-xs font-bold text-slate-900 tabular-nums">
            Real: {formatErpMoney(summary.realCosts, cur)}
          </div>
        </div>
      </div>
      <div className="mt-3 pt-3 border-t border-slate-100 flex flex-wrap items-center justify-between gap-2 text-xs">
        <div>
          <span className="text-slate-500">Resultado económico real: </span>
          <strong
            className={`tabular-nums ${
              summary.realizedResult < 0 ? 'text-rose-700' : 'text-emerald-700'
            }`}
          >
            {formatErpMoney(summary.realizedResult, cur)}
          </strong>
        </div>
        <div>
          <span className="text-slate-500">Margen real sobre ingreso reconocido: </span>
          <strong className="text-slate-900 tabular-nums">
            {formatErpMargin(
              summary.realizedMarginPercent,
              summary.hasSufficientDataForRealizedMargin
            )}
          </strong>
        </div>
      </div>
    </div>
  );
};

export const ReportsPage: React.FC<ReportsPageProps> = ({
  onNavigateToModule,
  onNavigateToEntity,
}) => {
  const [catalog, setCatalog] = useState<ReportsCatalogResponse | null>(null);
  const [isLoadingCatalog, setIsLoadingCatalog] = useState<boolean>(true);
  const [catalogError, setCatalogError] = useState<string | null>(null);

  const [selectedFamily, setSelectedFamily] = useState<ReportFamilyKey>('comercial');
  const [filters, setFilters] = useState<ReportFilterState>(INITIAL_FILTERS);
  const [searchDraft, setSearchDraft] = useState<string>('');

  const [isLoadingReport, setIsLoadingReport] = useState<boolean>(false);
  const [reportError, setReportError] = useState<string | null>(null);
  const [refreshCounter, setRefreshCounter] = useState<number>(0);

  const [commercialData, setCommercialData] = useState<CommercialReportResponse | null>(null);
  const [vacanciesData, setVacanciesData] = useState<VacanciesRecruitmentReportResponse | null>(null);
  const [interviewsData, setInterviewsData] = useState<InterviewsSelectionReportResponse | null>(null);
  const [decisionsData, setDecisionsData] = useState<ClientDecisionsBpmReportResponse | null>(null);
  const [erpData, setErpData] = useState<EconomicErpReportResponse | null>(null);

  const [isExportingCsv, setIsExportingCsv] = useState<boolean>(false);
  const [csvFeedback, setCsvFeedback] = useState<CsvDownloadSummary | null>(null);
  const [csvError, setCsvError] = useState<string | null>(null);

  const loadCatalog = useCallback(async () => {
    setIsLoadingCatalog(true);
    setCatalogError(null);
    try {
      const cat = await fetchReportsCatalog();
      setCatalog(cat);
      setSelectedFamily(current => cat.families.some(family => family.key === current)
        ? current : cat.families[0]?.key ?? current);
      setFilters(current => ({ ...current, contractId: cat.contracts?.length ? current.contractId : '', page: 1 }));
    } catch (err: any) {
      setCatalogError(
        err?.message || 'No fue posible cargar el catálogo de reportes desde PostgreSQL.'
      );
    } finally {
      setIsLoadingCatalog(false);
    }
  }, []);

  useEffect(() => {
    loadCatalog();
  }, [loadCatalog]);

  const activeFamilyDescriptor: ReportFamilyDescriptor | undefined = useMemo(
    () => catalog?.families.find((f) => f.key === selectedFamily),
    [catalog, selectedFamily]
  );

  const supportsFilter = useCallback(
    (key: ReportFilterKey): boolean => {
      if (key === 'contractId' && !hasPermission('Reports.Commercial')) return false;
      if (!activeFamilyDescriptor) return true;
      return activeFamilyDescriptor.supportedFilters.includes(key);
    },
    [activeFamilyDescriptor]
  );

  const handleSelectFamily = useCallback(
    (nextKey: ReportFamilyKey) => {
      if (nextKey === selectedFamily) return;
      const nextDescriptor = catalog?.families.find((f) => f.key === nextKey);
      if (!nextDescriptor) return;
      const allowed = new Set<ReportFilterKey>(nextDescriptor?.supportedFilters ?? []);

      setCsvFeedback(null);
      setCsvError(null);
      setReportError(null);
      setSelectedFamily(nextKey);

      setFilters((prev) => ({
        ...prev,
        clientId: allowed.has('clientId') ? prev.clientId : '',
        contractId: allowed.has('contractId') ? '' : '',
        serviceId: allowed.has('serviceId') ? prev.serviceId : '',
        jobPositionId: allowed.has('jobPositionId') ? prev.jobPositionId : '',
        responsible: allowed.has('responsible') ? prev.responsible : '',
        status: '',
        priority: allowed.has('priority') ? prev.priority : '',
        currency: allowed.has('currency') ? prev.currency : '',
        page: 1,
      }));
    },
    [catalog, selectedFamily]
  );

  useEffect(() => {
    let isCancelled = false;

    const loadActiveReport = async () => {
      if (!activeFamilyDescriptor || isLoadingCatalog || catalogError) return;
      if (filters.dateFrom && filters.dateTo && filters.dateFrom > filters.dateTo) {
        setReportError(
          "El rango de fechas es inválido: la fecha 'Desde' no puede ser posterior a la fecha 'Hasta'."
        );
        return;
      }

      setIsLoadingReport(true);
      setReportError(null);

      try {
        switch (selectedFamily) {
          case 'comercial': {
            const res = await fetchCommercialReport(filters);
            if (!isCancelled) setCommercialData(res);
            break;
          }
          case 'vacantes-reclutamiento': {
            const res = await fetchVacanciesRecruitmentReport(filters);
            if (!isCancelled) setVacanciesData(res);
            break;
          }
          case 'entrevistas-seleccion': {
            const res = await fetchInterviewsSelectionReport(filters);
            if (!isCancelled) setInterviewsData(res);
            break;
          }
          case 'decisiones-bpm': {
            const res = await fetchClientDecisionsBpmReport(filters);
            if (!isCancelled) setDecisionsData(res);
            break;
          }
          case 'economico-erp': {
            const res = await fetchEconomicErpReport(filters);
            if (!isCancelled) setErpData(res);
            break;
          }
        }
      } catch (err: any) {
        if (!isCancelled) {
          setReportError(
            err?.message || 'Ocurrió un error al consultar el reporte en PostgreSQL.'
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoadingReport(false);
        }
      }
    };

    loadActiveReport();
    return () => {
      isCancelled = true;
    };
  }, [selectedFamily, filters, refreshCounter, activeFamilyDescriptor, isLoadingCatalog, catalogError]);

  const handleOriginNavigation = useCallback(
    (link: ReportOriginLink) => {
      onNavigateToEntity(link.module, link.entityType, link.entityId);
    },
    [onNavigateToEntity]
  );

  const handleResetFilters = useCallback(() => {
    setSearchDraft('');
    setCsvFeedback(null);
    setCsvError(null);
    setReportError(null);
    setFilters((prev) => ({
      ...INITIAL_FILTERS,
      pageSize: prev.pageSize,
    }));
  }, []);

  const handleApplySearch = useCallback(
    (e: React.FormEvent) => {
      e.preventDefault();
      setFilters((prev) => ({ ...prev, search: searchDraft.trim(), page: 1 }));
    },
    [searchDraft]
  );

  const handleExportCsv = useCallback(async () => {
    if (!hasPermission('Reports.Export') || !activeFamilyDescriptor) return;
    setIsExportingCsv(true);
    setCsvFeedback(null);
    setCsvError(null);
    try {
      const result = await downloadReportCsv(selectedFamily, filters);
      setCsvFeedback(result);
    } catch (err: any) {
      setCsvError(err?.message || 'Error al generar el archivo CSV.');
    } finally {
      setIsExportingCsv(false);
    }
  }, [selectedFamily, filters, activeFamilyDescriptor]);

  const hasActiveFilters = Boolean(
    filters.search ||
      filters.clientId ||
      filters.serviceId ||
      filters.contractId ||
      filters.jobPositionId ||
      filters.responsible ||
      filters.status ||
      filters.priority ||
      filters.currency ||
      filters.dateFrom ||
      filters.dateTo
  );

  // Opciones dinámicas filtradas en cascada por cliente / contrato
  const filteredContractOptions = useMemo(() => {
    if (!catalog) return [];
    return filters.clientId
      ? (catalog.contracts ?? []).filter((c) => String(c.clientId) === filters.clientId)
      : catalog.contracts ?? [];
  }, [catalog, filters.clientId]);

  const filteredServiceOptions = useMemo(() => {
    if (!catalog) return [];
    return catalog.services.filter((s) => {
      if (filters.clientId && String(s.clientId) !== filters.clientId) return false;
      if (filters.contractId && String(s.contractId) !== filters.contractId) return false;
      return true;
    });
  }, [catalog, filters.clientId, filters.contractId]);

  const filteredVacancyOptions = useMemo(() => {
    if (!catalog) return [];
    return catalog.vacancies.filter((v) => {
      if (filters.clientId && String(v.clientId) !== filters.clientId) return false;
      if (filters.serviceId && String(v.serviceId ?? '') !== filters.serviceId) return false;
      return true;
    });
  }, [catalog, filters.clientId, filters.serviceId]);

  const currentComposition: ReportDataComposition | null = useMemo(() => {
    switch (selectedFamily) {
      case 'comercial':
        return commercialData?.dataComposition ?? null;
      case 'vacantes-reclutamiento':
        return vacanciesData?.dataComposition ?? null;
      case 'entrevistas-seleccion':
        return interviewsData?.dataComposition ?? null;
      case 'decisiones-bpm':
        return decisionsData?.dataComposition ?? null;
      case 'economico-erp':
        return erpData?.dataComposition ?? null;
    }
  }, [
    selectedFamily,
    commercialData,
    vacanciesData,
    interviewsData,
    decisionsData,
    erpData,
  ]);

  const currentGeneratedAt: string = useMemo(() => {
    switch (selectedFamily) {
      case 'comercial':
        return commercialData?.generatedAtNaturalCr ?? '';
      case 'vacantes-reclutamiento':
        return vacanciesData?.generatedAtNaturalCr ?? '';
      case 'entrevistas-seleccion':
        return interviewsData?.generatedAtNaturalCr ?? '';
      case 'decisiones-bpm':
        return decisionsData?.generatedAtNaturalCr ?? '';
      case 'economico-erp':
        return erpData?.generatedAtNaturalCr ?? '';
    }
  }, [
    selectedFamily,
    commercialData,
    vacanciesData,
    interviewsData,
    decisionsData,
    erpData,
  ]);

  if (isLoadingCatalog && !catalog) {
    return (
      <div className="p-6 lg:p-8 space-y-6">
        <div className="bg-white rounded-2xl border border-slate-200 p-8 animate-pulse space-y-4">
          <div className="h-6 bg-slate-200 rounded w-1/3" />
          <div className="h-4 bg-slate-100 rounded w-2/3" />
          <div className="grid grid-cols-1 md:grid-cols-5 gap-3 pt-2">
            {[1, 2, 3, 4, 5].map((n) => (
              <div key={n} className="h-24 bg-slate-100 rounded-xl" />
            ))}
          </div>
        </div>
      </div>
    );
  }

  if (catalogError && !catalog) {
    return (
      <div className="p-6 lg:p-8">
        <div
          data-testid="reports-catalog-error"
          className="bg-rose-50 border border-rose-200 rounded-2xl p-6 text-rose-900 space-y-3"
        >
          <h2 className="text-lg font-bold">
            No se pudo conectar con el servicio de Reportes Gerenciales
          </h2>
          <p className="text-sm text-rose-800">{catalogError}</p>
          <button
            type="button"
            onClick={loadCatalog}
            className="px-4 py-2 rounded-xl bg-rose-700 text-white text-xs font-semibold hover:bg-rose-800"
          >
            Reintentar conexión
          </button>
        </div>
      </div>
    );
  }

  const familyStatusOptions =
    catalog?.statusesByFamily[selectedFamily] ?? [];

  const renderEmptyRowsState = (message: string) => (
    <div
      data-testid="report-empty-state"
      className="py-12 px-6 text-center bg-white"
    >
      <div className="mx-auto w-12 h-12 rounded-2xl bg-slate-100 text-slate-500 flex items-center justify-center mb-3 font-bold">
        0
      </div>
      <h4 className="text-sm font-bold text-slate-900">
        Sin registros para los criterios seleccionados
      </h4>
      <p className="text-xs text-slate-500 max-w-md mx-auto mt-1">{message}</p>
      {hasActiveFilters && (
        <button
          type="button"
          onClick={handleResetFilters}
          className="mt-4 inline-flex items-center px-3.5 py-1.5 rounded-xl text-xs font-semibold bg-violet-600 text-white hover:bg-violet-700"
        >
          Restablecer filtros del reporte
        </button>
      )}
    </div>
  );

  return (
    <div className="p-4 sm:p-6 lg:p-8 space-y-6 max-w-[1600px] mx-auto">
      {/* =====================================================================
          ENCABEZADO EJECUTIVO Y ACCIONES PRINCIPALES
          ===================================================================== */}
      <section className="bg-gradient-to-r from-[#090A1A] via-[#131636] to-[#1E1B4B] rounded-2xl p-6 text-white shadow-md border border-indigo-950/60">
        <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
          <div className="space-y-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-bold uppercase tracking-wider bg-violet-500/25 text-violet-200 border border-violet-400/30">
                Bloque 6B · Reportes Gerenciales Integrados
              </span>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-sky-500/20 text-sky-200 border border-sky-400/30">
                PostgreSQL 16 en vivo
              </span>
              {currentComposition && (
                <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-amber-400/20 text-amber-200 border border-amber-300/30">
                  {currentComposition.classificationBadgeLabel}
                </span>
              )}
            </div>
            <h1 className="text-xl sm:text-2xl font-bold tracking-tight">
              Centro de Reportes Gerenciales y Trazabilidad Operativa
            </h1>
            <p className="text-xs sm:text-sm text-slate-300 max-w-3xl">
              Consultas consolidadas de solo lectura sobre CRM, Reclutamiento, Entrevistas,
              Decisiones BPM y Economía ERP con filtros contextuales y exportación CSV UTF-8.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5 shrink-0">
            <button
              type="button"
              data-testid="btn-refresh-report"
              disabled={isLoadingReport}
              onClick={() => {
                loadCatalog();
                setRefreshCounter((c) => c + 1);
              }}
              className="inline-flex items-center gap-2 px-3.5 py-2 rounded-xl text-xs font-semibold bg-white/10 hover:bg-white/20 text-white border border-white/20 transition-colors disabled:opacity-50"
            >
              <span>{isLoadingReport ? 'Actualizando…' : 'Actualizar datos'}</span>
            </button>

            {hasPermission('Reports.Export') && <button
              type="button"
              data-testid="btn-export-csv"
              disabled={isExportingCsv || isLoadingReport || !activeFamilyDescriptor}
              onClick={handleExportCsv}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-xl text-xs font-bold bg-gradient-to-r from-violet-600 to-sky-600 hover:from-violet-500 hover:to-sky-500 text-white shadow-sm transition-all disabled:opacity-50"
            >
              <span>
                {isExportingCsv ? 'Generando CSV…' : 'Exportar CSV filtrado'}
              </span>
            </button>}
          </div>
        </div>

        {/* Avisos transparentes de gobernanza, acceso y Metabase */}
        <div className="mt-4 pt-3.5 border-t border-white/10 grid grid-cols-1 md:grid-cols-3 gap-2.5 text-[11px] text-slate-300">
          <div className="bg-white/5 rounded-xl px-3 py-2 border border-white/10">
            <strong className="text-amber-200">Control de acceso actual: </strong>
            {catalog?.authenticationLimitationNotice}
          </div>
          <div className="bg-white/5 rounded-xl px-3 py-2 border border-white/10">
            <strong className="text-sky-200">Protección de privacidad (PII): </strong>
            {catalog?.privacyAndPiiNotice}
          </div>
          <div className="bg-white/5 rounded-xl px-3 py-2 border border-white/10">
            <strong className="text-violet-200">Convivencia analítica BTI29: </strong>
            {catalog?.metabaseComplementaryNotice}
          </div>
        </div>
      </section>

      {/* Confirmación / Error de exportación CSV */}
      {csvFeedback && (
        <div
          data-testid="csv-export-success-banner"
          className="bg-emerald-50 border border-emerald-200 rounded-xl px-4 py-3 flex flex-wrap items-center justify-between gap-2 text-xs text-emerald-900"
        >
          <div>
            <strong>Exportación CSV completada:</strong>{' '}
            <code className="font-mono bg-white px-1.5 py-0.5 rounded border border-emerald-200">
              {csvFeedback.fileName}
            </code>{' '}
            con <strong>{csvFeedback.exportedRows}</strong> fila(s) en codificación UTF-8 con
            BOM compatible con Microsoft Excel.
          </div>
          <button
            type="button"
            onClick={() => setCsvFeedback(null)}
            className="text-emerald-700 hover:text-emerald-900 font-semibold"
          >
            Cerrar
          </button>
        </div>
      )}

      {csvError && (
        <div className="bg-rose-50 border border-rose-200 rounded-xl px-4 py-3 text-xs text-rose-800 flex items-center justify-between">
          <span>
            <strong>Error en exportación CSV:</strong> {csvError}
          </span>
          <button
            type="button"
            onClick={() => setCsvError(null)}
            className="font-semibold underline"
          >
            Cerrar
          </button>
        </div>
      )}

      {/* =====================================================================
          CATÁLOGO Y SELECTOR DE LAS 5 FAMILIAS DE REPORTES
          ===================================================================== */}
      <section aria-label="Catálogo de familias de reportes">
        <div className="flex items-center justify-between mb-2.5">
          <h2 className="text-xs font-bold uppercase tracking-wider text-slate-500">
            Catálogo de Familias de Reportes ({catalog?.families.length ?? 5})
          </h2>
          {currentGeneratedAt && (
            <span className="text-xs text-slate-500">
              Última lectura PostgreSQL: <strong className="text-slate-700">{currentGeneratedAt}</strong>
            </span>
          )}
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-5 gap-3">
          {catalog?.families.map((fam) => {
            const isSelected = fam.key === selectedFamily;
            return (
              <button
                key={fam.key}
                type="button"
                data-testid={`family-card-${fam.key}`}
                onClick={() => handleSelectFamily(fam.key)}
                className={`text-left rounded-2xl p-4 border transition-all flex flex-col justify-between ${
                  isSelected
                    ? 'bg-white border-violet-600 ring-2 ring-violet-500/20 shadow-md'
                    : 'bg-white border-slate-200 hover:border-slate-300 hover:bg-slate-50/50 shadow-sm'
                }`}
              >
                <div>
                  <div className="flex items-center justify-between gap-2 mb-1.5">
                    <span
                      className={`px-2 py-0.5 rounded-md text-[10px] font-bold tracking-wide ${
                        isSelected
                          ? 'bg-violet-600 text-white'
                          : 'bg-slate-100 text-slate-600'
                      }`}
                    >
                      {fam.code}
                    </span>
                    <span className="text-[10px] font-medium text-slate-400 truncate">
                      {fam.sourceTables.length} tablas SQL
                    </span>
                  </div>
                  <div className="text-sm font-bold text-slate-900 leading-snug">
                    {fam.shortTitle}
                  </div>
                  <p className="text-[11px] text-slate-500 mt-1 line-clamp-3">
                    {fam.description}
                  </p>
                </div>
                <div className="mt-3 pt-2 border-t border-slate-100 text-[10px] font-semibold text-sky-700">
                  {fam.category}
                </div>
              </button>
            );
          })}
        </div>
      </section>

      {/* =====================================================================
          PANEL DE FILTROS DINÁMICOS CONTEXTUALES (SOLO FILTROS APLICABLES)
          ===================================================================== */}
      <section
        data-testid="report-dynamic-filters"
        className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm space-y-4"
      >
        <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2">
          <div>
            <h2 className="text-sm font-bold text-slate-900">
              {activeFamilyDescriptor?.title ?? 'Filtros del reporte'}
            </h2>
            <p className="text-xs text-slate-500">
              Solo se despliegan los filtros pertinentes para la familia seleccionada.{' '}
              {currentComposition?.governanceNotice}
            </p>
          </div>
          {hasActiveFilters && (
            <button
              type="button"
              data-testid="btn-clear-filters"
              onClick={handleResetFilters}
              className="self-start sm:self-auto px-3 py-1.5 rounded-xl text-xs font-semibold text-violet-700 bg-violet-50 hover:bg-violet-100 border border-violet-200"
            >
              Limpiar filtros activos
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 xl:grid-cols-5 gap-3">
          {supportsFilter('search') && (
            <form onSubmit={handleApplySearch} className="sm:col-span-2 lg:col-span-1">
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Búsqueda rápida
              </label>
              <div className="flex gap-1.5">
                <input
                  type="text"
                  data-testid="filter-search"
                  value={searchDraft}
                  onChange={(e) => {
                    setSearchDraft(e.target.value);
                    if (e.target.value === '') {
                      setFilters((prev) => ({ ...prev, search: '', page: 1 }));
                    }
                  }}
                  placeholder="Código, cliente, título…"
                  className="w-full rounded-xl border border-slate-300 px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
                />
                <button
                  type="submit"
                  className="px-2.5 py-1.5 rounded-xl bg-slate-900 text-white text-xs font-semibold hover:bg-slate-800"
                >
                  Ir
                </button>
              </div>
            </form>
          )}

          {supportsFilter('clientId') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Cliente
              </label>
              <select
                data-testid="filter-client"
                value={filters.clientId}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    clientId: e.target.value,
                    contractId: '',
                    serviceId: '',
                    jobPositionId: '',
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todos los clientes</option>
                {catalog?.clients.map((c) => (
                  <option key={c.id} value={String(c.id)}>
                    {c.clientCode} · {c.name}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('contractId') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Contrato
              </label>
              <select
                data-testid="filter-contract"
                value={filters.contractId}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    contractId: e.target.value,
                    serviceId: '',
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todos los contratos</option>
                {filteredContractOptions.map((ct) => (
                  <option key={ct.id} value={String(ct.id)}>
                    {ct.contractNumber} ({ct.currency}) · {ct.clientName}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('serviceId') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Servicio contratado
              </label>
              <select
                data-testid="filter-service"
                value={filters.serviceId}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    serviceId: e.target.value,
                    jobPositionId: '',
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todos los servicios</option>
                {filteredServiceOptions.map((s) => (
                  <option key={s.id} value={String(s.id)}>
                    {s.serviceCode} · {s.catalogName}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('jobPositionId') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Vacante
              </label>
              <select
                data-testid="filter-vacancy"
                value={filters.jobPositionId}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    jobPositionId: e.target.value,
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todas las vacantes</option>
                {filteredVacancyOptions.map((v) => (
                  <option key={v.id} value={String(v.id)}>
                    {v.jobCode} · {v.title}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('responsible') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Responsable
              </label>
              <select
                data-testid="filter-responsible"
                value={filters.responsible}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    responsible: e.target.value,
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todos los responsables</option>
                {catalog?.responsibles.map((resp) => (
                  <option key={resp} value={resp}>
                    {resp}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('status') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Estado
              </label>
              <select
                data-testid="filter-status"
                value={filters.status}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    status: e.target.value,
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todos los estados</option>
                {familyStatusOptions.map((st) => (
                  <option key={st.code} value={st.code}>
                    {st.label}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('priority') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Prioridad
              </label>
              <select
                data-testid="filter-priority"
                value={filters.priority}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    priority: e.target.value,
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">Todas las prioridades</option>
                {catalog?.priorities.map((pr) => (
                  <option key={pr.code} value={pr.code}>
                    {pr.label}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('currency') && (
            <div>
              <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                Moneda
              </label>
              <select
                data-testid="filter-currency"
                value={filters.currency}
                onChange={(e) =>
                  setFilters((prev) => ({
                    ...prev,
                    currency: e.target.value,
                    page: 1,
                  }))
                }
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              >
                <option value="">CRC y USD (separadas)</option>
                {catalog?.currencies.map((cur) => (
                  <option key={cur.code} value={cur.code}>
                    {cur.label}
                  </option>
                ))}
              </select>
            </div>
          )}

          {supportsFilter('dateRange') && (
            <>
              <div>
                <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                  Desde ({activeFamilyDescriptor?.dateFilterLabel ?? 'Fecha CR'})
                </label>
                <input
                  type="date"
                  data-testid="filter-date-from"
                  value={filters.dateFrom}
                  onChange={(e) =>
                    setFilters((prev) => ({
                      ...prev,
                      dateFrom: e.target.value,
                      page: 1,
                    }))
                  }
                  className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold text-slate-600 mb-1">
                  Hasta ({activeFamilyDescriptor?.dateFilterLabel ?? 'Fecha CR'})
                </label>
                <input
                  type="date"
                  data-testid="filter-date-to"
                  value={filters.dateTo}
                  onChange={(e) =>
                    setFilters((prev) => ({
                      ...prev,
                      dateTo: e.target.value,
                      page: 1,
                    }))
                  }
                  className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
                />
              </div>
            </>
          )}
        </div>
      </section>

      {/* Estado de error del reporte */}
      {reportError && (
        <div
          data-testid="report-query-error"
          className="bg-rose-50 border border-rose-200 rounded-2xl p-5 text-rose-900 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3"
        >
          <div className="space-y-0.5">
            <div className="text-sm font-bold">No se pudo ejecutar la consulta del reporte</div>
            <div className="text-xs text-rose-800">{reportError}</div>
          </div>
          <div className="flex items-center gap-2">
            {hasActiveFilters && (
              <button
                type="button"
                onClick={handleResetFilters}
                className="px-3 py-1.5 rounded-xl bg-white border border-rose-300 text-xs font-semibold text-rose-800 hover:bg-rose-100"
              >
                Restablecer filtros
              </button>
            )}
            <button
              type="button"
              onClick={() => setRefreshCounter((c) => c + 1)}
              className="px-3.5 py-1.5 rounded-xl bg-rose-700 text-white text-xs font-semibold hover:bg-rose-800"
            >
              Reintentar
            </button>
          </div>
        </div>
      )}

      {/* Indicador de carga no intrusivo */}
      {isLoadingReport && (
        <div className="bg-sky-50 border border-sky-200 rounded-xl px-4 py-2.5 text-xs text-sky-900 flex items-center gap-2">
          <span className="inline-block w-2 h-2 rounded-full bg-sky-600 animate-ping" />
          <span>Consultando registros filtrados directamente en PostgreSQL…</span>
        </div>
      )}

      {/* =====================================================================
          CONTENIDO ESPECÍFICO DE LA FAMILIA A: COMERCIAL Y CONTRATOS
          ===================================================================== */}
      {selectedFamily === 'comercial' && commercialData && !reportError && (
        <div data-testid="report-section-comercial" className="space-y-5">
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-5 gap-3.5">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">Clientes en alcance</div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {commercialData.summary.totalClientsInScopeCount}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {commercialData.summary.activeClientsCount} activos ·{' '}
                {commercialData.summary.inactiveClientsCount} inactivos
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">
                Oportunidades comerciales
              </div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {commercialData.summary.totalOpportunitiesCount}
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                <span className="text-sky-700 font-semibold">
                  {commercialData.summary.openOpportunitiesCount} abiertas
                </span>{' '}
                ·{' '}
                <span className="text-emerald-700 font-semibold">
                  {commercialData.summary.wonOpportunitiesCount} ganadas
                </span>{' '}
                ·{' '}
                <span className="text-rose-700 font-semibold">
                  {commercialData.summary.lostOpportunitiesCount} perdidas
                </span>
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-violet-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-violet-800">
                Contratos aceptados (CRC)
              </div>
              <div className="text-lg font-bold text-slate-900 tabular-nums mt-1">
                {formatErpMoney(commercialData.summary.contractedValueCrc, 'CRC')}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {commercialData.summary.acceptedContractsCount} contrato(s) aceptado(s) totales ·{' '}
                {commercialData.summary.pendingOrDraftContractsCount} en borrador/pendiente
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-sky-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-sky-800">
                Contratos aceptados (USD)
              </div>
              <div className="text-lg font-bold text-slate-900 tabular-nums mt-1">
                {formatErpMoney(commercialData.summary.contractedValueUsd, 'USD')}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Pipeline abierto USD:{' '}
                {formatErpMoney(commercialData.summary.openPipelineUsd, 'USD')}
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">
                Servicios contratados
              </div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {commercialData.summary.totalContractedServicesCount}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {commercialData.summary.activeOrExecutionServicesCount} activos/en ejecución ·{' '}
                {commercialData.summary.pendingActivationServicesCount} pendientes
              </div>
            </div>
          </div>

          <div className="bg-amber-50/70 border border-amber-200 rounded-xl px-4 py-2.5 text-xs text-amber-900">
            <strong>Regla de integridad comercial:</strong>{' '}
            {commercialData.commercialGovernanceRule}
          </div>

          {/* Subtablas: Oportunidades por etapa/estado y Servicios por cliente */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
                Oportunidades por etapa y estado
              </h3>
              {commercialData.opportunitiesByStageAndStatus.length === 0 ? (
                <p className="text-xs text-slate-500 py-4">
                  Sin oportunidades comerciales en el filtro actual.
                </p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-xs">
                    <thead>
                      <tr className="border-b border-slate-200 text-left text-slate-500">
                        <th className="py-2 pr-2">Etapa</th>
                        <th className="py-2 px-2">Estado</th>
                        <th className="py-2 px-2 text-right">Cant.</th>
                        <th className="py-2 px-2 text-right">Estimado CRC</th>
                        <th className="py-2 pl-2 text-right">Estimado USD</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {commercialData.opportunitiesByStageAndStatus.map((st) => (
                        <tr key={`${st.stageCode}-${st.statusCode}`}>
                          <td className="py-2 pr-2 font-medium text-slate-800">
                            {st.stageLabel}
                          </td>
                          <td className="py-2 px-2">
                            <span
                              className={`inline-flex px-2 py-0.5 rounded-full text-[11px] font-semibold border ${getOpportunityStatusBadge(
                                st.statusCode
                              )}`}
                            >
                              {st.statusLabel}
                            </span>
                          </td>
                          <td className="py-2 px-2 text-right font-bold tabular-nums">
                            {st.opportunitiesCount}
                          </td>
                          <td className="py-2 px-2 text-right tabular-nums">
                            {formatErpMoney(st.estimatedAmountCrc, 'CRC')}
                          </td>
                          <td className="py-2 pl-2 text-right tabular-nums">
                            {formatErpMoney(st.estimatedAmountUsd, 'USD')}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
                Valor contratado y servicios por cliente
              </h3>
              {commercialData.clientSummaries.length === 0 ? (
                <p className="text-xs text-slate-500 py-4">
                  Sin clientes en el filtro actual.
                </p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-xs">
                    <thead>
                      <tr className="border-b border-slate-200 text-left text-slate-500">
                        <th className="py-2 pr-2">Cliente</th>
                        <th className="py-2 px-2 text-center">Contratos</th>
                        <th className="py-2 px-2 text-right">Contratado CRC</th>
                        <th className="py-2 px-2 text-right">Contratado USD</th>
                        <th className="py-2 pl-2">Servicios contratados</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {commercialData.clientSummaries.map((cs) => (
                        <tr key={cs.clientId}>
                          <td className="py-2 pr-2">
                            <button
                              type="button"
                              onClick={() => handleOriginNavigation(cs.clientLink)}
                              className="font-semibold text-slate-900 hover:text-violet-700 text-left"
                            >
                              {cs.clientName}
                            </button>
                            <div className="text-[11px] text-slate-400">
                              {cs.clientCode} · {cs.industry}
                            </div>
                          </td>
                          <td className="py-2 px-2 text-center font-bold tabular-nums">
                            {cs.acceptedContractsCount}
                          </td>
                          <td className="py-2 px-2 text-right tabular-nums">
                            {formatErpMoney(cs.contractedValueCrc, 'CRC')}
                          </td>
                          <td className="py-2 px-2 text-right tabular-nums">
                            {formatErpMoney(cs.contractedValueUsd, 'USD')}
                          </td>
                          <td className="py-2 pl-2 text-[11px] text-slate-600">
                            {cs.contractedServicesSummary.length > 0
                              ? cs.contractedServicesSummary.join(' · ')
                              : 'Sin servicios activados'}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>

          {/* Tabla principal comercial */}
          <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-sm font-bold text-slate-900">
                Detalle de registros comerciales, contratos y servicios
              </h3>
              <span className="text-xs text-slate-500">
                {commercialData.pagination.totalFilteredCount} registro(s)
              </span>
            </div>
            {commercialData.items.length === 0 ? (
              renderEmptyRowsState(
                'Ningún expediente comercial coincide con los filtros aplicados.'
              )
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
                    <tr>
                      <th className="py-3 px-4 text-left">Cliente</th>
                      <th className="py-3 px-3 text-left">Oportunidad y Etapa</th>
                      <th className="py-3 px-3 text-right">Monto Oportunidad</th>
                      <th className="py-3 px-3 text-left">Contrato / Valor Aceptado</th>
                      <th className="py-3 px-3 text-left">Servicio Contratado</th>
                      <th className="py-3 px-3 text-left">Responsable / Fecha</th>
                      <th className="py-3 px-3 text-center">Origen datos</th>
                      <th className="py-3 px-4 text-right">Expediente origen</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {commercialData.items.map((row) => (
                      <tr key={row.rowKey} className="hover:bg-slate-50/70">
                        <td className="py-3 px-4">
                          <div className="font-bold text-slate-900">{row.clientName}</div>
                          <div className="text-[11px] text-slate-500">
                            {row.clientCode} · {row.industry}
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          {row.opportunityCode ? (
                            <>
                              <div className="font-semibold text-slate-900">
                                {row.opportunityCode} · {row.opportunityTitle}
                              </div>
                              <div className="flex flex-wrap items-center gap-1.5 mt-1">
                                <span
                                  className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getOpportunityStatusBadge(
                                    row.opportunityStatusCode
                                  )}`}
                                >
                                  {row.opportunityStatusLabel}
                                </span>
                                <span className="text-[11px] text-slate-500">
                                  {row.opportunityStageLabel} ({row.probabilityPercent}%)
                                </span>
                              </div>
                            </>
                          ) : (
                            <span className="text-slate-400 italic">
                              Cliente registrado sin oportunidades comerciales aún
                            </span>
                          )}
                        </td>
                        <td className="py-3 px-3 text-right tabular-nums font-semibold text-slate-800">
                          {row.opportunityCurrency && row.opportunityEstimatedAmount != null
                            ? formatErpMoney(
                                row.opportunityEstimatedAmount,
                                row.opportunityCurrency
                              )
                            : '—'}
                        </td>
                        <td className="py-3 px-3">
                          {row.contractNumber ? (
                            <>
                              <div className="font-semibold text-slate-800">
                                {row.contractNumber} ({row.contractStatusLabel})
                              </div>
                              <div className="text-[11px] text-emerald-700 font-semibold tabular-nums">
                                {row.isContractAccepted
                                  ? formatErpMoney(
                                      row.contractAgreedAmount,
                                      row.contractCurrency || 'CRC'
                                    )
                                  : 'Pendiente de aceptación formal'}
                              </div>
                            </>
                          ) : (
                            <span className="text-slate-400">Sin contrato</span>
                          )}
                        </td>
                        <td className="py-3 px-3">
                          {row.serviceCode ? (
                            <>
                              <div className="font-semibold text-slate-800">
                                {row.serviceCode} · {row.serviceCatalogName}
                              </div>
                              <div className="text-[11px] text-slate-500">
                                {row.serviceStatusLabel}
                              </div>
                            </>
                          ) : (
                            <span className="text-slate-400">Sin servicio activado</span>
                          )}
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-medium text-slate-800">
                            {row.responsibleName}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            {row.referenceDateNaturalCr}
                          </div>
                        </td>
                        <td className="py-3 px-3 text-center">
                          <SyntheticTag isSynthetic={row.isSyntheticData} />
                        </td>
                        <td className="py-3 px-4 text-right">
                          <OriginLinksCell
                            primary={row.primaryOriginLink}
                            related={row.relatedLinks}
                            onNavigate={handleOriginNavigation}
                          />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <PaginationBar
              pagination={commercialData.pagination}
              onPageChange={(p) => setFilters((prev) => ({ ...prev, page: p }))}
              onPageSizeChange={(sz) =>
                setFilters((prev) => ({ ...prev, pageSize: sz, page: 1 }))
              }
            />
          </div>
        </div>
      )}

      {/* =====================================================================
          CONTENIDO ESPECÍFICO DE LA FAMILIA B: VACANTES Y RECLUTAMIENTO
          ===================================================================== */}
      {selectedFamily === 'vacantes-reclutamiento' && vacanciesData && !reportError && (
        <div data-testid="report-section-vacantes" className="space-y-5">
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-5 gap-3.5">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">Vacantes filtradas</div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {vacanciesData.summary.totalVacanciesCount}
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                <span className="text-emerald-700 font-semibold">
                  {vacanciesData.summary.openProcessVacanciesCount} abiertas
                </span>{' '}
                ({vacanciesData.summary.activeVacanciesCount} activas,{' '}
                {vacanciesData.summary.inEvaluationVacanciesCount} en eval.)
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-violet-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-violet-800">
                Plazas configuradas vs. disponibles
              </div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {vacanciesData.summary.availableUncoveredPlazasCount}{' '}
                <span className="text-xs font-normal text-slate-500">
                  disponibles de {vacanciesData.summary.totalConfiguredPlazasCount}
                </span>
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                En vacantes abiertas: {vacanciesData.summary.openVacanciesConfiguredPlazasCount}{' '}
                plaza(s) totales
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-sky-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-sky-800">
                Postulaciones vs. candidatos únicos
              </div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {vacanciesData.summary.totalApplicationsCount}{' '}
                <span className="text-xs font-normal text-slate-500">postulaciones</span>
              </div>
              <div className="text-[11px] text-sky-800 font-semibold mt-1">
                {vacanciesData.summary.uniqueCandidatesInApplicationsCount} candidato(s) único(s)
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">Procesos cerrados</div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {vacanciesData.summary.closedOrCancelledProcessesCount}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {vacanciesData.summary.closedVacanciesCount} cerradas ·{' '}
                {vacanciesData.summary.cancelledVacanciesCount} canceladas
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">
                Contrataciones formales y plazos
              </div>
              <div className="text-2xl font-bold text-emerald-700 tabular-nums mt-1">
                {vacanciesData.summary.formalHiresCount}{' '}
                <span className="text-xs font-normal text-slate-500">contratados</span>
              </div>
              <div className="text-[11px] text-rose-700 font-semibold mt-1">
                {vacanciesData.summary.overdueTargetVacanciesCount} vacante(s) con objetivo vencido
              </div>
            </div>
          </div>

          <div className="bg-violet-50/70 border border-violet-200 rounded-xl px-4 py-2.5 text-xs text-violet-950">
            <strong>Regla de conteo de reclutamiento:</strong>{' '}
            {vacanciesData.distinctionGovernanceRule}
          </div>

          {/* Subtablas: Candidatos por etapa y Vacantes por cliente */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
                Distribución de postulaciones y candidatos únicos por etapa
              </h3>
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead>
                    <tr className="border-b border-slate-200 text-left text-slate-500">
                      <th className="py-2 pr-2">Etapa del embudo</th>
                      <th className="py-2 px-2 text-right">Postulaciones</th>
                      <th className="py-2 px-2 text-right">Candidatos únicos</th>
                      <th className="py-2 pl-2 text-right">Participación</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {vacanciesData.candidatesByStage.map((st) => (
                      <tr key={st.stageCode}>
                        <td className="py-1.5 pr-2 font-medium text-slate-800">
                          {st.orderIndex}. {st.stageLabel}
                        </td>
                        <td className="py-1.5 px-2 text-right font-bold tabular-nums">
                          {st.applicationsCount}
                        </td>
                        <td className="py-1.5 px-2 text-right tabular-nums text-slate-700">
                          {st.uniqueCandidatesCount}
                        </td>
                        <td className="py-1.5 pl-2 text-right tabular-nums text-slate-500">
                          {st.shareOfApplicationsPercent.toFixed(1)}%
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
                Vacantes, plazas disponibles y postulaciones por cliente
              </h3>
              {vacanciesData.vacanciesByClient.length === 0 ? (
                <p className="text-xs text-slate-500 py-4">
                  Sin vacantes para los criterios actuales.
                </p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-xs">
                    <thead>
                      <tr className="border-b border-slate-200 text-left text-slate-500">
                        <th className="py-2 pr-2">Cliente</th>
                        <th className="py-2 px-2 text-right">Abiertas / Total</th>
                        <th className="py-2 px-2 text-right">Plazas disp.</th>
                        <th className="py-2 px-2 text-right">Postulaciones</th>
                        <th className="py-2 pl-2 text-right">Contratados</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {vacanciesData.vacanciesByClient.map((vc) => (
                        <tr key={vc.clientId}>
                          <td className="py-2 pr-2">
                            <button
                              type="button"
                              onClick={() => handleOriginNavigation(vc.clientLink)}
                              className="font-semibold text-slate-900 hover:text-violet-700 text-left"
                            >
                              {vc.clientName}
                            </button>
                            <div className="text-[11px] text-slate-400">{vc.clientCode}</div>
                          </td>
                          <td className="py-2 px-2 text-right tabular-nums font-semibold">
                            {vc.openVacanciesCount} / {vc.totalVacanciesCount}
                          </td>
                          <td className="py-2 px-2 text-right tabular-nums">
                            {vc.availablePlazasCount} de {vc.configuredPlazasCount}
                          </td>
                          <td className="py-2 px-2 text-right tabular-nums">
                            {vc.applicationsCount} ({vc.uniqueCandidatesCount} cand.)
                          </td>
                          <td className="py-2 pl-2 text-right tabular-nums font-bold text-emerald-700">
                            {vc.formalHiresCount}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>

          {/* Tabla principal de vacantes */}
          <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-sm font-bold text-slate-900">
                Catálogo filtrado de vacantes y avance de reclutamiento
              </h3>
              <span className="text-xs text-slate-500">
                {vacanciesData.pagination.totalFilteredCount} vacante(s)
              </span>
            </div>
            {vacanciesData.items.length === 0 ? (
              renderEmptyRowsState(
                'No existen vacantes registradas para la combinación de filtros seleccionada.'
              )
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
                    <tr>
                      <th className="py-3 px-4 text-left">Vacante / Servicio</th>
                      <th className="py-3 px-3 text-left">Cliente</th>
                      <th className="py-3 px-3 text-left">Estado y Prioridad</th>
                      <th className="py-3 px-3 text-left">Responsable y Fechas (CR)</th>
                      <th className="py-3 px-3 text-right">Plazas disp.</th>
                      <th className="py-3 px-3 text-left">Postulaciones y etapas</th>
                      <th className="py-3 px-3 text-center">Origen datos</th>
                      <th className="py-3 px-4 text-right">Expediente origen</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {vacanciesData.items.map((row) => (
                      <tr key={row.jobPositionId} className="hover:bg-slate-50/70">
                        <td className="py-3 px-4">
                          <div className="font-bold text-slate-900">
                            {row.jobCode} · {row.title}
                          </div>
                          <div className="text-[11px] text-slate-500 mt-0.5">
                            {row.serviceCode
                              ? `Servicio ${row.serviceCode}`
                              : 'Línea base BTI29 (sin orden vinculada)'}
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">{row.clientName}</div>
                          <div className="text-[11px] text-slate-400">{row.clientCode}</div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="flex flex-wrap gap-1">
                            <span
                              className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getVacancyStatusBadge(
                                row.statusCode
                              )}`}
                            >
                              {row.statusLabel}
                            </span>
                            <span
                              className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getPriorityBadge(
                                row.priorityCode
                              )}`}
                            >
                              Prioridad {row.priorityLabel}
                            </span>
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">
                            {row.responsibleName}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            Apertura: {row.openedAtIsoCr}
                          </div>
                          <div
                            className={`text-[11px] ${
                              row.isTargetDateOverdue
                                ? 'text-rose-700 font-bold'
                                : 'text-slate-500'
                            }`}
                          >
                            Objetivo: {row.targetFillDateIsoCr ?? 'Sin fecha'}
                            {row.isTargetDateOverdue ? ' (Vencida)' : ''}
                          </div>
                        </td>
                        <td className="py-3 px-3 text-right tabular-nums">
                          <div className="font-bold text-slate-900">
                            {row.availablePlazasCount}{' '}
                            <span className="font-normal text-slate-500">
                              / {row.configuredPlazasCount}
                            </span>
                          </div>
                          <div className="text-[10px] text-slate-400">plazas disp.</div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">
                            {row.totalApplicationsCount} postulaciones ({row.uniqueCandidatesCount}{' '}
                            candidato(s))
                          </div>
                          <div className="text-[11px] text-slate-500 mt-0.5">
                            {row.stageDistributionCompact}
                          </div>
                        </td>
                        <td className="py-3 px-3 text-center">
                          <SyntheticTag isSynthetic={row.isSyntheticData} />
                        </td>
                        <td className="py-3 px-4 text-right">
                          <OriginLinksCell
                            primary={row.primaryOriginLink}
                            related={row.relatedLinks}
                            onNavigate={handleOriginNavigation}
                          />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <PaginationBar
              pagination={vacanciesData.pagination}
              onPageChange={(p) => setFilters((prev) => ({ ...prev, page: p }))}
              onPageSizeChange={(sz) =>
                setFilters((prev) => ({ ...prev, pageSize: sz, page: 1 }))
              }
            />
          </div>
        </div>
      )}

      {/* =====================================================================
          CONTENIDO ESPECÍFICO DE LA FAMILIA C: ENTREVISTAS Y SELECCIÓN
          ===================================================================== */}
      {selectedFamily === 'entrevistas-seleccion' && interviewsData && !reportError && (
        <div data-testid="report-section-entrevistas" className="space-y-5">
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-5 gap-3.5">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">
                Programadas y reprogramadas
              </div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {interviewsData.summary.scheduledPendingCount +
                  interviewsData.summary.rescheduledPendingCount}
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                {interviewsData.summary.scheduledPendingCount} programadas ·{' '}
                {interviewsData.summary.totalWithRescheduleHistoryCount} con reprogramación
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-emerald-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-emerald-800">
                Realizadas vs. canceladas / no asistidas
              </div>
              <div className="text-2xl font-bold text-emerald-800 tabular-nums mt-1">
                {interviewsData.summary.completedCount}{' '}
                <span className="text-xs font-normal text-slate-500">realizadas</span>
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                {interviewsData.summary.cancelledCount} canceladas ·{' '}
                {interviewsData.summary.noShowCount} no asistidas
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-rose-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-rose-800">Entrevistas vencidas</div>
              <div className="text-2xl font-bold text-rose-700 tabular-nums mt-1">
                {interviewsData.summary.overduePendingCount}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {interviewsData.summary.excludedTemporalAnomaliesCount} anomalía(s) temporal(es)
                excluida(s) BPM
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-violet-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-violet-800">
                Evaluaciones manuales
              </div>
              <div className="text-lg font-bold text-slate-900 tabular-nums mt-1">
                {interviewsData.summary.favorableEvaluationsCount} fav. ·{' '}
                {interviewsData.summary.favorableWithObservationsCount} c/obs. ·{' '}
                {interviewsData.summary.unfavorableEvaluationsCount} no fav.
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {interviewsData.summary.pendingManualEvaluationCount} pendiente(s) de cierre
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-sky-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-sky-800">
                Finalistas presentados vs. contratados
              </div>
              <div className="text-2xl font-bold text-sky-900 tabular-nums mt-1">
                {interviewsData.summary.formallyPresentedFinalistsCount}{' '}
                <span className="text-xs font-normal text-slate-500">presentados</span>
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                {interviewsData.summary.finalistStageApplicationsCount} en etapa finalista ·{' '}
                {interviewsData.summary.formalHiresInScopeCount} contratado(s)
              </div>
            </div>
          </div>

          <div className="bg-sky-50/80 border border-sky-200 rounded-xl px-4 py-2.5 text-xs text-sky-950">
            <strong>Gobernanza de selección:</strong>{' '}
            {interviewsData.evaluationGovernanceRule} {interviewsData.piiMinimizationNote}
          </div>

          {/* Subtablas: Evaluaciones manuales y Distribución de postulaciones por etapa */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
                Resultados de evaluación manual (sobre entrevistas realizadas)
              </h3>
              <div className="space-y-2.5">
                {interviewsData.manualEvaluationBreakdown.map((ev) => (
                  <div
                    key={ev.outcomeCode}
                    className="flex items-center justify-between p-2.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs"
                  >
                    <span className="font-semibold text-slate-800">{ev.outcomeLabel}</span>
                    <span className="font-bold text-slate-900 tabular-nums">
                      {ev.interviewsCount} ({ev.shareOfCompletedPercent.toFixed(1)}%)
                    </span>
                  </div>
                ))}
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
                Distribución de postulaciones del alcance por etapa
              </h3>
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-2 text-xs">
                {interviewsData.applicationsStageDistribution.map((st) => (
                  <div
                    key={st.stageCode}
                    className="p-2.5 rounded-xl bg-slate-50 border border-slate-200/80"
                  >
                    <div className="text-[11px] text-slate-500 truncate">{st.stageLabel}</div>
                    <div className="text-base font-bold text-slate-900 tabular-nums mt-0.5">
                      {st.applicationsCount}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </div>

          {/* Tabla principal de entrevistas */}
          <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-sm font-bold text-slate-900">
                Detalle de entrevistas, evaluaciones manuales y trazabilidad
              </h3>
              <span className="text-xs text-slate-500">
                {interviewsData.pagination.totalFilteredCount} entrevista(s)
              </span>
            </div>
            {interviewsData.items.length === 0 ? (
              renderEmptyRowsState(
                'No existen entrevistas registradas para los filtros seleccionados.'
              )
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
                    <tr>
                      <th className="py-3 px-4 text-left">Entrevista / Modalidad</th>
                      <th className="py-3 px-3 text-left">Cliente y Vacante</th>
                      <th className="py-3 px-3 text-left">Candidato (PII minimizada)</th>
                      <th className="py-3 px-3 text-left">Entrevistador y Cita (CR)</th>
                      <th className="py-3 px-3 text-left">Estado</th>
                      <th className="py-3 px-3 text-left">Evaluación manual / Finalista</th>
                      <th className="py-3 px-3 text-center">Origen datos</th>
                      <th className="py-3 px-4 text-right">Expediente origen</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {interviewsData.items.map((row) => (
                      <tr key={row.interviewId} className="hover:bg-slate-50/70">
                        <td className="py-3 px-4">
                          <div className="font-bold text-slate-900">
                            {row.interviewCode} · Ronda {row.roundNumber}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            {row.interviewType} ({row.modalityLabel})
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">
                            {row.jobCode} · {row.jobTitle}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            {row.clientCode} · {row.clientName}
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-900">
                            {row.candidateDeidentifiedRef}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            Etapa: {row.applicationStageLabel}
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">
                            {row.interviewerName}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            Cita: {row.scheduledAtNaturalCr}
                          </div>
                          {row.completedAtNaturalCr && (
                            <div className="text-[11px] text-slate-500">
                              Cierre: {row.completedAtNaturalCr}
                            </div>
                          )}
                        </td>
                        <td className="py-3 px-3">
                          <span
                            className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getInterviewStatusBadge(
                              row.statusCode,
                              row.isOverduePending
                            )}`}
                          >
                            {row.isOverduePending
                              ? `${row.statusLabel} (Vencida)`
                              : row.statusLabel}
                          </span>
                          {row.rescheduleCount > 0 && (
                            <div className="text-[10px] text-amber-700 font-medium mt-1">
                              {row.rescheduleCount} reprogramación(es)
                            </div>
                          )}
                          {row.hasTemporalAnomaly && (
                            <div className="text-[10px] text-rose-700 font-semibold mt-1">
                              Anomalía histórica excluida BPM
                            </div>
                          )}
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">
                            {row.manualOutcomeLabel}
                          </div>
                          <div className="text-[11px] text-slate-500 mt-0.5">
                            {row.isPresentedToClient
                              ? `Finalista presentado (${row.linkedDecisionCode})`
                              : 'No presentado a decisión aún'}
                            {row.isFormalHire ? ' · Contratado' : ''}
                          </div>
                        </td>
                        <td className="py-3 px-3 text-center">
                          <SyntheticTag isSynthetic={row.isSyntheticData} />
                        </td>
                        <td className="py-3 px-4 text-right">
                          <OriginLinksCell
                            primary={row.primaryOriginLink}
                            related={row.relatedLinks}
                            onNavigate={handleOriginNavigation}
                          />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <PaginationBar
              pagination={interviewsData.pagination}
              onPageChange={(p) => setFilters((prev) => ({ ...prev, page: p }))}
              onPageSizeChange={(sz) =>
                setFilters((prev) => ({ ...prev, pageSize: sz, page: 1 }))
              }
            />
          </div>
        </div>
      )}

      {/* =====================================================================
          CONTENIDO ESPECÍFICO DE LA FAMILIA D: DECISIONES DEL CLIENTE Y BPM
          ===================================================================== */}
      {selectedFamily === 'decisiones-bpm' && decisionsData && !reportError && (
        <div data-testid="report-section-decisiones-bpm" className="space-y-5">
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-5 gap-3.5">
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-slate-500">
                Presentaciones de finalistas
              </div>
              <div className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
                {decisionsData.summary.presentedFinalistsCount}
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                {decisionsData.summary.pendingDecisionsCount} pendientes ·{' '}
                {decisionsData.summary.definitiveDecisionsCount} definitivas
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-amber-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-amber-800">
                Solicitudes adicionales y espera
              </div>
              <div className="text-2xl font-bold text-amber-900 tabular-nums mt-1">
                {decisionsData.summary.informationRequestsCount}
              </div>
              <div className="text-[11px] text-slate-600 mt-1">
                Solicitudes info. · {decisionsData.summary.onHoldTotalCount} caso(s) en espera
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-rose-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-rose-800">Casos vencidos</div>
              <div className="text-2xl font-bold text-rose-700 tabular-nums mt-1">
                {decisionsData.summary.overdueCasesCount}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {decisionsData.summary.dueSoonCasesCount} próximo(s) a vencer
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-violet-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-violet-800">
                Tiempo de respuesta observado
              </div>
              <div className="text-lg font-bold text-slate-900 tabular-nums mt-1">
                {decisionsData.summary.observedAvgResponseDisplay}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Muestra válida: {decisionsData.summary.validRespondedCasesForAvgCount} caso(s) sin
                anomalía
              </div>
            </div>

            <div className="bg-white rounded-2xl border border-sky-200 p-4 shadow-sm">
              <div className="text-xs font-semibold text-sky-800">Cumplimiento de plazos</div>
              <div className="text-lg font-bold text-slate-900 tabular-nums mt-1">
                {decisionsData.summary.hasCalculableDeadlineCompliance &&
                decisionsData.summary.deadlineCompliancePercent != null
                  ? `${decisionsData.summary.deadlineCompliancePercent.toFixed(1)} %`
                  : 'No calculable'}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                {decisionsData.summary.deadlineComplianceDisplay}
              </div>
            </div>
          </div>

          {/* Verificación auditable de anomalías temporales + Bizagi aislado */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
            <div
              data-testid="bpm-anomaly-verification-card"
              className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm space-y-3"
            >
              <div className="flex items-center justify-between gap-2">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-700">
                  Verificación de Registros con Anomalía Temporal (Sin doble conteo)
                </h3>
                <span className="px-2.5 py-0.5 rounded-full text-xs font-bold bg-slate-900 text-white">
                  {decisionsData.anomalyVerification.totalDistinctAnomalousRecordsCount}{' '}
                  anómalo(s) directo(s)
                </span>
              </div>
              <p className="text-xs text-slate-600 leading-relaxed">
                {decisionsData.anomalyVerification.verifiableRuleDefinition}
              </p>
              <div className="grid grid-cols-3 gap-2 text-xs">
                <div className="p-2.5 rounded-xl bg-slate-50 border border-slate-200">
                  <div className="text-[11px] text-slate-500">Entrevistas anómalas</div>
                  <div className="text-base font-bold text-slate-900 tabular-nums">
                    {decisionsData.anomalyVerification.directAnomalousInterviewsCount}
                  </div>
                </div>
                <div className="p-2.5 rounded-xl bg-slate-50 border border-slate-200">
                  <div className="text-[11px] text-slate-500">Decisiones anómalas</div>
                  <div className="text-base font-bold text-slate-900 tabular-nums">
                    {decisionsData.anomalyVerification.directAnomalousDecisionsCount}
                  </div>
                </div>
                <div className="p-2.5 rounded-xl bg-amber-50/70 border border-amber-200">
                  <div className="text-[11px] text-amber-900">Subtramo previo omitido</div>
                  <div className="text-base font-bold text-amber-900 tabular-nums">
                    {
                      decisionsData.anomalyVerification
                        .decisionsWithUpstreamInterviewSubmetricExclusionCount
                    }
                  </div>
                </div>
              </div>
              {decisionsData.anomalyVerification.records.length > 0 && (
                <div className="space-y-2 pt-1">
                  {decisionsData.anomalyVerification.records.map((rec) => (
                    <div
                      key={`${rec.recordCode}-${rec.classification}`}
                      className="p-2.5 rounded-xl bg-slate-50 border border-slate-200 text-xs flex items-start justify-between gap-2"
                    >
                      <div>
                        <div className="font-bold text-slate-900">
                          {rec.recordCode} · {rec.sourceEntity}{' '}
                          <span className="text-[10px] font-semibold px-1.5 py-0.5 rounded bg-slate-200 text-slate-700 ml-1">
                            {rec.classification === 'AnomaliaDirecta'
                              ? 'Exclusión directa'
                              : 'Solo subtramo previo'}
                          </span>
                        </div>
                        <div className="text-[11px] text-slate-600 mt-0.5">{rec.explanation}</div>
                        <div className="text-[11px] text-violet-800 font-medium mt-0.5">
                          {rec.impactOnMetrics}
                        </div>
                      </div>
                      <button
                        type="button"
                        onClick={() => handleOriginNavigation(rec.originLink)}
                        className="shrink-0 text-[11px] font-semibold text-violet-700 hover:underline"
                      >
                        {rec.originLink.actionLabel} →
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>

            <div className="space-y-4">
              {/* Cuellos de botella observados */}
              <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-700 mb-2.5">
                  Cuellos de botella observados en PostgreSQL
                </h3>
                {decisionsData.observedBottlenecks.length === 0 ? (
                  <p className="text-xs text-emerald-700 font-medium">
                    No se detectan cuellos de botella vencidos en el alcance actual.
                  </p>
                ) : (
                  <div className="space-y-2">
                    {decisionsData.observedBottlenecks.map((bn) => (
                      <div
                        key={bn.code}
                        className="p-2.5 rounded-xl bg-rose-50/50 border border-rose-200/80 flex items-center justify-between gap-3 text-xs"
                      >
                        <div>
                          <div className="font-bold text-slate-900">
                            {bn.stageName} ({bn.severity})
                          </div>
                          <div className="text-[11px] text-slate-600">{bn.evidenceDetail}</div>
                        </div>
                        <button
                          type="button"
                          onClick={() => onNavigateToModule(bn.targetModule)}
                          className="shrink-0 px-2.5 py-1 rounded-lg bg-white border border-slate-300 font-semibold text-slate-700 hover:bg-slate-100"
                        >
                          Revisar
                        </button>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Referencia académica Bizagi estrictamente aislada */}
              <div
                data-testid="isolated-bizagi-benchmark-card"
                className="bg-slate-900 text-white rounded-2xl p-5 border border-indigo-900"
              >
                <div className="flex items-center justify-between gap-2 mb-1.5">
                  <span className="px-2 py-0.5 rounded text-[10px] font-bold uppercase bg-violet-500/30 text-violet-200 border border-violet-400/30">
                    Referencia Académica Aislada · Simulación Bizagi Taller 2
                  </span>
                  <span className="text-[11px] text-slate-400">
                    {decisionsData.academicBizagiBenchmark.benchmarkCode}
                  </span>
                </div>
                <p className="text-[11px] text-slate-300 mb-3">
                  {decisionsData.academicBizagiBenchmark.strictSeparationDisclaimer}
                </p>
                <div className="grid grid-cols-3 gap-2 text-xs">
                  <div className="p-2.5 rounded-xl bg-white/5 border border-white/10">
                    <div className="text-[10px] text-slate-400">Ciclo As-Is teórico</div>
                    <div className="font-bold tabular-nums">
                      {decisionsData.academicBizagiBenchmark.asIsTotalMinutes.toLocaleString(
                        'es-CR'
                      )}{' '}
                      min
                    </div>
                  </div>
                  <div className="p-2.5 rounded-xl bg-white/5 border border-white/10">
                    <div className="text-[10px] text-slate-400">Meta To-Be estimada</div>
                    <div className="font-bold tabular-nums text-sky-300">
                      {decisionsData.academicBizagiBenchmark.toBeEstimatedMinutes.toLocaleString(
                        'es-CR'
                      )}{' '}
                      min
                    </div>
                  </div>
                  <div className="p-2.5 rounded-xl bg-white/5 border border-white/10">
                    <div className="text-[10px] text-slate-400">Reducción simulada</div>
                    <div className="font-bold tabular-nums text-violet-300">
                      −{decisionsData.academicBizagiBenchmark.theoreticalReductionPercent}%
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>

          {/* Tabla principal de decisiones del cliente y BPM */}
          <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-sm font-bold text-slate-900">
                Expedientes de presentación de finalistas, SLA y tiempos observados
              </h3>
              <span className="text-xs text-slate-500">
                {decisionsData.pagination.totalFilteredCount} expediente(s)
              </span>
            </div>
            {decisionsData.items.length === 0 ? (
              renderEmptyRowsState(
                'No existen presentaciones de finalistas ni decisiones del cliente para los filtros seleccionados.'
              )
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
                    <tr>
                      <th className="py-3 px-4 text-left">Expediente</th>
                      <th className="py-3 px-3 text-left">Cliente y Vacante</th>
                      <th className="py-3 px-3 text-left">Finalista (PII minimizada)</th>
                      <th className="py-3 px-3 text-left">Presentación y Plazo (CR)</th>
                      <th className="py-3 px-3 text-left">Resultado / SLA</th>
                      <th className="py-3 px-3 text-right">Respuesta observada</th>
                      <th className="py-3 px-3 text-center">Origen datos</th>
                      <th className="py-3 px-4 text-right">Expediente origen</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {decisionsData.items.map((row) => (
                      <tr key={row.decisionId} className="hover:bg-slate-50/70">
                        <td className="py-3 px-4">
                          <div className="font-bold text-slate-900">{row.decisionCode}</div>
                          <div className="text-[11px] text-slate-500">
                            Coord.: {row.coordinatorName}
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-800">
                            {row.jobCode} · {row.jobTitle}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            {row.clientCode} · {row.clientName}
                          </div>
                        </td>
                        <td className="py-3 px-3 font-semibold text-slate-900">
                          {row.candidateDeidentifiedRef}
                        </td>
                        <td className="py-3 px-3">
                          <div className="text-slate-700">
                            Pres.: {row.presentedAtNaturalCr}
                          </div>
                          <div
                            className={`text-[11px] ${
                              row.isOverdue ? 'text-rose-700 font-bold' : 'text-slate-500'
                            }`}
                          >
                            Límite: {row.decisionDeadlineNaturalCr}
                          </div>
                          {row.decisionDateNaturalCr && (
                            <div className="text-[11px] text-emerald-700">
                              Resp.: {row.decisionDateNaturalCr}
                            </div>
                          )}
                        </td>
                        <td className="py-3 px-3">
                          <span
                            className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getDecisionBadge(
                              row.outcomeCode,
                              row.isOverdue
                            )}`}
                          >
                            {row.outcomeLabel}
                          </span>
                          <div className="text-[11px] text-slate-500 mt-1">
                            {row.slaAlertLabel}
                          </div>
                        </td>
                        <td className="py-3 px-3 text-right tabular-nums">
                          <div className="font-bold text-slate-900">
                            {row.observedResponseDisplay}
                          </div>
                          {row.anomalyVerificationNote && (
                            <div className="text-[10px] text-amber-800 max-w-[210px] ml-auto mt-0.5">
                              {row.anomalyVerificationNote}
                            </div>
                          )}
                        </td>
                        <td className="py-3 px-3 text-center">
                          <SyntheticTag isSynthetic={row.isSyntheticData} />
                        </td>
                        <td className="py-3 px-4 text-right">
                          <OriginLinksCell
                            primary={row.primaryOriginLink}
                            related={row.relatedLinks}
                            onNavigate={handleOriginNavigation}
                          />
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <PaginationBar
              pagination={decisionsData.pagination}
              onPageChange={(p) => setFilters((prev) => ({ ...prev, page: p }))}
              onPageSizeChange={(sz) =>
                setFilters((prev) => ({ ...prev, pageSize: sz, page: 1 }))
              }
            />
          </div>
        </div>
      )}

      {/* =====================================================================
          CONTENIDO ESPECÍFICO DE LA FAMILIA E: ECONÓMICO ERP
          ===================================================================== */}
      {selectedFamily === 'economico-erp' && erpData && !reportError && (
        <div data-testid="report-section-economico-erp" className="space-y-5">
          {/* Paneles multimoneda estrictamente separados (CRC vs USD) */}
          <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
            <ErpCurrencySummaryPanel
              title="Resumen Financiero en Colones Costarricenses (CRC ₡)"
              accentBorderClass="border-violet-200"
              summary={erpData.crcSummary}
            />
            <ErpCurrencySummaryPanel
              title="Resumen Financiero en Dólares Estadounidenses (USD $)"
              accentBorderClass="border-sky-200"
              summary={erpData.usdSummary}
            />
          </div>

          <div className="bg-amber-50/80 border border-amber-200 rounded-xl px-4 py-2.5 text-xs text-amber-950">
            <strong>Regla contable y financiera ERP:</strong>{' '}
            {erpData.financialGovernanceRule}
          </div>

          {/* Rentabilidad consolidada por cliente */}
          <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600 mb-3">
              Rentabilidad consolidada por cliente (CRC y USD separados)
            </h3>
            {erpData.clientProfitability.length === 0 ? (
              <p className="text-xs text-slate-500 py-3">
                Sin clientes con contratos aceptados o movimientos económicos en el filtro actual.
              </p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead>
                    <tr className="border-b border-slate-200 text-left text-slate-500">
                      <th className="py-2 pr-3">Cliente</th>
                      <th className="py-2 px-2 text-right">Contratado CRC</th>
                      <th className="py-2 px-2 text-right">Registrado / Cobrado CRC</th>
                      <th className="py-2 px-2 text-right">Costo Real / Resultado CRC</th>
                      <th className="py-2 px-2 text-right">Margen CRC</th>
                      <th className="py-2 px-2 text-right">Contratado USD</th>
                      <th className="py-2 pl-2 text-right">Resultado / Margen USD</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {erpData.clientProfitability.map((cp) => (
                      <tr key={cp.clientId}>
                        <td className="py-2.5 pr-3">
                          <button
                            type="button"
                            onClick={() => onNavigateToEntity('crm', 'client', cp.clientId)}
                            className="font-bold text-slate-900 hover:text-violet-700 text-left"
                          >
                            {cp.clientName}
                          </button>
                          <div className="text-[11px] text-slate-400">
                            {cp.clientCode} · {cp.totalServicesCount} servicio(s)
                          </div>
                        </td>
                        <td className="py-2.5 px-2 text-right tabular-nums font-semibold">
                          {formatErpMoney(cp.crc.contractedValue, 'CRC')}
                        </td>
                        <td className="py-2.5 px-2 text-right tabular-nums">
                          <div>{formatErpMoney(cp.crc.recognizedRevenue, 'CRC')}</div>
                          <div className="text-[11px] text-emerald-700">
                            Cobrado: {formatErpMoney(cp.crc.collectedRevenue, 'CRC')}
                          </div>
                        </td>
                        <td className="py-2.5 px-2 text-right tabular-nums">
                          <div>Real: {formatErpMoney(cp.crc.realCosts, 'CRC')}</div>
                          <div
                            className={`font-bold ${
                              cp.crc.realizedResult < 0 ? 'text-rose-700' : 'text-emerald-700'
                            }`}
                          >
                            Res.: {formatErpMoney(cp.crc.realizedResult, 'CRC')}
                          </div>
                        </td>
                        <td className="py-2.5 px-2 text-right tabular-nums font-bold">
                          {formatErpMargin(
                            cp.crc.realizedMarginPercent,
                            cp.crc.hasSufficientDataForRealizedMargin
                          )}
                        </td>
                        <td className="py-2.5 px-2 text-right tabular-nums font-semibold">
                          {formatErpMoney(cp.usd.contractedValue, 'USD')}
                        </td>
                        <td className="py-2.5 pl-2 text-right tabular-nums">
                          <div>{formatErpMoney(cp.usd.realizedResult, 'USD')}</div>
                          <div className="text-[11px] text-slate-500">
                            {formatErpMargin(
                              cp.usd.realizedMarginPercent,
                              cp.usd.hasSufficientDataForRealizedMargin
                            )}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          {/* Tabla principal de rentabilidad por servicio contratado */}
          <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-sm font-bold text-slate-900">
                Rentabilidad y ejecución económica por servicio contratado
              </h3>
              <span className="text-xs text-slate-500">
                {erpData.pagination.totalFilteredCount} servicio(s)
              </span>
            </div>
            {erpData.items.length === 0 ? (
              renderEmptyRowsState(
                'No se encontraron servicios contratados ni movimientos económicos para los filtros aplicados.'
              )
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
                    <tr>
                      <th className="py-3 px-4 text-left">Servicio / Cliente</th>
                      <th className="py-3 px-3 text-right">Contrato Aceptado</th>
                      <th className="py-3 px-3 text-right">Ingresos Reg. / Facturados</th>
                      <th className="py-3 px-3 text-right">Cobros / Por cobrar</th>
                      <th className="py-3 px-3 text-right">Costos Est. vs. Reales</th>
                      <th className="py-3 px-3 text-right">Resultado y Margen Real</th>
                      <th className="py-3 px-3 text-center">Estado / Origen</th>
                      <th className="py-3 px-4 text-right">Expediente origen</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {erpData.items.map((row) => {
                      const cur = row.contractCurrency;
                      const recRev =
                        cur === 'USD' ? row.recognizedRevenueUsd : row.recognizedRevenueCrc;
                      const billedRev =
                        cur === 'USD' ? row.billedRevenueUsd : row.billedRevenueCrc;
                      const collectedRev =
                        cur === 'USD' ? row.collectedRevenueUsd : row.collectedRevenueCrc;
                      const pendingRev =
                        cur === 'USD' ? row.pendingCollectionUsd : row.pendingCollectionCrc;
                      const estCost =
                        cur === 'USD' ? row.estimatedCostsUsd : row.estimatedCostsCrc;
                      const realCost = cur === 'USD' ? row.realCostsUsd : row.realCostsCrc;

                      return (
                        <tr key={row.serviceId} className="hover:bg-slate-50/70">
                          <td className="py-3 px-4">
                            <div className="font-bold text-slate-900">
                              {row.serviceCode} · {row.catalogName}
                            </div>
                            <div className="text-[11px] text-slate-600">
                              {row.clientCode} · {row.clientName}
                            </div>
                            <div className="text-[11px] text-slate-400">
                              Resp.: {row.responsibleName} · {row.serviceStatusLabel}
                            </div>
                          </td>
                          <td className="py-3 px-3 text-right tabular-nums">
                            <div className="font-bold text-slate-900">
                              {formatErpMoney(row.contractAgreedAmount, cur)}
                            </div>
                            <div className="text-[11px] text-slate-500">
                              {row.contractNumber} ({cur})
                            </div>
                          </td>
                          <td className="py-3 px-3 text-right tabular-nums">
                            <div className="font-semibold text-violet-900">
                              Reg.: {formatErpMoney(recRev, cur)}
                            </div>
                            <div className="text-[11px] text-indigo-700">
                              Fact.: {formatErpMoney(billedRev, cur)}
                            </div>
                          </td>
                          <td className="py-3 px-3 text-right tabular-nums">
                            <div className="font-semibold text-emerald-700">
                              Cob.: {formatErpMoney(collectedRev, cur)}
                            </div>
                            <div className="text-[11px] text-amber-800">
                              Pend.: {formatErpMoney(pendingRev, cur)}
                            </div>
                          </td>
                          <td className="py-3 px-3 text-right tabular-nums">
                            <div className="text-slate-600">
                              Est.: {formatErpMoney(estCost, cur)}
                            </div>
                            <div className="font-semibold text-slate-900">
                              Real: {formatErpMoney(realCost, cur)}
                            </div>
                          </td>
                          <td className="py-3 px-3 text-right tabular-nums">
                            <div
                              className={`font-bold ${
                                (row.comparableRealizedResult ?? 0) < 0
                                  ? 'text-rose-700'
                                  : 'text-slate-900'
                              }`}
                            >
                              {row.comparableRealizedResult != null
                                ? formatErpMoney(row.comparableRealizedResult, cur)
                                : 'No comparable'}
                            </div>
                            <div className="text-[11px] text-slate-600">
                              {formatErpMargin(
                                row.comparableRealizedMarginPercent,
                                row.hasSufficientDataForRealizedMargin
                              )}
                            </div>
                          </td>
                          <td className="py-3 px-3 text-center space-y-1">
                            <div>
                              <span
                                className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getProfitabilityBadgeClass(
                                  row.profitabilityStatusCode
                                )}`}
                              >
                                {row.profitabilityStatusLabel}
                              </span>
                            </div>
                            <div>
                              <SyntheticTag isSynthetic={row.isSyntheticData} />
                            </div>
                          </td>
                          <td className="py-3 px-4 text-right">
                            <OriginLinksCell
                              primary={row.primaryOriginLink}
                              related={row.relatedLinks}
                              onNavigate={handleOriginNavigation}
                            />
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
            <PaginationBar
              pagination={erpData.pagination}
              onPageChange={(p) => setFilters((prev) => ({ ...prev, page: p }))}
              onPageSizeChange={(sz) =>
                setFilters((prev) => ({ ...prev, pageSize: sz, page: 1 }))
              }
            />
          </div>
        </div>
      )}
    </div>
  );
};

export default ReportsPage;
