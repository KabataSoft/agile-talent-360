export type OpportunityStageCode =
  | 'Contacto'
  | 'ReunionNecesidades'
  | 'PropuestaEnviada'
  | 'Negociacion'
  | 'ContratoFirmado';

export type OpportunityStatusCode = 'Abierta' | 'Ganada' | 'Perdida';
export type CurrencyCode = 'CRC' | 'USD';
export type CommercialActivityType = 'Llamada' | 'Reunión' | 'Correo' | 'Tarea' | 'Seguimiento';

export interface OpportunityClientOption {
  id: number;
  clientCode: string;
  name: string;
  industry: string;
  isActive: boolean;
  primaryContactName?: string | null;
  primaryContactEmail?: string | null;
}

export interface OpportunityServiceOption {
  id: number;
  code: string;
  name: string;
  description?: string | null;
  isOperationalInCurrentPhase: boolean;
}

export interface OpportunityTeamMemberOption {
  id: number;
  memberCode: string;
  fullName: string;
  roleTitle: string;
}

export interface OpportunityStageDefinition {
  code: OpportunityStageCode;
  displayName: string;
  sequenceOrder: number;
  referenceProbability: number;
  requiresAcceptedContract: boolean;
}

export interface OpportunityFormCatalogs {
  activeClients: OpportunityClientOption[];
  serviceCatalogItems: OpportunityServiceOption[];
  teamMembers: OpportunityTeamMemberOption[];
  stageDefinitions: OpportunityStageDefinition[];
  probabilityReferenceNote: string;
}

export interface NextCommercialActivitySummary {
  id: number;
  activityType: string;
  description: string;
  scheduledAtUtc: string;
  scheduledAtCostaRica: string;
  responsibleName: string;
  isOverdue: boolean;
}

export interface OpportunityCard {
  id: number;
  opportunityCode: string;
  title: string;

  clientId: number;
  clientCode: string;
  clientName: string;
  clientIndustry: string;
  primaryContactName?: string | null;
  primaryContactEmail?: string | null;

  serviceCatalogItemId: number;
  serviceCode: string;
  serviceName: string;

  responsibleTeamMemberId?: number | null;
  responsibleName: string;

  stage: OpportunityStageCode;
  stageDisplayName: string;
  probability: number;

  estimatedAmount: number;
  weightedForecastAmount: number;
  currency: CurrencyCode;

  status: OpportunityStatusCode;
  lossReason?: string | null;

  expectedCloseDateUtc: string;
  expectedCloseDateCostaRica: string;
  isExpectedCloseOverdue: boolean;

  hasContract: boolean;
  isContractAccepted: boolean;
  contractNumber?: string | null;

  operationalServiceId?: number | null;
  operationalServiceCode?: string | null;
  operationalServiceStatus?: string | null;

  totalActivitiesCount: number;
  pendingActivitiesCount: number;
  overdueActivitiesCount: number;
  nextActivity?: NextCommercialActivitySummary | null;

  notes?: string | null;
  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
}

export interface OpportunitiesBoardResponse {
  items: OpportunityCard[];
  totalCount: number;
  openCount: number;
  wonCount: number;
  lostCount: number;
  formalizedContractsCount: number;
  overdueActivitiesCount: number;

  openPipelineCrc: number;
  openWeightedForecastCrc: number;
  wonAmountCrc: number;

  openPipelineUsd: number;
  openWeightedForecastUsd: number;
  wonAmountUsd: number;

  availableResponsibles: string[];
}

export interface OpportunityClientContactSummary {
  id: number;
  fullName: string;
  jobTitle?: string | null;
  email: string;
  phone?: string | null;
  isPrimary: boolean;
}

export interface OpportunityContractSummary {
  id: number;
  contractNumber: string;
  title: string;
  agreedAmount: number;
  currency: CurrencyCode;
  status: string;
  isAccepted: boolean;
  acceptedByClientContact?: string | null;
  acceptedAtCostaRica?: string | null;
}

export interface OpportunityOperationalServiceSummary {
  id: number;
  serviceCode: string;
  catalogName: string;
  description: string;
  status: string;
  statusDisplayName: string;
  responsibleName: string;
  startDateCostaRica: string;
  endDateCostaRica?: string | null;
}

export interface CommercialActivityItem {
  id: number;
  opportunityId: number;
  activityType: string;
  summary: string;
  description: string;
  outcome?: string | null;
  scheduledAtUtc: string;
  scheduledAtCostaRica: string;
  completedAtUtc?: string | null;
  completedAtCostaRica?: string | null;
  responsibleName: string;
  isCompleted: boolean;
  isOverdue: boolean;
  status: 'Pendiente' | 'Vencida' | 'Completada';
  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
}

export interface OpportunityStageHistoryItem {
  id: number;
  previousStage?: string | null;
  previousStageDisplayName?: string | null;
  newStage: string;
  newStageDisplayName: string;
  newProbability: number;
  changedByActor: string;
  notes?: string | null;
  changedAtUtc: string;
  changedAtCostaRica: string;
}

export interface OpportunityDetail {
  opportunity: OpportunityCard;
  clientContacts: OpportunityClientContactSummary[];
  contractSummary?: OpportunityContractSummary | null;
  serviceSummary?: OpportunityOperationalServiceSummary | null;
  activities: CommercialActivityItem[];
  stageHistories: OpportunityStageHistoryItem[];
}

export interface CreateOpportunityPayload {
  clientId: number;
  serviceCatalogItemId: number;
  responsibleTeamMemberId?: number | null;
  responsibleName?: string;
  title: string;
  stage: OpportunityStageCode;
  estimatedAmount: number;
  currency: CurrencyCode;
  expectedCloseDate: string;
  notes?: string;
  isSyntheticData: boolean;
}

export interface UpdateOpportunityPayload {
  clientId: number;
  serviceCatalogItemId: number;
  responsibleTeamMemberId?: number | null;
  responsibleName?: string;
  title: string;
  estimatedAmount: number;
  currency: CurrencyCode;
  expectedCloseDate: string;
  notes?: string;
}

export interface TransitionOpportunityStagePayload {
  targetStage: OpportunityStageCode;
  notes?: string;
}

export interface CloseOpportunityLostPayload {
  lossReason: string;
  notes?: string;
}

export interface CreateCommercialActivityPayload {
  activityType: string;
  description: string;
  outcome?: string;
  scheduledAt: string;
  responsibleName: string;
  isCompleted: boolean;
  isSyntheticData: boolean;
}

export interface UpdateCommercialActivityPayload {
  activityType: string;
  description: string;
  outcome?: string;
  scheduledAt: string;
  responsibleName: string;
  isCompleted: boolean;
}
