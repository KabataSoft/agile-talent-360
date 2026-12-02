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
import { ReportsPage } from './pages/ReportsPage';
import { AuditPage } from './pages/AuditPage';
import { ModuleId } from './types/navigation';
import { DashboardEntityTargetType } from './types/dashboard';
import { HealthCheckData } from './types/health';
import { fetchHealthCheck } from './services/api';
import { canAccessModule, landingModule, restoreSession, useSession } from './services/auth';
import { LoginScreen } from './components/common/LoginScreen';
import { UsersPage } from './pages/UsersPage';

export const App: React.FC = () => {
  const session = useSession();
  const [sessionLoading, setSessionLoading] = useState(true);
  const [sessionError, setSessionError] = useState('');
  useEffect(() => {
    let active = true;
    restoreSession().then(() => {
      if (active) setCurrentModule(landingModule());
    }).catch(error => {
      if (active && error?.status !== 401) setSessionError('No fue posible verificar la sesión. Intente iniciar sesión nuevamente.');
    }).finally(() => { if (active) setSessionLoading(false); });
    return () => { active = false; };
  }, []);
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
  const [preselectedErpServiceToOpen, setPreselectedErpServiceToOpen] = useState<number | null>(
    null
  );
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

  const navigateToErpServiceEconomicDetail = useCallback((serviceId: number) => {
    setPreselectedErpServiceToOpen(serviceId);
    setCurrentModule('erp');
  }, []);

  const handleDashboardEntityNavigation = useCallback(
    (
      module: ModuleId,
      entityType?: DashboardEntityTargetType | null,
      entityId?: number | null
    ) => {
      if (entityType && entityId && entityId > 0) {
        switch (entityType) {
          case 'client':
            navigateToClient(entityId);
            return;
          case 'opportunity':
            navigateToOpportunity(entityId);
            return;
          case 'contract':
            navigateToContract(entityId);
            return;
          case 'activateServiceForContract':
            navigateToActivateService(entityId);
            return;
          case 'service':
            navigateToServiceDetail(entityId);
            return;
          case 'vacancy':
            navigateToVacancyDetail(entityId);
            return;
          case 'candidate':
            navigateToCandidateDetail(entityId);
            return;
          case 'interview':
            navigateToInterviewDetail(entityId);
            return;
          case 'clientDecision':
            navigateToClientDecisionDetail(entityId);
            return;
          case 'erpService':
            navigateToErpServiceEconomicDetail(entityId);
            return;
        }
      }
      setCurrentModule(module);
    },
    [
      navigateToActivateService,
      navigateToCandidateDetail,
      navigateToClient,
      navigateToClientDecisionDetail,
      navigateToContract,
      navigateToErpServiceEconomicDetail,
      navigateToInterviewDetail,
      navigateToOpportunity,
      navigateToServiceDetail,
      navigateToVacancyDetail,
    ]
  );

  const renderModuleContent = () => {
    if (!canAccessModule(currentModule)) {
      return <div role="alert" className="p-6 bg-white rounded-2xl border border-slate-200 text-rose-700">Acceso denegado. No tiene permiso para este módulo.</div>;
    }
    switch (currentModule) {
      case 'usuarios':
        return <UsersPage />;
      case 'inicio':
        return (
          <DashboardPage
            onNavigateToModule={setCurrentModule}
            onNavigateToEntity={handleDashboardEntityNavigation}
          />
        );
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
            onOpenErpServiceEconomicDetail={navigateToErpServiceEconomicDetail}
          />
        );
      case 'erp':
      case 'erp-ingresos':
      case 'erp-gastos':
      case 'erp-rentabilidad':
        return (
          <ErpPage
            activeSubView={
              currentModule === 'erp-ingresos'
                ? 'ingresos'
                : currentModule === 'erp-gastos'
                ? 'costos'
                : currentModule === 'erp-rentabilidad'
                ? 'rentabilidad'
                : 'resumen'
            }
            onSelectModule={setCurrentModule}
            preselectedServiceIdToOpen={preselectedErpServiceToOpen}
            onConsumePreselection={() => setPreselectedErpServiceToOpen(null)}
            onNavigateToClient={(cliId) => navigateToClient(cliId)}
            onNavigateToOpportunity={(oppId) => navigateToOpportunity(oppId)}
            onNavigateToContract={navigateToContract}
            onNavigateToServiceOperational={navigateToServiceDetail}
            onNavigateToVacancy={navigateToVacancyDetail}
          />
        );
      case 'reportes':
        return (
          <ReportsPage
            onNavigateToModule={setCurrentModule}
            onNavigateToEntity={handleDashboardEntityNavigation}
          />
        );
      case 'auditoria':
        return <AuditPage onNavigateToEntity={handleDashboardEntityNavigation} />;
      default:
        return (
          <DashboardPage
            onNavigateToModule={setCurrentModule}
            onNavigateToEntity={handleDashboardEntityNavigation}
          />
        );
    }
  };

  if (sessionLoading) return <div role="status" className="min-h-screen bg-[#090A1A] text-white flex items-center justify-center">Verificando sesión…</div>;
  if (!session) return <LoginScreen message={sessionError} onLogin={() => {
    setSessionError('');
    setCurrentModule(landingModule());
  }} />;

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
