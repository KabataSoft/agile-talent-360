import React, { useState, useEffect } from 'react';
import { ModuleId, NavItem } from '../../types/navigation';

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
    id: 'talento',
    label: 'Procesos de talento',
    icon: 'layers',
    hasSubmenu: true,
    phase: 'Fase 2',
    isImplementedInPhase1: false,
    subItems: [
      { id: 'talento-vacantes', label: 'Vacantes', phase: 'Fase 2', statusText: 'En desarrollo' },
      { id: 'talento-candidatos', label: 'Candidatos', phase: 'Fase 2', statusText: 'En desarrollo' },
      { id: 'talento-entrevistas', label: 'Entrevistas', phase: 'Fase 2', statusText: 'En desarrollo' },
      { id: 'talento-seguimiento', label: 'Seguimiento', phase: 'Fase 2', statusText: 'En desarrollo' },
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
    phase: 'Fase 3',
    isImplementedInPhase1: false,
    subItems: [
      { id: 'erp-servicios', label: 'Servicios contratados', phase: 'Fase 3', statusText: 'En desarrollo' },
      { id: 'erp-ingresos', label: 'Ingresos', phase: 'Fase 3', statusText: 'En desarrollo' },
      { id: 'erp-gastos', label: 'Gastos', phase: 'Fase 3', statusText: 'En desarrollo' },
      { id: 'erp-rentabilidad', label: 'Rentabilidad', phase: 'Fase 3', statusText: 'En desarrollo' },
    ],
  },
  {
    id: 'reportes',
    label: 'Reportes',
    icon: 'chart',
    phase: 'Fase 3',
    isImplementedInPhase1: false,
  },
  {
    id: 'auditoria',
    label: 'Auditoría',
    icon: 'shield',
    phase: 'Fase 1',
    isImplementedInPhase1: true,
  },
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
  // Estado para controlar qué submenús están expandidos
  const [expandedSubmenus, setExpandedSubmenus] = useState<Record<string, boolean>>({
    talento: false,
    erp: false,
  });

  // Auto-expandir el menú padre si se está navegando en uno de sus hijos
  useEffect(() => {
    if (currentModule.startsWith('talento')) {
      setExpandedSubmenus((prev) => ({ ...prev, talento: true }));
    } else if (currentModule.startsWith('erp')) {
      setExpandedSubmenus((prev) => ({ ...prev, erp: true }));
    }
  }, [currentModule]);

  const toggleSubmenu = (parentId: string) => {
    setExpandedSubmenus((prev) => ({
      ...prev,
      [parentId]: !prev[parentId],
    }));
  };

  const handleItemClick = (item: NavItem) => {
    if (item.hasSubmenu) {
      // Abre o cierra el submenú y navega a la sección principal si no estaba activa
      toggleSubmenu(item.id);
      onSelectModule(item.id);
    } else {
      onSelectModule(item.id);
      onCloseMobile();
    }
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

      {/* Sidebar Principal (Azul Noche #090A1A) */}
      <aside
        className={`fixed inset-y-0 left-0 z-50 w-64 bg-[#090A1A] border-r border-[#161834] flex flex-col justify-between transition-transform duration-300 ease-in-out lg:static lg:translate-x-0 ${
          isOpenMobile ? 'translate-x-0' : '-translate-x-full'
        } relative overflow-hidden`}
      >
        {/* =========================================================================
            ONDAS VECTORIALES ANIMADAS EN LA BASE DEL SIDEBAR (MULTICAPA Y FLUIDAS)
            ========================================================================= */}
        <div className="absolute -bottom-6 -left-6 w-64 h-72 pointer-events-none overflow-hidden z-0 select-none">
          {/* Resplandor ambiental de fondo */}
          <div className="absolute bottom-4 left-2 w-48 h-48 bg-[#7C3AED]/20 rounded-full blur-3xl animate-ambient-violet" />
          <div className="absolute bottom-0 left-10 w-44 h-44 bg-[#0284C7]/18 rounded-full blur-3xl animate-ambient-blue" />

          {/* SVG multicapa con movimiento continuo lento (18s y 22s) */}
          <svg
            viewBox="0 0 240 280"
            fill="none"
            xmlns="http://www.w3.org/2000/svg"
            className="w-full h-full opacity-60"
          >
            <defs>
              <linearGradient id="sidebarPurpleWave" x1="0%" y1="100%" x2="100%" y2="0%">
                <stop offset="0%" stopColor="#7C3AED" stopOpacity="0.6" />
                <stop offset="60%" stopColor="#8B5CF6" stopOpacity="0.25" />
                <stop offset="100%" stopColor="#0B0C1E" stopOpacity="0" />
              </linearGradient>

              <linearGradient id="sidebarBlueWave" x1="0%" y1="100%" x2="100%" y2="0%">
                <stop offset="0%" stopColor="#0284C7" stopOpacity="0.5" />
                <stop offset="50%" stopColor="#38BDF8" stopOpacity="0.25" />
                <stop offset="100%" stopColor="#090A1A" stopOpacity="0" />
              </linearGradient>
            </defs>

            {/* Capa de onda 1: Violeta (Ciclo 18s) */}
            <g className="animate-sidebar-primary">
              <path
                d="M -30,280 C 30,220 80,160 50,70 C 40,20 110,-10 160,20 L 160,280 Z"
                fill="url(#sidebarPurpleWave)"
              />
              <path
                d="M -20,280 C 40,210 90,150 60,65 C 50,15 120,-15 170,15"
                stroke="#A855F7"
                strokeWidth="1.8"
                strokeOpacity="0.5"
                fill="none"
              />
            </g>

            {/* Capa de onda 2: Azul Eléctrico (Ciclo 22s) */}
            <g className="animate-sidebar-secondary">
              <path
                d="M -10,280 C 50,230 100,170 85,95 C 75,40 140,10 180,35 L 180,280 Z"
                fill="url(#sidebarBlueWave)"
              />
              <path
                d="M 0,280 C 60,225 110,165 95,90 C 85,35 150,5 190,30"
                stroke="#38BDF8"
                strokeWidth="1.4"
                strokeOpacity="0.45"
                fill="none"
              />
            </g>
          </svg>
        </div>

        {/* =========================================================================
            SECCIÓN SUPERIOR: LOGO Y NAVEGACIÓN PRINCIPAL CON SUBMENÚS
            ========================================================================= */}
        <div className="relative z-10">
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

          {/* Menú de Navegación */}
          <nav className="px-3 space-y-1">
            {navItems.map((item) => {
              // Determina si este ítem o alguno de sus hijos está activo
              const isDirectlyActive = currentModule === item.id;
              const isChildActive = Boolean(item.subItems?.some((sub) => sub.id === currentModule));
              const isParentActive = isDirectlyActive || isChildActive;
              const isExpanded = Boolean(expandedSubmenus[item.id]);

              return (
                <div key={item.id} className="space-y-0.5">
                  <button
                    onClick={() => handleItemClick(item)}
                    onKeyDown={(e) => handleKeyDown(e, item)}
                    aria-expanded={item.hasSubmenu ? isExpanded : undefined}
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

                    {/* FLECHAS ÚNICAMENTE EN SECCIONES CON SUBMENÚS CON ROTACIÓN SUAVE */}
                    {item.hasSubmenu && (
                      <svg
                        className={`w-3.5 h-3.5 transition-transform duration-200 ease-in-out ${
                          isExpanded ? 'rotate-90 text-white' : 'rotate-0 text-slate-500 group-hover:text-slate-300'
                        }`}
                        fill="none"
                        viewBox="0 0 24 24"
                        stroke="currentColor"
                      >
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
                      </svg>
                    )}
                  </button>

                  {/* SUBMENÚ COLAPSABLE CON TRANSICIÓN SUAVE */}
                  {item.hasSubmenu && item.subItems && (
                    <div
                      id={`submenu-${item.id}`}
                      className={`overflow-hidden transition-all duration-300 ease-in-out ${
                        isExpanded ? 'max-h-56 opacity-100 py-1' : 'max-h-0 opacity-0 py-0'
                      }`}
                    >
                      <div className="ml-5 pl-3 border-l border-slate-800/80 space-y-1">
                        {item.subItems.map((sub) => {
                          const isSubActive = currentModule === sub.id;
                          return (
                            <button
                              key={sub.id}
                              onClick={() => {
                                onSelectModule(sub.id);
                                onCloseMobile();
                              }}
                              className={`w-full flex items-center justify-between px-3 py-1.5 rounded-lg text-[11px] font-medium transition-colors text-left outline-none focus-visible:ring-1 focus-visible:ring-brand-violet ${
                                isSubActive
                                  ? 'bg-[#6366F1]/20 text-white font-semibold border-l-2 border-[#8B5CF6] pl-2.5'
                                  : 'text-slate-400 hover:text-slate-200 hover:bg-white/5'
                              }`}
                            >
                              <span className="truncate">{sub.label}</span>
                              {sub.statusText && (
                                <span className="text-[9px] uppercase tracking-wider font-semibold px-1.5 py-0.5 rounded bg-amber-500/15 text-amber-300/90 border border-amber-500/20">
                                  {sub.statusText}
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
            SECCIÓN INFERIOR: USUARIO ADMINISTRADOR (JUAN MARTÍNEZ)
            ========================================================================= */}
        <div className="relative z-10 p-3 mb-2 border-t border-[#161834]/80">
          <div className="flex items-center justify-between p-2 rounded-xl hover:bg-white/5 transition-colors cursor-pointer select-none">
            <div className="flex items-center gap-2.5">
              <div className="w-8 h-8 rounded-full bg-gradient-to-br from-[#7C3AED] to-[#4F46E5] text-white font-bold text-xs flex items-center justify-center shadow-sm">
                JM
              </div>
              <div className="text-left">
                <p className="text-xs font-semibold text-white leading-tight">
                  Juan Martínez
                </p>
                <p className="text-[10px] text-slate-400 leading-tight">
                  Administrador
                </p>
              </div>
            </div>
            <svg className="w-3.5 h-3.5 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
            </svg>
          </div>
        </div>
      </aside>
    </>
  );
};
