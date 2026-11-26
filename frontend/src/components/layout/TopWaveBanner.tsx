import React from 'react';
import { HealthCheckData } from '../../types/health';

interface TopWaveBannerProps {
  onOpenMobile: () => void;
  health: HealthCheckData | null;
  onOpenHealthModal: () => void;
}

export const TopWaveBanner: React.FC<TopWaveBannerProps> = ({
  onOpenMobile,
  health,
  onOpenHealthModal,
}) => {
  const isHealthy = health?.status === 'Healthy' && health?.database.connected === true;

  return (
    <div className="relative bg-[#0A0B1A] text-white overflow-hidden px-6 pt-5 pb-16 lg:px-10 lg:pt-6 lg:pb-20">
      {/* Fondo Vectorial de Ondas Abstractas & Resplandores Etereos Violeta y Azul Eléctrico */}
      <div className="absolute inset-0 pointer-events-none overflow-hidden">
        {/* Curvas de onda luminosas y translúcidas exactamente como en la imagen */}
        <svg
          className="absolute right-0 top-0 w-[900px] h-[340px] max-w-none opacity-80"
          viewBox="0 0 900 340"
          fill="none"
          xmlns="http://www.w3.org/2000/svg"
        >
          <defs>
            <linearGradient id="purpleGlow" x1="100%" y1="0%" x2="0%" y2="100%">
              <stop offset="0%" stopColor="#8B5CF6" stopOpacity="0.7" />
              <stop offset="50%" stopColor="#6366F1" stopOpacity="0.4" />
              <stop offset="100%" stopColor="#0B0C1E" stopOpacity="0" />
            </linearGradient>

            <linearGradient id="blueGlow" x1="0%" y1="0%" x2="100%" y2="100%">
              <stop offset="0%" stopColor="#38BDF8" stopOpacity="0.5" />
              <stop offset="60%" stopColor="#2563EB" stopOpacity="0.3" />
              <stop offset="100%" stopColor="#0A0B1A" stopOpacity="0" />
            </linearGradient>
          </defs>

          {/* Velo de onda púrpura fluido */}
          <path
            d="M 200,340 C 350,180 500,60 900,10 L 900,340 Z"
            fill="url(#purpleGlow)"
          />

          {/* Velo de onda azul eléctrico fluido */}
          <path
            d="M 380,340 C 520,210 650,90 900,80 L 900,340 Z"
            fill="url(#blueGlow)"
          />

          {/* Líneas de cresta de onda hiper-definidas */}
          <path
            d="M 120,340 C 320,170 540,50 900,30"
            stroke="#A855F7"
            strokeWidth="1.5"
            strokeOpacity="0.6"
            fill="none"
          />
          <path
            d="M 280,340 C 460,190 660,80 900,90"
            stroke="#38BDF8"
            strokeWidth="1.2"
            strokeOpacity="0.5"
            fill="none"
          />
        </svg>

        {/* Patrón de puntos matriciales en esquina superior derecha (idéntico a la imagen) */}
        <div className="absolute right-28 top-8 opacity-25">
          <svg width="120" height="48" fill="none">
            <pattern id="dotPattern" x="0" y="0" width="12" height="12" patternUnits="userSpaceOnUse">
              <circle cx="2" cy="2" r="1.2" fill="#E0E7FF" />
            </pattern>
            <rect width="120" height="48" fill="url(#dotPattern)" />
          </svg>
        </div>

        {/* Resplandor violeta en centro superior */}
        <div className="absolute top-0 right-1/4 w-96 h-48 bg-[#7C3AED]/20 rounded-full blur-3xl" />
      </div>

      {/* Barra de Acciones Superior: Hamburguesa (móvil), Health Check, Búsqueda, Notificaciones y Perfil */}
      <div className="relative z-10 flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <button
            onClick={onOpenMobile}
            className="p-1.5 -ml-1.5 rounded-lg text-slate-300 hover:text-white hover:bg-white/10 lg:hidden"
            aria-label="Abrir Menú"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 6h16M4 12h16M4 18h16" />
            </svg>
          </button>
        </div>

        {/* Iconos de la cabecera superior derecha (idénticos a la imagen de referencia) */}
        <div className="flex items-center gap-3">
          {/* Pill de Telemetría / Health Check integrado armónicamente */}
          <button
            onClick={onOpenHealthModal}
            className={`hidden sm:flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-medium border transition-colors ${
              isHealthy
                ? 'bg-emerald-500/15 border-emerald-400/30 text-emerald-300 hover:bg-emerald-500/25'
                : 'bg-amber-500/15 border-amber-400/30 text-amber-300 hover:bg-amber-500/25'
            }`}
            title="Ver telemetría del Backend y PostgreSQL"
          >
            <span className={`w-1.5 h-1.5 rounded-full ${isHealthy ? 'bg-emerald-400 animate-pulse' : 'bg-amber-400'}`} />
            <span>{isHealthy ? 'API & DB Online' : 'Verificando API'}</span>
          </button>

          {/* Icono de Búsqueda */}
          <button className="w-8 h-8 rounded-full bg-white/5 border border-white/10 hover:bg-white/15 flex items-center justify-center text-slate-300 hover:text-white transition-colors">
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M21 21l-4.35-4.35M16.65 16.65A7.5 7.5 0 1116.65 2a7.5 7.5 0 010 14.65z" />
            </svg>
          </button>

          {/* Icono de Campana con Punto Rojo de Notificación */}
          <button className="relative w-8 h-8 rounded-full bg-white/5 border border-white/10 hover:bg-white/15 flex items-center justify-center text-slate-300 hover:text-white transition-colors">
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9" />
            </svg>
            <span className="absolute top-1 right-1 w-2 h-2 bg-rose-500 rounded-full ring-2 ring-[#0A0B1A]" />
          </button>

          {/* Icono de Perfil de Usuario */}
          <button className="w-8 h-8 rounded-full bg-white/5 border border-white/10 hover:bg-white/15 flex items-center justify-center text-slate-300 hover:text-white transition-colors">
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
            </svg>
          </button>
        </div>
      </div>

      {/* Saludo y Título del Módulo Principal (Fiel a la imagen) */}
      <div className="relative z-10 max-w-3xl">
        <p className="text-xs text-slate-300/90 font-medium mb-1 tracking-wide">
          Jue, 28 de noviembre
        </p>
        <h1 className="text-3xl lg:text-4xl font-extrabold text-white tracking-tight">
          Hola, Juan
        </h1>
        <p className="text-xs lg:text-sm text-slate-300/80 font-normal mt-1">
          Gestión integral de talento, procesos y servicios
        </p>
      </div>
    </div>
  );
};
