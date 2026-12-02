import { apiFetch as fetch } from './auth';
import {
  CreateVacancyPayload,
  ReopenVacancyPayload,
  TransitionVacancyStatusPayload,
  UpdateVacancyPayload,
  VacanciesListResponse,
  VacancyDetail,
  VacancyFormCatalogs,
} from '../types/vacancies';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchVacancyCatalogs(): Promise<VacancyFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/vacancies/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<VacancyFormCatalogs>(response);
}

export interface VacancyQueryFilters {
  search?: string;
  clientId?: number | null;
  serviceId?: number | null;
  status?: string;
  priority?: string;
  responsibleTeamMemberId?: number | null;
  openedFrom?: string;
  openedTo?: string;
  targetFrom?: string;
  targetTo?: string;
  scheduleAlert?: string;
  page?: number;
  pageSize?: number;
}

export async function fetchVacancies(
  filters: VacancyQueryFilters
): Promise<VacanciesListResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.clientId && filters.clientId > 0) params.set('clientId', String(filters.clientId));
  if (filters.serviceId && filters.serviceId > 0) params.set('serviceId', String(filters.serviceId));
  if (filters.status?.trim()) params.set('status', filters.status.trim());
  if (filters.priority?.trim()) params.set('priority', filters.priority.trim());
  if (filters.responsibleTeamMemberId && filters.responsibleTeamMemberId > 0) {
    params.set('responsibleTeamMemberId', String(filters.responsibleTeamMemberId));
  }
  if (filters.openedFrom?.trim()) params.set('openedFrom', filters.openedFrom.trim());
  if (filters.openedTo?.trim()) params.set('openedTo', filters.openedTo.trim());
  if (filters.targetFrom?.trim()) params.set('targetFrom', filters.targetFrom.trim());
  if (filters.targetTo?.trim()) params.set('targetTo', filters.targetTo.trim());
  if (filters.scheduleAlert?.trim() && filters.scheduleAlert !== 'all') {
    params.set('scheduleAlert', filters.scheduleAlert.trim());
  }
  params.set('page', String(filters.page ?? 1));
  params.set('pageSize', String(filters.pageSize ?? 10));

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/vacancies?${qs}` : `${API_BASE_URL}/vacancies`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<VacanciesListResponse>(response);
}

export async function fetchVacancyDetail(id: number): Promise<VacancyDetail> {
  const response = await fetch(`${API_BASE_URL}/vacancies/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<VacancyDetail>(response);
}

export async function createVacancy(payload: CreateVacancyPayload): Promise<VacancyDetail> {
  const response = await fetch(`${API_BASE_URL}/vacancies`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<VacancyDetail>(response);
}

export async function updateVacancy(
  id: number,
  payload: UpdateVacancyPayload
): Promise<VacancyDetail> {
  const response = await fetch(`${API_BASE_URL}/vacancies/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<VacancyDetail>(response);
}

export async function transitionVacancyStatus(
  id: number,
  payload: TransitionVacancyStatusPayload
): Promise<VacancyDetail> {
  const response = await fetch(`${API_BASE_URL}/vacancies/${id}/status`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<VacancyDetail>(response);
}

export async function reopenVacancy(
  id: number,
  payload: ReopenVacancyPayload
): Promise<VacancyDetail> {
  const response = await fetch(`${API_BASE_URL}/vacancies/${id}/reopen`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<VacancyDetail>(response);
}
