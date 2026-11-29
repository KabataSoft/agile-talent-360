import { CurrencyCode } from './opportunities';

export type ServiceStatusCode =
  | 'PendienteActivacion'
  | 'Activo'
  | 'EnEjecucion'
  | 'Suspendido'
  | 'Finalizado';

export interface ServiceEligibleContractOption {
  contractId: number;
  contractNumber: string;
  contractTitle: string;
  feeType: string;
  agreedAmount: number;
  currency: CurrencyCode;

  clientId: number;
  clientCode: string;
  clientName: string;
  clientIndustry: string;

  opportunityId: number;
  opportunityCode: string;
  opportunityTitle: string;
  suggestedResponsibleTeamMemberId?: number | null;
  suggestedResponsibleName?: string | null;

  serviceCatalogItemId: number;
  catalogCode: string;
  catalogName: string;

  startDateCostaRica: string;
  endDateCostaRica?: string | null;
  acceptedByClientContact?: string | null;
  acceptedAtCostaRica?: string | null;

  existingPendingServiceId?: number | null;
  existingPendingServiceCode?: string | null;
  isSyntheticData: boolean;
}

export interface ServiceContractFilterOption {
  id: number;
  contractNumber: string;
  title: string;
  clientName: string;
  status: string;
  isAccepted: boolean;
  hasService: boolean;
  operationalServiceCode?: string | null;
}

export interface ServiceClientFilterOption {
  id: number;
  clientCode: string;
  name: string;
  isActive: boolean;
}

export interface ServiceTeamMemberOption {
  id: number;
  memberCode: string;
  fullName: string;
  roleTitle: string;
  department: string;
}

export interface ServiceCatalogOverviewItem {
  id: number;
  code: string;
  name: string;
  description?: string | null;
  isOperationalInCurrentPhase: boolean;
  isActive: boolean;
  registeredOrdersCount: number;
}

export interface ServiceStatusDefinition {
  code: ServiceStatusCode;
  displayName: string;
  operationalPhase: string;
  sequenceOrder: number;
  requiresNotesOnEnter: boolean;
  isTerminal: boolean;
}

export interface ServiceFormCatalogs {
  eligibleContracts: ServiceEligibleContractOption[];
  contracts: ServiceContractFilterOption[];
  clients: ServiceClientFilterOption[];
  teamMembers: ServiceTeamMemberOption[];
  serviceCatalogItems: ServiceCatalogOverviewItem[];
  statusDefinitions: ServiceStatusDefinition[];
}

export interface ServiceListItem {
  id: number;
  serviceCode: string;
  description: string;
  operationalNotes?: string | null;

  status: ServiceStatusCode;
  statusDisplayName: string;
  allowedNextStatuses: ServiceStatusCode[];

  responsibleTeamMemberId?: number | null;
  responsibleMemberCode?: string | null;
  responsibleName: string;
  responsibleRoleTitle?: string | null;

  clientId: number;
  clientCode: string;
  clientName: string;
  clientIndustry: string;

  opportunityId: number;
  opportunityCode: string;
  opportunityTitle: string;
  opportunityStage: string;
  opportunityStageDisplayName: string;
  opportunityStatus: string;

  contractId: number;
  contractNumber: string;
  contractTitle: string;
  contractFeeType: string;
  contractAgreedAmount: number;
  contractCurrency: CurrencyCode;
  contractAcceptedBy?: string | null;
  contractAcceptedAtCostaRica?: string | null;

  serviceCatalogItemId: number;
  catalogCode: string;
  catalogName: string;
  isOperationalInCurrentPhase: boolean;

  startDateUtc: string;
  startDateCostaRica: string;
  endDateUtc?: string | null;
  endDateCostaRica?: string | null;
  isEndDateOverdue: boolean;

  linkedVacanciesCount: number;
  activeVacanciesCount: number;

  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
}

export interface ServicesListResponse {
  items: ServiceListItem[];
  totalCount: number;
  pendingActivationCount: number;
  activeCount: number;
  inExecutionCount: number;
  suspendedCount: number;
  finishedCount: number;
  readyContractsCount: number;
  totalLinkedVacanciesCount: number;
  activeAmountCrc: number;
  activeAmountUsd: number;
  availableResponsibles: string[];
}

export interface ServiceClientContact {
  id: number;
  fullName: string;
  jobTitle?: string | null;
  email: string;
  phone?: string | null;
  isPrimary: boolean;
}

export interface ServiceLinkedVacancySummary {
  id: number;
  jobCode: string;
  title: string;
  priority: string;
  status: string;
  plazasCount: number;
  responsibleName: string;
  openedAtCostaRica: string;
  targetFillDateCostaRica?: string | null;
}

export interface ServiceAuditEntry {
  id: number;
  action: string;
  actorType: string;
  performedBy: string;
  timestampCostaRica: string;
  details?: string | null;
  isSyntheticData: boolean;
}

export interface ServiceDetail {
  service: ServiceListItem;
  clientContacts: ServiceClientContact[];
  linkedVacancies: ServiceLinkedVacancySummary[];
  auditTrail: ServiceAuditEntry[];
}

export interface ActivateOrRegisterServicePayload {
  contractId: number;
  responsibleTeamMemberId?: number | null;
  responsibleName?: string;
  description: string;
  operationalNotes?: string;
  startDate: string;
  endDate?: string;
  initialStatus: 'PendienteActivacion' | 'Activo';
  isSyntheticData: boolean;
}

export interface UpdateServiceOperationalInfoPayload {
  responsibleTeamMemberId?: number | null;
  responsibleName?: string;
  description: string;
  operationalNotes?: string;
  startDate: string;
  endDate?: string;
}

export interface TransitionServiceStatusPayload {
  targetStatus: ServiceStatusCode;
  notes?: string;
}
