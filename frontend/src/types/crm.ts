export interface ClientListItem {
  id: number;
  clientCode: string;
  name: string;
  legalName?: string | null;
  taxId: string;
  industry: string;
  phone?: string | null;
  email?: string | null;
  city: string;
  country: string;
  isActive: boolean;
  isSyntheticData: boolean;
  primaryContactName?: string | null;
  primaryContactEmail?: string | null;
  contactsCount: number;
  opportunitiesCount: number;
  vacanciesCount: number;
  createdAtUtc: string;
  createdAtCostaRica: string;
}

export interface ClientsListResponse {
  items: ClientListItem[];
  totalCount: number;
  activeCount: number;
  inactiveCount: number;
  totalContactsCount: number;
  availableIndustries: string[];
}

export interface ClientContact {
  id: number;
  clientId: number;
  fullName: string;
  jobTitle?: string | null;
  email: string;
  phone?: string | null;
  isPrimary: boolean;
  isActive: boolean;
  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
}

export interface ClientOpportunitySummary {
  id: number;
  opportunityCode: string;
  title: string;
  stage: string;
  probability: number;
  estimatedAmount: number;
  currency: string;
  status: string;
  responsibleName: string;
  expectedCloseDateCostaRica: string;
}

export interface ClientContractSummary {
  id: number;
  contractNumber: string;
  title: string;
  agreedAmount: number;
  currency: string;
  status: string;
  isAccepted: boolean;
  startDateCostaRica: string;
}

export interface ClientServiceSummary {
  id: number;
  serviceCode: string;
  serviceTypeName: string;
  description: string;
  status: string;
  startDateCostaRica: string;
  statusDisplayName?: string;
  endDateCostaRica?: string | null;
  responsibleName?: string | null;
  contractId?: number | null;
  contractNumber?: string | null;
  opportunityId?: number | null;
  opportunityCode?: string | null;
}

export interface ClientVacancySummary {
  id: number;
  jobCode: string;
  title: string;
  priority: string;
  status: string;
  plazasCount: number;
  openedAtCostaRica: string;
}

export interface ClientCommercialHistory {
  opportunities: ClientOpportunitySummary[];
  contracts: ClientContractSummary[];
  services: ClientServiceSummary[];
  jobPositions: ClientVacancySummary[];
}

export interface ClientDetail {
  id: number;
  clientCode: string;
  name: string;
  legalName?: string | null;
  taxId: string;
  industry: string;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  city: string;
  country: string;
  isActive: boolean;
  isSyntheticData: boolean;
  createdAtUtc: string;
  createdAtCostaRica: string;
  updatedAtCostaRica?: string | null;
  contacts: ClientContact[];
  commercialHistory: ClientCommercialHistory;
}

export interface CreateClientContactPayload {
  fullName: string;
  jobTitle?: string;
  email: string;
  phone?: string;
  isPrimary: boolean;
  isSyntheticData: boolean;
}

export interface UpdateClientContactPayload {
  fullName: string;
  jobTitle?: string;
  email: string;
  phone?: string;
  isPrimary: boolean;
  isActive: boolean;
}

export interface CreateClientPayload {
  name: string;
  legalName?: string;
  taxId: string;
  industry: string;
  phone?: string;
  email?: string;
  address?: string;
  city: string;
  country: string;
  isSyntheticData: boolean;
  initialContact?: CreateClientContactPayload;
}

export interface UpdateClientPayload {
  name: string;
  legalName?: string;
  taxId: string;
  industry: string;
  phone?: string;
  email?: string;
  address?: string;
  city: string;
  country: string;
}
