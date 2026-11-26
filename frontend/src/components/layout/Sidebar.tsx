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
    id: 'dashboard',
    label: 'Dashboard',
    category: 'operaciones',
    icon: 'dashboard',
    status: 'active',
    phase: 'Fase 1',
    description: 'Indicadores empresariales y resumen ejecutivo',
  },
  {
    id: 'crm',
    label: 'CRM Comercial',
    category: 'operaciones',
    icon: 'crm',
    badge: 'Fase 2',
    badgeType: 'warning',
    status: 'in_development',
    phase: 'Fase 2',
    description: 'Clientes corporativos, oportunidades y contratos',
  },
  {
    id: 'recruitment',
    label: 'Reclutamiento',
    category: 'operaciones',
    icon: 'recruitment',
    badge: 'Fase 2',
    badgeType: 'warning',
    status: 'in_development',
    phase: 'Fase 2',
    description: 'Vacantes, pipeline de talento y entrevistas',
  },
  {
    id: 'bpm',
    label: 'BPM & Procesos',
    category: 'gestion',
    icon: 'bpm',
    badge: 'Fase 3',
    badgeType: 'info',
    status: 'planned',
    phase: 'Fase 3',
    description: 'Flujos operativos, tiempos SLA y seguimiento',
  },
  {
    id: 'erp',
    label: 'ERP Ligero',
    category: 'gestion',
    icon: 'erp',
    badge: 'Fase 3',
    badgeType: 'info',
    status: 'planned',
    phase: 'Fase 3',
    description: 'Servicios, ingresos, gastos y rentabilidad',
  },
  {
    id: 'audit',
    label: 'Auditoría',
    category: 'sistema',
    icon: 'audit',
    badge: 'Base',
    badgeType: 'primary',
    status: 'active',
    phase: 'Fase 1',
    description: 'Registro de cambios, trazabilidad y usuarios',
  },
  {
    id: 'settings',
    label: 'Configuración',
    category: 'sistema',
    icon: 'settings',
    status: 'active',
    phase: 'Fase 1',
    description: 'Parámetros del sistema y variables de entorno',
  },
];

const renderIcon = (icon: string, isActive: boolean) => {
  const strokeClass = isActive ? 'stroke-brand-violet' : 'stroke-slate-400 group-hover:stroke-slate-200';
  
  switch (icon) {
    case 'dashboard':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <rect x="3" y="3" width="7" height="9" rx="1.5" />
          <rect x="14" y="3" width="7" height="5" rx="1.5" />
          <rect x="14" y="12" width="7" height="9" rx="1.5" />
          <rect x="3" y="16" width="7" height="5" rx="1.5" />
        </svg>
      );
    case 'crm':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
          <circle cx="9" cy="7" r="4" />
          <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
          <path d="M16 3.13a4 4 0 0 1 0 7.75" />
        </svg>
      );
    case 'recruitment':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <path d="M21 21l-4.35-4.35" />
          <circle cx="11" cy="11" r="7" />
          <path d="M11 8v6M8 11h6" />
        </svg>
      );
    case 'bpm':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <polyline points="22 12 18 12 15 21 9 3 6 12 2 12" />
        </svg>
      );
    case 'erp':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <rect x="2" y="5" width="20" height="14" rx="2" />
          <line x1="2" y1="10" x2="22" y2="10" />
          <line x1="12" y1="15" x2="16" y2="15" />
        </svg>
      );
    case 'audit':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
          <path d="M9 12l2 2 4-4" />
        </svg>
      );
    case 'settings':
      return (
        <svg className={`w-5 h-5 transition-colors ${strokeClass}`} fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
          <circle cx="12" cy="12" r="3" />
          <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z" />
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
  const operations = navItems.filter((item) => item.category === 'operaciones');
  const management = navItems.filter((item) => item.category === 'gestion');
  const system = navItems.filter((item) => item.category === 'sistema');

  const renderNavGroup = (title: string, items: NavItem[]) => (
    <div className="mb-6">
      <h3 className="px-3 mb-2 text-[10px] font-bold uppercase tracking-wider text-slate-400/80">
        {title}
      </h3>
      <ul className="space-y-1">
        {items.map((item) => {
          const isActive = currentModule === item.id;
          return (
            <li key={item.id}>
              <button
                onClick={() => {
                  onSelectModule(item.id);
                  onCloseMobile();
                }}
                className={`w-full group flex items-center justify-between px-3 py-2.5 rounded-xl text-sm font-medium transition-all duration-200 relative ${
                  isActive
                    ? 'bg-gradient-to-r from-night-800 to-indigo-950/60 text-white shadow-sm border border-indigo-500/20'
                    : 'text-slate-300 hover:text-white hover:bg-night-900/90'
                }`}
              >
                {/* Indicador de barra vertical activa en acento violeta / eléctrico */}
                {isActive && (
                  <span className="absolute left-0 top-1/2 -translate-y-1/2 w-1.5 h-6 bg-gradient-to-b from-brand-violet to-brand-electric rounded-r-full shadow-glow-violet" />
                )}

                <div className="flex items-center gap-3">
                  <div
                    className={`p-1.5 rounded-lg transition-colors ${
                      isActive
                        ? 'bg-indigo-600/20 text-brand-violet'
                        : 'bg-night-900 text-slate-400 group-hover:bg-night-800 group-hover:text-slate-200'
                    }`}
                  >
                    {renderIcon(item.icon, isActive)}
                  </div>
                  <span className="truncate">{item.label}</span>
                </div>

                {/* Badge de estado */}
                {item.badge && (
                  <span
                    className={`text-[10px] px-2 py-0.5 rounded-full font-semibold uppercase tracking-wider ${
                      item.badgeType === 'warning'
                        ? 'bg-amber-500/15 text-amber-300 border border-amber-500/30'
                        : item.badgeType === 'info'
                        ? 'bg-sky-500/15 text-sky-300 border border-sky-500/30'
                        : 'bg-indigo-500/20 text-indigo-300 border border-indigo-500/30'
                    }`}
                  >
                    {item.badge}
                  </span>
                )}
              </button>
            </li>
          );
        })}
      </ul>
    </div>
  );

  return (
    <>
      {/* Overlay para móviles */}
      {isOpenMobile && (
        <div
          onClick={onCloseMobile}
          className="fixed inset-0 z-40 bg-black/60 backdrop-blur-sm lg:hidden"
        />
      )}

      {/* Contenedor del Sidebar: Azul Noche Muy Oscuro (#080C16) */}
      <aside
        className={`fixed inset-y-0 left-0 z-50 w-72 bg-[#080C16] border-r border-slate-800/80 flex flex-col transition-transform duration-300 ease-in-out lg:static lg:translate-x-0 ${
          isOpenMobile ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        {/* Cabecera / Logo Corporativo */}
        <div className="p-5 flex items-center justify-between border-b border-slate-800/60">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-brand-violet to-brand-electric p-0.5 shadow-glow-electric">
              <div className="w-full h-full bg-[#080C16] rounded-[10px] flex items-center justify-center">
                <span className="font-extrabold text-transparent bg-clip-text bg-gradient-to-r from-brand-violet to-cyan-400 text-lg">
                  AT
                </span>
              </div>
            </div>
            <div>
              <div className="flex items-center gap-1.5">
                <span className="font-bold text-white tracking-tight text-base leading-none">
                  Agile Talent
                </span>
                <span className="text-[10px] font-bold px-1.5 py-0.2 rounded bg-indigo-500/30 text-indigo-300 border border-indigo-500/40">
                  360
                </span>
              </div>
              <p className="text-[11px] text-slate-400 font-medium tracking-wide mt-1">
                Partner S.A. • Costa Rica
              </p>
            </div>
          </div>

          <button
            onClick={onCloseMobile}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 lg:hidden"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        {/* Lista de Navegación con scroll personalizado */}
        <div className="flex-1 overflow-y-auto custom-scrollbar px-4 py-5">
          {renderNavGroup('Operaciones de Talento', operations)}
          {renderNavGroup('Gestión Empresarial', management)}
          {renderNavGroup('Infraestructura & Sistema', system)}
        </div>

        {/* Tarjeta de Perfil / Sesión en Pie del Sidebar */}
        <div className="p-4 border-t border-slate-800/80 bg-night-950/60">
          <div className="flex items-center gap-3 p-2 rounded-xl bg-night-900 border border-slate-800">
            <div className="w-9 h-9 rounded-lg bg-gradient-to-br from-indigo-600 to-brand-violet text-white font-bold flex items-center justify-center text-xs">
              CR
            </div>
            <div className="flex-1 min-w-0">
              <p className="text-xs font-semibold text-white truncate">
                Admin Agile Talent
              </p>
              <p className="text-[11px] text-slate-400 truncate">
                admin@agiletalentpartner.cr
              </p>
            </div>
            <span className="w-2 h-2 rounded-full bg-emerald-400 ring-4 ring-emerald-500/20" />
          </div>
        </div>
      </aside>
    </>
  );
};
