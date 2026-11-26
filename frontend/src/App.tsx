import React, { useState, useEffect, useCallback } from 'react';
import { MainLayout } from './components/layout/MainLayout';
import { DashboardPage } from './pages/DashboardPage';
import { CrmPage } from './pages/CrmPage';
import { RecruitmentPage } from './pages/RecruitmentPage';
import { BpmPage } from './pages/BpmPage';
import { ErpPage } from './pages/ErpPage';
import { AuditPage } from './pages/AuditPage';
import { SettingsPage } from './pages/SettingsPage';
import { ModuleId } from './types/navigation';
import { HealthCheckData } from './types/health';
import { fetchHealthCheck } from './services/api';

export const App: React.FC = () => {
  const [currentModule, setCurrentModule] = useState<ModuleId>('dashboard');
  const [health, setHealth] = useState<HealthCheckData | null>(null);
  const [isLoadingHealth, setIsLoadingHealth] = useState(false);

  const checkHealth = useCallback(async () => {
    setIsLoadingHealth(true);
    try {
      const data = await fetchHealthCheck();
      setHealth(data);
    } catch (error) {
      console.error('Error fetching health status:', error);
    } finally {
      setIsLoadingHealth(false);
    }
  }, []);

  useEffect(() => {
    checkHealth();
    // Recomprobar salud periódicamente cada 30 segundos
    const interval = setInterval(checkHealth, 30000);
    return () => clearInterval(interval);
  }, [checkHealth]);

  const renderModuleContent = () => {
    switch (currentModule) {
      case 'dashboard':
        return <DashboardPage health={health} onNavigateToModule={setCurrentModule} />;
      case 'crm':
        return <CrmPage />;
      case 'recruitment':
        return <RecruitmentPage />;
      case 'bpm':
        return <BpmPage />;
      case 'erp':
        return <ErpPage />;
      case 'audit':
        return <AuditPage />;
      case 'settings':
        return <SettingsPage />;
      default:
        return <DashboardPage health={health} onNavigateToModule={setCurrentModule} />;
    }
  };

  return (
    <MainLayout
      currentModule={currentModule}
      onSelectModule={setCurrentModule}
      health={health}
      isLoadingHealth={isLoadingHealth}
      onRefreshHealth={checkHealth}
    >
      {renderModuleContent()}
    </MainLayout>
  );
};

export default App;
