import React from 'react';
import { ModuleId } from '../../types/navigation';

interface DashboardPageProps {
  onNavigateToModule: (module: ModuleId) => void;
}

export const DashboardPage: React.FC<DashboardPageProps> = ({ onNavigateToModule }) => {
  return (
    <div className="space-y-6 -mt-10 lg:-mt-12 relative z-20">
      {/* 1. Fila Superior: 4 Tarjetas de Métricas KPI con Curvas Sparkline */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-5">
        {/* Tarjeta 1: Procesos activos */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Procesos activos</span>
          </div>

          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">12</div>

          <div className="mt-3 flex items-center justify-between">
            <span className="text-xs font-semibold text-emerald-600 flex items-center gap-0.5">
              <span>↑</span> +20%
            </span>
            {/* Sparkline Púrpura Fluido */}
            <svg className="w-24 h-7 overflow-visible" viewBox="0 0 80 24">
              <path
                d="M 2,18 C 20,20 35,4 50,14 C 65,22 72,6 78,8"
                fill="none"
                stroke="#A855F7"
                strokeWidth="2.5"
                strokeLinecap="round"
              />
            </svg>
          </div>
        </div>

        {/* Tarjeta 2: Vacantes abiertas */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EFF6FF] text-[#3B82F6] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
                <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Vacantes abiertas</span>
          </div>

          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">18</div>

          <div className="mt-3 flex items-center justify-between">
            <span className="text-xs font-semibold text-emerald-600 flex items-center gap-0.5">
              <span>↑</span> +12%
            </span>
            {/* Sparkline Azul Eléctrico Fluido */}
            <svg className="w-24 h-7 overflow-visible" viewBox="0 0 80 24">
              <path
                d="M 2,16 C 18,18 30,22 45,12 C 60,2 68,14 78,6"
                fill="none"
                stroke="#38BDF8"
                strokeWidth="2.5"
                strokeLinecap="round"
              />
            </svg>
          </div>
        </div>

        {/* Tarjeta 3: Candidatos en proceso */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#F5F3FF] text-[#8B5CF6] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M12 4.354a4 4 0 110 5.292M15 21H3v-1a6 6 0 0112 0v1zm0 0h6v-1a6 6 0 00-9-5.197M13 7a4 4 0 11-8 0 4 4 0 018 0z" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Candidatos en proceso</span>
          </div>

          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">48</div>

          <div className="mt-3 flex items-center justify-between">
            <span className="text-xs font-semibold text-emerald-600 flex items-center gap-0.5">
              <span>↑</span> +27%
            </span>
            {/* Sparkline Púrpura Fluido */}
            <svg className="w-24 h-7 overflow-visible" viewBox="0 0 80 24">
              <path
                d="M 2,20 C 22,22 32,8 48,15 C 62,20 70,4 78,8"
                fill="none"
                stroke="#A855F7"
                strokeWidth="2.5"
                strokeLinecap="round"
              />
            </svg>
          </div>
        </div>

        {/* Tarjeta 4: Cumplimiento de plazos */}
        <div className="bg-white rounded-2xl p-5 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 hover:shadow-md transition-shadow">
          <div className="flex items-center gap-3 mb-2">
            <div className="w-8 h-8 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <circle cx="12" cy="12" r="10" />
                <circle cx="12" cy="12" r="6" />
                <circle cx="12" cy="12" r="2" />
              </svg>
            </div>
            <span className="text-xs font-medium text-slate-500">Cumplimiento de plazos</span>
          </div>

          <div className="text-3xl font-extrabold text-[#0D0E22] tracking-tight">92%</div>

          <div className="mt-3 flex items-center justify-between">
            <span className="text-xs font-semibold text-emerald-600 flex items-center gap-0.5">
              <span>↑</span> +5 p.p.
            </span>
            {/* Sparkline Cyan/Celeste Fluido */}
            <svg className="w-24 h-7 overflow-visible" viewBox="0 0 80 24">
              <path
                d="M 2,16 C 16,14 28,24 45,18 C 62,12 68,6 78,8"
                fill="none"
                stroke="#38BDF8"
                strokeWidth="2.5"
                strokeLinecap="round"
              />
            </svg>
          </div>
        </div>
      </div>

      {/* 2. Fila Media: Procesos de Reclutamiento (Funnel) + Desempeño del Mes (Gráfico Spline) */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
        {/* Flujo General por Etapas (7 columnas en pantallas grandes) */}
        <div className="lg:col-span-7 bg-white rounded-2xl p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 flex flex-col justify-between">
          <div className="flex items-center justify-between mb-6">
            <div>
              <h3 className="text-base font-bold text-slate-900">Procesos de reclutamiento</h3>
              <p className="text-xs text-slate-400 mt-0.5">Flujo general por etapas</p>
            </div>
            <button
              onClick={() => onNavigateToModule('talento')}
              className="text-xs font-semibold text-[#6366F1] hover:text-[#4F46E5] flex items-center gap-1 transition-colors"
            >
              <span>Ver todos</span>
              <span>→</span>
            </button>
          </div>

          {/* Stepper horizontal de 8 etapas fiel a la imagen */}
          <div className="relative my-4">
            {/* Línea horizontal de conexión detrás de los nodos */}
            <div className="absolute top-5 left-4 right-4 h-0.5 bg-slate-200 -z-0" />

            <div className="grid grid-cols-4 sm:grid-cols-8 gap-2 relative z-10 text-center">
              {/* Etapa 1: Perfil (Activo, círculo violeta brillante) */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-gradient-to-tr from-[#6366F1] to-[#8B5CF6] text-white flex items-center justify-center shadow-md shadow-indigo-300 ring-4 ring-indigo-50">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
                  </svg>
                </div>
                <span className="text-[11px] font-semibold text-slate-700 mt-2">Perfil</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">12</span>
              </div>

              {/* Etapa 2: Atracción */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Atracción</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">11</span>
              </div>

              {/* Etapa 3: Evaluación */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Evaluación</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">9</span>
              </div>

              {/* Etapa 4: Entrevistas */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <rect x="3" y="4" width="18" height="18" rx="2" ry="2" />
                    <line x1="16" y1="2" x2="16" y2="6" />
                    <line x1="8" y1="2" x2="8" y2="6" />
                    <line x1="3" y1="10" x2="21" y2="10" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Entrevistas</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">6</span>
              </div>

              {/* Etapa 5: Referencias */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Referencias</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">5</span>
              </div>

              {/* Etapa 6: Finalistas */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Finalistas</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">4</span>
              </div>

              {/* Etapa 7: Contratación */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M14.828 14.828a4 4 0 01-5.656 0M9 10h.01M15 10h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Contratación</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">3</span>
              </div>

              {/* Etapa 8: Seguimiento */}
              <div className="flex flex-col items-center">
                <div className="w-10 h-10 rounded-full bg-white border-2 border-slate-200 text-slate-600 flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
                  </svg>
                </div>
                <span className="text-[11px] font-medium text-slate-600 mt-2">Seguimiento</span>
                <span className="text-xs font-bold text-slate-900 mt-0.5">3</span>
              </div>
            </div>
          </div>
        </div>

        {/* Gráfico de Desempeño del Mes (5 columnas en pantallas grandes) */}
        <div className="lg:col-span-5 bg-white rounded-2xl p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 flex flex-col justify-between">
          <div className="flex items-center justify-between mb-4">
            <div>
              <h3 className="text-base font-bold text-slate-900">Desempeño del mes</h3>
              <p className="text-xs text-slate-400 mt-0.5">Procesos iniciados vs. cerrados</p>
            </div>
            {/* Leyenda con puntos */}
            <div className="flex items-center gap-3 text-xs">
              <span className="flex items-center gap-1.5 font-medium text-slate-600">
                <span className="w-2 h-2 rounded-full bg-[#6366F1]" />
                Iniciados
              </span>
              <span className="flex items-center gap-1.5 font-medium text-slate-600">
                <span className="w-2 h-2 rounded-full bg-[#38BDF8]" />
                Cerrados
              </span>
            </div>
          </div>

          {/* Gráfico SVG de Áreas y Curvas Spline idéntico a la imagen */}
          <div className="relative pt-2">
            <svg viewBox="0 0 320 130" className="w-full h-32 overflow-visible">
              <defs>
                <linearGradient id="purpleArea" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor="#8B5CF6" stopOpacity="0.25" />
                  <stop offset="100%" stopColor="#8B5CF6" stopOpacity="0.0" />
                </linearGradient>

                <linearGradient id="blueArea" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor="#38BDF8" stopOpacity="0.25" />
                  <stop offset="100%" stopColor="#38BDF8" stopOpacity="0.0" />
                </linearGradient>
              </defs>

              {/* Líneas horizontales de guía */}
              <line x1="20" y1="10" x2="310" y2="10" stroke="#F1F5F9" strokeWidth="1" />
              <line x1="20" y1="40" x2="310" y2="40" stroke="#F1F5F9" strokeWidth="1" />
              <line x1="20" y1="70" x2="310" y2="70" stroke="#F1F5F9" strokeWidth="1" />
              <line x1="20" y1="100" x2="310" y2="100" stroke="#F1F5F9" strokeWidth="1" />

              {/* Rótulos del eje Y */}
              <text x="10" y="14" fill="#94A3B8" fontSize="8" textAnchor="end">20</text>
              <text x="10" y="44" fill="#94A3B8" fontSize="8" textAnchor="end">15</text>
              <text x="10" y="74" fill="#94A3B8" fontSize="8" textAnchor="end">10</text>
              <text x="10" y="104" fill="#94A3B8" fontSize="8" textAnchor="end">5</text>
              <text x="10" y="118" fill="#94A3B8" fontSize="8" textAnchor="end">0</text>

              {/* Área y Curva Púrpura (Iniciados) */}
              <path
                d="M 30,105 C 80,103 140,48 200,52 C 260,56 280,26 310,24 L 310,115 L 30,115 Z"
                fill="url(#purpleArea)"
              />
              <path
                d="M 30,105 C 80,103 140,48 200,52 C 260,56 280,26 310,24"
                fill="none"
                stroke="#6366F1"
                strokeWidth="2.5"
                strokeLinecap="round"
              />
              <circle cx="310" cy="24" r="3.5" fill="#6366F1" stroke="#FFFFFF" strokeWidth="1.5" />

              {/* Área y Curva Azul (Cerrados) */}
              <path
                d="M 30,114 C 90,112 150,88 200,92 C 250,96 280,68 310,64 L 310,115 L 30,115 Z"
                fill="url(#blueArea)"
              />
              <path
                d="M 30,114 C 90,112 150,88 200,92 C 250,96 280,68 310,64"
                fill="none"
                stroke="#38BDF8"
                strokeWidth="2"
                strokeLinecap="round"
              />
              <circle cx="310" cy="64" r="3.5" fill="#38BDF8" stroke="#FFFFFF" strokeWidth="1.5" />

              {/* Rótulos del eje X: S1, S2, S3, S4 */}
              <text x="50" y="128" fill="#94A3B8" fontSize="9" textAnchor="middle">S1</text>
              <text x="135" y="128" fill="#94A3B8" fontSize="9" textAnchor="middle">S2</text>
              <text x="220" y="128" fill="#94A3B8" fontSize="9" textAnchor="middle">S3</text>
              <text x="305" y="128" fill="#94A3B8" fontSize="9" textAnchor="middle">S4</text>
            </svg>
          </div>
        </div>
      </div>

      {/* 3. Fila Inferior: Procesos Recientes + Próximas Actividades */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
        {/* Procesos Recientes */}
        <div className="bg-white rounded-2xl p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100">
          <div className="mb-4">
            <h3 className="text-base font-bold text-slate-900">Procesos recientes</h3>
            <p className="text-xs text-slate-400 mt-0.5">Últimos procesos en gestión</p>
          </div>

          <div className="divide-y divide-slate-100">
            {/* Item 1: Recepcionista - Hotel Costa Sur */}
            <div className="py-3.5 flex items-center justify-between gap-3 first:pt-1 last:pb-1">
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl border border-slate-200 text-[#6366F1] flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="1.8">
                    <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
                    <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
                  </svg>
                </div>
                <div>
                  <h4 className="text-xs font-bold text-slate-900">Recepcionista</h4>
                  <p className="text-[11px] text-slate-400">Hotel Costa Sur</p>
                </div>
              </div>

              <div className="flex items-center gap-4">
                <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                  Entrevistas
                </span>
                <span className="text-xs text-slate-400 whitespace-nowrap">Hace 2 h</span>
                <button className="text-slate-400 hover:text-slate-600 font-bold tracking-widest text-xs">
                  •••
                </button>
              </div>
            </div>

            {/* Item 2: Analista financiero - Grupo Nova */}
            <div className="py-3.5 flex items-center justify-between gap-3 last:pb-1">
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl border border-slate-200 text-[#3B82F6] flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="1.8">
                    <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
                    <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
                  </svg>
                </div>
                <div>
                  <h4 className="text-xs font-bold text-slate-900">Analista financiero</h4>
                  <p className="text-[11px] text-slate-400">Grupo Nova</p>
                </div>
              </div>

              <div className="flex items-center gap-4">
                <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#E0F2FE] text-[#0284C7]">
                  Evaluación
                </span>
                <span className="text-xs text-slate-400 whitespace-nowrap">Hace 4 h</span>
                <button className="text-slate-400 hover:text-slate-600 font-bold tracking-widest text-xs">
                  •••
                </button>
              </div>
            </div>

            {/* Item 3: Gerente de operaciones - Empresa Pacífico */}
            <div className="py-3.5 flex items-center justify-between gap-3 last:pb-1">
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl border border-slate-200 text-[#10B981] flex items-center justify-center">
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="1.8">
                    <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
                    <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
                  </svg>
                </div>
                <div>
                  <h4 className="text-xs font-bold text-slate-900">Gerente de operaciones</h4>
                  <p className="text-[11px] text-slate-400">Empresa Pacífico</p>
                </div>
              </div>

              <div className="flex items-center gap-4">
                <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#ECFDF5] text-[#059669]">
                  Finalistas
                </span>
                <span className="text-xs text-slate-400 whitespace-nowrap">Hace 1 día</span>
                <button className="text-slate-400 hover:text-slate-600 font-bold tracking-widest text-xs">
                  •••
                </button>
              </div>
            </div>
          </div>
        </div>

        {/* Próximas Actividades */}
        <div className="bg-white rounded-2xl p-6 shadow-[0_4px_20px_rgba(0,0,0,0.04)] border border-slate-100 flex flex-col justify-between">
          <div>
            <div className="flex items-center justify-between mb-4">
              <div>
                <h3 className="text-base font-bold text-slate-900">Próximas actividades</h3>
                <p className="text-xs text-slate-400 mt-0.5">Tareas y compromisos programados</p>
              </div>
              <button
                onClick={() => onNavigateToModule('talento')}
                className="text-xs font-semibold text-[#6366F1] hover:text-[#4F46E5] flex items-center gap-1 transition-colors"
              >
                <span>Ver agenda</span>
                <span>→</span>
              </button>
            </div>

            {/* Lista cronológica con icono lateral y línea de puntos */}
            <div className="flex gap-4 pt-1">
              {/* Icono de Calendario Violeta */}
              <div className="w-9 h-9 rounded-xl bg-[#EEF2FF] text-[#6366F1] flex items-center justify-center shrink-0">
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                  <rect x="3" y="4" width="18" height="18" rx="2" ry="2" />
                  <line x1="16" y1="2" x2="16" y2="6" />
                  <line x1="8" y1="2" x2="8" y2="6" />
                  <line x1="3" y1="10" x2="21" y2="10" />
                </svg>
              </div>

              {/* Lista con puntos de color y timestamps */}
              <div className="flex-1 space-y-4">
                {/* Tarea 1 */}
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-start gap-2.5">
                    <span className="w-2 h-2 rounded-full bg-[#6366F1] mt-1.5 shrink-0" />
                    <div>
                      <h4 className="text-xs font-bold text-slate-900">
                        Entrevista – Candidata finalista
                      </h4>
                      <p className="text-[11px] text-slate-400">
                        Recepcionista · Hotel Costa Sur
                      </p>
                    </div>
                  </div>
                  <span className="text-xs text-slate-500 font-medium whitespace-nowrap">
                    10:00 a.m.
                  </span>
                </div>

                {/* Tarea 2 */}
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-start gap-2.5">
                    <span className="w-2 h-2 rounded-full bg-[#6366F1] mt-1.5 shrink-0" />
                    <div>
                      <h4 className="text-xs font-bold text-slate-900">
                        Presentación de finalistas
                      </h4>
                      <p className="text-[11px] text-slate-400">
                        Analista financiero · Grupo Nova
                      </p>
                    </div>
                  </div>
                  <span className="text-xs text-slate-500 font-medium whitespace-nowrap">
                    2:00 p.m.
                  </span>
                </div>

                {/* Tarea 3 */}
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-start gap-2.5">
                    <span className="w-2 h-2 rounded-full bg-[#6366F1] mt-1.5 shrink-0" />
                    <div>
                      <h4 className="text-xs font-bold text-slate-900">
                        Reunión de seguimiento
                      </h4>
                      <p className="text-[11px] text-slate-400">
                        Gerente de operaciones · Empresa Pacífico
                      </p>
                    </div>
                  </div>
                  <span className="text-xs text-slate-500 font-medium whitespace-nowrap">
                    4:00 p.m.
                  </span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Aviso de Transparencia de Datos Sintéticos para Fase 1 */}
      <div className="text-center py-2">
        <p className="text-[11px] text-slate-400">
          <span className="font-semibold text-slate-500">Nota de Arquitectura Fase 1:</span> Los datos mostrados corresponden a valores sintéticos de demostración que reproducen fielmente el diseño de referencia aprobado para <strong>Agile Talent Partner S.A.</strong>
        </p>
      </div>
    </div>
  );
};
