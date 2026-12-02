import React, { useCallback, useEffect, useState } from 'react';
import { fetchAuditLogs } from '../services/auditApi';
import { AuditLogEntry, AuditLogFilterOptions, AuditQueryFilters } from '../types/audit';
import { canAccessModule, hasPermission, useSession } from '../services/auth';
import { ModuleId } from '../types/navigation';
import { DashboardEntityTargetType } from '../types/dashboard';

const EMPTY_FILTER_OPTIONS: AuditLogFilterOptions = {
  modules: [],
  entityNames: [],
  actions: [],
  actorTypes: [],
  results: [],
};

const ACTOR_TYPE_LABELS: Record<string, string> = {
  SystemStartup: 'Proceso de arranque del sistema',
  ControlledDemoSeeder: 'Cargador controlado de datos sintéticos',
  UnauthenticatedLocalOperator: 'Operador local (sin autenticar)',
  DemoProtectedOperator: 'Operador local (clave demo verificada)',
  AuthenticatedUser: 'Usuario autenticado',
  Authentication: 'Intento de autenticación',
  SystemConfiguration: 'Configuración del sistema',
  OfflineBootstrap: 'Aprovisionamiento local',
};

const RESULT_BADGE_CLASSES: Record<string, string> = {
  Success: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  Failed: 'bg-rose-50 text-rose-700 border-rose-200',
  Denied: 'bg-amber-50 text-amber-700 border-amber-200',
};

const DEFAULT_PAGE_SIZE = 25;

interface AuditPageProps {
  onNavigateToEntity: (module: ModuleId, entityType?: DashboardEntityTargetType | null, entityId?: number | null) => void;
}
const AUDIT_TARGETS: Record<string, [ModuleId, DashboardEntityTargetType]> = {
  Client: ['crm', 'client'],
  Opportunity: ['oportunidades', 'opportunity'],
  Contract: ['contratos', 'contract'],
  Service: ['servicios', 'service'],
  JobPosition: ['talento-vacantes', 'vacancy'],
  Candidate: ['talento-candidatos', 'candidate'],
  Interview: ['talento-entrevistas', 'interview'],
  ClientDecision: ['talento-seguimiento', 'clientDecision'],
};
export const AuditPage: React.FC<AuditPageProps> = ({ onNavigateToEntity }) => {
  const session = useSession();
  const reservedDetails = !hasPermission('Users.Manage');
  const [logs, setLogs] = useState<AuditLogEntry[]>([]);
  const [filterOptions, setFilterOptions] = useState<AuditLogFilterOptions>(EMPTY_FILTER_OPTIONS);
  const [pagination, setPagination] = useState({
    page: 1,
    pageSize: DEFAULT_PAGE_SIZE,
    totalFilteredCount: 0,
    totalPages: 0,
  });
  const [filters, setFilters] = useState<AuditQueryFilters>({ page: 1, pageSize: DEFAULT_PAGE_SIZE });
  const [entityIdDraft, setEntityIdDraft] = useState('');
  const [performedByDraft, setPerformedByDraft] = useState('');
  const [selectedLog, setSelectedLog] = useState<AuditLogEntry | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const loadLogs = useCallback(async (currentFilters: AuditQueryFilters) => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const data = await fetchAuditLogs(currentFilters);
      setLogs(data.items);
      setFilterOptions(data.filterOptions);
      setPagination({
        page: data.pagination.page,
        pageSize: data.pagination.pageSize,
        totalFilteredCount: data.pagination.totalFilteredCount,
        totalPages: data.pagination.totalPages,
      });
    } catch (err) {
      setLogs([]);
      setLoadError(
        err instanceof Error
          ? err.message
          : 'No fue posible conectar con el servicio de auditoría del servidor.'
      );
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    loadLogs(filters);
  }, [filters, loadLogs]);

  const handleFilterChange = (patch: Partial<AuditQueryFilters>) => {
    setFilters((prev) => ({ ...prev, ...patch, page: 1 }));
  };

  const handleApplyTextFilters = (e: React.FormEvent) => {
    e.preventDefault();
    setFilters((prev) => ({
      ...prev,
      entityId: entityIdDraft.trim() || undefined,
      performedBy: performedByDraft.trim() || undefined,
      page: 1,
    }));
  };

  const handleResetFilters = () => {
    setEntityIdDraft('');
    setPerformedByDraft('');
    setFilters({ page: 1, pageSize: DEFAULT_PAGE_SIZE });
  };

  const hasActiveFilters = Boolean(
    filters.module ||
      filters.entityName ||
      filters.entityId ||
      filters.action ||
      filters.performedBy ||
      filters.actorType ||
      filters.result ||
      filters.dateFrom ||
      filters.dateTo
  );

  const goToPage = (page: number) => {
    if (page < 1 || page > pagination.totalPages) return;
    setFilters((prev) => ({ ...prev, page }));
  };
  const selectedTarget = selectedLog ? AUDIT_TARGETS[selectedLog.entityName] : undefined;
  const selectedEntityId = selectedLog?.entityId && /^[1-9]\d*$/.test(selectedLog.entityId)
    ? Number(selectedLog.entityId) : null;

  return (
    <div className="space-y-6">
      {/* Cabecera del módulo */}
      <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="px-2.5 py-0.5 rounded-full text-xs font-bold uppercase tracking-wider bg-emerald-100 text-emerald-800 border border-emerald-200">
                Consola de Auditoría (Bloque 6C)
              </span>
              <span className="text-xs text-slate-500 font-medium">
                Tabla PostgreSQL: <code className="text-slate-700 bg-slate-100 px-1 py-0.5 rounded">audit_logs</code>
              </span>
            </div>
            <h2 className="text-xl font-bold text-slate-900">Auditoría, Usuarios y Trazabilidad</h2>
            <p className="text-xs text-slate-500 mt-1">
              Registro inmutable de acciones críticas para cumplimiento normativo y trazabilidad empresarial.
              Los eventos solo pueden consultarse: no existe edición ni eliminación desde esta interfaz.
            </p>
          </div>

          <div className="text-xs text-slate-500 bg-slate-50 p-3 rounded-xl border border-slate-200 max-w-xs">
            <span className="font-semibold block text-slate-700">Estado de autenticación individual:</span>
            {session?.fullName || session?.userName} · {session?.roles.join(', ')}.
            Los actores históricos conservan su atribución original; los datos reservados no se reconstruyen.
          </div>
        </div>
      </div>

      {/* Barra de filtros */}
      <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-soft">
        <div className="flex items-center justify-between mb-3">
          <h3 className="font-bold text-slate-900 text-sm">Filtros de búsqueda</h3>
          {hasActiveFilters && (
            <button
              type="button"
              onClick={handleResetFilters}
              className="px-3 py-1.5 rounded-xl text-xs font-semibold text-violet-700 bg-violet-50 hover:bg-violet-100 border border-violet-200"
            >
              Limpiar filtros activos
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Módulo</label>
            <select
              value={filters.module ?? ''}
              onChange={(e) => handleFilterChange({ module: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            >
              <option value="">Todos los módulos</option>
              {filterOptions.modules.map((m) => (
                <option key={m} value={m}>
                  {m}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Entidad afectada</label>
            <select
              value={filters.entityName ?? ''}
              onChange={(e) => handleFilterChange({ entityName: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            >
              <option value="">Todas las entidades</option>
              {filterOptions.entityNames.map((e) => (
                <option key={e} value={e}>
                  {e}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Operación</label>
            <select
              value={filters.action ?? ''}
              onChange={(e) => handleFilterChange({ action: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            >
              <option value="">Todas las operaciones</option>
              {filterOptions.actions.map((a) => (
                <option key={a} value={a}>
                  {a}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Resultado</label>
            <select
              value={filters.result ?? ''}
              onChange={(e) => handleFilterChange({ result: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            >
              <option value="">Todos los resultados</option>
              {filterOptions.results.map((r) => (
                <option key={r} value={r}>
                  {r}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Tipo de actor</label>
            <select
              value={filters.actorType ?? ''}
              onChange={(e) => handleFilterChange({ actorType: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            >
              <option value="">Todos los tipos de actor</option>
              {filterOptions.actorTypes.map((a) => (
                <option key={a} value={a}>
                  {ACTOR_TYPE_LABELS[a] ?? a}
                </option>
              ))}
            </select>
          </div>

          <form onSubmit={handleApplyTextFilters} className="lg:col-span-2">
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">
              Entidad/código y responsable
            </label>
            <div className="flex gap-1.5">
              <input
                type="text"
                value={entityIdDraft}
                onChange={(e) => setEntityIdDraft(e.target.value)}
                placeholder="Código o ID de registro…"
                className="w-full rounded-xl border border-slate-300 px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              />
              <input
                type="text"
                value={performedByDraft}
                onChange={(e) => setPerformedByDraft(e.target.value)}
                placeholder="Responsable / operador…"
                className="w-full rounded-xl border border-slate-300 px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
              />
              <button
                type="submit"
                className="px-2.5 py-1.5 rounded-xl bg-slate-900 text-white text-xs font-semibold hover:bg-slate-800 shrink-0"
              >
                Buscar
              </button>
            </div>
          </form>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Desde (hora CR)</label>
            <input
              type="date"
              value={filters.dateFrom ?? ''}
              onChange={(e) => handleFilterChange({ dateFrom: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-slate-600 mb-1">Hasta (hora CR)</label>
            <input
              type="date"
              value={filters.dateTo ?? ''}
              onChange={(e) => handleFilterChange({ dateTo: e.target.value || undefined })}
              className="w-full rounded-xl border border-slate-300 px-3 py-1.5 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-violet-500"
            />
          </div>
        </div>
      </div>

      {/* Tabla de Registros */}
      <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
        <div className="flex items-center justify-between mb-4">
          <h3 className="font-bold text-slate-900 text-sm">Eventos de Auditoría</h3>
          <span className="text-[11px] font-semibold text-slate-500">
            Total filtrado: {pagination.totalFilteredCount} · Página {pagination.page} de{' '}
            {Math.max(pagination.totalPages, 1)}
          </span>
        </div>

        {isLoading ? (
          <div className="py-12 text-center text-xs text-slate-500">
            Cargando registros de auditoría...
          </div>
        ) : loadError ? (
          <div className="py-10 text-center">
            <p className="text-sm font-semibold text-rose-700 mb-1">
              No fue posible cargar el historial de auditoría.
            </p>
            <p className="text-xs text-slate-500">{loadError}</p>
          </div>
        ) : logs.length === 0 ? (
          <div className="py-10 text-center text-xs text-slate-500">
            No se encontraron eventos de auditoría con los filtros seleccionados.
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs text-slate-600">
                <thead>
                  <tr className="border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-400">
                    <th className="pb-3">Fecha / Hora (CR)</th>
                    <th className="pb-3">Módulo</th>
                    <th className="pb-3">Operación</th>
                    <th className="pb-3">Entidad / Código</th>
                    <th className="pb-3">Actor</th>
                    <th className="pb-3">Resultado</th>
                    <th className="pb-3 text-right">Detalle</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 font-medium">
                  {logs.map((log) => (
                    <tr key={log.id} className="hover:bg-slate-50/70 transition-colors">
                      <td className="py-3 font-mono text-[11px] text-slate-500 whitespace-nowrap">
                        {log.timestampCostaRica}
                      </td>
                      <td className="py-3 font-semibold text-slate-800">
                        <span className="px-2 py-0.5 rounded bg-slate-100 text-slate-700">{log.module}</span>
                      </td>
                      <td className="py-3 font-medium text-slate-900">{log.action}</td>
                      <td className="py-3 text-slate-600">
                        <div className="font-semibold text-slate-800">{log.entityName}</div>
                        {log.entityId && (
                          <div className="font-mono text-[11px] text-slate-500">{log.entityId}</div>
                        )}
                      </td>
                      <td className="py-3 text-slate-600">
                        <div className="font-mono text-[11px]">{reservedDetails ? 'Detalle reservado' : log.performedBy || 'Sin responsable registrado'}</div>
                        <div className="text-[10px] text-slate-400">
                          {ACTOR_TYPE_LABELS[log.actorType] ?? log.actorType}
                          {log.isVerifiedIndividualActor ? '' : ' (no verificado)'}
                        </div>
                      </td>
                      <td className="py-3">
                        <span
                          className={`px-2 py-0.5 rounded text-[10px] font-semibold border ${
                            RESULT_BADGE_CLASSES[log.result] ??
                            'bg-slate-50 text-slate-700 border-slate-200'
                          }`}
                        >
                          {log.result}
                        </span>
                        {log.isSyntheticData && (
                          <span className="ml-1 px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-50 text-amber-700 border border-amber-200">
                            Sintético
                          </span>
                        )}
                      </td>
                      <td className="py-3 text-right">
                        <button
                          type="button"
                          onClick={() => setSelectedLog(log)}
                          className="px-2.5 py-1 rounded-lg text-[11px] font-semibold text-violet-700 bg-violet-50 hover:bg-violet-100 border border-violet-200"
                        >
                          Ver detalle
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {/* Paginación */}
            <div className="flex items-center justify-between mt-4 pt-3 border-t border-slate-100">
              <button
                type="button"
                disabled={!pagination.page || pagination.page <= 1}
                onClick={() => goToPage(pagination.page - 1)}
                className="px-3 py-1.5 rounded-xl text-xs font-semibold text-slate-600 bg-slate-50 hover:bg-slate-100 border border-slate-200 disabled:opacity-40 disabled:cursor-not-allowed"
              >
                ← Anterior
              </button>
              <span className="text-[11px] text-slate-500">
                Mostrando {logs.length} de {pagination.totalFilteredCount} eventos
              </span>
              <button
                type="button"
                disabled={pagination.page >= pagination.totalPages}
                onClick={() => goToPage(pagination.page + 1)}
                className="px-3 py-1.5 rounded-xl text-xs font-semibold text-slate-600 bg-slate-50 hover:bg-slate-100 border border-slate-200 disabled:opacity-40 disabled:cursor-not-allowed"
              >
                Siguiente →
              </button>
            </div>
          </>
        )}
      </div>

      {/* Panel de detalle */}
      {selectedLog && (
        <div
          className="fixed inset-0 z-50 bg-black/40 backdrop-blur-sm flex items-center justify-center p-4"
          onClick={() => setSelectedLog(null)}
        >
          <div
            className="bg-white rounded-2xl p-6 max-w-lg w-full shadow-2xl border border-slate-200"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-center justify-between mb-4">
              <h3 className="font-bold text-slate-900 text-sm">Detalle del evento #{selectedLog.id}</h3>
              <button
                type="button"
                onClick={() => setSelectedLog(null)}
                className="text-slate-400 hover:text-slate-700"
                aria-label="Cerrar"
              >
                ✕
              </button>
            </div>
            <dl className="space-y-2 text-xs">
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Fecha / Hora (CR)</dt>
                <dd className="text-slate-800 font-mono">{selectedLog.timestampCostaRica}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Módulo</dt>
                <dd className="text-slate-800">{selectedLog.module}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Operación</dt>
                <dd className="text-slate-800">{selectedLog.action}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Entidad</dt>
                <dd className="text-slate-800">{selectedLog.entityName}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Código / ID</dt>
                <dd className="text-slate-800 font-mono">{selectedLog.entityId || '—'}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Responsable declarado</dt>
                <dd className="text-slate-800 font-mono text-right">{reservedDetails ? 'Detalle reservado' : selectedLog.performedBy || 'Sin responsable registrado'}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Tipo de actor</dt>
                <dd className="text-slate-800 text-right">
                  {ACTOR_TYPE_LABELS[selectedLog.actorType] ?? selectedLog.actorType}
                </dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Dirección IP</dt>
                <dd className="text-slate-800 font-mono">{reservedDetails ? 'Detalle reservado' : selectedLog.ipAddress || 'Sin dirección registrada'}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="font-semibold text-slate-500">Resultado</dt>
                <dd className="text-slate-800">{selectedLog.result}</dd>
              </div>
              <div>
                <dt className="font-semibold text-slate-500 mb-1">Detalle</dt>
                <dd className="text-slate-700 bg-slate-50 rounded-lg p-2 break-words">
                  {reservedDetails ? 'Detalle reservado' : selectedLog.details || 'Sin detalle adicional registrado.'}
                </dd>
              </div>
            </dl>
            {selectedTarget && selectedEntityId && Number.isSafeInteger(selectedEntityId) && canAccessModule(selectedTarget[0]) && (
              <button type="button" className="mt-4 px-4 py-2 rounded-xl bg-indigo-50 text-indigo-700 text-sm font-semibold"
                onClick={() => {
                  setSelectedLog(null);
                  onNavigateToEntity(selectedTarget[0], selectedTarget[1], selectedEntityId);
                }}>
                Abrir expediente asociado
              </button>
            )}
          </div>
        </div>
      )}
    </div>
  );
};
