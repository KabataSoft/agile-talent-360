import React from 'react';

interface TopWaveBannerProps {
  currentModuleTitle: string;
  currentModuleDescription: string;
}

export const TopWaveBanner: React.FC<TopWaveBannerProps> = ({
  currentModuleTitle,
  currentModuleDescription,
}) => {
  return (
    <div className="relative overflow-hidden bg-[#0A0D1A] text-white rounded-2xl shadow-xl mx-4 sm:mx-6 lg:mx-8 mt-4 border border-indigo-950/40">
      {/* Fondo de Ondas Abstractas Elegantes en SVG con Gradientes Violeta y Azul Eléctrico */}
      <div className="absolute inset-0 pointer-events-none opacity-85">
        <svg
          className="w-full h-full object-cover"
          viewBox="0 0 1200 240"
          preserveAspectRatio="none"
          xmlns="http://www.w3.org/2000/svg"
        >
          <defs>
            {/* Gradiente Azul Eléctrico */}
            <linearGradient id="electricGlow" x1="0%" y1="0%" x2="100%" y2="100%">
              <stop offset="0%" stopColor="#1E1B4B" stopOpacity="0.8" />
              <stop offset="45%" stopColor="#3B82F6" stopOpacity="0.4" />
              <stop offset="100%" stopColor="#06B6D4" stopOpacity="0.1" />
            </linearGradient>

            {/* Gradiente Violeta Púrpura */}
            <linearGradient id="violetGlow" x1="100%" y1="0%" x2="0%" y2="100%">
              <stop offset="0%" stopColor="#8B5CF6" stopOpacity="0.55" />
              <stop offset="60%" stopColor="#6366F1" stopOpacity="0.35" />
              <stop offset="100%" stopColor="#0B0F1C" stopOpacity="0.9" />
            </linearGradient>

            {/* Filtro de Resplandor Neon Sutil */}
            <filter id="neonBlur" x="-20%" y="-20%" width="140%" height="140%">
              <feGaussianBlur stdDeviation="16" result="blur" />
              <feComposite in="SourceGraphic" in2="blur" operator="over" />
            </filter>
          </defs>

          {/* Ondas base suaves */}
          <path
            d="M 0,160 C 240,80 480,240 780,120 C 980,40 1100,100 1200,80 L 1200,240 L 0,240 Z"
            fill="url(#violetGlow)"
          />
          <path
            d="M 0,200 C 320,130 560,70 850,170 C 1040,230 1120,150 1200,160 L 1200,240 L 0,240 Z"
            fill="url(#electricGlow)"
          />
          <path
            d="M 0,220 C 180,170 380,210 650,160 C 920,110 1080,180 1200,190 L 1200,240 L 0,240 Z"
            fill="#0A0D1A"
            fillOpacity="0.6"
          />

          {/* Líneas de onda luminosas y definidas */}
          <path
            d="M 0,140 C 260,60 520,230 820,110 C 1020,30 1140,90 1200,70"
            fill="none"
            stroke="#8B5CF6"
            strokeWidth="1.8"
            strokeOpacity="0.5"
          />
          <path
            d="M 0,180 C 300,110 540,60 830,160 C 1020,220 1110,140 1200,150"
            fill="none"
            stroke="#38BDF8"
            strokeWidth="1.5"
            strokeOpacity="0.45"
          />
        </svg>

        {/* Resplandor radial en esquina derecha */}
        <div className="absolute -top-16 -right-16 w-80 h-80 bg-brand-violet/20 rounded-full blur-3xl pointer-events-none" />
        <div className="absolute -bottom-10 left-1/3 w-96 h-40 bg-brand-electric/15 rounded-full blur-3xl pointer-events-none" />
      </div>

      {/* Contenido del Banner */}
      <div className="relative z-10 px-6 py-7 sm:px-8 sm:py-8 flex flex-col md:flex-row md:items-center justify-between gap-5">
        <div>
          <div className="flex items-center gap-2.5 mb-2">
            <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-semibold bg-indigo-500/20 text-indigo-300 border border-indigo-400/30 tracking-wide uppercase">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse" />
              Agile Talent Partner S.A.
            </span>
            <span className="text-xs text-slate-400 font-medium hidden sm:inline">
              Costa Rica • San José
            </span>
          </div>

          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-white flex items-center gap-3">
            {currentModuleTitle}
          </h1>
          <p className="mt-1 text-sm sm:text-base text-slate-300 max-w-2xl font-normal leading-relaxed">
            {currentModuleDescription}
          </p>
        </div>

        {/* Indicador de Entorno y Versión */}
        <div className="flex sm:flex-col items-start sm:items-end justify-between border-t border-indigo-900/40 sm:border-0 pt-3 sm:pt-0">
          <div className="flex items-center gap-2">
            <span className="text-xs text-slate-300">Fase 1:</span>
            <span className="px-2.5 py-1 text-xs font-medium rounded-md bg-gradient-to-r from-brand-violet to-brand-electric text-white shadow-sm">
              Arquitectura Base & Layout
            </span>
          </div>
          <p className="text-xs text-slate-400 mt-1 font-mono">
            Stack: React • Vite • Tailwind • ASP.NET Core • Postgres
          </p>
        </div>
      </div>
    </div>
  );
};
