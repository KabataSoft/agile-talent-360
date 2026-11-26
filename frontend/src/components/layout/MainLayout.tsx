import React, { useState } from 'react';
import { Sidebar } from './Sidebar';
import { TopWaveBanner } from './TopWaveBanner';
import { ModuleId } from '../../types/navigation';
import { HealthCheckData } from '../../types/health';
import { HealthCheckIndicator } from '../common/HealthCheckIndicator';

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
  const [showHealthModal, setShowHealthModal] = useState(false);

  return (
    <div className="min-h-screen bg-[#F0F2FA] flex font-sans">
      {/* Sidebar Fiel a la Identidad Visual (Azul noche #090A1A) */}
      <Sidebar
        currentModule={currentModule}
        onSelectModule={onSelectModule}
        isOpenMobile={isMobileSidebarOpen}
        onCloseMobile={() => setIsMobileSidebarOpen(false)}
      />

      {/* Contenedor Principal */}
      <div className="flex-1 flex flex-col min-w-0 overflow-x-hidden">
        {/* Cabecera Wave Hero Superior */}
        <TopWaveBanner
          onOpenMobile={() => setIsMobileSidebarOpen(true)}
          health={health}
          onOpenHealthModal={() => setShowHealthModal(true)}
        />

        {/* Contenedor del Contenido Central */}
        <main className="flex-1 px-4 sm:px-6 lg:px-10 pb-10">
          {children}
        </main>
      </div>

      {/* Modal de Comprobación de Salud del Sistema (ASP.NET Core & PostgreSQL) */}
      {showHealthModal && (
        <HealthCheckIndicator
          health={health}
          isLoading={isLoadingHealth}
          onRefresh={onRefreshHealth}
          onClose={() => setShowHealthModal(false)}
        />
      )}
    </div>
  );
};
