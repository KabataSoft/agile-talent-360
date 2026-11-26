import React from 'react';
import { EmptyModuleState } from '../components/common/EmptyModuleState';

export const BpmPage: React.FC = () => {
  return (
    <EmptyModuleState
      title="BPM: Flujos de Procesos y Métricas de Tiempo"
      phase="Fase 3"
      description="Orquestador de procesos empresariales para garantizar el cumplimiento de SLAs, medir cuellos de botella en el reclutamiento y optimizar tiempos de respuesta."
      plannedFeatures={[
        'Definición de etapas obligatorias por tipo de vacante (roles ejecutivos vs. técnicos).',
        'Cronómetros de cumplimiento de SLA desde la apertura de vacante hasta la presentación de terna.',
        'Alertas tempranas de retrasos en retroalimentación por parte del cliente contratante.',
        'Métricas de tiempo promedio de ciclo (Time to Hire, Time to Fill).',
        'Historial de auditoría por cada transición de estado en el proceso.'
      ]}
      dbEntities={[
        'bpm_workflows',
        'workflow_steps',
        'workflow_instances',
        'sla_definitions',
        'step_execution_logs'
      ]}
    />
  );
};
