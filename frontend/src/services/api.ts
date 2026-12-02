import { HealthCheckData } from '../types/health';
import { apiFetch } from './auth';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';
export async function fetchHealthCheck(): Promise<HealthCheckData> {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 4000);
  try {
    const response = await apiFetch(`${API_BASE_URL}/health`, {
      headers: { Accept: 'application/json' }, signal: controller.signal,
    });
    const data = await response.json() as HealthCheckData;
    if (data.status !== 'Healthy' && data.status !== 'Unhealthy') throw new Error('Respuesta inválida.');
    return data;
  } catch {
    return { status: 'Unhealthy' };
  } finally { clearTimeout(timeout); }
}
