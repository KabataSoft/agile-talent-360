import React, { useState } from 'react';
import { HealthCheckData } from '../../types/health';
import { HealthCheckIndicator } from '../common/HealthCheckIndicator';

interface HeaderProps {
  onOpenMobile: () => void;
  health: HealthCheckData | null;
  isLoadingHealth: boolean;
  onRefreshHealth: () => void;
}

export const Header: React.FC<HeaderProps> = ({
  onOpenMobile,
  health,
  isLoadingHealth,
  onRefreshHealth,
}) => {
  const [showHealthModal, setShowHealthModal] = useState(false);

  const isHealthy = health?.status === 'Healthy';
  const isDbConnected = health?.database.connected === true;

  return (
    <>
      <header className="sticky top-0 z-30 bg-white/95 backdrop-blur-md border-b border-slate-200/80 px-4 sm:px-6 lg:px-8 py-3.5 transition-all">
        <div className="flex items-center justify-between gap-4">
          {/* Botón Móvil y Breadcrumb */}
          <div className="flex items-center gap-3">
            <button
              onClick={onOpenMobile}
              className="p-2 -ml-2 rounded-xl text-slate-600 hover:text-slate-900 hover:bg-slate-100 lg:hidden focus:outline-none"
              aria-label="Abrir Menú"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 6h16M4 12h16M4 18h16" />
              </svg>
            </button>

            <div className="flex items-center gap-2 text-xs sm:text-sm">
              <span className="font-semibold text-slate-800">Agile Talent Partner</span>
              <span className="text-slate-300">/</span>
              <span className="text-slate-500 font-medium">Plataforma 360</span>
            </div>
          </div>

          {/* Acciones y Estado del Sistema */}
          <div className="flex items-center gap-3 sm:gap-4">
            {/* Etiqueta de Datos Sintéticos */}
            <span className="hidden md:inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md text-[11px] font-semibold bg-amber-50 text-amber-700 border border-amber-200/80 shadow-xs">
              <svg className="w-3.5 h-3.5 text-amber-500" fill="currentColor" viewBox="0 0 20 20">
                <path fillRule="evenodd" d="M8.257 3.099c.765-1.36 2.722-1.36 3.486 0l5.58 9.92c.75 1.334-.213 2.98-1.742 2.98H4.42c-1.53 0-2.493-1.646-1.743-2.98l5.58-9.92zM11 13a1 1 0 11-2 0 1 1 0 012 0zm-1-8a1 1 0 00-1 1v3a1 1 0 002 0V6a1 1 0 00-1-1z" clipRule="evenodd" />
              </svg>
              DATOS SINTÉTICOS (FASE 1)
            </span>

            {/* Pill Interactivo de Estado del Backend & Health Check */}
            <button
              onClick={() => setShowHealthModal(true)}
              className={`flex items-center gap-2 px-3 py-1.5 rounded-full text-xs font-medium transition-all shadow-xs border ${
                isHealthy && isDbConnected
                  ? 'bg-emerald-50 text-emerald-700 border-emerald-200 hover:bg-emerald-100'
                  : 'bg-amber-50 text-amber-800 border-amber-200 hover:bg-amber-100'
              }`}
              title="Click para ver telemetría de API y PostgreSQL"
            >
              <span className="relative flex h-2 w-2">
                <span
                  className={`animate-ping absolute inline-flex h-full w-full rounded-full opacity-75 ${
                    isHealthy && isDbConnected ? 'bg-emerald-400' : 'bg-amber-400'
                  }`}
                />
                <span
                  className={`relative inline-flex rounded-full h-2 w-2 ${
                    isHealthy && isDbConnected ? 'bg-emerald-500' : 'bg-amber-500'
                  }`}
                />
              </span>
              <span className="hidden sm:inline">
                {isHealthy && isDbConnected ? 'Servicios Saludables' : 'Verificando API / DB'}
              </span>
              <span className="sm:hidden">API</span>
              <svg className="w-3.5 h-3.5 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M19 9l-7 7-7-7" />
              </svg>
            </button>

            {/* Botón de recarga de salud */}
            <button
              onClick={onRefreshHealth}
              disabled={isLoadingHealth}
              className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100 transition-colors"
              title="Actualizar comprobación de salud"
            >
              <svg
                className={`w-4 h-4 ${isLoadingHealth ? 'animate-spin text-brand-electric' : ''}`}
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
              </svg>
            </button>
          </div>
        </div>
      </header>

      {/* Modal de Telemetría y Comprobación de Salud */}
      {showHealthModal && (
        <HealthCheckIndicator
          health={health}
          isLoading={isLoadingHealth}
          onRefresh={onRefreshHealth}
          onClose={() => setShowHealthModal(false)}
        />
      )}
    </>
  );
};
