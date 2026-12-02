export type ModuleId = 
  | 'usuarios'
  | 'inicio'
  | 'crm' 
  | 'oportunidades'
  | 'contratos'
  | 'talento' 
  | 'talento-vacantes'
  | 'talento-candidatos'
  | 'talento-entrevistas'
  | 'talento-seguimiento'
  | 'servicios'
  | 'erp' 
  | 'erp-servicios'
  | 'erp-ingresos'
  | 'erp-gastos'
  | 'erp-rentabilidad'
  | 'reportes'
  | 'auditoria';

export interface SubNavItem {
  id: ModuleId;
  label: string;
  phase: string;
  statusText?: string;
}

export interface NavItem {
  id: ModuleId;
  label: string;
  icon: string;
  hasSubmenu?: boolean;
  subItems?: SubNavItem[];
  phase: string;
  isImplementedInPhase1: boolean;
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

export interface MetricCardData {
  id: string;
  title: string;
  value: string;
  change: string;
  iconType: 'processes' | 'jobs' | 'candidates' | 'sla';
  sparklineColor: 'purple' | 'blue' | 'cyan';
}

export interface RecruitmentStage {
  id: string;
  label: string;
  count: number;
  icon: string;
  isActive?: boolean;
}

export interface RecentProcess {
  id: string;
  role: string;
  company: string;
  badgeText: string;
  badgeType: 'purple' | 'blue' | 'emerald';
  timeAgo: string;
}

export interface UpcomingActivity {
  id: string;
  title: string;
  subtitle: string;
  time: string;
}
