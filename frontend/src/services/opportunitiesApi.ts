import { apiFetch as fetch } from './auth';
import {
  CloseOpportunityLostPayload,
  CommercialActivityItem,
  CreateCommercialActivityPayload,
  CreateOpportunityPayload,
  OpportunitiesBoardResponse,
  OpportunityDetail,
  OpportunityFormCatalogs,
  TransitionOpportunityStagePayload,
  UpdateCommercialActivityPayload,
  UpdateOpportunityPayload,
} from '../types/opportunities';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchOpportunityCatalogs(): Promise<OpportunityFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/opportunities/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<OpportunityFormCatalogs>(response);
}

export async function fetchOpportunities(filters: {
  search?: string;
  clientId?: number | null;
  stage?: string;
  status?: string;
  currency?: string;
  responsible?: string;
  onlyOverdueActivities?: boolean;
}): Promise<OpportunitiesBoardResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.clientId && filters.clientId > 0) params.set('clientId', String(filters.clientId));
  if (filters.stage?.trim()) params.set('stage', filters.stage.trim());
  if (filters.status?.trim()) params.set('status', filters.status.trim());
  if (filters.currency?.trim()) params.set('currency', filters.currency.trim());
  if (filters.responsible?.trim()) params.set('responsible', filters.responsible.trim());
  if (filters.onlyOverdueActivities) params.set('onlyOverdueActivities', 'true');

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/opportunities?${qs}` : `${API_BASE_URL}/opportunities`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });

  return parseResponseOrThrow<OpportunitiesBoardResponse>(response);
}

export async function fetchOpportunityDetail(id: number): Promise<OpportunityDetail> {
  const response = await fetch(`${API_BASE_URL}/opportunities/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<OpportunityDetail>(response);
}

export async function createOpportunity(
  payload: CreateOpportunityPayload
): Promise<OpportunityDetail> {
  const response = await fetch(`${API_BASE_URL}/opportunities`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<OpportunityDetail>(response);
}

export async function updateOpportunity(
  id: number,
  payload: UpdateOpportunityPayload
): Promise<OpportunityDetail> {
  const response = await fetch(`${API_BASE_URL}/opportunities/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<OpportunityDetail>(response);
}

export async function transitionOpportunityStage(
  id: number,
  payload: TransitionOpportunityStagePayload
): Promise<OpportunityDetail> {
  const response = await fetch(`${API_BASE_URL}/opportunities/${id}/stage`, {
    method: 'PATCH',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<OpportunityDetail>(response);
}

export async function closeOpportunityAsLost(
  id: number,
  payload: CloseOpportunityLostPayload
): Promise<OpportunityDetail> {
  const response = await fetch(`${API_BASE_URL}/opportunities/${id}/close-lost`, {
    method: 'PATCH',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<OpportunityDetail>(response);
}

export async function createCommercialActivity(
  opportunityId: number,
  payload: CreateCommercialActivityPayload
): Promise<CommercialActivityItem> {
  const response = await fetch(`${API_BASE_URL}/opportunities/${opportunityId}/activities`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<CommercialActivityItem>(response);
}

export async function updateCommercialActivity(
  opportunityId: number,
  activityId: number,
  payload: UpdateCommercialActivityPayload
): Promise<CommercialActivityItem> {
  const response = await fetch(
    `${API_BASE_URL}/opportunities/${opportunityId}/activities/${activityId}`,
    {
      method: 'PUT',
      headers: buildWriteHeaders(),
      body: JSON.stringify(payload),
    }
  );
  return parseResponseOrThrow<CommercialActivityItem>(response);
}
