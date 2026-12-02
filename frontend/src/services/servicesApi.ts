import { apiFetch as fetch } from './auth';
import {
  ActivateOrRegisterServicePayload,
  ServiceDetail,
  ServiceFormCatalogs,
  ServicesListResponse,
  TransitionServiceStatusPayload,
  UpdateServiceOperationalInfoPayload,
} from '../types/services';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchServiceCatalogs(): Promise<ServiceFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/services/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ServiceFormCatalogs>(response);
}

export async function fetchServices(filters: {
  search?: string;
  status?: string;
  responsible?: string;
  contractId?: number | null;
  clientId?: number | null;
}): Promise<ServicesListResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.status?.trim()) params.set('status', filters.status.trim());
  if (filters.responsible?.trim()) params.set('responsible', filters.responsible.trim());
  if (filters.contractId && filters.contractId > 0) {
    params.set('contractId', String(filters.contractId));
  }
  if (filters.clientId && filters.clientId > 0) {
    params.set('clientId', String(filters.clientId));
  }

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/services?${qs}` : `${API_BASE_URL}/services`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ServicesListResponse>(response);
}

export async function fetchServiceDetail(id: number): Promise<ServiceDetail> {
  const response = await fetch(`${API_BASE_URL}/services/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ServiceDetail>(response);
}

export async function registerOrActivateService(
  payload: ActivateOrRegisterServicePayload
): Promise<ServiceDetail> {
  const response = await fetch(`${API_BASE_URL}/services`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ServiceDetail>(response);
}

export async function updateServiceOperationalInfo(
  id: number,
  payload: UpdateServiceOperationalInfoPayload
): Promise<ServiceDetail> {
  const response = await fetch(`${API_BASE_URL}/services/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ServiceDetail>(response);
}

export async function transitionServiceStatus(
  id: number,
  payload: TransitionServiceStatusPayload
): Promise<ServiceDetail> {
  const response = await fetch(`${API_BASE_URL}/services/${id}/status`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ServiceDetail>(response);
}
