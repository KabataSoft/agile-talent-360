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

const SESSION_WRITE_KEY_STORAGE = 'agile_talent_demo_write_key';
const SESSION_OPERATOR_STORAGE = 'agile_talent_operator_ref';

export class ApiRequestError extends Error {
  public readonly status: number;
  public readonly code: string;

  constructor(message: string, status: number, code = 'API_ERROR') {
    super(message);
    this.name = 'ApiRequestError';
    this.status = status;
    this.code = code;
  }
}

export function hasActiveDemoWriteSession(): boolean {
  try {
    return Boolean(sessionStorage.getItem(SESSION_WRITE_KEY_STORAGE));
  } catch {
    return false;
  }
}

export function getActiveOperatorReference(): string {
  try {
    return sessionStorage.getItem(SESSION_OPERATOR_STORAGE) || '';
  } catch {
    return '';
  }
}

export function clearDemoWriteSession(): void {
  try {
    sessionStorage.removeItem(SESSION_WRITE_KEY_STORAGE);
    sessionStorage.removeItem(SESSION_OPERATOR_STORAGE);
  } catch {
    // ignore storage errors
  }
}

export function buildWriteHeaders(): Record<string, string> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    'Accept': 'application/json',
  };

  try {
    const key = sessionStorage.getItem(SESSION_WRITE_KEY_STORAGE);
    const operatorRef = sessionStorage.getItem(SESSION_OPERATOR_STORAGE);

    if (key) {
      headers['X-Demo-Write-Key'] = key;
    }
    if (operatorRef) {
      headers['X-Operator-Reference'] = encodeURIComponent(operatorRef);
    }
  } catch {
    // ignore storage errors
  }

  return headers;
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
      clearDemoWriteSession();
    }

    throw new ApiRequestError(
      errorBody?.message || `Error en la solicitud (${response.status}).`,
      response.status,
      errorBody?.code || 'HTTP_ERROR'
    );
  }

  return (await response.json()) as T;
}

export async function verifyAndSaveDemoWriteKey(
  writeKey: string,
  operatorReference?: string
): Promise<void> {
  const trimmedKey = writeKey.trim();
  if (!trimmedKey) {
    throw new ApiRequestError('Debe ingresar la clave de autorización de escritura.', 400, 'EMPTY_KEY');
  }

  const headers: Record<string, string> = {
    'Accept': 'application/json',
    'X-Demo-Write-Key': trimmedKey,
  };

  if (operatorReference?.trim()) {
    headers['X-Operator-Reference'] = encodeURIComponent(operatorReference.trim());
  }

  const response = await fetch(`${API_BASE_URL}/security/verify-write-key`, {
    method: 'POST',
    headers,
  });

  await parseResponseOrThrow<{ authorized: boolean }>(response);

  sessionStorage.setItem(SESSION_WRITE_KEY_STORAGE, trimmedKey);
  if (operatorReference?.trim()) {
    sessionStorage.setItem(SESSION_OPERATOR_STORAGE, operatorReference.trim());
  } else {
    sessionStorage.removeItem(SESSION_OPERATOR_STORAGE);
  }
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
