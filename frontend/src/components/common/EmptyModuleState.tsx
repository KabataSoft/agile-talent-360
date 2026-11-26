import React from 'react';

interface EmptyModuleStateProps {
  title: string;
  phase: string;
  description: string;
  plannedFeatures: string[];
  dbEntities: string[];
}

export const EmptyModuleState: React.FC<EmptyModuleStateProps> = ({
  title,
  phase,
  description,
  plannedFeatures,
  dbEntities,
}) => {
  return (
    <div className="bg-white rounded-2xl p-6 sm:p-10 border border-slate-200 shadow-soft max-w-4xl mx-auto my-4">
      {/* Encabezado de Identificación Clara */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pb-6 border-b border-slate-100">
        <div>
          <div className="flex items-center gap-2 mb-2">
            <span className="px-2.5 py-1 rounded-full text-xs font-bold uppercase tracking-wider bg-amber-100 text-amber-800 border border-amber-200">
              Módulo No Implementado ({phase})
            </span>
            <span className="text-xs text-slate-500 font-medium">
              Agile Talent Partner S.A.
            </span>
          </div>
          <h2 className="text-2xl font-bold text-slate-900">{title}</h2>
          <p className="text-sm text-slate-600 mt-1 max-w-xl">{description}</p>
        </div>

        <div className="flex sm:flex-col items-start sm:items-end gap-1">
          <span className="text-xs font-semibold text-slate-400">Estado de Entrega:</span>
          <span className="inline-flex items-center gap-1.5 text-xs font-bold text-indigo-700 bg-indigo-50 px-3 py-1.5 rounded-lg border border-indigo-100">
            <span className="w-2 h-2 rounded-full bg-indigo-500" />
            Programado para {phase}
          </span>
        </div>
      </div>

      {/* Explicación de Alcance y Transparencia */}
      <div className="my-6 p-4 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-700 flex items-start gap-3">
        <div className="p-1 rounded-md bg-amber-100 text-amber-700 mt-0.5">
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
          </svg>
        </div>
        <div>
          <p className="font-semibold text-slate-900">
            Criterio de Arquitectura & Integridad:
          </p>
          <p className="mt-0.5 text-slate-600 leading-relaxed">
            De acuerdo a los lineamientos del proyecto, las interfaces no simulan funcionalidades interactivas falsas. Este módulo será conectado con endpoints dedicados en ASP.NET Core y tablas en PostgreSQL una vez aprobada la Fase 1.
          </p>
        </div>
      </div>

      {/* Grid de Funcionalidades Planificadas y Entidades de Datos */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6 mt-6">
        {/* Funcionalidades */}
        <div className="border border-slate-200/80 rounded-xl p-5 bg-white shadow-xs">
          <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 flex items-center gap-2 mb-3">
            <svg className="w-4 h-4 text-brand-violet" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
            </svg>
            Funcionalidades Diseñadas para {phase}
          </h4>
          <ul className="space-y-2 text-xs text-slate-700">
            {plannedFeatures.map((feat, idx) => (
              <li key={idx} className="flex items-start gap-2">
                <span className="text-indigo-600 font-bold mt-0.5">•</span>
                <span>{feat}</span>
              </li>
            ))}
          </ul>
        </div>

        {/* Modelo de Datos / Tablas Planificadas */}
        <div className="border border-slate-200/80 rounded-xl p-5 bg-white shadow-xs">
          <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 flex items-center gap-2 mb-3">
            <svg className="w-4 h-4 text-brand-electric" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 7v10c0 2 1.5 3 3.5 3h9c2 0 3.5-1 3.5-3V7c0-2-1.5-3-3.5-3h-9C5.5 4 4 5 4 7zm0 5h16" />
            </svg>
            Entidades PostgreSQL Relacionadas
          </h4>
          <div className="flex flex-wrap gap-1.5">
            {dbEntities.map((entity, idx) => (
              <span
                key={idx}
                className="px-2.5 py-1 rounded-md text-[11px] font-mono font-medium bg-slate-100 text-slate-800 border border-slate-200"
              >
                {entity}
              </span>
            ))}
          </div>
          <p className="text-[11px] text-slate-400 mt-4 leading-normal">
            Las migraciones de Entity Framework Core correspondientes a estas tablas se incorporarán en sus respectivas fases.
          </p>
        </div>
      </div>
    </div>
  );
};
