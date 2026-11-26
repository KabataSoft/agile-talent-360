export type ModuleId = 
  | 'dashboard' 
  | 'crm' 
  | 'recruitment' 
  | 'bpm' 
  | 'erp' 
  | 'audit' 
  | 'settings';

export type ModuleStatus = 'active' | 'in_development' | 'planned';

export interface NavItem {
  id: ModuleId;
  label: string;
  category: 'operaciones' | 'gestion' | 'sistema';
  icon: string;
  badge?: string;
  badgeType?: 'primary' | 'warning' | 'info';
  status: ModuleStatus;
  phase: string;
  description: string;
}

export interface MetricSummary {
  id: string;
  label: string;
  value: string | number;
  change?: string;
  isPositive?: boolean;
  category: string;
  subtext: string;
  isSynthetic: boolean;
}

export interface SyntheticCandidate {
  id: string;
  nombre: string;
  rol: string;
  pais: string;
  estado: 'En Evaluación' | 'Entrevista Técnica' | 'Oferta Presentada' | 'Contratado';
  salarioEsperado: string;
  compatibilidad: number;
}
