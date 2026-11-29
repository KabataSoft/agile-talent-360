import { CurrencyCode } from './opportunities';

export type ContractStatusCode =
  | 'Borrador'
  | 'PendienteAceptacion'
  | 'Aceptado'
  | 'Cancelado';

export interface ContractEligibleOpportunityOption {
  id: number;
  opportunityCode: string;
  title: string;
  stage: string;
  stageDisplayName: string;
  probability: number;
  clientId: number;
  clientCode: string;
  clientName: string;
  primaryContactName?: string | null;
  serviceCatalogItemId: number;
  serviceCode: string;
  serviceName: string;
  estimatedAmount: number;
  currency: CurrencyCode;
  isSyntheticData: boolean;
}

export interface ContractClientFilterOption {
  id: number;
  clientCode: string;
  name: string;
  isActive: boolean;
}

export interface ContractServiceOption {
  id: number;
  code: string;
  name: string;
  isOperationalInCurrentPhase: boolean;
}

export interface ContractFormCatalogs {
  eligibleOpportunities: ContractEligibleOpportunityOption[];
  clients: ContractClientFilterOption[];
  serviceCatalogItems: ContractServiceOption[];
  supportedFeeTypes: string[];
}

export interface ContractListItem {
  id: number;
  contractNumber: string;
  title: string;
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
  opportunityStage: string;
  opportunityStageDisplayName: string;
  opportunityStatus: string;

  serviceCatalogItemId: number;
  serviceCode: string;
  serviceName: string;

  operationalServiceId?: number | null;
  operationalServiceCode?: string | null;
  operationalServiceStatus?: string | null;
  operationalServiceStatusDisplayName?: string | null;
  operationalServiceDescription?: string | null;
  operationalServiceResponsibleName?: string | null;
  operationalServiceStartDateCostaRica?: string | null;
  operationalServiceEndDateCostaRica?: string | null;

  startDateUtc: string;
  startDateCostaRica: string;
  endDateUtc?: string | null;
  endDateCostaRica?: string | null;

  status: ContractStatusCode;
  isAccepted: boolean;
  acceptedAtUtc?: string | null;
  acceptedAtCostaRica?: string | null;
  acceptedByClientContact?: string | null;

  termsSummary?: string | null;
  cleanTerms?: string | null;
  acceptanceCondition?: string | null;

  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
}

export interface ContractsListResponse {
  items: ContractListItem[];
  totalCount: number;
  draftCount: number;
  pendingAcceptanceCount: number;
  acceptedCount: number;
  cancelledCount: number;
  readyForServiceActivationCount: number;

  acceptedAmountCrc: number;
  pendingFormalizationAmountCrc: number;
  acceptedAmountUsd: number;
  pendingFormalizationAmountUsd: number;
}

export interface ContractClientContact {
  id: number;
  fullName: string;
  jobTitle?: string | null;
  email: string;
  isPrimary: boolean;
}

export interface ContractAuditEntry {
  id: number;
  action: string;
  actorType: string;
  performedBy: string;
  timestampCostaRica: string;
  details?: string | null;
  isSyntheticData: boolean;
}

export interface ContractDetail {
  contract: ContractListItem;
  clientContacts: ContractClientContact[];
  auditTrail: ContractAuditEntry[];
}

export interface CreateContractPayload {
  opportunityId: number;
  clientId?: number;
  serviceCatalogItemId: number;
  title: string;
  feeType: string;
  agreedAmount: number;
  currency: CurrencyCode;
  startDate: string;
  endDate?: string;
  initialStatus: 'Borrador' | 'PendienteAceptacion';
  termsSummary?: string;
  isSyntheticData: boolean;
}

export interface UpdateContractPayload {
  serviceCatalogItemId: number;
  title: string;
  feeType: string;
  agreedAmount: number;
  currency: CurrencyCode;
  startDate: string;
  endDate?: string;
  status: 'Borrador' | 'PendienteAceptacion' | 'Cancelado';
  termsSummary?: string;
}

export interface AcceptContractPayload {
  acceptedByClientContact: string;
  acceptanceCondition: string;
  acceptedAt?: string;
  advanceOpportunityToSigned: boolean;
}
