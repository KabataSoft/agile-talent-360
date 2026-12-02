import { apiFetch as fetch } from './auth';
import {
  AcceptContractPayload,
  ContractDetail,
  ContractFormCatalogs,
  ContractsListResponse,
  CreateContractPayload,
  UpdateContractPayload,
} from '../types/contracts';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchContractCatalogs(): Promise<ContractFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/contracts/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ContractFormCatalogs>(response);
}

export async function fetchContracts(filters: {
  search?: string;
  clientId?: number | null;
  opportunityId?: number | null;
  status?: string;
  currency?: string;
}): Promise<ContractsListResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.clientId && filters.clientId > 0) params.set('clientId', String(filters.clientId));
  if (filters.opportunityId && filters.opportunityId > 0) {
    params.set('opportunityId', String(filters.opportunityId));
  }
  if (filters.status?.trim()) params.set('status', filters.status.trim());
  if (filters.currency?.trim()) params.set('currency', filters.currency.trim());

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/contracts?${qs}` : `${API_BASE_URL}/contracts`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ContractsListResponse>(response);
}

export async function fetchContractDetail(id: number): Promise<ContractDetail> {
  const response = await fetch(`${API_BASE_URL}/contracts/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ContractDetail>(response);
}

export async function createContract(payload: CreateContractPayload): Promise<ContractDetail> {
  const response = await fetch(`${API_BASE_URL}/contracts`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ContractDetail>(response);
}

export async function updateContract(
  id: number,
  payload: UpdateContractPayload
): Promise<ContractDetail> {
  const response = await fetch(`${API_BASE_URL}/contracts/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ContractDetail>(response);
}

export async function acceptContract(
  id: number,
  payload: AcceptContractPayload
): Promise<ContractDetail> {
  const response = await fetch(`${API_BASE_URL}/contracts/${id}/accept`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ContractDetail>(response);
}
