import React, { useState, useEffect } from 'react';
import { ModuleId, NavItem } from '../../types/navigation';
import { canAccessModule, logout, useSession } from '../../services/auth';

interface SidebarProps {
  currentModule: ModuleId;
  onSelectModule: (module: ModuleId) => void;
  isOpenMobile: boolean;
  onCloseMobile: () => void;
}

export const navItems: NavItem[] = [
  {
    id: 'inicio',
    label: 'Inicio',
    icon: 'home',
    phase: 'Fase 1',
    isImplementedInPhase1: true,
  },
  {
    id: 'crm',
    label: 'Clientes (CRM)',
    icon: 'clients',
    phase: 'Fase 2',
    isImplementedInPhase1: false,
  },
  {
    id: 'oportunidades',
    label: 'Oportunidades',
    icon: 'target',
    phase: 'Fase 2',
    isImplementedInPhase1: false,
  },
  {
    id: 'contratos',
    label: 'Contratos',
    icon: 'document',
    phase: 'Fase 2',
    isImplementedInPhase1: false,
  },
  {
    id: 'talento',
    label: 'Procesos de talento',
    icon: 'layers',
    hasSubmenu: true,
    phase: 'Fase 2',
    isImplementedInPhase1: false,
    subItems: [
      { id: 'talento-vacantes', label: 'Vacantes', phase: '', statusText: 'Operativo' },
      { id: 'talento-candidatos', label: 'Candidatos', phase: '', statusText: 'Operativo' },
      { id: 'talento-entrevistas', label: 'Entrevistas', phase: '', statusText: 'Operativo' },
      { id: 'talento-seguimiento', label: 'Seguimiento', phase: '', statusText: 'Operativo' },
    ],
  },
  {
    id: 'servicios',
    label: 'Servicios',
    icon: 'grid',
    phase: 'Fase 3',
    isImplementedInPhase1: false,
  },
  {
    id: 'erp',
    label: 'Operación (ERP)',
    icon: 'briefcase',
    hasSubmenu: true,
    phase: 'Bloque 5',
    isImplementedInPhase1: false,
    subItems: [
      { id: 'erp', label: 'Panel general ERP', phase: '', statusText: 'Operativo' },
      { id: 'erp-servicios', label: 'Servicios contratados', phase: '', statusText: 'Operativo' },
      { id: 'erp-ingresos', label: 'Ingresos', phase: '', statusText: 'Operativo' },
      { id: 'erp-gastos', label: 'Costos operativos', phase: '', statusText: 'Operativo' },
      { id: 'erp-rentabilidad', label: 'Rentabilidad e indicadores', phase: '', statusText: 'Operativo' },
    ],
  },
  {
    id: 'reportes',
    label: 'Reportes',
    icon: 'chart',
    phase: 'Bloque 6B',
    isImplementedInPhase1: true,
  },
  {
    id: 'auditoria',
    label: 'Auditoría',
    icon: 'shield',
    phase: 'Fase 1',
    isImplementedInPhase1: true,
  },
  { id: 'usuarios', label: 'Usuarios', icon: 'clients', phase: '', isImplementedInPhase1: true },
];

const renderIcon = (icon: string, isActive: boolean) => {
  const strokeClass = isActive ? 'stroke-white' : 'stroke-slate-400 group-hover:stroke-slate-200';

  switch (icon) {
    case 'home':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" d="M3 12l2-2m0 0l7-7 7 7M5 10v10a1 1 0 001 1h3m10-11l2 2m-2-2v10a1 1 0 01-1 1h-3m-6 0a1 1 0 001-1v-4a1 1 0 011-1h2a1 1 0 011 1v4a1 1 0 001 1m-6 0h6" />
        </svg>
      );
    case 'clients':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z" />
        </svg>
      );
    case 'target':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <circle cx="12" cy="12" r="10" />
          <circle cx="12" cy="12" r="6" />
          <circle cx="12" cy="12" r="2" />
        </svg>
      );
    case 'document':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
        </svg>
      );
    case 'layers':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <polygon points="12 2 2 7 12 12 22 7 12 2" />
          <polyline points="2 17 12 22 22 17" />
          <polyline points="2 12 12 17 22 12" />
        </svg>
      );
    case 'grid':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <rect x="3" y="3" width="7" height="7" rx="1.5" />
          <rect x="14" y="3" width="7" height="7" rx="1.5" />
          <rect x="14" y="14" width="7" height="7" rx="1.5" />
          <rect x="3" y="14" width="7" height="7" rx="1.5" />
        </svg>
      );
    case 'briefcase':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
          <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
        </svg>
      );
    case 'chart':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <line x1="18" y1="20" x2="18" y2="10" />
          <line x1="12" y1="20" x2="12" y2="4" />
          <line x1="6" y1="20" x2="6" y2="14" />
        </svg>
      );
    case 'shield':
      return (
        <svg className={`w-4 h-4 ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="1.8" stroke="currentColor">
          <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
          <path d="M9 12l2 2 4-4" />
        </svg>
      );
    default:
      return null;
  }
};

export const Sidebar: React.FC<SidebarProps> = ({
  currentModule,
  onSelectModule,
  isOpenMobile,
  onCloseMobile,
}) => {
  // Estado para controlar qué submenús están abiertos/cerrados
  const session = useSession();
  const [logoutError, setLogoutError] = useState('');
  const [loggingOut, setLoggingOut] = useState(false);
  const [openSubmenus, setOpenSubmenus] = useState<Record<string, boolean>>({
    talento: false,
    erp: false,
  });

  // Si la ruta activa pertenece a un submenú, asegurarse de que ese submenú esté desplegado
  useEffect(() => {
    if (currentModule.startsWith('talento')) {
      setOpenSubmenus((prev) => ({ ...prev, talento: true }));
    } else if (currentModule.startsWith('erp')) {
      setOpenSubmenus((prev) => ({ ...prev, erp: true }));
    }
  }, [currentModule]);

  // Manejar clic en opciones principales
  const handleItemClick = (item: NavItem) => {
    if (item.hasSubmenu) {
      // Alternar apertura/cierre del submenú sin forzar navegación indeseada
      setOpenSubmenus((prev) => ({
        ...prev,
        [item.id]: !prev[item.id],
      }));
    } else {
      // Opción directa sin submenú: navega y cierra en móvil
      onSelectModule(item.id);
      onCloseMobile();
    }
  };

  // Manejar clic en subopciones
  const handleSubItemClick = (subId: ModuleId) => {
    onSelectModule(subId);
    onCloseMobile();
  };

  const handleKeyDown = (e: React.KeyboardEvent, item: NavItem) => {
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      handleItemClick(item);
    }
  };

  return (
    <>
      {/* Overlay para móviles */}
      {isOpenMobile && (
        <div
          onClick={onCloseMobile}
          className="fixed inset-0 z-40 bg-black/70 backdrop-blur-sm lg:hidden transition-opacity"
        />
      )}

      {/* Sidebar Principal (Azul Noche #090A1A, sticky a la altura de pantalla) */}
      <aside
        className={`fixed inset-y-0 left-0 z-50 w-64 bg-[#090A1A] border-r border-[#161834] flex flex-col justify-between transition-transform duration-300 ease-in-out lg:sticky lg:top-0 lg:h-screen lg:translate-x-0 ${
          isOpenMobile ? 'translate-x-0' : '-translate-x-full'
        } relative overflow-hidden shrink-0 select-none`}
      >
        {/* =========================================================================
            ONDAS VECTORIALES ANIMADAS EN LA BASE DEL SIDEBAR (160px DE ALTO, ANCHO COMPLETO)
            ========================================================================= */}
        <div className="absolute bottom-0 left-0 right-0 w-full h-[160px] pointer-events-none overflow-hidden z-0 select-none">
          {/* Resplandores ambientales amplios en violeta y azul eléctrico */}
          <div className="absolute bottom-4 left-2 w-56 h-36 bg-[#8B5CF6]/35 rounded-full blur-2xl animate-ambient-violet" />
          <div className="absolute bottom-0 right-0 w-52 h-32 bg-[#38BDF8]/30 rounded-full blur-2xl animate-ambient-blue" />

          {/* SVG multicapa animado a lo ancho completo (viewBox 360x160 para cobertura total) */}
          <svg
            viewBox="0 0 360 160"
            fill="none"
            xmlns="http://www.w3.org/2000/svg"
            className="w-[130%] h-full max-w-none opacity-90 -ml-4"
          >
            <defs>
              <linearGradient id="sidebarWaveViolet" x1="0%" y1="100%" x2="100%" y2="0%">
                <stop offset="0%" stopColor="#7C3AED" stopOpacity="0.8" />
                <stop offset="50%" stopColor="#8B5CF6" stopOpacity="0.5" />
                <stop offset="100%" stopColor="#0B0C1E" stopOpacity="0.1" />
              </linearGradient>

              <linearGradient id="sidebarWaveBlue" x1="0%" y1="100%" x2="100%" y2="0%">
                <stop offset="0%" stopColor="#0284C7" stopOpacity="0.75" />
                <stop offset="60%" stopColor="#38BDF8" stopOpacity="0.45" />
                <stop offset="100%" stopColor="#090A1A" stopOpacity="0.1" />
              </linearGradient>
            </defs>

            {/* Capa 1: Velo Violeta Fluido de Fondo (Ciclo de 14s) */}
            <g className="animate-sidebar-wave-1">
              <path
                d="M -20,160 C 50,85 130,35 210,90 C 290,145 340,65 420,60 L 420,160 Z"
                fill="url(#sidebarWaveViolet)"
              />
              <path
                d="M -20,160 C 50,85 130,35 210,90 C 290,145 340,65 420,60"
                stroke="#A855F7"
                strokeWidth="2"
                strokeOpacity="0.75"
                fill="none"
              />
            </g>

            {/* Capa 2: Velo Azul Eléctrico Medio (Ciclo de 18s) */}
            <g className="animate-sidebar-wave-2">
              <path
                d="M -30,160 C 60,105 140,50 230,110 C 310,160 370,80 430,75 L 430,160 Z"
                fill="url(#sidebarWaveBlue)"
              />
              <path
                d="M -30,160 C 60,105 140,50 230,110 C 310,160 370,80 430,75"
                stroke="#38BDF8"
                strokeWidth="1.8"
                strokeOpacity="0.7"
                fill="none"
              />
            </g>

            {/* Capa 3: Línea de cresta luminosa rápida (Ciclo de 22s) */}
            <g className="animate-sidebar-wave-3">
              <path
                d="M -10,160 C 70,120 160,70 250,125 C 330,170 380,95 440,90"
                stroke="#C084FC"
                strokeWidth="1.4"
                strokeOpacity="0.85"
                fill="none"
              />
            </g>
          </svg>
        </div>

        {/* =========================================================================
            SECCIÓN SUPERIOR: LOGO Y NAVEGACIÓN PRINCIPAL CON SUBMENÚS
            ========================================================================= */}
        <div className="relative z-10 flex-1 overflow-y-auto custom-scrollbar">
          {/* Logo Corporativo */}
          <div className="px-5 pt-6 pb-5 flex items-center justify-between">
            <div className="flex items-center gap-2.5">
              {/* Trazos inclinados Cyan & Violeta */}
              <div className="flex items-center gap-1">
                <span className="w-1.5 h-6 bg-gradient-to-b from-[#38BDF8] to-[#0284C7] rounded-full transform -skew-x-12 shadow-sm" />
                <span className="w-1.5 h-6 bg-gradient-to-b from-[#A855F7] to-[#7C3AED] rounded-full transform -skew-x-12 shadow-sm" />
              </div>

              {/* Nombre de la Empresa */}
              <div className="flex flex-col">
                <span className="text-white font-bold text-sm leading-tight tracking-wide">
                  Agile Talent
                </span>
                <span className="text-slate-300 text-xs font-normal leading-tight">
                  Partner
                </span>
              </div>

              {/* Badge 360 */}
              <span className="ml-1 px-2 py-0.5 rounded-full text-[10px] font-bold text-white bg-gradient-to-r from-[#6366F1] to-[#4F46E5] shadow-xs">
                360
              </span>
            </div>

            {/* Botón cerrar para móvil */}
            <button
              onClick={onCloseMobile}
              className="p-1 rounded-lg text-slate-400 hover:text-white lg:hidden focus:outline-none"
              aria-label="Cerrar navegación"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>

          {/* Menú de Navegación Principal */}
          <nav className="px-3 space-y-1 pb-4">
            {navItems.filter(item => canAccessModule(item.id)).map((item) => {
              const isDirectlyActive = currentModule === item.id;
              const isChildActive = Boolean(item.subItems?.some((sub) => sub.id === currentModule));
              const isParentActive = isDirectlyActive || isChildActive;
              const isOpen = Boolean(openSubmenus[item.id]);

              return (
                <div key={item.id} className="space-y-0.5">
                  <button
                    onClick={() => handleItemClick(item)}
                    onKeyDown={(e) => handleKeyDown(e, item)}
                    aria-expanded={item.hasSubmenu ? isOpen : undefined}
                    aria-controls={item.hasSubmenu ? `submenu-${item.id}` : undefined}
                    className={`w-full group flex items-center justify-between px-3.5 py-2.5 rounded-xl text-xs font-medium transition-all duration-200 outline-none focus-visible:ring-2 focus-visible:ring-brand-violet ${
                      isDirectlyActive
                        ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-lg shadow-indigo-950/40'
                        : isChildActive
                        ? 'bg-white/10 text-white border-l-2 border-[#6366F1] pl-[12px]'
                        : 'text-slate-300 hover:text-white hover:bg-white/5'
                    }`}
                  >
                    <div className="flex items-center gap-3">
                      {renderIcon(item.icon, isParentActive)}
                      <span className="tracking-wide">{item.label}</span>
                    </div>

                    {/* FLECHAS ÚNICAMENTE EN LAS SECCIONES CON SUBMENÚ */}
                    {item.hasSubmenu && (
                      <svg
                        className={`w-3.5 h-3.5 transition-transform duration-250 ease-in-out ${
                          isOpen
                            ? 'rotate-90 text-white'
                            : 'rotate-0 text-slate-500 group-hover:text-slate-300'
                        }`}
                        fill="none"
                        viewBox="0 0 24 24"
                        stroke="currentColor"
                      >
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
                      </svg>
                    )}
                  </button>

                  {/* SUBMENÚ COLAPSABLE CON TRANSICIÓN SUAVE (250ms) */}
                  {item.hasSubmenu && item.subItems && (
                    <div
                      id={`submenu-${item.id}`}
                      className={`grid transition-all duration-250 ease-in-out ${
                        isOpen
                          ? 'grid-rows-[1fr] opacity-100 py-1'
                          : 'grid-rows-[0fr] opacity-0 py-0 pointer-events-none'
                      }`}
                    >
                      <div className="overflow-hidden ml-3.5 pl-2.5 border-l border-[#1E2849]/80 space-y-1">
                        {item.subItems.filter(sub => canAccessModule(sub.id)).map((sub) => {
                          const isSubActive = currentModule === sub.id;
                          return (
                            <button
                              key={sub.id}
                              onClick={() => handleSubItemClick(sub.id)}
                              className={`w-full flex items-center justify-between px-2 py-1.5 rounded-lg text-[11px] font-medium transition-all text-left outline-none focus-visible:ring-1 focus-visible:ring-brand-violet ${
                                isSubActive
                                  ? 'bg-[#6366F1]/30 text-white font-semibold border-l-2 border-[#8B5CF6] pl-2 shadow-sm'
                                  : 'text-slate-400 hover:text-slate-100 hover:bg-white/5'
                              }`}
                            >
                              <div className="flex items-center gap-2 min-w-0">
                                <span
                                  className={`w-1.5 h-1.5 rounded-full shrink-0 ${
                                    isSubActive ? 'bg-[#A855F7] shadow-sm' : 'bg-slate-600'
                                  }`}
                                />
                                <span className="truncate">{sub.label}</span>
                              </div>

                              {sub.phase && (
                                <span className="text-[8.5px] font-semibold px-1.5 py-0.5 rounded bg-amber-500/15 text-amber-300/90 border border-amber-500/20 shrink-0 ml-1">
                                  {sub.phase}
                                </span>
                              )}
                            </button>
                          );
                        })}
                      </div>
                    </div>
                  )}
                </div>
              );
            })}
          </nav>
        </div>

        {/* =========================================================================
            SECCIÓN INFERIOR: SESIÓN INDIVIDUAL (CON FONDO TRANSLÚCIDO PARA ONDAS)
            ========================================================================= */}
        <div className="relative z-10 p-3 mb-2 border-t border-[#161834]/60">
          <div className="flex items-center justify-between p-2.5 rounded-xl bg-[#090A1A]/85 backdrop-blur-md border border-[#1E2849]/50 hover:bg-white/5 transition-colors cursor-pointer select-none">
            <div className="flex items-center gap-2.5">
              <div className="w-8 h-8 rounded-full bg-gradient-to-br from-[#7C3AED] to-[#4F46E5] text-white font-bold text-xs flex items-center justify-center shadow-sm">
                {session?.fullName?.slice(0, 1) || session?.userName?.slice(0, 1)}
              </div>
              <div className="text-left">
                <p className="text-xs font-semibold text-white leading-tight">
                  {session?.fullName || session?.userName}
                </p>
                <p className="text-[10px] text-slate-400 leading-tight">
                  {session?.userName} · {session?.roles.join(', ')}
                </p>
              </div>
            </div>
            <svg className="w-3.5 h-3.5 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
            </svg>
          </div>
          <button disabled={loggingOut} className="text-xs text-white underline p-3 disabled:opacity-50" onClick={async () => {
            setLoggingOut(true); setLogoutError('');
            try { await logout(); }
            catch (err) { setLogoutError(err instanceof Error ? err.message : 'No fue posible cerrar sesión.'); }
            finally { setLoggingOut(false); }
          }}>{loggingOut ? 'Cerrando sesión…' : 'Cerrar sesión'}</button>
          {logoutError && <p role="alert" className="text-xs text-rose-300 px-3">{logoutError}</p>}
        </div>
      </aside>
    </>
  );
};
