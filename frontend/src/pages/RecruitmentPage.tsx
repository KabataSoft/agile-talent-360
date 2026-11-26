import React from 'react';
import { EmptyModuleState } from '../components/common/EmptyModuleState';

export const RecruitmentPage: React.FC = () => {
  return (
    <EmptyModuleState
      title="Reclutamiento y Selección de Talento"
      phase="Fase 2"
      description="Núcleo operativo para la publicación de vacantes, atracción de perfiles especializados en Costa Rica y LATAM, evaluación de candidatos y coordinación de entrevistas."
      plannedFeatures={[
        'Tablero Kanban de vacantes con estados: Publicada, Filtro Curricular, Entrevistas, Terna Final y Contratado.',
        'Base de datos centralizada de candidatos con etiquetas de habilidades técnicas, nivel de inglés y salario.',
        'Registro estructurado de retroalimentación de entrevistas técnicas y culturales.',
        'Envío automatizado de postulaciones y avisos de estado a candidatos.',
        'Generación de reportes de terna final para presentación a gerencia de clientes.'
      ]}
      dbEntities={[
        'job_positions',
        'candidates',
        'job_applications',
        'interviews',
        'candidate_evaluations',
        'skill_tags'
      ]}
    />
  );
};
