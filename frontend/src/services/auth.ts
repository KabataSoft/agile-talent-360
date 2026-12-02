import { useSyncExternalStore } from 'react';
import { ModuleId } from '../types/navigation';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';
export interface AuthSession {
  id: number;
  userName: string;
  fullName: string;
  roles: string[];
  permissions: string[];
}
let session: AuthSession | null = null;
let requestToken: string | null = null;
let csrfRequest: Promise<void> | null = null;
const listeners = new Set<() => void>();
function publish(value: AuthSession | null) {
  session = value;
  listeners.forEach(listener => listener());
}
export function useSession() {
  return useSyncExternalStore(
    listener => { listeners.add(listener); return () => { listeners.delete(listener); }; },
    () => session
  );
}
export function getSession() { return session; }
export function hasPermission(permission: string) {
  return session?.permissions.includes(permission) ?? false;
}
export function clearLegacyCredentials() {
  try {
    sessionStorage.removeItem('agile_talent_demo_write_key');
    sessionStorage.removeItem('agile_talent_operator_ref');
  } catch { /* Storage can be unavailable. Authentication never depends on it. */ }
}
export function resetSession() {
  requestToken = null;
  clearLegacyCredentials();
  publish(null);
}
async function refreshCsrf() {
  requestToken = null;
  const response = await fetch(sameOriginUrl(`${API_BASE_URL}/auth/csrf`), {
    credentials: 'same-origin', cache: 'no-store', headers: { Accept: 'application/json' },
  });
  if (!response.ok) throw new Error('No fue posible preparar la sesión segura.');
  const data = await response.json() as { requestToken: string };
  if (!data.requestToken) throw new Error('Respuesta de seguridad inválida.');
  requestToken = data.requestToken;
}
async function ensureCsrf() {
  if (requestToken) return;
  if (!csrfRequest) csrfRequest = refreshCsrf().finally(() => { csrfRequest = null; });
  await csrfRequest;
}
export class HttpError extends Error {
  constructor(message: string, public readonly status: number, public readonly code = 'HTTP_ERROR') {
    super(message);
  }
}
function sameOriginUrl(input: RequestInfo | URL): string {
  const url = new URL(input instanceof Request ? input.url : String(input), window.location.href);
  if (url.origin !== window.location.origin) throw new Error('La API debe utilizar el mismo origen seguro de la aplicación.');
  return url.href;
}
export async function apiFetch(input: RequestInfo | URL, init: RequestInit = {}): Promise<Response> {
  sameOriginUrl(input);
  const headers = new Headers(init.headers ?? (input instanceof Request ? input.headers : undefined));
  const method = (init.method || (input instanceof Request ? input.method : 'GET')).toUpperCase();
  if (!['GET', 'HEAD', 'OPTIONS'].includes(method)) {
    await ensureCsrf();
    headers.set('X-CSRF-TOKEN', requestToken!);
  }
  const response = await fetch(input, { ...init, headers, credentials: 'same-origin', cache: 'no-store' });
  if (response.status === 401) {
    resetSession();
    throw new HttpError('La sesión no está vigente. Inicie sesión nuevamente.', 401);
  }
  if (response.status === 403) throw new HttpError('Acceso denegado. No tiene permiso para esta operación.', 403);
  return response;
}
export async function restoreSession() {
  clearLegacyCredentials();
  const response = await apiFetch(`${API_BASE_URL}/auth/session`);
  if (!response.ok) throw new Error('No fue posible consultar la sesión.');
  const value = await response.json() as AuthSession;
  await ensureCsrf();
  publish(value);
}
export async function login(userName: string, password: string) {
  const response = await apiFetch(`${API_BASE_URL}/auth/login`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ userName, password }),
  });
  if (!response.ok) throw new Error(response.status === 429
    ? 'Demasiados intentos. Espere antes de intentar nuevamente.'
    : 'No fue posible iniciar sesión. Revise sus datos e intente nuevamente.');
  const value = await response.json() as AuthSession;
  try {
    await refreshCsrf();
    publish(value);
  } catch (error) {
    resetSession();
    throw error;
  }
}
export async function logout() {
  const response = await apiFetch(`${API_BASE_URL}/auth/logout`, { method: 'POST' });
  if (!response.ok) throw new Error('No fue posible cerrar sesión. Intente nuevamente.');
  resetSession();
  await refreshCsrf();
}
const MODULE_PERMISSIONS: Record<ModuleId, string> = {
  inicio: 'Dashboard.Read',
  crm: 'Commercial.Read',
  oportunidades: 'Commercial.Read',
  contratos: 'Commercial.Read',
  servicios: 'Services.Read',
  talento: 'Recruitment.Read',
  'talento-vacantes': 'Recruitment.Read',
  'talento-candidatos': 'Recruitment.Read',
  'talento-entrevistas': 'Recruitment.Read',
  'talento-seguimiento': 'Recruitment.Read',
  erp: 'Finance.Read',
  'erp-servicios': 'Services.Read',
  'erp-ingresos': 'Finance.Read',
  'erp-gastos': 'Finance.Read',
  'erp-rentabilidad': 'Finance.Read',
  reportes: 'Reports.Read',
  usuarios: 'Users.Manage',
  auditoria: 'Audit.Read',
};
export function modulePermission(module: ModuleId): string { return MODULE_PERMISSIONS[module]; }
export function canAccessModule(module: ModuleId) {
  if (module === 'talento-candidatos' && !hasPermission('Candidates.ReadSensitive')) return false;
  const permission = modulePermission(module);
  return Boolean(permission) && hasPermission(permission);
}
export function landingModule(): ModuleId {
  return (['inicio', 'crm', 'talento-vacantes', 'auditoria', 'usuarios', 'reportes'] as ModuleId[])
    .find(canAccessModule) ?? 'inicio';
}
