import React from 'react';
import { EmptyModuleState } from '../components/common/EmptyModuleState';

export const ErpPage: React.FC = () => {
  return (
    <EmptyModuleState
      title="ERP Ligero: Servicios, Finanzas y Rentabilidad"
      phase="Fase 3"
      description="Módulo financiero simplificado para control de ingresos por colocación, gastos operativos, comisiones de reclutadores y rentabilidad neta por cliente y servicio."
      plannedFeatures={[
        'Catálogo de servicios de Agile Talent Partner (Headhunting, RPO, Staff Augmentation).',
        'Registro de colocaciones confirmadas y emisión de órdenes de facturación.',
        'Cálculo automático de comisiones para el equipo de adquisición de talento.',
        'Control de costos operativos asociados a plataformas de búsqueda y evaluaciones.',
        'Informes de rentabilidad bruta y neta por cuenta corporativa.'
      ]}
      dbEntities={[
        'services_catalog',
        'placement_billings',
        'operating_expenses',
        'commission_rules',
        'financial_ledger'
      ]}
    />
  );
};
