import { apiFetch as fetch } from './auth';
import {
  ClientDecisionsBpmReportResponse,
  CommercialReportResponse,
  CsvDownloadSummary,
  EconomicErpReportResponse,
  InterviewsSelectionReportResponse,
  ReportFamilyKey,
  ReportFilterState,
  ReportsCatalogResponse,
  VacanciesRecruitmentReportResponse,
} from '../types/reports';
import { parseResponseOrThrow } from './clientsApi';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

function buildReportSearchParams(
  filters: Partial<ReportFilterState>,
  includePagination = true
): URLSearchParams {
  const params = new URLSearchParams();

  if (filters.search && filters.search.trim()) {
    params.set('search', filters.search.trim());
  }
  if (filters.clientId) {
    params.set('clientId', filters.clientId);
  }
  if (filters.serviceId) {
    params.set('serviceId', filters.serviceId);
  }
  if (filters.contractId) {
    params.set('contractId', filters.contractId);
  }
  if (filters.jobPositionId) {
    params.set('jobPositionId', filters.jobPositionId);
  }
  if (filters.responsible && filters.responsible.trim()) {
    params.set('responsible', filters.responsible.trim());
  }
  if (filters.status && filters.status.trim()) {
    params.set('status', filters.status.trim());
  }
  if (filters.priority && filters.priority.trim()) {
    params.set('priority', filters.priority.trim());
  }
  if (filters.currency && filters.currency.trim()) {
    params.set('currency', filters.currency.trim());
  }
  if (filters.dateFrom) {
    params.set('dateFrom', filters.dateFrom);
  }
  if (filters.dateTo) {
    params.set('dateTo', filters.dateTo);
  }

  if (includePagination) {
    params.set('page', String(filters.page && filters.page > 0 ? filters.page : 1));
    params.set(
      'pageSize',
      String(filters.pageSize && filters.pageSize > 0 ? filters.pageSize : 15)
    );
  }

  return params;
}

export async function fetchReportsCatalog(): Promise<ReportsCatalogResponse> {
  const response = await fetch(`${API_BASE_URL}/reports/catalog`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ReportsCatalogResponse>(response);
}

export async function fetchCommercialReport(
  filters: ReportFilterState
): Promise<CommercialReportResponse> {
  const qs = buildReportSearchParams(filters, true).toString();
  const response = await fetch(`${API_BASE_URL}/reports/comercial?${qs}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<CommercialReportResponse>(response);
}

export async function fetchVacanciesRecruitmentReport(
  filters: ReportFilterState
): Promise<VacanciesRecruitmentReportResponse> {
  const qs = buildReportSearchParams(filters, true).toString();
  const response = await fetch(
    `${API_BASE_URL}/reports/vacantes-reclutamiento?${qs}`,
    { headers: { Accept: 'application/json' } }
  );
  return parseResponseOrThrow<VacanciesRecruitmentReportResponse>(response);
}

export async function fetchInterviewsSelectionReport(
  filters: ReportFilterState
): Promise<InterviewsSelectionReportResponse> {
  const qs = buildReportSearchParams(filters, true).toString();
  const response = await fetch(
    `${API_BASE_URL}/reports/entrevistas-seleccion?${qs}`,
    { headers: { Accept: 'application/json' } }
  );
  return parseResponseOrThrow<InterviewsSelectionReportResponse>(response);
}

export async function fetchClientDecisionsBpmReport(
  filters: ReportFilterState
): Promise<ClientDecisionsBpmReportResponse> {
  const qs = buildReportSearchParams(filters, true).toString();
  const response = await fetch(`${API_BASE_URL}/reports/decisiones-bpm?${qs}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<ClientDecisionsBpmReportResponse>(response);
}

export async function fetchEconomicErpReport(
  filters: ReportFilterState
): Promise<EconomicErpReportResponse> {
  const qs = buildReportSearchParams(filters, true).toString();
  const response = await fetch(`${API_BASE_URL}/reports/economico-erp?${qs}`, {
    headers: { Accept: 'application/json' },
  });
  return parseResponseOrThrow<EconomicErpReportResponse>(response);
}

function extractFileNameFromDisposition(
  disposition: string | null,
  fallbackKey: ReportFamilyKey
): string {
  if (disposition) {
    const utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/i);
    if (utf8Match && utf8Match[1]) {
      return decodeURIComponent(utf8Match[1].replace(/["']/g, '').trim());
    }
    const asciiMatch = disposition.match(/filename="?([^";]+)"?/i);
    if (asciiMatch && asciiMatch[1]) {
      return asciiMatch[1].trim();
    }
  }
  const stamp = new Date().toISOString().slice(0, 10).replace(/-/g, '');
  return `agile_talent_360_reporte_${fallbackKey.replace(/-/g, '_')}_${stamp}.csv`;
}

export async function downloadReportCsv(
  familyKey: ReportFamilyKey,
  filters: ReportFilterState
): Promise<CsvDownloadSummary> {
  const qs = buildReportSearchParams(filters, false).toString();
  const url = qs
    ? `${API_BASE_URL}/reports/${familyKey}/export.csv?${qs}`
    : `${API_BASE_URL}/reports/${familyKey}/export.csv`;

  const response = await fetch(url, {
    headers: { Accept: 'text/csv, application/json' },
  });

  if (!response.ok) {
    const errPayload = await response.json().catch(() => null);
    throw new Error(
      errPayload?.message ||
        `No fue posible generar la exportación CSV (HTTP ${response.status}).`
    );
  }

  const blob = await response.blob();
  const fileName = extractFileNameFromDisposition(
    response.headers.get('Content-Disposition'),
    familyKey
  );
  const exportedRows = Number(response.headers.get('X-Export-Row-Count') ?? '0');
  const isTruncated = response.headers.get('X-Export-Truncated') === 'true';

  const objectUrl = window.URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = objectUrl;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  document.body.removeChild(anchor);
  window.setTimeout(() => window.URL.revokeObjectURL(objectUrl), 1500);

  return {
    fileName,
    exportedRows,
    isTruncated,
  };
}
