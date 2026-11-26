import React, { useState } from 'react';
import { Sidebar, navItems } from './Sidebar';
import { Header } from './Header';
import { TopWaveBanner } from './TopWaveBanner';
import { ModuleId } from '../../types/navigation';
import { HealthCheckData } from '../../types/health';

interface MainLayoutProps {
  currentModule: ModuleId;
  onSelectModule: (module: ModuleId) => void;
  health: HealthCheckData | null;
  isLoadingHealth: boolean;
  onRefreshHealth: () => void;
  children: React.ReactNode;
}

export const MainLayout: React.FC<MainLayoutProps> = ({
  currentModule,
  onSelectModule,
  health,
  isLoadingHealth,
  onRefreshHealth,
  children,
}) => {
  const [isMobileSidebarOpen, setIsMobileSidebarOpen] = useState(false);

  const activeItem = navItems.find((item) => item.id === currentModule) || navItems[0];

  return (
    <div className="min-h-screen bg-[#F8FAFC] flex">
      {/* Sidebar Azul Noche Muy Oscuro */}
      <Sidebar
        currentModule={currentModule}
        onSelectModule={onSelectModule}
        isOpenMobile={isMobileSidebarOpen}
        onCloseMobile={() => setIsMobileSidebarOpen(false)}
      />

      {/* Área Principal de Contenido */}
      <div className="flex-1 flex flex-col min-w-0 overflow-x-hidden">
        {/* Cabecera Superior con Health Check y Navegación Rápida */}
        <Header
          onOpenMobile={() => setIsMobileSidebarOpen(true)}
          health={health}
          isLoadingHealth={isLoadingHealth}
          onRefreshHealth={onRefreshHealth}
        />

        {/* Cabecera Elegante con Ondas Abstractas y Acentos Violeta / Azul Eléctrico */}
        <TopWaveBanner
          currentModuleTitle={activeItem.label}
          currentModuleDescription={activeItem.description}
        />

        {/* Contenido Dinámico de la Página */}
        <main className="flex-1 px-4 sm:px-6 lg:px-8 py-6">
          {children}
        </main>

        {/* Pie de Página Corporativo */}
        <footer className="mt-auto border-t border-slate-200/80 bg-white py-4 px-6 text-center text-xs text-slate-400">
          <p>
            © {new Date().getFullYear()} <strong>Agile Talent Partner S.A.</strong> — San José, Costa Rica. Todos los derechos reservados.
          </p>
          <p className="mt-0.5 text-[11px] text-slate-400">
            Agile Talent 360 • Plataforma Integral de Reclutamiento, CRM, BPM y ERP Ligero.
          </p>
        </footer>
      </div>
    </div>
  );
};
