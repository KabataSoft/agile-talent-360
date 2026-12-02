import React, { useCallback, useEffect, useState } from 'react';
import { canAccessModule, hasPermission } from '../services/auth';
import {
  formatErpMargin,
  formatErpMoney,
  getProfitabilityBadgeClass,
} from '../components/erp/erpUiHelpers';
import { getServiceStatusBadgeStyle } from '../components/services/ServiceDetailDrawer';
import { fetchHomeDashboard } from '../services/dashboardApi';
import {
  DashboardEntityTargetType,
  HomeDashboardResponse,
  HomePriorityActionItem,
  HomeScheduledCommitment,
} from '../types/dashboard';
import { ErpCurrencyFinancialSummary } from '../types/erp';
import { ModuleId } from '../types/navigation';

interface DashboardPageProps {
  onNavigateToModule: (module: ModuleId) => void;
  onNavigateToEntity?: (
    module: ModuleId,
    entityType?: DashboardEntityTargetType | null,
    entityId?: number | null
  ) => void;
}

function getSeverityStyles(severity: string): {
  badge: string;
  border: string;
  dot: string;
} {
  switch (severity) {
    case 'Critica':
      return {
        badge: 'bg-rose-50 text-rose-700 border-rose-200',
        border: 'border-l-4 border-l-rose-500 border-slate-200',
        dot: 'bg-rose-500',
      };
    case 'Alta':
      return {
        badge: 'bg-amber-50 text-amber-800 border-amber-200',
        border: 'border-l-4 border-l-amber-500 border-slate-200',
        dot: 'bg-amber-500',
      };
    case 'Media':
      return {
        badge: 'bg-sky-50 text-sky-700 border-sky-200',
        border: 'border-l-4 border-l-sky-500 border-slate-200',
        dot: 'bg-sky-500',
      };
    default:
      return {
        badge: 'bg-slate-100 text-slate-700 border-slate-200',
        border: 'border-l-4 border-l-indigo-500 border-slate-200',
        dot: 'bg-indigo-500',
      };
  }
}

function getVacancyStatusBadge(status: string): string {
  switch (status) {
    case 'Activa':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'EnEvaluacion':
      return 'bg-indigo-50 text-indigo-700 border-indigo-200';
    case 'Cerrada':
      return 'bg-slate-100 text-slate-700 border-slate-200';
    case 'Cancelada':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    default:
      return 'bg-amber-50 text-amber-800 border-amber-200';
  }
}

function getPriorityBadge(priority: string): string {
  switch (priority) {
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

const ExecutiveCurrencyCard: React.FC<{
  label: string;
  accentClass: string;
  summary: ErpCurrencyFinancialSummary;
  onOpenErp: () => void;
}> = ({ label, accentClass, summary, onOpenErp }) => {
  const cur = summary.currency;
  return (
    <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-xs flex flex-col justify-between space-y-4">
      <div className="flex items-center justify-between border-b border-slate-100 pb-3 gap-2">
        <div>
          <span
            className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${accentClass}`}
          >
            Moneda {cur}
          </span>
          <h4 className="text-sm font-bold text-slate-900 mt-1.5">{label}</h4>
        </div>
        <div className="text-right">
          <div className="text-[11px] text-slate-500">Contratos aceptados</div>
          <div className="text-base font-extrabold text-slate-900">
            {summary.acceptedContractsCount}
          </div>
        </div>
      </div>

      <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-xs">
        <div className="bg-slate-50/90 rounded-xl p-3 border border-slate-100">
          <div className="text-slate-500">Valor contratado</div>
          <div className="text-sm font-bold text-slate-900 mt-0.5">
            {formatErpMoney(summary.contractedValue, cur)}
          </div>
          <div className="text-[10px] text-slate-400 mt-0.5">Monto acordado en contratos</div>
        </div>

        <div className="bg-slate-50/90 rounded-xl p-3 border border-slate-100">
          <div className="text-slate-500">Ingresos registrados</div>
          <div className="text-sm font-bold text-indigo-700 mt-0.5">
            {formatErpMoney(summary.recognizedRevenue, cur)}
          </div>
          <div className="text-[10px] text-slate-500 mt-0.5">
            Cobrado: {formatErpMoney(summary.collectedRevenue, cur)}
          </div>
        </div>

        <div className="bg-slate-50/90 rounded-xl p-3 border border-slate-100">
          <div className="text-slate-500">Costos reales</div>
          <div className="text-sm font-bold text-cyan-800 mt-0.5">
            {formatErpMoney(summary.realCosts, cur)}
          </div>
          <div className="text-[10px] text-amber-700 mt-0.5">
            Estimado aislado: {formatErpMoney(summary.estimatedCosts, cur)}
          </div>
        </div>

        <div className="bg-slate-50/90 rounded-xl p-3 border border-slate-100">
          <div className="text-slate-500">Facturado pend. cobro</div>
          <div
            className={`text-sm font-bold mt-0.5 ${
              summary.billedPendingCollectionRevenue > 0 ? 'text-amber-700' : 'text-slate-800'
            }`}
          >
            {formatErpMoney(summary.billedPendingCollectionRevenue, cur)}
          </div>
          <div className="text-[10px] text-slate-400 mt-0.5">
            Facturado total: {formatErpMoney(summary.billedRevenue, cur)}
          </div>
        </div>

        <div className="bg-indigo-50/60 rounded-xl p-3 border border-indigo-100">
          <div className="text-indigo-900 font-semibold">Resultado económico</div>
          <div
            className={`text-sm font-extrabold mt-0.5 ${
              summary.realizedResult < 0 ? 'text-rose-700' : 'text-emerald-700'
            }`}
          >
            {formatErpMoney(summary.realizedResult, cur)}
          </div>
          <div className="text-[10px] text-indigo-700/80 mt-0.5">Ingresos − Costos reales</div>
        </div>

        <div className="bg-indigo-50/60 rounded-xl p-3 border border-indigo-100">
          <div className="text-indigo-900 font-semibold">Margen realizado</div>
          <div className="text-sm font-extrabold text-slate-900 mt-0.5">
            {formatErpMargin(
              summary.realizedMarginPercent,
              summary.hasSufficientDataForRealizedMargin
            )}
          </div>
          <div className="text-[10px] text-indigo-700/80 mt-0.5">
            {summary.hasSufficientDataForRealizedMargin
              ? `${summary.revenueEntriesCount} ingreso(s) · ${summary.realCostEntriesCount} costo(s) real(es)`
              : 'Denominador de ingresos = 0'}
          </div>
        </div>
      </div>

      <div className="pt-1 flex justify-end">
        <button
          type="button"
          onClick={onOpenErp}
          className="text-xs font-semibold text-indigo-600 hover:text-indigo-800 inline-flex items-center gap-1"
        >
          <span>Ir a Operación ERP ({cur})</span>
          <span>→</span>
        </button>
      </div>
    </div>
  );
};

export const DashboardPage: React.FC<DashboardPageProps> = ({
  onNavigateToModule,
  onNavigateToEntity,
}) => {
  const [dashboard, setDashboard] = useState<HomeDashboardResponse | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isRefreshing, setIsRefreshing] = useState<boolean>(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [showCountingRules, setShowCountingRules] = useState<boolean>(false);

  const loadDashboard = useCallback(async (manual = false) => {
    if (manual) {
      setIsRefreshing(true);
    } else {
      setIsLoading(true);
    }
    setErrorMessage(null);

    try {
      const response = await fetchHomeDashboard();
      setDashboard(response);
    } catch (error: unknown) {
      const message =
        error instanceof Error
          ? error.message
          : 'No fue posible consultar los indicadores gerenciales desde PostgreSQL.';
      setErrorMessage(message);
    } finally {
      setIsLoading(false);
      setIsRefreshing(false);
    }
  }, []);

  useEffect(() => {
    void loadDashboard(false);
  }, [loadDashboard]);

  const handleNavigateTarget = useCallback(
    (
      module: ModuleId,
      entityType?: DashboardEntityTargetType | null,
      entityId?: number | null
    ) => {
      if (onNavigateToEntity) {
        onNavigateToEntity(module, entityType, entityId);
      } else {
        onNavigateToModule(module);
      }
    },
    [onNavigateToEntity, onNavigateToModule]
  );

  const scrollToPriorityActions = () => {
    const el = document.getElementById('seccion-atencion-requerida');
    if (el) {
      el.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
  };

  // 1. Estado de carga inicial (sin mostrar jamás cifras estáticas de respaldo)
  if (isLoading && !dashboard) {
    return (
      <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
          {[1, 2, 3, 4].map((idx) => (
            <div
              key={idx}
              className="bg-white rounded-2xl p-5 border border-slate-200 shadow-xs animate-pulse space-y-3"
            >
              <div className="h-4 w-32 bg-slate-200 rounded" />
              <div className="h-8 w-20 bg-slate-200 rounded" />
              <div className="h-3 w-40 bg-slate-100 rounded" />
            </div>
          ))}
        </div>
        <div className="bg-white rounded-2xl p-8 border border-slate-200 shadow-xs text-center">
          <div className="inline-flex items-center gap-2.5 text-sm font-semibold text-slate-700">
            <span className="w-4 h-4 rounded-full border-2 border-indigo-600 border-t-transparent animate-spin" />
            <span>Calculando indicadores gerenciales en tiempo real desde PostgreSQL...</span>
          </div>
        </div>
      </div>
    );
  }

  // 2. Estado explícito de error o indisponibilidad (nunca recurre a valores inventados)
  if (errorMessage && !dashboard) {
    return (
      <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
        <div
          role="alert"
          className="bg-white rounded-2xl p-6 sm:p-8 border border-rose-200 shadow-sm space-y-4"
        >
          <div className="flex items-start gap-3.5">
            <div className="w-10 h-10 rounded-xl bg-rose-50 text-rose-600 border border-rose-200 flex items-center justify-center shrink-0">
              <svg
                className="w-5 h-5"
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
                strokeWidth="2"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z"
                />
              </svg>
            </div>
            <div className="space-y-1.5">
              <h2 className="text-base sm:text-lg font-bold text-slate-900">
                Indicadores gerenciales temporalmente no disponibles
              </h2>
              <p className="text-xs sm:text-sm text-slate-600">
                No fue posible obtener los indicadores calculados desde la API y PostgreSQL. Por
                política de integridad de Agile Talent 360, no se muestran valores de respaldo ni
                cifras demostrativas desconectadas.
              </p>
              <p className="text-xs font-mono bg-rose-50 text-rose-800 border border-rose-100 rounded-lg px-3 py-2">
                Detalle técnico: {errorMessage}
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-3 pt-1">
            <button
              type="button"
              onClick={() => void loadDashboard(true)}
              disabled={isRefreshing}
              className="px-4 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold shadow-xs disabled:opacity-60 transition-colors"
            >
              {isRefreshing ? 'Reintentando consulta...' : 'Reintentar conexión con PostgreSQL'}
            </button>
          </div>
        </div>
      </div>
    );
  }

  if (!dashboard) {
    return null;
  }

  const {
    dataComposition,
    executiveSummary,
    commercialAndServices,
    talentAndBpm,
    economics,
    priorityActions,
    countingRules,
  } = dashboard;

  const maxFunnelCount = Math.max(
    1,
    ...talentAndBpm.funnelStages.map((s) => s.applicationsCount)
  );

  return (
    <div className="space-y-7 -mt-10 lg:-mt-12 relative z-20">
      {/* Barra superior de control gerencial, clasificación de datos y actualización manual */}
      <div className="bg-white rounded-2xl p-4 sm:p-5 border border-slate-200 shadow-[0_4px_20px_rgba(0,0,0,0.04)] flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
        <div className="space-y-1.5">
          <div className="flex flex-wrap items-center gap-2">
            <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-bold bg-indigo-50 text-indigo-700 border border-indigo-200">
              <span className="w-1.5 h-1.5 rounded-full bg-indigo-600" />
              Inicio Gerencial · PostgreSQL en vivo
            </span>
            <span
              className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-[11px] font-semibold border ${
                dataComposition.containsSyntheticDemoData
                  ? 'bg-amber-50 text-amber-800 border-amber-200'
                  : 'bg-emerald-50 text-emerald-700 border-emerald-200'
              }`}
            >
              {dataComposition.classificationBadgeLabel}
            </span>
            <span className="text-[11px] text-slate-500">
              Corte Costa Rica: <strong className="text-slate-700">{dashboard.generatedAtNaturalCr}</strong>
            </span>
          </div>
          <p className="text-xs text-slate-600 leading-relaxed">
            {dataComposition.transparencyNotice}
          </p>
        </div>

        <div className="flex items-center gap-2.5 shrink-0">
          <button
            type="button"
            onClick={() => void loadDashboard(true)}
            disabled={isRefreshing}
            className="inline-flex items-center gap-2 px-3.5 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold shadow-xs disabled:opacity-60 transition-colors"
          >
            <svg
              className={`w-3.5 h-3.5 ${isRefreshing ? 'animate-spin' : ''}`}
              fill="none"
              viewBox="0 0 24 24"
              stroke="currentColor"
              strokeWidth="2.2"
            >
              <path
                strokeLinecap="round"
                strokeLinejoin="round"
                d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15"
              />
            </svg>
            <span>{isRefreshing ? 'Actualizando...' : 'Actualizar indicadores'}</span>
          </button>
        </div>
      </div>

      {/* Aviso de error no bloqueante si falla un refresco manual posterior */}
      {errorMessage && (
        <div
          role="alert"
          className="bg-rose-50 border border-rose-200 text-rose-800 rounded-xl px-4 py-3 text-xs flex items-center justify-between gap-3"
        >
          <span>No se pudo refrescar la consulta: {errorMessage}</span>
          <button
            type="button"
            onClick={() => void loadDashboard(true)}
            className="font-semibold underline hover:text-rose-950"
          >
            Reintentar
          </button>
        </div>
      )}

      {/* Estado explícito cuando la base no contiene registros operativos */}
      {!dataComposition.hasAnyPersistedRecords && (
        <div className="bg-slate-50 border border-slate-200 rounded-2xl p-6 text-center space-y-2">
          <h3 className="text-sm font-bold text-slate-900">
            Base de datos sin registros comerciales ni operativos
          </h3>
          <p className="text-xs text-slate-600 max-w-2xl mx-auto">
            PostgreSQL respondió correctamente, pero aún no existen clientes, contratos, servicios,
            vacantes ni movimientos financieros registrados. Todos los contadores se presentan en
            cero y las razones porcentuales indican «Sin datos suficientes».
          </p>
        </div>
      )}

      {/* =========================================================================
          SECCIÓN A: RESUMEN EJECUTIVO
          ========================================================================= */}
      <section aria-labelledby="heading-resumen-ejecutivo" className="space-y-4">
        <div className="flex items-center justify-between">
          <div>
            <h2
              id="heading-resumen-ejecutivo"
              className="text-sm font-extrabold uppercase tracking-wider text-slate-700"
            >
              A. Resumen ejecutivo
            </h2>
            <p className="text-xs text-slate-500">
              Estado general conectado de servicios, reclutamiento, rentabilidad y alertas críticas
            </p>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
          {/* KPI A1: Servicios en operación */}
          <button
            type="button"
            onClick={() => onNavigateToModule('servicios')}
            className="text-left bg-white rounded-2xl p-5 border border-slate-200 shadow-xs hover:border-indigo-300 hover:shadow-md transition-all group"
          >
            <div className="flex items-center justify-between mb-2">
              <span className="text-xs font-semibold text-slate-500">
                Servicios activos / en ejecución
              </span>
              <span className="w-8 h-8 rounded-xl bg-indigo-50 text-indigo-600 flex items-center justify-center">
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
                </svg>
              </span>
            </div>
            <div className="text-3xl font-extrabold text-slate-900 tracking-tight">
              {executiveSummary.activeOrInExecutionServicesCount}
            </div>
            <div className="mt-2.5 flex items-center justify-between text-xs">
              <span className="text-slate-600">
                Pendientes de activar:{' '}
                <strong className="text-slate-900">
                  {executiveSummary.pendingActivationTotalCount}
                </strong>
              </span>
              <span className="text-indigo-600 font-semibold group-hover:translate-x-0.5 transition-transform">
                Servicios →
              </span>
            </div>
          </button>

          {/* KPI A2: Vacantes en proceso vs Plazas */}
          <button
            type="button"
            onClick={() => onNavigateToModule('talento-vacantes')}
            className="text-left bg-white rounded-2xl p-5 border border-slate-200 shadow-xs hover:border-sky-300 hover:shadow-md transition-all group"
          >
            <div className="flex items-center justify-between mb-2">
              <span className="text-xs font-semibold text-slate-500">
                Vacantes en proceso activo
              </span>
              <span className="w-8 h-8 rounded-xl bg-sky-50 text-sky-600 flex items-center justify-center">
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                  <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
                  <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
                </svg>
              </span>
            </div>
            <div className="text-3xl font-extrabold text-slate-900 tracking-tight">
              {executiveSummary.openProcessVacanciesCount}
            </div>
            <div className="mt-2.5 flex items-center justify-between text-xs">
              <span className="text-slate-600">
                {talentAndBpm.openActiveVacanciesCount} abiertas ·{' '}
                {talentAndBpm.inEvaluationVacanciesCount} evaluación ({executiveSummary.openProcessPlazasCount}{' '}
                plazas)
              </span>
              <span className="text-sky-700 font-semibold group-hover:translate-x-0.5 transition-transform">
                Vacantes →
              </span>
            </div>
          </button>

          {/* KPI A3: Postulaciones activas vs Candidatos únicos */}
          <button
            type="button"
            onClick={() => onNavigateToModule('talento-candidatos')}
            className="text-left bg-white rounded-2xl p-5 border border-slate-200 shadow-xs hover:border-violet-300 hover:shadow-md transition-all group"
          >
            <div className="flex items-center justify-between mb-2">
              <span className="text-xs font-semibold text-slate-500">Postulaciones activas</span>
              <span className="w-8 h-8 rounded-xl bg-violet-50 text-violet-600 flex items-center justify-center">
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0z" />
                </svg>
              </span>
            </div>
            <div className="text-3xl font-extrabold text-slate-900 tracking-tight">
              {executiveSummary.activeApplicationsCount}
            </div>
            <div className="mt-2.5 flex items-center justify-between text-xs">
              <span className="text-slate-600">
                {executiveSummary.registeredCandidatesCount} candidatos únicos ·{' '}
                {talentAndBpm.formalHiresCount} contratado(s)
              </span>
              <span className="text-violet-700 font-semibold group-hover:translate-x-0.5 transition-transform">
                Candidatos →
              </span>
            </div>
          </button>

          {/* KPI A4: Casos que requieren atención */}
          <button
            type="button"
            onClick={scrollToPriorityActions}
            className="text-left bg-white rounded-2xl p-5 border border-slate-200 shadow-xs hover:border-rose-300 hover:shadow-md transition-all group"
          >
            <div className="flex items-center justify-between mb-2">
              <span className="text-xs font-semibold text-slate-500">Atención requerida</span>
              <span
                className={`w-8 h-8 rounded-xl flex items-center justify-center ${
                  executiveSummary.criticalAttentionCount > 0
                    ? 'bg-rose-50 text-rose-600'
                    : 'bg-emerald-50 text-emerald-600'
                }`}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
                </svg>
              </span>
            </div>
            <div className="text-3xl font-extrabold text-slate-900 tracking-tight">
              {executiveSummary.priorityAttentionCount}
            </div>
            <div className="mt-2.5 flex items-center justify-between text-xs">
              <span
                className={
                  executiveSummary.criticalAttentionCount > 0
                    ? 'text-rose-700 font-semibold'
                    : 'text-slate-600'
                }
              >
                {executiveSummary.criticalAttentionCount} críticos ·{' '}
                {executiveSummary.overdueItemsTotalCount} vencidos
              </span>
              <span className="text-indigo-600 font-semibold">Ver alertas ↓</span>
            </div>
          </button>
        </div>

        {/* Franja ejecutiva rápida multimoneda (CRC y USD separados) */}
        <div className="bg-white rounded-2xl border border-slate-200 p-4 sm:px-5 flex flex-col md:flex-row md:items-center md:justify-between gap-3 text-xs">
          <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
            <div>
              <span className="text-slate-500">Resultado realizado CRC: </span>
              <strong className="text-slate-900">
                {formatErpMoney(executiveSummary.realizedResultCrc, 'CRC')}
              </strong>{' '}
              <span className="text-slate-500">
                (Margen:{' '}
                {formatErpMargin(
                  executiveSummary.realizedMarginPercentCrc,
                  economics.crc.hasSufficientDataForRealizedMargin
                )}
                )
              </span>
            </div>
            <div className="hidden md:block h-4 w-px bg-slate-200" />
            <div>
              <span className="text-slate-500">Resultado realizado USD: </span>
              <strong className="text-slate-900">
                {formatErpMoney(executiveSummary.realizedResultUsd, 'USD')}
              </strong>{' '}
              <span className="text-slate-500">
                (Margen:{' '}
                {formatErpMargin(
                  executiveSummary.realizedMarginPercentUsd,
                  economics.usd.hasSufficientDataForRealizedMargin
                )}
                )
              </span>
            </div>
          </div>
          <button
            type="button"
            onClick={() => onNavigateToModule('erp-rentabilidad')}
            className="text-indigo-600 hover:text-indigo-800 font-semibold self-start md:self-auto"
          >
            Ver análisis de rentabilidad →
          </button>
        </div>
      </section>

      {/* =========================================================================
          SECCIÓN B: COMERCIAL Y SERVICIOS
          ========================================================================= */}
      <section aria-labelledby="heading-comercial-servicios" className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2
              id="heading-comercial-servicios"
              className="text-sm font-extrabold uppercase tracking-wider text-slate-700"
            >
              B. Comercial y servicios
            </h2>
            <p className="text-xs text-slate-500">
              Clientes CRM, embudo comercial, formalización contractual y órdenes de servicio
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2 text-xs">
            <button
              type="button"
              onClick={() => onNavigateToModule('crm')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Clientes CRM
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('oportunidades')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Oportunidades
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('contratos')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Contratos
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('servicios')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Servicios
            </button>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
          {/* Clientes activos */}
          <button
            type="button"
            onClick={() => onNavigateToModule('crm')}
            className="text-left bg-white rounded-2xl p-4 border border-slate-200 shadow-xs hover:border-indigo-300 transition-colors"
          >
            <div className="text-xs font-semibold text-slate-500">Clientes activos</div>
            <div className="text-2xl font-extrabold text-slate-900 mt-1">
              {commercialAndServices.activeClientsCount}
            </div>
            <div className="text-[11px] text-slate-500 mt-2">
              De {commercialAndServices.totalClientsCount} registrados (
              {commercialAndServices.inactiveClientsCount} inactivos)
            </div>
          </button>

          {/* Oportunidades abiertas y en negociación */}
          <button
            type="button"
            onClick={() => onNavigateToModule('oportunidades')}
            className="text-left bg-white rounded-2xl p-4 border border-slate-200 shadow-xs hover:border-indigo-300 transition-colors"
          >
            <div className="text-xs font-semibold text-slate-500">Oportunidades abiertas</div>
            <div className="text-2xl font-extrabold text-slate-900 mt-1">
              {commercialAndServices.openOpportunitiesCount}
            </div>
            <div className="text-[11px] text-slate-600 mt-2">
              En negociación:{' '}
              <strong>{commercialAndServices.inNegotiationOpportunitiesCount}</strong> · Propuesta:{' '}
              <strong>{commercialAndServices.proposalSentOpportunitiesCount}</strong>
            </div>
            <div className="text-[10px] text-slate-500 mt-1">
              Pipeline: {formatErpMoney(commercialAndServices.openPipelineAmountCrc, 'CRC')} |{' '}
              {formatErpMoney(commercialAndServices.openPipelineAmountUsd, 'USD')}
            </div>
          </button>

          {/* Oportunidades ganadas */}
          <button
            type="button"
            onClick={() => onNavigateToModule('oportunidades')}
            className="text-left bg-white rounded-2xl p-4 border border-slate-200 shadow-xs hover:border-indigo-300 transition-colors"
          >
            <div className="text-xs font-semibold text-slate-500">Oportunidades ganadas</div>
            <div className="text-2xl font-extrabold text-emerald-700 mt-1">
              {commercialAndServices.wonOpportunitiesCount}
            </div>
            <div className="text-[11px] text-slate-500 mt-2">
              Perdidas: {commercialAndServices.lostOpportunitiesCount} · Total:{' '}
              {commercialAndServices.totalOpportunitiesCount}
            </div>
            <div className="text-[10px] text-amber-700 mt-1">
              Oportunidad ganada ≠ dinero cobrado
            </div>
          </button>

          {/* Contratos aceptados y valor contratado por moneda */}
          <button
            type="button"
            onClick={() => onNavigateToModule('contratos')}
            className="text-left bg-white rounded-2xl p-4 border border-slate-200 shadow-xs hover:border-indigo-300 transition-colors"
          >
            <div className="text-xs font-semibold text-slate-500">Contratos aceptados</div>
            <div className="text-2xl font-extrabold text-slate-900 mt-1">
              {commercialAndServices.acceptedContractsCount}
            </div>
            <div className="text-[11px] font-semibold text-slate-800 mt-1.5">
              CRC: {formatErpMoney(commercialAndServices.contractedValueCrc, 'CRC')}
            </div>
            <div className="text-[11px] font-semibold text-slate-800">
              USD: {formatErpMoney(commercialAndServices.contractedValueUsd, 'USD')}
            </div>
            <div className="text-[10px] text-slate-500 mt-1">
              Pendientes/borrador: {commercialAndServices.pendingOrDraftContractsCount}
            </div>
          </button>

          {/* Estado operativo de servicios */}
          <button
            type="button"
            onClick={() => onNavigateToModule('servicios')}
            className="text-left bg-white rounded-2xl p-4 border border-slate-200 shadow-xs hover:border-indigo-300 transition-colors"
          >
            <div className="text-xs font-semibold text-slate-500">Ejecución de servicios</div>
            <div className="text-2xl font-extrabold text-indigo-700 mt-1">
              {commercialAndServices.activeOrInExecutionServicesCount}
            </div>
            <div className="text-[11px] text-slate-600 mt-2">
              {commercialAndServices.activeOnlyServicesCount} activos ·{' '}
              {commercialAndServices.inExecutionOnlyServicesCount} en ejecución
            </div>
            <div className="text-[10px] text-slate-500 mt-1">
              Pendientes de activación: {commercialAndServices.pendingActivationTotalCount}
            </div>
          </button>
        </div>

        {/* Nota de gobernanza comercial + Resumen de servicios contratados */}
        <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-xs space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 border-b border-slate-100 pb-3">
            <div>
              <h3 className="text-sm font-bold text-slate-900">
                Servicios contratados y trazabilidad operativa
              </h3>
              <p className="text-[11px] text-slate-500 mt-0.5">
                {commercialAndServices.commercialGovernanceNote}
              </p>
            </div>
          </div>

          {commercialAndServices.servicesSnapshot.length === 0 ? (
            <p className="text-xs text-slate-500 py-3">
              No hay órdenes de servicio registradas actualmente en PostgreSQL.
            </p>
          ) : (
            <div className="overflow-x-auto">
              <table className="min-w-full text-xs">
                <thead>
                  <tr className="text-left text-slate-500 border-b border-slate-100">
                    <th className="pb-2 font-semibold">Servicio</th>
                    <th className="pb-2 font-semibold">Cliente / Contrato</th>
                    <th className="pb-2 font-semibold">Valor contratado</th>
                    <th className="pb-2 font-semibold">Estado operativo</th>
                    <th className="pb-2 font-semibold">Vacantes</th>
                    <th className="pb-2 font-semibold">Estado ERP</th>
                    <th className="pb-2 font-semibold text-right">Expedientes</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {commercialAndServices.servicesSnapshot.map((svc) => (
                    <tr key={svc.serviceId} className="hover:bg-slate-50/70">
                      <td className="py-2.5 pr-3">
                        <div className="font-bold text-slate-900">{svc.serviceCode}</div>
                        <div className="text-[11px] text-slate-500">{svc.catalogName}</div>
                      </td>
                      <td className="py-2.5 pr-3">
                        <div className="font-semibold text-slate-800">{svc.clientName}</div>
                        <div className="text-[11px] text-slate-500">{svc.contractNumber}</div>
                      </td>
                      <td className="py-2.5 pr-3 font-semibold text-slate-900 whitespace-nowrap">
                        {formatErpMoney(svc.contractAgreedAmount, svc.contractCurrency)}
                      </td>
                      <td className="py-2.5 pr-3">
                        <span
                          className={`inline-flex px-2 py-0.5 rounded-full text-[11px] font-semibold border ${getServiceStatusBadgeStyle(
                            svc.status
                          )}`}
                        >
                          {svc.statusDisplayName}
                        </span>
                      </td>
                      <td className="py-2.5 pr-3 text-slate-700 font-semibold">
                        {svc.linkedVacanciesCount}
                      </td>
                      <td className="py-2.5 pr-3">
                        <span
                          className={`inline-flex px-2 py-0.5 rounded-full text-[11px] font-semibold border ${getProfitabilityBadgeClass(
                            svc.profitabilityStatusCode
                          )}`}
                        >
                          {svc.profitabilityStatusLabel}
                        </span>
                      </td>
                      <td className="py-2.5 text-right whitespace-nowrap space-x-2">
                        <button
                          type="button"
                          onClick={() => handleNavigateTarget('servicios', 'service', svc.serviceId)}
                          className="text-indigo-600 hover:text-indigo-800 font-semibold"
                        >
                          Operación
                        </button>
                        <span className="text-slate-300">|</span>
                        <button
                          type="button"
                          onClick={() => handleNavigateTarget('erp', 'erpService', svc.serviceId)}
                          className="text-cyan-700 hover:text-cyan-900 font-semibold"
                        >
                          ERP
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </section>

      {/* =========================================================================
          SECCIÓN C: TALENTO Y BPM
          ========================================================================= */}
      <section aria-labelledby="heading-talento-bpm" className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2
              id="heading-talento-bpm"
              className="text-sm font-extrabold uppercase tracking-wider text-slate-700"
            >
              C. Talento, entrevistas y seguimiento BPM
            </h2>
            <p className="text-xs text-slate-500">
              Vacantes vs. plazas, candidatos vs. postulaciones, entrevistas, decisiones del cliente
              y cuellos de botella observados
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2 text-xs">
            <button
              type="button"
              onClick={() => onNavigateToModule('talento-vacantes')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Vacantes
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('talento-candidatos')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Candidatos
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('talento-entrevistas')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Entrevistas
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('talento-seguimiento')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Decisiones y BPM
            </button>
          </div>
        </div>

        {/* Tarjetas operativas de Reclutamiento + Entrevistas + Decisiones BPM */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          {/* Vacantes registradas vs plazas */}
          <div className="bg-white rounded-2xl p-4 border border-slate-200 shadow-xs space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-slate-500">Estado de vacantes</span>
              <span className="text-[11px] font-bold text-slate-700">
                Total: {talentAndBpm.totalVacanciesCount}
              </span>
            </div>
            <div className="grid grid-cols-2 gap-2 text-xs pt-1">
              <div className="bg-emerald-50/70 rounded-lg p-2 border border-emerald-100">
                <div className="text-emerald-800 text-[11px]">Abiertas (Activas)</div>
                <div className="text-lg font-extrabold text-emerald-900">
                  {talentAndBpm.openActiveVacanciesCount}
                </div>
              </div>
              <div className="bg-indigo-50/70 rounded-lg p-2 border border-indigo-100">
                <div className="text-indigo-800 text-[11px]">En evaluación</div>
                <div className="text-lg font-extrabold text-indigo-900">
                  {talentAndBpm.inEvaluationVacanciesCount}
                </div>
              </div>
            </div>
            <div className="text-[11px] text-slate-600 pt-0.5">
              Plazas en procesos abiertos:{' '}
              <strong className="text-slate-900">{talentAndBpm.openProcessPlazasCount}</strong> (de{' '}
              {talentAndBpm.totalRegisteredPlazasCount} totales) · Cerradas:{' '}
              <strong>{talentAndBpm.closedVacanciesCount}</strong> · Canceladas:{' '}
              <strong>{talentAndBpm.cancelledVacanciesCount}</strong>
            </div>
          </div>

          {/* Candidatos registrados vs Postulaciones y Contrataciones */}
          <div className="bg-white rounded-2xl p-4 border border-slate-200 shadow-xs space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-slate-500">
                Candidatos vs. Postulaciones
              </span>
              <span className="text-[11px] font-bold text-violet-700">
                Personas ≠ Postulaciones
              </span>
            </div>
            <div className="grid grid-cols-2 gap-2 text-xs pt-1">
              <div className="bg-slate-50 rounded-lg p-2 border border-slate-200">
                <div className="text-slate-600 text-[11px]">Candidatos únicos</div>
                <div className="text-lg font-extrabold text-slate-900">
                  {talentAndBpm.registeredCandidatesCount}
                </div>
              </div>
              <div className="bg-violet-50/70 rounded-lg p-2 border border-violet-100">
                <div className="text-violet-800 text-[11px]">Postulaciones activas</div>
                <div className="text-lg font-extrabold text-violet-900">
                  {talentAndBpm.activeApplicationsCount}
                </div>
              </div>
            </div>
            <div className="text-[11px] text-slate-600 pt-0.5">
              Finalistas: <strong className="text-slate-900">{talentAndBpm.finalistStageApplicationsCount}</strong>{' '}
              (Terna {talentAndBpm.ternaFinalApplicationsCount} + Oferta{' '}
              {talentAndBpm.ofertaPresentadaApplicationsCount}) · Contrataciones formales:{' '}
              <strong className="text-emerald-700">{talentAndBpm.formalHiresCount}</strong> ·
              Descartadas: {talentAndBpm.discardedApplicationsCount}
            </div>
          </div>

          {/* Gestión de entrevistas */}
          <div className="bg-white rounded-2xl p-4 border border-slate-200 shadow-xs space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-slate-500">Entrevistas</span>
              <button
                type="button"
                onClick={() => onNavigateToModule('talento-entrevistas')}
                className="text-[11px] font-semibold text-indigo-600 hover:text-indigo-800"
              >
                Abrir ({talentAndBpm.totalInterviewsCount}) →
              </button>
            </div>
            <div className="grid grid-cols-3 gap-1.5 text-xs pt-1 text-center">
              <div className="bg-sky-50/70 rounded-lg p-2 border border-sky-100">
                <div className="text-sky-800 text-[10px]">Próximas</div>
                <div className="text-base font-extrabold text-sky-900">
                  {talentAndBpm.upcomingInterviewsCount}
                </div>
              </div>
              <div
                className={`rounded-lg p-2 border ${
                  talentAndBpm.overduePendingInterviewsCount > 0
                    ? 'bg-rose-50 border-rose-200'
                    : 'bg-slate-50 border-slate-200'
                }`}
              >
                <div className="text-rose-800 text-[10px]">Vencidas</div>
                <div className="text-base font-extrabold text-rose-700">
                  {talentAndBpm.overduePendingInterviewsCount}
                </div>
              </div>
              <div className="bg-emerald-50/70 rounded-lg p-2 border border-emerald-100">
                <div className="text-emerald-800 text-[10px]">Realizadas</div>
                <div className="text-base font-extrabold text-emerald-900">
                  {talentAndBpm.completedInterviewsCount}
                </div>
              </div>
            </div>
            <div className="text-[11px] text-slate-600 pt-0.5">
              Válidas BPM: <strong>{talentAndBpm.bpmValidCompletedInterviewsCount}</strong> ·
              Excluidas por anomalía:{' '}
              <strong className="text-amber-700">
                {talentAndBpm.excludedInterviewAnomaliesCount}
              </strong>
            </div>
          </div>

          {/* Decisiones del cliente y tiempos BPM */}
          <div className="bg-white rounded-2xl p-4 border border-slate-200 shadow-xs space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-slate-500">Decisiones del cliente</span>
              <button
                type="button"
                onClick={() => onNavigateToModule('talento-seguimiento')}
                className="text-[11px] font-semibold text-indigo-600 hover:text-indigo-800"
              >
                Seguimiento →
              </button>
            </div>
            <div className="grid grid-cols-3 gap-1.5 text-xs pt-1 text-center">
              <div className="bg-slate-50 rounded-lg p-2 border border-slate-200">
                <div className="text-slate-600 text-[10px]">Presentados</div>
                <div className="text-base font-extrabold text-slate-900">
                  {talentAndBpm.presentedFinalistsCount}
                </div>
              </div>
              <div className="bg-amber-50/80 rounded-lg p-2 border border-amber-200">
                <div className="text-amber-800 text-[10px]">Pendientes</div>
                <div className="text-base font-extrabold text-amber-900">
                  {talentAndBpm.pendingClientDecisionsCount}
                </div>
              </div>
              <div
                className={`rounded-lg p-2 border ${
                  talentAndBpm.overdueClientDecisionsCount > 0
                    ? 'bg-rose-50 border-rose-200'
                    : 'bg-slate-50 border-slate-200'
                }`}
              >
                <div className="text-rose-800 text-[10px]">Vencidas</div>
                <div className="text-base font-extrabold text-rose-700">
                  {talentAndBpm.overdueClientDecisionsCount}
                </div>
              </div>
            </div>
            <div className="text-[11px] text-slate-600 pt-0.5">
              Requieren seguimiento: <strong>{talentAndBpm.casesRequiringFollowUpCount}</strong> ·
              Tiempo resp. promedio:{' '}
              <strong className="text-slate-900">
                {talentAndBpm.observedAvgClientResponseDisplay}
              </strong>
            </div>
          </div>
        </div>

        {/* Embudo real de selección + Métricas BPM verificables y exclusión de anomalías */}
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
          {/* Embudo real de postulaciones desde PostgreSQL (7 cols) */}
          <div className="lg:col-span-7 bg-white rounded-2xl p-5 border border-slate-200 shadow-xs space-y-4">
            <div className="flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">
                  Distribución real de postulaciones por etapa
                </h3>
                <p className="text-xs text-slate-500">
                  Total persistido: {talentAndBpm.totalApplicationsCount} postulaciones sobre{' '}
                  {talentAndBpm.registeredCandidatesCount} candidatos registrados
                </p>
              </div>
              <button
                type="button"
                onClick={() => onNavigateToModule('talento-candidatos')}
                className="text-xs font-semibold text-indigo-600 hover:text-indigo-800"
              >
                Expedientes →
              </button>
            </div>

            <div className="space-y-2.5">
              {talentAndBpm.funnelStages.map((stage) => {
                const widthPct =
                  stage.applicationsCount > 0
                    ? Math.max(8, Math.round((stage.applicationsCount / maxFunnelCount) * 100))
                    : 0;
                const barColor =
                  stage.stageCode === 'Contratado'
                    ? 'bg-emerald-500'
                    : stage.stageCode === 'Descartado'
                    ? 'bg-slate-400'
                    : 'bg-gradient-to-r from-indigo-600 to-cyan-500';

                return (
                  <button
                    key={stage.stageCode}
                    type="button"
                    onClick={() => onNavigateToModule(stage.targetModule)}
                    className="w-full text-left group hover:bg-slate-50 rounded-xl p-1.5 -mx-1.5 transition-colors"
                  >
                    <div className="flex items-center justify-between text-xs mb-1">
                      <span className="font-semibold text-slate-800 group-hover:text-indigo-700">
                        {stage.sequenceOrder}. {stage.stageLabel}
                        {stage.isTerminal && (
                          <span className="ml-1.5 text-[10px] font-normal text-slate-400">
                            (Etapa final)
                          </span>
                        )}
                      </span>
                      <span className="font-bold text-slate-900">
                        {stage.applicationsCount}{' '}
                        <span className="text-[11px] font-normal text-slate-500">
                          (
                          {stage.shareOfTotalPercent !== null &&
                          stage.shareOfTotalPercent !== undefined
                            ? `${stage.shareOfTotalPercent.toLocaleString('es-CR', {
                                minimumFractionDigits: 1,
                                maximumFractionDigits: 1,
                              })} %`
                            : 'Sin datos suficientes'}
                          )
                        </span>
                      </span>
                    </div>
                    <div className="w-full h-2 rounded-full bg-slate-100 overflow-hidden">
                      <div
                        className={`h-full rounded-full ${barColor} transition-all`}
                        style={{ width: `${widthPct}%` }}
                      />
                    </div>
                  </button>
                );
              })}
            </div>

            {(talentAndBpm.favorableInterviewsWithoutFormalHireCount > 0 ||
              talentAndBpm.clientApprovedPendingHireTransitionCount > 0) && (
              <div className="bg-slate-50 border border-slate-200 rounded-xl px-3.5 py-2.5 text-[11px] text-slate-600">
                <strong>Nota de rigor en contrataciones:</strong> existen{' '}
                {talentAndBpm.favorableInterviewsWithoutFormalHireCount} postulación(es) con
                entrevista favorable y {talentAndBpm.clientApprovedPendingHireTransitionCount}{' '}
                aprobación(es) de cliente aún no cerradas; ninguna se contabiliza como contratación
                hasta registrar formalmente la transición a <code>Contratado</code>.
              </div>
            )}
          </div>

          {/* Tiempos BPM, cuellos de botella y separación estricta Bizagi (5 cols) */}
          <div className="lg:col-span-5 bg-white rounded-2xl p-5 border border-slate-200 shadow-xs flex flex-col justify-between space-y-4">
            <div className="space-y-3">
              <div>
                <h3 className="text-sm font-bold text-slate-900">
                  Indicadores BPM observados y cuellos de botella
                </h3>
                <p className="text-xs text-slate-500">
                  Métricas calculadas únicamente sobre secuencias temporales válidas
                </p>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                <div className="bg-slate-50 rounded-xl p-3 border border-slate-200">
                  <div className="text-slate-500">Tiempo prom. respuesta cliente</div>
                  <div className="text-sm font-extrabold text-slate-900 mt-1">
                    {talentAndBpm.observedAvgClientResponseDisplay}
                  </div>
                  <div className="text-[10px] text-slate-500 mt-0.5">
                    Muestras cerradas válidas: {talentAndBpm.validClientResponseBpmSamplesCount}
                  </div>
                </div>

                <div className="bg-slate-50 rounded-xl p-3 border border-slate-200">
                  <div className="text-slate-500">Cumplimiento de plazos cliente</div>
                  <div className="text-sm font-extrabold text-slate-900 mt-1">
                    {talentAndBpm.hasSufficientDataForDeadlineCompliance &&
                    talentAndBpm.verifiableClientDeadlineCompliancePercent !== null &&
                    talentAndBpm.verifiableClientDeadlineCompliancePercent !== undefined
                      ? `${talentAndBpm.verifiableClientDeadlineCompliancePercent.toLocaleString(
                          'es-CR',
                          { minimumFractionDigits: 1, maximumFractionDigits: 1 }
                        )} %`
                      : 'Sin datos suficientes'}
                  </div>
                  <div className="text-[10px] text-slate-500 mt-0.5">
                    Denominador evaluado: {talentAndBpm.totalEvaluatedDeadlineResponsesCount}{' '}
                    decisión(es) definitiva(s)
                  </div>
                </div>
              </div>

              {/* Principales cuellos de botella BPM */}
              <div className="space-y-2">
                <div className="text-xs font-bold text-slate-700">
                  Principales cuellos de botella detectados
                </div>
                {talentAndBpm.observedBottlenecks.length === 0 ? (
                  <div className="text-xs text-slate-500 bg-slate-50 rounded-xl p-3 border border-slate-100">
                    Sin cuellos de botella activos registrados en este momento.
                  </div>
                ) : (
                  <div className="space-y-2">
                    {talentAndBpm.observedBottlenecks.map((bn) => {
                      const st = getSeverityStyles(bn.severity);
                      return (
                        <button
                          key={bn.bottleneckCode}
                          type="button"
                          onClick={() => onNavigateToModule(bn.targetModule)}
                          className="w-full text-left bg-slate-50 hover:bg-indigo-50/40 rounded-xl p-3 border border-slate-200 transition-colors"
                        >
                          <div className="flex items-center justify-between gap-2">
                            <span className="text-xs font-bold text-slate-900">{bn.title}</span>
                            <span
                              className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${st.badge}`}
                            >
                              {bn.affectedCount} caso(s)
                            </span>
                          </div>
                          <p className="text-[11px] text-slate-600 mt-1">{bn.explanation}</p>
                        </button>
                      );
                    })}
                  </div>
                )}
              </div>

              {/* Exclusión explícita de anomalías históricas (ej. INT-0003) */}
              {talentAndBpm.totalExcludedBpmAnomaliesCount > 0 && (
                <div className="bg-amber-50/90 border border-amber-200 rounded-xl p-3 text-[11px] text-amber-900 space-y-1">
                  <div className="font-bold">
                    Integridad BPM: {talentAndBpm.totalExcludedBpmAnomaliesCount} registro(s) con
                    anomalía temporal excluido(s) de promedios
                  </div>
                  {talentAndBpm.excludedAnomaliesSummaries.map((msg, i) => (
                    <p key={i} className="text-amber-800">
                      • {msg}
                    </p>
                  ))}
                </div>
              )}
            </div>

            {/* Referencia académica aislada de Bizagi (nunca presentada como resultado operativo real) */}
            <div className="bg-slate-900 text-slate-100 rounded-xl p-3.5 text-[11px] space-y-1">
              <div className="flex items-center justify-between gap-2">
                <span className="font-bold text-cyan-300">
                  Referencia académica aislada · Simulación Bizagi
                </span>
                <span className="px-2 py-0.5 rounded bg-white/10 text-[10px] font-semibold">
                  Meta teórica (no operativa)
                </span>
              </div>
              <p className="text-slate-300 leading-relaxed">
                {talentAndBpm.academicBizagiReference.strictSeparationDisclaimer}
              </p>
            </div>
          </div>
        </div>

        {/* Vacantes prioritarias en gestión + Compromisos y vencimientos programados */}
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
          {/* Vacantes activas / recientes */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200 shadow-xs space-y-3">
            <div className="flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">Vacantes en seguimiento</h3>
                <p className="text-xs text-slate-500">
                  Requerimientos reales ordenados por estado operativo y prioridad
                </p>
              </div>
              <button
                type="button"
                onClick={() => onNavigateToModule('talento-vacantes')}
                className="text-xs font-semibold text-indigo-600 hover:text-indigo-800"
              >
                Ver todas →
              </button>
            </div>

            {talentAndBpm.activeVacanciesSpotlight.length === 0 ? (
              <p className="text-xs text-slate-500 py-4">
                No existen vacantes registradas en PostgreSQL.
              </p>
            ) : (
              <div className="divide-y divide-slate-100">
                {talentAndBpm.activeVacanciesSpotlight.map((vac) => (
                  <div
                    key={vac.jobPositionId}
                    className="py-3 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2"
                  >
                    <div className="min-w-0">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <span className="text-xs font-extrabold text-slate-900">{vac.jobCode}</span>
                        <span className="text-xs font-semibold text-slate-800 truncate">
                          {vac.title}
                        </span>
                        <span
                          className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${getPriorityBadge(
                            vac.priority
                          )}`}
                        >
                          {vac.priority}
                        </span>
                      </div>
                      <p className="text-[11px] text-slate-500 mt-0.5">
                        {vac.clientName} · {vac.plazasCount}{' '}
                        {vac.plazasCount === 1 ? 'plaza' : 'plazas'} · {vac.activeApplicationsCount}{' '}
                        postulación(es) activa(s)
                        {vac.isOverdueTargetFill && (
                          <span className="ml-1.5 text-rose-700 font-semibold">
                            · Meta vencida ({vac.targetFillDateNaturalCr})
                          </span>
                        )}
                      </p>
                    </div>
                    <div className="flex items-center gap-2 shrink-0">
                      <span
                        className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getVacancyStatusBadge(
                          vac.status
                        )}`}
                      >
                        {vac.statusDisplayName}
                      </span>
                      <button
                        type="button"
                        onClick={() =>
                          handleNavigateTarget('talento-vacantes', 'vacancy', vac.jobPositionId)
                        }
                        className="text-xs font-semibold text-indigo-600 hover:text-indigo-800"
                      >
                        Abrir →
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* Agenda real de entrevistas pendientes y decisiones del cliente */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200 shadow-xs space-y-3">
            <div className="flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">
                  Compromisos y vencimientos activos
                </h3>
                <p className="text-xs text-slate-500">
                  Entrevistas pendientes y plazos de decisión del cliente (hora de Costa Rica)
                </p>
              </div>
            </div>

            {talentAndBpm.upcomingAndPendingCommitments.length === 0 ? (
              <p className="text-xs text-slate-500 py-4">
                No existen entrevistas pendientes ni decisiones abiertas en este momento.
              </p>
            ) : (
              <div className="divide-y divide-slate-100">
                {talentAndBpm.upcomingAndPendingCommitments.map(
                  (item: HomeScheduledCommitment) => {
                    const badgeStyle =
                      item.temporalStateCode === 'Vencido'
                        ? 'bg-rose-50 text-rose-700 border-rose-200'
                        : item.temporalStateCode === 'ProximoAVencer'
                        ? 'bg-amber-50 text-amber-800 border-amber-200'
                        : 'bg-sky-50 text-sky-700 border-sky-200';

                    return (
                      <div
                        key={item.commitmentId}
                        className="py-3 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2"
                      >
                        <div className="min-w-0">
                          <div className="flex flex-wrap items-center gap-1.5">
                            <span className="text-[11px] font-bold text-indigo-700">
                              {item.referenceCode}
                            </span>
                            <span className="text-xs font-bold text-slate-900">{item.title}</span>
                          </div>
                          <p className="text-[11px] text-slate-500 mt-0.5">{item.subtitle}</p>
                          <p className="text-[11px] text-slate-600 mt-0.5">
                            Horario / límite CR:{' '}
                            <strong className="text-slate-800">
                              {item.scheduledOrDeadlineNaturalCr}
                            </strong>
                          </p>
                        </div>
                        <div className="flex items-center gap-2 shrink-0">
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${badgeStyle}`}
                          >
                            {item.temporalStateLabel}
                          </span>
                          <button
                            type="button"
                            onClick={() =>
                              handleNavigateTarget(
                                item.targetModule,
                                item.targetEntityType,
                                item.targetEntityId
                              )
                            }
                            className="text-xs font-semibold text-indigo-600 hover:text-indigo-800"
                          >
                            Expediente →
                          </button>
                        </div>
                      </div>
                    );
                  }
                )}
              </div>
            )}
          </div>
        </div>
      </section>

      {/* =========================================================================
          SECCIÓN D: ECONOMÍA (OPERACIÓN ERP)
          ========================================================================= */}
      <section aria-labelledby="heading-economia-erp" className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2
              id="heading-economia-erp"
              className="text-sm font-extrabold uppercase tracking-wider text-slate-700"
            >
              D. Economía de servicios (ERP)
            </h2>
            <p className="text-xs text-slate-500">
              Valor contratado, ingresos registrados, cobros, costos reales y margen por moneda
              original
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2 text-xs">
            <button
              type="button"
              onClick={() => onNavigateToModule('erp')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Resumen ERP
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('erp-ingresos')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Ingresos
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('erp-gastos')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Costos
            </button>
            <button
              type="button"
              onClick={() => onNavigateToModule('erp-rentabilidad')}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-200 hover:border-indigo-300 font-semibold text-slate-700"
            >
              Rentabilidad
            </button>
          </div>
        </div>

        {/* Tarjetas separadas CRC y USD */}
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
          <ExecutiveCurrencyCard
            label="Colones costarricenses (CRC)"
            accentClass="bg-indigo-50 text-indigo-700 border-indigo-200"
            summary={economics.crc}
            onOpenErp={() => onNavigateToModule('erp')}
          />
          <ExecutiveCurrencyCard
            label="Dólares estadounidenses (USD)"
            accentClass="bg-cyan-50 text-cyan-800 border-cyan-200"
            summary={economics.usd}
            onOpenErp={() => onNavigateToModule('erp')}
          />
        </div>

        {/* Estado de desviaciones / pérdidas y clasificación de movimientos sintéticos */}
        <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-xs space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-3 text-xs">
              <span className="px-2.5 py-1 rounded-lg bg-emerald-50 text-emerald-800 border border-emerald-200 font-semibold">
                Servicios rentables: {economics.profitableServicesCount}
              </span>
              <span
                className={`px-2.5 py-1 rounded-lg border font-semibold ${
                  economics.lossOrDeviationServicesCount > 0
                    ? 'bg-rose-50 text-rose-800 border-rose-200'
                    : 'bg-slate-50 text-slate-700 border-slate-200'
                }`}
              >
                Con pérdidas o desviaciones: {economics.lossOrDeviationServicesCount}
              </span>
              <span className="px-2.5 py-1 rounded-lg bg-slate-50 text-slate-700 border border-slate-200 font-semibold">
                Sin movimientos: {economics.servicesWithoutMovementsCount}
              </span>
            </div>

            {economics.allFinancialMovementsAreSynthetic &&
              economics.totalFinancialMovementsCount > 0 && (
                <span className="px-2.5 py-1 rounded-full text-[11px] font-semibold bg-amber-50 text-amber-800 border border-amber-200">
                  Movimientos sintéticos de demostración identificados
                </span>
              )}
          </div>

          {economics.servicesWithDeviationsOrLosses.length > 0 && (
            <div className="border-t border-slate-100 pt-3 space-y-2">
              <div className="text-xs font-bold text-rose-800">
                Servicios con desviaciones presupuestarias o pérdidas realizadas
              </div>
              {economics.servicesWithDeviationsOrLosses.map((dev) => (
                <div
                  key={dev.serviceId}
                  className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 bg-rose-50/50 border border-rose-100 rounded-xl px-3.5 py-2.5 text-xs"
                >
                  <div>
                    <span className="font-extrabold text-slate-900">{dev.serviceCode}</span> ·{' '}
                    <span className="font-semibold text-slate-700">{dev.clientName}</span> (
                    {dev.contractNumber}) —{' '}
                    <span className="text-rose-700 font-semibold">
                      {dev.profitabilityStatusLabel}
                    </span>
                  </div>
                  <div className="flex items-center gap-3">
                    <span className="font-bold text-slate-900">
                      Resultado: {formatErpMoney(dev.realizedResult, dev.currency)}
                    </span>
                    <button
                      type="button"
                      onClick={() => handleNavigateTarget('erp', 'erpService', dev.serviceId)}
                      className="font-semibold text-indigo-600 hover:text-indigo-800"
                    >
                      Expediente ERP →
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}

          <div className="text-[11px] text-slate-500 border-t border-slate-100 pt-2.5 space-y-1">
            <p>{economics.financialDataClassificationNote}</p>
            <p>{economics.currencyAndAccountingRuleNote}</p>
          </div>
        </div>
      </section>

      {/* =========================================================================
          SECCIÓN E: ATENCIÓN REQUERIDA
          ========================================================================= */}
      <section
        id="seccion-atencion-requerida"
        aria-labelledby="heading-atencion-requerida"
        className="space-y-4 scroll-mt-6"
      >
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2
              id="heading-atencion-requerida"
              className="text-sm font-extrabold uppercase tracking-wider text-slate-700"
            >
              E. Atención requerida ({priorityActions.length})
            </h2>
            <p className="text-xs text-slate-500">
              Casos reales priorizados por severidad operativa y antigüedad del vencimiento
            </p>
          </div>
        </div>

        {priorityActions.length === 0 ? (
          <div className="bg-white rounded-2xl border border-emerald-200 p-6 text-center space-y-1.5">
            <div className="text-sm font-bold text-emerald-800">
              Sin alertas ni vencimientos pendientes de atención inmediata
            </div>
            <p className="text-xs text-slate-600">
              No se detectaron entrevistas vencidas, decisiones de cliente fuera de plazo, servicios
              bloqueados por activación ni pérdidas realizadas en PostgreSQL.
            </p>
          </div>
        ) : (
          <div className="grid grid-cols-1 gap-3">
            {priorityActions.map((act: HomePriorityActionItem) => {
              const st = getSeverityStyles(act.severityCode);
              return (
                <div
                  key={act.actionId}
                  className={`bg-white rounded-2xl border p-4 sm:p-5 shadow-xs flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4 ${st.border}`}
                >
                  <div className="space-y-1.5 min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                      <span
                        className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${st.badge}`}
                      >
                        <span className={`w-1.5 h-1.5 rounded-full ${st.dot}`} />#
                        {act.priorityRank} · {act.severityLabel}
                      </span>
                      <span className="text-[11px] font-semibold text-slate-500">
                        {act.categoryLabel}
                      </span>
                      <span className="px-2 py-0.5 rounded bg-slate-100 text-slate-800 text-[11px] font-mono font-bold">
                        {act.entityCode}
                      </span>
                      {act.clientName && (
                        <span className="text-[11px] text-slate-600 font-medium">
                          Cliente: <strong>{act.clientName}</strong>
                        </span>
                      )}
                    </div>

                    <h3 className="text-sm font-bold text-slate-900">
                      {act.whatHappened} — <span className="font-semibold">{act.entityTitle}</span>
                    </h3>

                    <p className="text-xs text-slate-600">{act.whyAttentionNeeded}</p>

                    <div className="text-[11px] font-semibold text-slate-700 pt-0.5">
                      Estado / vencimiento:{' '}
                      <span className="text-slate-900">{act.statusOrDueSummary}</span>
                    </div>
                  </div>

                  <div className="shrink-0 flex items-center">
                    <button
                      type="button"
                      disabled={!canAccessModule(act.navigation.module) ||
                        (act.navigation.entityType === 'activateServiceForContract' && !hasPermission('Commercial.Write'))}
                      title={act.navigation.entityType === 'activateServiceForContract' && !hasPermission('Commercial.Write')
                        ? 'Solo lectura · Sin permiso de escritura' : undefined}
                      onClick={() =>
                        handleNavigateTarget(
                          act.navigation.module,
                          act.navigation.entityType,
                          act.navigation.entityId
                        )
                      }
                      className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-slate-900 hover:bg-indigo-700 text-white text-xs font-semibold transition-colors"
                    >
                      <span>{act.navigation.actionLabel}</span>
                      <span>→</span>
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </section>

      {/* Gobernanza y reglas explícitas de conteo verificables */}
      <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs">
        <div className="flex items-center justify-between gap-2">
          <div className="text-xs text-slate-600">
            <strong className="text-slate-800">Reglas verificables de conteo y fuentes SQL:</strong>{' '}
            documentación activa de definiciones operativas para auditoría académica y gerencial.
          </div>
          <button
            type="button"
            onClick={() => setShowCountingRules((prev) => !prev)}
            className="text-xs font-semibold text-indigo-600 hover:text-indigo-800 shrink-0"
          >
            {showCountingRules ? 'Ocultar reglas ▲' : 'Ver reglas de conteo ▼'}
          </button>
        </div>

        {showCountingRules && (
          <div className="mt-3 pt-3 border-t border-slate-100 grid grid-cols-1 md:grid-cols-2 gap-3 text-xs">
            {countingRules.map((rule, idx) => (
              <div
                key={idx}
                className="bg-slate-50 rounded-xl p-3 border border-slate-200 space-y-1"
              >
                <div className="font-bold text-slate-900">
                  [{rule.section}] {rule.indicator}
                </div>
                <p className="text-[11px] text-slate-600 leading-relaxed">{rule.ruleDefinition}</p>
                <div className="text-[10px] font-mono text-indigo-700">
                  Tablas PostgreSQL: {rule.postgreSqlSources}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
};
