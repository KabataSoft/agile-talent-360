import React from 'react';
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
  return (
    <>
      {/* Overlay para móviles */}
      {isOpenMobile && (
        <div
          onClick={onCloseMobile}
          className="fixed inset-0 z-40 bg-black/70 backdrop-blur-sm lg:hidden"
        />
      )}

      {/* Sidebar Azul Noche Muy Oscuro (#0B0C1E / #080918) */}
      <aside
        className={`fixed inset-y-0 left-0 z-50 w-64 bg-[#090A1A] border-r border-[#161834] flex flex-col justify-between transition-transform duration-300 ease-in-out lg:static lg:translate-x-0 ${
          isOpenMobile ? 'translate-x-0' : '-translate-x-full'
        } relative overflow-hidden`}
      >
        {/* Resplandor y ondas luminosas en la parte inferior del Sidebar (Fiel a la imagen) */}
        <div className="absolute -bottom-10 -left-10 w-56 h-64 pointer-events-none opacity-40 z-0">
          <svg viewBox="0 0 200 240" fill="none" xmlns="http://www.w3.org/2000/svg" className="w-full h-full">
            <path d="M-40 220C20 180 60 120 40 40C30 0 100 -20 140 10" stroke="#8B5CF6" strokeWidth="24" strokeOpacity="0.4" filter="blur(16px)" />
            <path d="M-20 230C40 200 80 140 70 70C60 20 120 0 160 20" stroke="#38BDF8" strokeWidth="10" strokeOpacity="0.3" filter="blur(10px)" />
          </svg>
        </div>

        {/* Sección Superior: Logotipo y Menú de Navegación */}
        <div className="relative z-10">
          {/* Logo Corporativo: Líneas diagonales cyan + violeta, "Agile Talent Partner", pill "360" */}
          <div className="px-5 pt-6 pb-6 flex items-center justify-between">
            <div className="flex items-center gap-2.5">
              {/* Icono de dos trazos inclinados (Cyan & Violeta) */}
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
              className="p-1 rounded-lg text-slate-400 hover:text-white lg:hidden"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>

          {/* Menú de Navegación */}
          <nav className="px-3 space-y-1">
            {navItems.map((item) => {
              const isActive = currentModule === item.id;
              return (
                <button
                  key={item.id}
                  onClick={() => {
                    onSelectModule(item.id);
                    onCloseMobile();
                  }}
                  className={`w-full group flex items-center justify-between px-3.5 py-2.5 rounded-xl text-xs font-medium transition-all duration-150 ${
                    isActive
                      ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-lg shadow-indigo-950/40'
                      : 'text-slate-300 hover:text-white hover:bg-white/5'
                  }`}
                >
                  <div className="flex items-center gap-3">
                    {renderIcon(item.icon, isActive)}
                    <span>{item.label}</span>
                  </div>

                  {/* Flecha derecha para menús desplegables */}
                  {item.hasSubmenu && (
                    <svg
                      className={`w-3.5 h-3.5 transition-colors ${
                        isActive ? 'text-white' : 'text-slate-500 group-hover:text-slate-300'
                      }`}
                      fill="none"
                      viewBox="0 0 24 24"
                      stroke="currentColor"
                    >
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
                    </svg>
                  )}
                </button>
              );
            })}
          </nav>
        </div>

        {/* Sección Inferior: Usuario Administrador (Juan Martínez) */}
        <div className="relative z-10 p-3 mb-2 border-t border-[#161834]/80">
          <div className="flex items-center justify-between p-2 rounded-xl hover:bg-white/5 transition-colors cursor-pointer">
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
