import { apiFetch as fetch } from './auth';
import { HomeDashboardResponse } from '../types/dashboard';
import { parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchHomeDashboard(dueSoonHours?: number): Promise<HomeDashboardResponse> {
  const params = new URLSearchParams();
  if (dueSoonHours && dueSoonHours > 0) {
    params.set('dueSoonHours', String(dueSoonHours));
  }
  const qs = params.toString();
  const url = qs ? `${API_BASE_URL}/dashboard/home?${qs}` : `${API_BASE_URL}/dashboard/home`;

  const response = await fetch(url, {
    headers: {
      Accept: 'application/json',
    },
  });

  return parseResponseOrThrow<HomeDashboardResponse>(response);
}
