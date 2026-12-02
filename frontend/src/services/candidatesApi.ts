import { apiFetch as fetch } from './auth';
import {
  ApplicationItem,
  CandidateDetail,
  CandidateFormCatalogs,
  CandidatesListResponse,
  CreateApplicationPayload,
  CreateCandidatePayload,
  EvaluateApplicationProfilePayload,
  TransitionApplicationStagePayload,
  UpdateCandidatePayload,
} from '../types/candidates';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchCandidateCatalogs(): Promise<CandidateFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/candidates/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<CandidateFormCatalogs>(response);
}

export interface CandidateQueryFilters {
  search?: string;
  isAvailable?: boolean | null;
  location?: string;
  stageCode?: string;
  currency?: string;
  onlyWithActiveProcesses?: boolean;
  page?: number;
  pageSize?: number;
}

export async function fetchCandidates(
  filters: CandidateQueryFilters
): Promise<CandidatesListResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.isAvailable !== undefined && filters.isAvailable !== null) {
    params.set('isAvailable', String(filters.isAvailable));
  }
  if (filters.location?.trim()) params.set('location', filters.location.trim());
  if (filters.stageCode?.trim()) params.set('stageCode', filters.stageCode.trim());
  if (filters.currency?.trim()) params.set('currency', filters.currency.trim());
  if (filters.onlyWithActiveProcesses) {
    params.set('onlyWithActiveProcesses', 'true');
  }
  params.set('page', String(filters.page ?? 1));
  params.set('pageSize', String(filters.pageSize ?? 10));

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/candidates?${qs}` : `${API_BASE_URL}/candidates`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<CandidatesListResponse>(response);
}

export async function fetchCandidateDetail(id: number): Promise<CandidateDetail> {
  const response = await fetch(`${API_BASE_URL}/candidates/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<CandidateDetail>(response);
}

export async function createCandidate(payload: CreateCandidatePayload): Promise<CandidateDetail> {
  const response = await fetch(`${API_BASE_URL}/candidates`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<CandidateDetail>(response);
}

export async function updateCandidate(
  id: number,
  payload: UpdateCandidatePayload
): Promise<CandidateDetail> {
  const response = await fetch(`${API_BASE_URL}/candidates/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<CandidateDetail>(response);
}

export async function fetchApplicationDetail(id: number): Promise<ApplicationItem> {
  const response = await fetch(`${API_BASE_URL}/applications/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ApplicationItem>(response);
}

export async function createApplication(
  payload: CreateApplicationPayload
): Promise<ApplicationItem> {
  const response = await fetch(`${API_BASE_URL}/applications`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ApplicationItem>(response);
}

export async function transitionApplicationStage(
  applicationId: number,
  payload: TransitionApplicationStagePayload
): Promise<ApplicationItem> {
  const response = await fetch(`${API_BASE_URL}/applications/${applicationId}/stage`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ApplicationItem>(response);
}

export async function evaluateApplicationProfile(
  applicationId: number,
  payload: EvaluateApplicationProfilePayload
): Promise<ApplicationItem> {
  const response = await fetch(`${API_BASE_URL}/applications/${applicationId}/evaluation`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<ApplicationItem>(response);
}
