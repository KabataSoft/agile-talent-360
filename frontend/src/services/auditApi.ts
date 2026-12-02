import { apiFetch as fetch } from './auth';
import { AuditLogListResponse, AuditQueryFilters } from '../types/audit';
import { parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

function buildAuditSearchParams(filters: AuditQueryFilters): URLSearchParams {
  const params = new URLSearchParams();

  if (filters.module) params.set('module', filters.module);
  if (filters.entityName) params.set('entityName', filters.entityName);
  if (filters.entityId && filters.entityId.trim()) params.set('entityId', filters.entityId.trim());
  if (filters.action) params.set('action', filters.action);
  if (filters.performedBy && filters.performedBy.trim()) params.set('performedBy', filters.performedBy.trim());
  if (filters.actorType) params.set('actorType', filters.actorType);
  if (filters.result) params.set('result', filters.result);
  if (filters.dateFrom) params.set('dateFrom', filters.dateFrom);
  if (filters.dateTo) params.set('dateTo', filters.dateTo);

  params.set('page', String(filters.page && filters.page > 0 ? filters.page : 1));
  params.set('pageSize', String(filters.pageSize && filters.pageSize > 0 ? filters.pageSize : 25));

  return params;
}

export async function fetchAuditLogs(filters: AuditQueryFilters): Promise<AuditLogListResponse> {
  const qs = buildAuditSearchParams(filters).toString();
  const response = await fetch(`${API_BASE_URL}/audit?${qs}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<AuditLogListResponse>(response);
}
