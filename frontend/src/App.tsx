import React, { useState, useEffect, useCallback } from 'react';
import { MainLayout } from './components/layout/MainLayout';
import { DashboardPage } from './pages/DashboardPage';
import { CrmPage } from './pages/CrmPage';
import { OpportunitiesPage } from './pages/OpportunitiesPage';
import { ContractsPage } from './pages/ContractsPage';
import { ServicesPage } from './pages/ServicesPage';
import { VacanciesPage } from './pages/VacanciesPage';
import { CandidatesPage } from './pages/CandidatesPage';
import { InterviewsPage } from './pages/InterviewsPage';
import { ClientDecisionsPage } from './pages/ClientDecisionsPage';
import { RecruitmentPage } from './pages/RecruitmentPage';
import { ErpPage } from './pages/ErpPage';
import { AuditPage } from './pages/AuditPage';
import { EmptyModuleState } from './components/common/EmptyModuleState';
import { ModuleId } from './types/navigation';
import { HealthCheckData } from './types/health';
import { fetchHealthCheck } from './services/api';

export const App: React.FC = () => {
  const [currentModule, setCurrentModule] = useState<ModuleId>('inicio');
  const [preselectedClientToOpen, setPreselectedClientToOpen] = useState<number | null>(null);
  const [preselectedOpportunityToOpen, setPreselectedOpportunityToOpen] = useState<number | null>(
    null
  );
  const [preselectedOpportunityForContract, setPreselectedOpportunityForContract] = useState<
    number | null
  >(null);
  const [preselectedContractToOpen, setPreselectedContractToOpen] = useState<number | null>(null);
  const [preselectedContractForService, setPreselectedContractForService] = useState<
    number | null
  >(null);
  const [preselectedServiceToOpen, setPreselectedServiceToOpen] = useState<number | null>(null);
  const [preselectedServiceForVacancy, setPreselectedServiceForVacancy] = useState<
    number | null
  >(null);
  const [preselectedVacancyToOpen, setPreselectedVacancyToOpen] = useState<number | null>(null);
  const [preselectedCandidateToOpen, setPreselectedCandidateToOpen] = useState<number | null>(
    null
  );
  const [preselectedInterviewToOpen, setPreselectedInterviewToOpen] = useState<number | null>(
    null
  );
  const [preselectedApplicationForInterview, setPreselectedApplicationForInterview] = useState<
    number | null
  >(null);
  const [preselectedClientDecisionToOpen, setPreselectedClientDecisionToOpen] = useState<
    number | null
  >(null);
  const [preselectedApplicationForFinalist, setPreselectedApplicationForFinalist] = useState<
    number | null
  >(null);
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

  const navigateToClient = useCallback((clientId?: number) => {
    setPreselectedClientToOpen(clientId ?? null);
    setCurrentModule('crm');
  }, []);

  const navigateToOpportunity = useCallback((opportunityId?: number) => {
    setPreselectedOpportunityToOpen(opportunityId ?? null);
    setCurrentModule('oportunidades');
  }, []);

  const navigateToContract = useCallback((contractId: number) => {
    setPreselectedContractToOpen(contractId);
    setPreselectedOpportunityForContract(null);
    setCurrentModule('contratos');
  }, []);

  const navigateToActivateService = useCallback((contractId: number) => {
    setPreselectedContractForService(contractId);
    setPreselectedServiceToOpen(null);
    setCurrentModule('servicios');
  }, []);

  const navigateToServiceDetail = useCallback((serviceId: number) => {
    setPreselectedServiceToOpen(serviceId);
    setPreselectedContractForService(null);
    setCurrentModule('servicios');
  }, []);

  const navigateToVacancyDetail = useCallback((vacancyId: number) => {
    setPreselectedVacancyToOpen(vacancyId);
    setPreselectedServiceForVacancy(null);
    setCurrentModule('talento-vacantes');
  }, []);

  const navigateToCreateVacancyForService = useCallback((serviceId: number) => {
    setPreselectedServiceForVacancy(serviceId);
    setPreselectedVacancyToOpen(null);
    setCurrentModule('talento-vacantes');
  }, []);

  const navigateToCandidateDetail = useCallback((candidateId: number) => {
    setPreselectedCandidateToOpen(candidateId);
    setCurrentModule('talento-candidatos');
  }, []);

  const navigateToInterviewDetail = useCallback((interviewId: number) => {
    setPreselectedInterviewToOpen(interviewId);
    setPreselectedApplicationForInterview(null);
    setCurrentModule('talento-entrevistas');
  }, []);

  const navigateToScheduleInterview = useCallback((applicationId: number) => {
    setPreselectedApplicationForInterview(applicationId);
    setPreselectedInterviewToOpen(null);
    setCurrentModule('talento-entrevistas');
  }, []);

  const navigateToClientDecisionDetail = useCallback((decisionId: number) => {
    setPreselectedClientDecisionToOpen(decisionId);
    setPreselectedApplicationForFinalist(null);
    setCurrentModule('talento-seguimiento');
  }, []);

  const navigateToPresentFinalist = useCallback((applicationId: number) => {
    setPreselectedApplicationForFinalist(applicationId);
    setPreselectedClientDecisionToOpen(null);
    setCurrentModule('talento-seguimiento');
  }, []);

  const renderModuleContent = () => {
    switch (currentModule) {
      case 'inicio':
        return <DashboardPage onNavigateToModule={setCurrentModule} />;
      case 'crm':
        return (
          <CrmPage
            preselectedClientIdToOpen={preselectedClientToOpen}
            onConsumePreselection={() => setPreselectedClientToOpen(null)}
            onOpenContract={navigateToContract}
            onOpenService={navigateToServiceDetail}
          />
        );
      case 'oportunidades':
        return (
          <OpportunitiesPage
            preselectedOpportunityIdToOpen={preselectedOpportunityToOpen}
            onConsumePreselection={() => setPreselectedOpportunityToOpen(null)}
            onCreateContractFromOpportunity={(oppId) => {
              setPreselectedOpportunityForContract(oppId);
              setPreselectedContractToOpen(null);
              setCurrentModule('contratos');
            }}
            onOpenExistingContract={navigateToContract}
            onActivateServiceFromContract={navigateToActivateService}
            onOpenExistingService={navigateToServiceDetail}
          />
        );
      case 'contratos':
        return (
          <ContractsPage
            preselectedOpportunityIdForCreate={preselectedOpportunityForContract}
            preselectedContractIdToOpen={preselectedContractToOpen}
            onConsumePreselection={() => {
              setPreselectedOpportunityForContract(null);
              setPreselectedContractToOpen(null);
            }}
            onNavigateToOpportunities={navigateToOpportunity}
            onNavigateToClients={navigateToClient}
            onActivateServiceFromContract={navigateToActivateService}
            onOpenExistingService={navigateToServiceDetail}
          />
        );
      case 'talento':
        return <RecruitmentPage />;
      case 'talento-vacantes':
        return (
          <VacanciesPage
            preselectedServiceIdForCreate={preselectedServiceForVacancy}
            preselectedVacancyIdToOpen={preselectedVacancyToOpen}
            onConsumePreselection={() => {
              setPreselectedServiceForVacancy(null);
              setPreselectedVacancyToOpen(null);
            }}
            onNavigateToCandidate={navigateToCandidateDetail}
            onNavigateToClient={(cliId) => navigateToClient(cliId)}
            onNavigateToService={navigateToServiceDetail}
            onNavigateToContract={navigateToContract}
            onNavigateToInterview={navigateToInterviewDetail}
            onScheduleInterviewForApplication={navigateToScheduleInterview}
            onNavigateToClientDecision={navigateToClientDecisionDetail}
            onPresentFinalistForApplication={navigateToPresentFinalist}
          />
        );
      case 'talento-candidatos':
        return (
          <CandidatesPage
            preselectedCandidateIdToOpen={preselectedCandidateToOpen}
            onConsumePreselection={() => setPreselectedCandidateToOpen(null)}
            onNavigateToVacancy={navigateToVacancyDetail}
            onNavigateToClient={(cliId) => navigateToClient(cliId)}
            onNavigateToInterview={navigateToInterviewDetail}
            onScheduleInterviewForApplication={navigateToScheduleInterview}
            onNavigateToClientDecision={navigateToClientDecisionDetail}
            onPresentFinalistForApplication={navigateToPresentFinalist}
          />
        );
      case 'talento-entrevistas':
        return (
          <InterviewsPage
            preselectedInterviewId={preselectedInterviewToOpen}
            onClearPreselectedInterview={() => setPreselectedInterviewToOpen(null)}
            preselectedScheduleApplicationId={preselectedApplicationForInterview}
            onClearPreselectedScheduleApplication={() =>
              setPreselectedApplicationForInterview(null)
            }
            onOpenCandidate={navigateToCandidateDetail}
            onOpenVacancy={navigateToVacancyDetail}
            onOpenClient={(cliId) => navigateToClient(cliId)}
          />
        );
      case 'talento-seguimiento':
        return (
          <ClientDecisionsPage
            preselectedDecisionId={preselectedClientDecisionToOpen}
            onClearPreselectedDecision={() => setPreselectedClientDecisionToOpen(null)}
            preselectedPresentApplicationId={preselectedApplicationForFinalist}
            onClearPreselectedPresentApplication={() =>
              setPreselectedApplicationForFinalist(null)
            }
            onOpenClient={(cliId) => navigateToClient(cliId)}
            onOpenVacancy={navigateToVacancyDetail}
            onOpenCandidate={navigateToCandidateDetail}
            onOpenInterview={navigateToInterviewDetail}
          />
        );
      case 'servicios':
      case 'erp-servicios':
        return (
          <ServicesPage
            preselectedContractIdForActivation={preselectedContractForService}
            preselectedServiceIdToOpen={preselectedServiceToOpen}
            onConsumePreselection={() => {
              setPreselectedContractForService(null);
              setPreselectedServiceToOpen(null);
            }}
            onNavigateToClient={(cliId) => navigateToClient(cliId)}
            onNavigateToOpportunity={(oppId) => navigateToOpportunity(oppId)}
            onNavigateToContract={navigateToContract}
            onOpenVacancy={navigateToVacancyDetail}
            onCreateVacancyForService={navigateToCreateVacancyForService}
          />
        );
      case 'erp':
        return <ErpPage />;
      case 'erp-ingresos':
        return (
          <EmptyModuleState
            title="Control de Ingresos por Colocación"
            phase="Fase 3"
            description="Administración de comisiones de colocación, facturación a clientes y proyecciones de cobro."
            plannedFeatures={[
              'Registro de colocaciones confirmadas y emisión de cobro.',
              'Control de estados: Pendiente, Facturado, Cobrado.',
              'Monedas múltiples (USD y Colones costarricenses CRC).',
              'Informes de ingresos mensuales vs. presupuesto.'
            ]}
            dbEntities={['placement_invoices', 'income_ledger', 'payment_receipts']}
          />
        );
      case 'erp-gastos':
        return (
          <EmptyModuleState
            title="Control de Gastos Operativos"
            phase="Fase 3"
            description="Seguimiento de egresos operativos, plataformas de reclutamiento, pruebas psicométricas y comisiones de equipo."
            plannedFeatures={[
              'Registro de costos directos asociados a cada proceso de selección.',
              'Comisiones devengadas por los consultores de atracción de talento.',
              'Gastos generales de operación y licencias tecnológicas.',
              'Clasificación contable y comprobantes digitales.'
            ]}
            dbEntities={['operating_expenses', 'consultant_commissions', 'expense_categories']}
          />
        );
      case 'erp-rentabilidad':
        return (
          <EmptyModuleState
            title="Rentabilidad por Cliente y Servicio"
            phase="Fase 3"
            description="Análisis financiero integral de margen bruto y neto por cuenta empresarial y por tipo de servicio prestado."
            plannedFeatures={[
              'Margen de contribución por cliente corporativo.',
              'Rentabilidad neta por proceso de selección cubierto.',
              'Comparativa de rentabilidad por industria (Fintech, Médica, Servicios).',
              'Gráficos de dispersión de costo vs. ingreso por colocación.'
            ]}
            dbEntities={['profitability_snapshots', 'client_margin_reports', 'financial_kpis']}
          />
        );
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
