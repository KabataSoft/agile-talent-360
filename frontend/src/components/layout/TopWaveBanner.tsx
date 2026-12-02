import React, { useEffect, useState } from 'react';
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
  const [scrollY, setScrollY] = useState(0);
  const [prefersReducedMotion, setPrefersReducedMotion] = useState(false);

  useEffect(() => {
    // Detectar preferencia de movimiento reducido
    const mediaQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
    setPrefersReducedMotion(mediaQuery.matches);

    const handleMediaChange = (e: MediaQueryListEvent) => {
      setPrefersReducedMotion(e.matches);
    };

    mediaQuery.addEventListener('change', handleMediaChange);

    // Efecto parallax discreto en el scroll vertical
    const handleScroll = () => {
      if (!mediaQuery.matches) {
        // Desplazamiento sutil con factor 0.12 y límite máximo de 40px
        const offset = Math.min(window.scrollY * 0.12, 40);
        setScrollY(offset);
      }
    };

    window.addEventListener('scroll', handleScroll, { passive: true });

    return () => {
      mediaQuery.removeEventListener('change', handleMediaChange);
      window.removeEventListener('scroll', handleScroll);
    };
  }, []);

  const isHealthy = health?.status === 'Healthy' && health?.database.connected === true;

  const currentCostaRicaDateLabel = React.useMemo(() => {
    const raw = new Intl.DateTimeFormat('es-CR', {
      timeZone: 'America/Costa_Rica',
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
    }).format(new Date());
    return raw.charAt(0).toUpperCase() + raw.slice(1);
  }, []);

  // Transformación combinada con parallax suave
  const parallaxTransform = prefersReducedMotion ? 'none' : `translate3d(0, ${scrollY}px, 0)`;

  return (
    <div className="relative bg-[#0A0B1A] text-white overflow-hidden px-6 pt-5 pb-16 lg:px-10 lg:pt-6 lg:pb-20">
      {/* =========================================================================
          FONDO VECTORIAL DE ONDAS MULTICAPA ANIMADAS CON RESPLANDOR Y PARALLAX
          ========================================================================= */}
      <div
        className="absolute inset-0 pointer-events-none overflow-hidden transition-transform duration-100 ease-out z-0"
        style={{ transform: parallaxTransform }}
      >
        {/* Resplandores ambientales palpitantes (Violeta y Azul Eléctrico) */}
        <div className="absolute top-0 right-1/4 w-[420px] h-[220px] bg-[#7C3AED]/25 rounded-full blur-3xl animate-ambient-violet" />
        <div className="absolute top-4 right-10 w-[360px] h-[200px] bg-[#0284C7]/20 rounded-full blur-3xl animate-ambient-blue" />

        {/* SVG de Ondas Fluidas Multicapa a Distintas Velocidades */}
        <svg
          className="absolute right-0 top-0 w-[950px] h-[350px] max-w-none opacity-85"
          viewBox="0 0 900 340"
          fill="none"
          xmlns="http://www.w3.org/2000/svg"
        >
          <defs>
            <linearGradient id="purpleGlowAnim" x1="100%" y1="0%" x2="0%" y2="100%">
              <stop offset="0%" stopColor="#8B5CF6" stopOpacity="0.75" />
              <stop offset="50%" stopColor="#6366F1" stopOpacity="0.45" />
              <stop offset="100%" stopColor="#0B0C1E" stopOpacity="0" />
            </linearGradient>

            <linearGradient id="blueGlowAnim" x1="0%" y1="0%" x2="100%" y2="100%">
              <stop offset="0%" stopColor="#38BDF8" stopOpacity="0.55" />
              <stop offset="60%" stopColor="#2563EB" stopOpacity="0.32" />
              <stop offset="100%" stopColor="#0A0B1A" stopOpacity="0" />
            </linearGradient>
          </defs>

          {/* Capa 1: Velo de onda púrpura de fondo (Ciclo 16s) */}
          <g className="animate-wave-primary">
            <path
              d="M 180,340 C 340,175 490,55 900,8 L 900,340 Z"
              fill="url(#purpleGlowAnim)"
            />
          </g>

          {/* Capa 2: Velo de onda azul eléctrico intermedio (Ciclo 20s) */}
          <g className="animate-wave-secondary">
            <path
              d="M 360,340 C 510,205 640,85 900,75 L 900,340 Z"
              fill="url(#blueGlowAnim)"
            />
          </g>

          {/* Capa 3: Líneas de cresta de onda hiper-definidas (Ciclo 14s) */}
          <g className="animate-wave-tertiary">
            <path
              d="M 110,340 C 310,165 530,45 900,25"
              stroke="#A855F7"
              strokeWidth="1.6"
              strokeOpacity="0.65"
              fill="none"
            />
            <path
              d="M 270,340 C 450,185 650,75 900,85"
              stroke="#38BDF8"
              strokeWidth="1.3"
              strokeOpacity="0.55"
              fill="none"
            />
          </g>
        </svg>

        {/* Patrón de puntos matriciales en esquina superior derecha */}
        <div className="absolute right-28 top-8 opacity-25">
          <svg width="120" height="48" fill="none">
            <pattern id="dotPatternAnim" x="0" y="0" width="12" height="12" patternUnits="userSpaceOnUse">
              <circle cx="2" cy="2" r="1.2" fill="#E0E7FF" />
            </pattern>
            <rect width="120" height="48" fill="url(#dotPatternAnim)" />
          </svg>
        </div>
      </div>

      {/* =========================================================================
          CONTENIDO DE LA CABECERA (Z-10 PARA GARANTIZAR INTERACCIÓN Y LEGIBILIDAD)
          ========================================================================= */}
      <div className="relative z-10 flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <button
            onClick={onOpenMobile}
            className="p-1.5 -ml-1.5 rounded-lg text-slate-300 hover:text-white hover:bg-white/10 lg:hidden focus:outline-none focus:ring-2 focus:ring-brand-violet"
            aria-label="Abrir Menú de Navegación"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 6h16M4 12h16M4 18h16" />
            </svg>
          </button>
        </div>

        {/* Iconos de cabecera superior derecha */}
        <div className="flex items-center gap-3">
          {/* Indicador interactivo de telemetría / salud */}
          <button
            onClick={onOpenHealthModal}
            className={`hidden sm:flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-medium border transition-colors focus:outline-none focus:ring-2 focus:ring-brand-violet ${
              isHealthy
                ? 'bg-emerald-500/15 border-emerald-400/30 text-emerald-300 hover:bg-emerald-500/25'
                : 'bg-amber-500/15 border-amber-400/30 text-amber-300 hover:bg-amber-500/25'
            }`}
            title="Ver telemetría del Backend y PostgreSQL"
          >
            <span className={`w-1.5 h-1.5 rounded-full ${isHealthy ? 'bg-emerald-400 animate-pulse' : 'bg-amber-400'}`} />
            <span>{isHealthy ? 'API & DB Online' : 'Verificando API'}</span>
          </button>

          {/* Búsqueda */}
          <button
            className="w-8 h-8 rounded-full bg-white/5 border border-white/10 hover:bg-white/15 flex items-center justify-center text-slate-300 hover:text-white transition-colors focus:outline-none focus:ring-2 focus:ring-brand-violet"
            aria-label="Buscar en el sistema"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M21 21l-4.35-4.35M16.65 16.65A7.5 7.5 0 1116.65 2a7.5 7.5 0 010 14.65z" />
            </svg>
          </button>

          {/* Campana con Punto Rojo */}
          <button
            className="relative w-8 h-8 rounded-full bg-white/5 border border-white/10 hover:bg-white/15 flex items-center justify-center text-slate-300 hover:text-white transition-colors focus:outline-none focus:ring-2 focus:ring-brand-violet"
            aria-label="Notificaciones"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9" />
            </svg>
            <span className="absolute top-1 right-1 w-2 h-2 bg-rose-500 rounded-full ring-2 ring-[#0A0B1A]" />
          </button>

          {/* Perfil de Usuario */}
          <button
            className="w-8 h-8 rounded-full bg-white/5 border border-white/10 hover:bg-white/15 flex items-center justify-center text-slate-300 hover:text-white transition-colors focus:outline-none focus:ring-2 focus:ring-brand-violet"
            aria-label="Perfil de usuario"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
            </svg>
          </button>
        </div>
      </div>

      {/* Saludo y Título del Módulo Principal */}
      <div className="relative z-10 max-w-3xl">
        <p className="text-xs text-slate-300/90 font-medium mb-1 tracking-wide">
          {currentCostaRicaDateLabel} · Hora de Costa Rica
        </p>
        <h1 className="text-3xl lg:text-4xl font-extrabold text-white tracking-tight">
          Agile Talent 360
        </h1>
        <p className="text-xs lg:text-sm text-slate-300/80 font-normal mt-1">
          Gestión integral comercial, operativa, reclutamiento BPM y control económico ERP
        </p>
      </div>
    </div>
  );
};
