export interface AuditQueryFilters {
  module?: string;
  entityName?: string;
  entityId?: string;
  action?: string;
  performedBy?: string;
  actorType?: string;
  result?: string;
  dateFrom?: string;
  dateTo?: string;
  page?: number;
  pageSize?: number;
}

export interface AuditLogEntry {
  id: number;
  module: string;
  entityName: string;
  entityId?: string | null;
  action: string;
  actorType: string;
  performedBy: string | null;
  result: string;
  timestampUtc: string;
  timestampCostaRica: string;
  ipAddress: string | null;
  details?: string | null;
  isSyntheticData: boolean;
  isVerifiedIndividualActor: boolean;
}

export interface AuditLogPagination {
  page: number;
  pageSize: number;
  totalFilteredCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface AuditLogFilterOptions {
  modules: string[];
  entityNames: string[];
  actions: string[];
  actorTypes: string[];
  results: string[];
}

export interface AuditLogListResponse {
  items: AuditLogEntry[];
  pagination: AuditLogPagination;
  filterOptions: AuditLogFilterOptions;
}
