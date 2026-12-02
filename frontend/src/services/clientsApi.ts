import { apiFetch as fetch, clearLegacyCredentials, getSession, hasPermission, HttpError, resetSession } from './auth';
import {
  ClientContact,
  ClientDetail,
  ClientsListResponse,
  CreateClientContactPayload,
  CreateClientPayload,
  UpdateClientContactPayload,
  UpdateClientPayload,
} from '../types/crm';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export class ApiRequestError extends HttpError {
  public readonly status: number;
  public readonly code: string;

  constructor(message: string, status: number, code = 'API_ERROR') {
    super(message, status, code);
    this.name = 'ApiRequestError';
    this.status = status;
    this.code = code;
  }
}

export function hasActiveDemoWriteSession(permission?: string): boolean {
  return permission ? hasPermission(permission) : false;
}

export function getActiveOperatorReference(): string {
  return getSession()?.fullName || getSession()?.userName || '';
}

export function clearDemoWriteSession(): void {
  clearLegacyCredentials();
}

export function buildWriteHeaders(): Record<string, string> {
  return {
    'Content-Type': 'application/json',
    'Accept': 'application/json',
  };
}

export async function parseResponseOrThrow<T>(response: Response): Promise<T> {
  if (!response.ok) {
    let errorBody: { code?: string; message?: string } | null = null;
    try {
      errorBody = await response.json();
    } catch {
      // non-JSON response
    }

    if (response.status === 401) {
      resetSession();
    }

    throw new ApiRequestError(
      response.status === 403 ? 'Acceso denegado. No tiene permiso para esta operación.'
        : errorBody?.message || `Error en la solicitud (${response.status}).`,
      response.status,
      errorBody?.code || 'HTTP_ERROR'
    );
  }

  return (await response.json()) as T;
}

export async function verifyAndSaveDemoWriteKey(
  _writeKey: string,
  _operatorReference?: string
): Promise<void> {
  clearLegacyCredentials();
  throw new ApiRequestError('La clave demo ya no está disponible. Utilice su sesión individual y sus permisos.', 403);
}

export async function fetchClients(filters: {
  search?: string;
  industry?: string;
  isActive?: boolean | null;
}): Promise<ClientsListResponse> {
  const params = new URLSearchParams();
  if (filters.search?.trim()) {
    params.set('search', filters.search.trim());
  }
  if (filters.industry?.trim()) {
    params.set('industry', filters.industry.trim());
  }
  if (filters.isActive !== undefined && filters.isActive !== null) {
    params.set('isActive', String(filters.isActive));
  }

  const queryString = params.toString();
  const url = queryString ? `${API_BASE_URL}/clients?${queryString}` : `${API_BASE_URL}/clients`;

  const response = await fetch(url, {
    headers: { Accept: 'application/json' },
  });

  return parseResponseOrThrow<ClientsListResponse>(response);
}

export async function fetchClientDetail(id: number): Promise<ClientDetail> {
  const response = await fetch(`${API_BASE_URL}/clients/${id}`, {
    headers: { Accept: 'application/json' },
  });

  return parseResponseOrThrow<ClientDetail>(response);
}

export async function createClient(payload: CreateClientPayload): Promise<ClientDetail> {
  const response = await fetch(`${API_BASE_URL}/clients`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });

  return parseResponseOrThrow<ClientDetail>(response);
}

export async function updateClient(id: number, payload: UpdateClientPayload): Promise<ClientDetail> {
  const response = await fetch(`${API_BASE_URL}/clients/${id}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });

  return parseResponseOrThrow<ClientDetail>(response);
}

export async function updateClientStatus(id: number, isActive: boolean): Promise<ClientDetail> {
  const response = await fetch(`${API_BASE_URL}/clients/${id}/status`, {
    method: 'PATCH',
    headers: buildWriteHeaders(),
    body: JSON.stringify({ isActive }),
  });

  return parseResponseOrThrow<ClientDetail>(response);
}

export async function createClientContact(
  clientId: number,
  payload: CreateClientContactPayload
): Promise<ClientContact> {
  const response = await fetch(`${API_BASE_URL}/clients/${clientId}/contacts`, {
    method: 'POST',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });

  return parseResponseOrThrow<ClientContact>(response);
}

export async function updateClientContact(
  clientId: number,
  contactId: number,
  payload: UpdateClientContactPayload
): Promise<ClientContact> {
  const response = await fetch(`${API_BASE_URL}/clients/${clientId}/contacts/${contactId}`, {
    method: 'PUT',
    headers: buildWriteHeaders(),
    body: JSON.stringify(payload),
  });

  return parseResponseOrThrow<ClientContact>(response);
}
