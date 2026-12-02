import { apiFetch as fetch } from './auth';
import {
  CreateServiceCostPayload,
  CreateServiceRevenuePayload,
  ErpCatalogsResponse,
  ErpCostEntry,
  ErpCostsListResponse,
  ErpOverviewResponse,
  ErpRevenueEntry,
  ErpRevenuesListResponse,
  ErpServiceEconomicDetail,
  RectifyServiceCostPayload,
  RectifyServiceRevenuePayload,
  UpdateRevenueCollectionStatusPayload,
} from '../types/erp';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export interface ErpCommonFilters {
  search?: string;
  clientId?: number | null;
  contractId?: number | null;
  serviceId?: number | null;
  responsible?: string;
  currency?: string;
  serviceStatus?: string;
  economicStatus?: string;
  costNature?: string;
  costCategory?: string;
  dateFrom?: string;
  dateTo?: string;
}

function appendCommonQueryParams(params: URLSearchParams, filters: ErpCommonFilters): void {
  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.clientId && filters.clientId > 0) params.set('clientId', String(filters.clientId));
  if (filters.contractId && filters.contractId > 0) {
    params.set('contractId', String(filters.contractId));
  }
  if (filters.serviceId && filters.serviceId > 0) {
    params.set('serviceId', String(filters.serviceId));
  }
  if (filters.responsible?.trim()) params.set('responsible', filters.responsible.trim());
  if (filters.currency?.trim()) params.set('currency', filters.currency.trim());
  if (filters.serviceStatus?.trim()) params.set('serviceStatus', filters.serviceStatus.trim());
  if (filters.economicStatus?.trim()) params.set('economicStatus', filters.economicStatus.trim());
  if (filters.costNature?.trim()) params.set('costNature', filters.costNature.trim());
  if (filters.costCategory?.trim()) params.set('costCategory', filters.costCategory.trim());
  if (filters.dateFrom?.trim()) params.set('dateFrom', filters.dateFrom.trim());
  if (filters.dateTo?.trim()) params.set('dateTo', filters.dateTo.trim());
}

export async function fetchErpCatalogs(): Promise<ErpCatalogsResponse> {
  const response = await fetch(`${API_BASE_URL}/erp/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ErpCatalogsResponse>(response);
}

export async function fetchErpOverview(
  filters: ErpCommonFilters = {}
): Promise<ErpOverviewResponse> {
  const params = new URLSearchParams();
  appendCommonQueryParams(params, filters);
  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/erp/overview?${qs}` : `${API_BASE_URL}/erp/overview`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ErpOverviewResponse>(response);
}

export async function fetchErpRevenues(
  filters: ErpCommonFilters = {}
): Promise<ErpRevenuesListResponse> {
  const params = new URLSearchParams();
  appendCommonQueryParams(params, filters);
  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/erp/revenues?${qs}` : `${API_BASE_URL}/erp/revenues`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ErpRevenuesListResponse>(response);
}

export async function fetchErpCosts(
  filters: ErpCommonFilters = {}
): Promise<ErpCostsListResponse> {
  const params = new URLSearchParams();
  appendCommonQueryParams(params, filters);
  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/erp/costs?${qs}` : `${API_BASE_URL}/erp/costs`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ErpCostsListResponse>(response);
}

export async function fetchErpServiceEconomicDetail(
  serviceId: number
): Promise<ErpServiceEconomicDetail> {
  const response = await fetch(`${API_BASE_URL}/erp/services/${serviceId}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ErpServiceEconomicDetail>(response);
}

export async function registerErpRevenue(
  payload: CreateServiceRevenuePayload
): Promise<ErpRevenueEntry> {
  const response = await fetch(`${API_BASE_URL}/erp/revenues`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ErpRevenueEntry>(response);
}

export async function updateErpRevenueStatus(
  id: number,
  payload: UpdateRevenueCollectionStatusPayload
): Promise<ErpRevenueEntry> {
  const response = await fetch(`${API_BASE_URL}/erp/revenues/${id}/status`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ErpRevenueEntry>(response);
}

export async function rectifyErpRevenue(
  id: number,
  payload: RectifyServiceRevenuePayload
): Promise<ErpRevenueEntry> {
  const response = await fetch(`${API_BASE_URL}/erp/revenues/${id}/rectify`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ErpRevenueEntry>(response);
}

export async function registerErpCost(
  payload: CreateServiceCostPayload
): Promise<ErpCostEntry> {
  const response = await fetch(`${API_BASE_URL}/erp/costs`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ErpCostEntry>(response);
}

export async function rectifyErpCost(
  id: number,
  payload: RectifyServiceCostPayload
): Promise<ErpCostEntry> {
  const response = await fetch(`${API_BASE_URL}/erp/costs/${id}/rectify`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ErpCostEntry>(response);
}
