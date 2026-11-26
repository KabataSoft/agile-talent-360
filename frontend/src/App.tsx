import React, { useState, useEffect, useCallback } from 'react';
import { MainLayout } from './components/layout/MainLayout';
import { DashboardPage } from './pages/DashboardPage';
import { CrmPage } from './pages/CrmPage';
import { RecruitmentPage } from './pages/RecruitmentPage';
import { ErpPage } from './pages/ErpPage';
import { AuditPage } from './pages/AuditPage';
import { EmptyModuleState } from './components/common/EmptyModuleState';
import { ModuleId } from './types/navigation';
import { HealthCheckData } from './types/health';
import { fetchHealthCheck } from './services/api';

export const App: React.FC = () => {
  const [currentModule, setCurrentModule] = useState<ModuleId>('inicio');
  const [health, setHealth] = useState<HealthCheckData | null>(null);
  const [isLoadingHealth, setIsLoadingHealth] = useState(false);

  const checkHealth = useCallback(async () => {
    setIsLoadingHealth(true);
    try {
      const data = await fetchHealthCheck();
      setHealth(data);
    } catch (error) {
      console.error('Error al comprobar salud de la API:', error);
    } finally {
      setIsLoadingHealth(false);
    }
  }, []);

  useEffect(() => {
    checkHealth();
    const interval = setInterval(checkHealth, 30000);
    return () => clearInterval(interval);
  }, [checkHealth]);

  const renderModuleContent = () => {
    switch (currentModule) {
      case 'inicio':
        return <DashboardPage onNavigateToModule={setCurrentModule} />;
      case 'crm':
        return <CrmPage />;
      case 'oportunidades':
        return (
          <EmptyModuleState
            title="Oportunidades Comerciales"
            phase="Fase 2"
            description="Embudo comercial de atracción de clientes y cotizaciones de servicios para Agile Talent Partner S.A."
            plannedFeatures={[
              'Pipeline de cotizaciones y propuestas enviadas.',
              'Tasa de conversión de oportunidades a contratos firmados.',
              'Asignación de ejecutivos comerciales por cuenta.',
              'Métricas de valor estimado del pipeline en USD y CRC.'
            ]}
            dbEntities={['commercial_opportunities', 'proposals', 'client_leads']}
          />
        );
      case 'talento':
        return <RecruitmentPage />;
      case 'servicios':
        return (
          <EmptyModuleState
            title="Catálogo de Servicios de Talento"
            phase="Fase 3"
            description="Administración de líneas de servicio: Headhunting Ejecutivo, Reclutamiento Masivo, Staff Augmentation y Consultoría BPM."
            plannedFeatures={[
              'Tarifarios por tipo de posición y nivel de seniority.',
              'Plazos de garantía por servicio (30 a 90 días).',
              'SLA contratado por cliente corporativo.',
              'Historial de servicios prestados por empresa.'
            ]}
            dbEntities={['services_catalog', 'service_contracts', 'service_slas']}
          />
        );
      case 'erp':
        return <ErpPage />;
      case 'reportes':
        return (
          <EmptyModuleState
            title="Centro de Reportes & BI"
            phase="Fase 3"
            description="Generación automatizada de informes ejecutivos de contratación, rotación temprana y rentabilidad por cliente."
            plannedFeatures={[
              'Exportación de métricas de Time to Hire y Cost per Hire a Excel y PDF.',
              'Informes de cumplimiento de SLAs para reuniones gerenciales.',
              'Análisis de canales de atracción con mayor efectividad.',
              'Tableros de control para la dirección general de Agile Talent Partner S.A.'
            ]}
            dbEntities={['analytics_snapshots', 'bi_reports', 'export_logs']}
          />
        );
      case 'auditoria':
        return <AuditPage />;
      default:
        return <DashboardPage onNavigateToModule={setCurrentModule} />;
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
