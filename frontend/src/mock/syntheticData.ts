import { MetricSummary, SyntheticCandidate } from '../types/navigation';

export const IS_DEMO_DATA_NOTICE = "Aviso: Datos generados sintéticamente para validación de arquitectura Fase 1. No representan información contractual real de Agile Talent Partner S.A.";

export const SYNTHETIC_METRICS: MetricSummary[] = [
  {
    id: 'active_jobs',
    label: 'Vacantes Activas',
    value: 18,
    change: '+3 este mes',
    isPositive: true,
    category: 'Reclutamiento',
    subtext: 'Procesos abiertos en Costa Rica y LATAM',
    isSynthetic: true
  },
  {
    id: 'candidates_pipeline',
    label: 'Candidatos en Pipeline',
    value: 142,
    change: '+14% vs mes anterior',
    isPositive: true,
    category: 'Talento',
    subtext: 'En etapas de screening y entrevistas',
    isSynthetic: true
  },
  {
    id: 'placement_rate',
    label: 'Tasa de Éxito de Colocación',
    value: '91.4%',
    change: '+2.1% SLA cumplimiento',
    isPositive: true,
    category: 'BPM & Calidad',
    subtext: 'Tiempo promedio de entrega: 14 días',
    isSynthetic: true
  },
  {
    id: 'monthly_revenue',
    label: 'Ingresos por Servicios (Est.)',
    value: '$38,500',
    change: '+8.5% meta Q4',
    isPositive: true,
    category: 'ERP Ligero',
    subtext: 'Fee de colocación y servicios staff',
    isSynthetic: true
  }
];

export const SYNTHETIC_CANDIDATES: SyntheticCandidate[] = [
  {
    id: 'CAN-CR-001',
    nombre: 'Valeria Solís Castro',
    rol: 'Senior Full-Stack .NET & React',
    pais: 'Costa Rica (San José)',
    estado: 'Entrevista Técnica',
    salarioEsperado: '$4,200 USD',
    compatibilidad: 96
  },
  {
    id: 'CAN-CR-002',
    nombre: 'Esteban Morales Rivera',
    rol: 'Cloud DevOps Architect (AWS / K8s)',
    pais: 'Costa Rica (Heredia)',
    estado: 'Oferta Presentada',
    salarioEsperado: '$5,000 USD',
    compatibilidad: 92
  },
  {
    id: 'CAN-CR-003',
    nombre: 'Mariana Chaves Gutiérrez',
    rol: 'Product Owner / Scrum Master Bilingüe',
    pais: 'Costa Rica (Alajuela)',
    estado: 'En Evaluación',
    salarioEsperado: '$3,800 USD',
    compatibilidad: 89
  },
  {
    id: 'CAN-CR-004',
    nombre: 'Diego Navarro Jiménez',
    rol: 'Lead Data Engineer & PostgreSQL',
    pais: 'Costa Rica (Cartago)',
    estado: 'Contratado',
    salarioEsperado: '$4,500 USD',
    compatibilidad: 98
  }
];

export const SYNTHETIC_CLIENTS = [
  {
    id: 'CLI-01',
    nombre: 'Fintech Innovations CR',
    contacto: 'Lucía Vargas (VP Human Capital)',
    vacantesAbiertas: 4,
    estadoContrato: 'Activo',
    origen: 'San José, CR'
  },
  {
    id: 'CLI-02',
    nombre: 'Medical Devices Hub S.A.',
    contacto: 'Carlos Méndez (Talent Acquisition Director)',
    vacantesAbiertas: 6,
    estadoContrato: 'Activo',
    origen: 'Zona Franca Coyol, Alajuela'
  },
  {
    id: 'CLI-03',
    nombre: 'Global Software Services Ltd',
    contacto: 'Andrea Quesada (Operations Manager)',
    vacantesAbiertas: 3,
    estadoContrato: 'En Renovación',
    origen: 'Escazú, San José'
  }
];
