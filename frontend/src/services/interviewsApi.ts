import { apiFetch as fetch } from './auth';
import {
  CancelInterviewPayload,
  InterviewDetail,
  InterviewFormCatalogs,
  InterviewsListResponse,
  RecordInterviewResultPayload,
  RescheduleInterviewPayload,
  ScheduleInterviewPayload,
  UpdateInterviewPayload,
} from '../types/interviews';
import { buildWriteHeaders, parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export interface InterviewQueryFilters {
  search?: string;
  candidateId?: number | null;
  jobPositionId?: number | null;
  clientId?: number | null;
  jobApplicationId?: number | null;
  interviewer?: string;
  modality?: string;
  status?: string;
  scheduledFrom?: string;
  scheduledTo?: string;
  timeView?: string;
  page?: number;
  pageSize?: number;
}

export async function fetchInterviewCatalogs(): Promise<InterviewFormCatalogs> {
  const response = await fetch(`${API_BASE_URL}/interviews/catalogs`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<InterviewFormCatalogs>(response);
}

export async function fetchInterviews(
  filters: InterviewQueryFilters
): Promise<InterviewsListResponse> {
  const params = new URLSearchParams();

  if (filters.search?.trim()) params.set('search', filters.search.trim());
  if (filters.candidateId && filters.candidateId > 0) {
    params.set('candidateId', String(filters.candidateId));
  }
  if (filters.jobPositionId && filters.jobPositionId > 0) {
    params.set('jobPositionId', String(filters.jobPositionId));
  }
  if (filters.clientId && filters.clientId > 0) {
    params.set('clientId', String(filters.clientId));
  }
  if (filters.jobApplicationId && filters.jobApplicationId > 0) {
    params.set('jobApplicationId', String(filters.jobApplicationId));
  }
  if (filters.interviewer?.trim()) params.set('interviewer', filters.interviewer.trim());
  if (filters.modality?.trim()) params.set('modality', filters.modality.trim());
  if (filters.status?.trim()) params.set('status', filters.status.trim());
  if (filters.scheduledFrom?.trim()) params.set('scheduledFrom', filters.scheduledFrom.trim());
  if (filters.scheduledTo?.trim()) params.set('scheduledTo', filters.scheduledTo.trim());
  if (filters.timeView?.trim()) params.set('timeView', filters.timeView.trim());
  params.set('page', String(filters.page ?? 1));
  params.set('pageSize', String(filters.pageSize ?? 10));

  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/interviews?${qs}` : `${API_BASE_URL}/interviews`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<InterviewsListResponse>(response);
}

export async function fetchInterviewDetail(id: number): Promise<InterviewDetail> {
  const response = await fetch(`${API_BASE_URL}/interviews/${id}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<InterviewDetail>(response);
}

export async function scheduleInterview(
  payload: ScheduleInterviewPayload
): Promise<InterviewDetail> {
  const response = await fetch(`${API_BASE_URL}/interviews`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<InterviewDetail>(response);
}

export async function updateInterview(
  id: number,
  payload: UpdateInterviewPayload
): Promise<InterviewDetail> {
  const response = await fetch(`${API_BASE_URL}/interviews/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<InterviewDetail>(response);
}

export async function rescheduleInterview(
  id: number,
  payload: RescheduleInterviewPayload
): Promise<InterviewDetail> {
  const response = await fetch(`${API_BASE_URL}/interviews/${id}/reschedule`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<InterviewDetail>(response);
}

export async function cancelInterview(
  id: number,
  payload: CancelInterviewPayload
): Promise<InterviewDetail> {
  const response = await fetch(`${API_BASE_URL}/interviews/${id}/cancel`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<InterviewDetail>(response);
}

export async function recordInterviewResult(
  id: number,
  payload: RecordInterviewResultPayload
): Promise<InterviewDetail> {
  const response = await fetch(`${API_BASE_URL}/interviews/${id}/result`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });
  return parseResponseOrThrow<InterviewDetail>(response);
}
