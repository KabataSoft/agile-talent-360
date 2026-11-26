import React from 'react';
import { EmptyModuleState } from '../components/common/EmptyModuleState';

export const CrmPage: React.FC = () => {
  return (
    <EmptyModuleState
      title="CRM: Gestión Comercial y Contratos"
      phase="Fase 2"
      description="Módulo enfocado en la administración integral de clientes empresariales, oportunidades de contratación, acuerdos de nivel de servicio (SLA) y contratos marco para Agile Talent Partner S.A."
      plannedFeatures={[
        'Directorio de empresas cliente con clasificación por industria (Fintech, Médica, Servicios Globales).',
        'Embudo comercial de oportunidades de atracción de talento (Pipeline comercial).',
        'Gestión de contratos marco, tarifas por colocación (% fee) y condiciones de garantía.',
        'Asignación de ejecutivos de cuenta y seguimiento de reuniones comerciales.',
        'Historial de solicitudes de vacantes por cliente y estado de facturación.'
      ]}
      dbEntities={[
        'clients',
        'client_contacts',
        'commercial_opportunities',
        'contracts',
        'service_agreements'
      ]}
    />
  );
};
