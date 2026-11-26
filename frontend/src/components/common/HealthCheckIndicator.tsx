import React from 'react';
import { HealthCheckData } from '../../types/health';

interface HealthCheckIndicatorProps {
  health: HealthCheckData | null;
  isLoading: boolean;
  onRefresh: () => void;
  onClose: () => void;
}

export const HealthCheckIndicator: React.FC<HealthCheckIndicatorProps> = ({
  health,
  isLoading,
  onRefresh,
  onClose,
}) => {
  const isHealthy = health?.status === 'Healthy';
  const isDbConnected = health?.database.connected === true;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-night-950/70 backdrop-blur-sm animate-fadeIn">
      <div className="bg-white rounded-2xl shadow-2xl max-w-xl w-full border border-slate-200 overflow-hidden">
        {/* Cabecera del Modal */}
        <div className="p-5 bg-[#0B0F1C] text-white flex items-center justify-between border-b border-slate-800">
          <div className="flex items-center gap-3">
            <div className="w-8 h-8 rounded-lg bg-indigo-500/20 text-brand-violet flex items-center justify-center border border-indigo-500/30">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
              </svg>
            </div>
            <div>
              <h3 className="font-bold text-base leading-tight">Telemetría & Health Check</h3>
              <p className="text-xs text-slate-400 mt-0.5">Agile Talent 360 Core API • ASP.NET Core & PostgreSQL</p>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-1 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition-colors"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        {/* Cuerpo del Modal */}
        <div className="p-6 space-y-5">
          {/* Tarjeta de Estado Global */}
          <div className={`p-4 rounded-xl border flex items-center justify-between ${
            isHealthy && isDbConnected
              ? 'bg-emerald-50/60 border-emerald-200 text-emerald-900'
              : 'bg-amber-50/70 border-amber-200 text-amber-900'
          }`}>
            <div>
              <span className="text-xs font-semibold uppercase tracking-wider text-slate-500">
                Estado General del Sistema
              </span>
              <h4 className="text-lg font-bold mt-0.5 flex items-center gap-2">
                <span className={`w-2.5 h-2.5 rounded-full ${isHealthy && isDbConnected ? 'bg-emerald-500' : 'bg-amber-500'}`} />
                {health?.status || 'Consultando...'}
              </h4>
              <p className="text-xs text-slate-600 mt-1">
                Servicio: {health?.service || 'Agile Talent 360 API'} ({health?.environment || 'N/A'})
              </p>
            </div>
            <button
              onClick={onRefresh}
              disabled={isLoading}
              className="px-3 py-1.5 rounded-lg bg-white border border-slate-300 text-xs font-semibold text-slate-700 hover:bg-slate-50 shadow-xs flex items-center gap-1.5"
            >
              <svg className={`w-3.5 h-3.5 ${isLoading ? 'animate-spin text-brand-violet' : ''}`} fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
              </svg>
              Recomprobar
            </button>
          </div>

          {/* Desglose de Base de Datos PostgreSQL */}
          <div className="bg-slate-50 rounded-xl p-4 border border-slate-200">
            <div className="flex items-center justify-between mb-2">
              <span className="text-xs font-bold uppercase tracking-wider text-slate-600">
                Base de Datos PostgreSQL (EF Core)
              </span>
              <span className={`text-xs px-2 py-0.5 rounded-full font-bold ${
                isDbConnected
                  ? 'bg-emerald-100 text-emerald-800'
                  : 'bg-rose-100 text-rose-800'
              }`}>
                {isDbConnected ? 'Conectada & Operativa' : 'No Conectada'}
              </span>
            </div>
            <div className="text-xs space-y-1 text-slate-600">
              <div className="flex justify-between">
                <span>Proveedor:</span>
                <span className="font-mono text-slate-800">{health?.database.provider}</span>
              </div>
              <div className="flex justify-between">
                <span>Latencia de respuesta:</span>
                <span className="font-mono text-slate-800">{health?.database.latencyMs || 'N/A'}</span>
              </div>
              {health?.database.errorMessage && (
                <div className="mt-2 p-2 rounded bg-rose-50 border border-rose-200 text-rose-700 text-[11px]">
                  <strong>Detalle de conexión:</strong> {health.database.errorMessage}
                </div>
              )}
            </div>
          </div>

          {/* Estado de Módulos */}
          <div>
            <h5 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2">
              Arquitectura Modular del Sistema
            </h5>
            <div className="grid grid-cols-2 gap-2 text-xs">
              {health?.modules && Object.entries(health.modules).map(([moduleName, status]) => (
                <div key={moduleName} className="p-2.5 rounded-lg bg-white border border-slate-200 shadow-xs flex flex-col justify-between">
                  <span className="font-semibold text-slate-700">{moduleName}</span>
                  <span className={`text-[11px] font-medium mt-1 ${
                    status.includes('Activo') ? 'text-emerald-600 font-bold' : 'text-slate-400'
                  }`}>
                    {status}
                  </span>
                </div>
              ))}
            </div>
          </div>
        </div>

        {/* Pie del Modal */}
        <div className="px-6 py-3.5 bg-slate-50 border-t border-slate-200 flex items-center justify-between text-xs text-slate-500">
          <span>Último chequeo: {health?.timestamp ? new Date(health.timestamp).toLocaleTimeString() : 'N/A'}</span>
          <button
            onClick={onClose}
            className="px-4 py-1.5 rounded-lg bg-slate-800 text-white font-medium hover:bg-slate-700"
          >
            Cerrar
          </button>
        </div>
      </div>
    </div>
  );
};
