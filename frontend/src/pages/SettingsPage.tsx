import React from 'react';

export const SettingsPage: React.FC = () => {
  return (
    <div className="space-y-6">
      <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
        <h2 className="text-xl font-bold text-slate-900">Configuración del Entorno y Sistema</h2>
        <p className="text-xs text-slate-500 mt-1">
          Parámetros arquitectónicos de Agile Talent 360 (Fase 1).
        </p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        {/* Parámetros de Entorno */}
        <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft space-y-4">
          <h3 className="text-sm font-bold uppercase tracking-wider text-slate-500">
            Variables de Entorno Activas
          </h3>

          <div className="space-y-3 text-xs">
            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
              <span className="font-semibold text-slate-700 block">ASPNETCORE_ENVIRONMENT</span>
              <span className="font-mono text-indigo-600 mt-0.5 block">Development</span>
            </div>

            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
              <span className="font-semibold text-slate-700 block">VITE_API_BASE_URL</span>
              <span className="font-mono text-indigo-600 mt-0.5 block">http://localhost:5000/api</span>
            </div>

            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
              <span className="font-semibold text-slate-700 block">Zona Horaria & Ubicación</span>
              <span className="font-mono text-indigo-600 mt-0.5 block">América/Costa_Rica (UTC-6)</span>
            </div>
          </div>
        </div>

        {/* Políticas de Seguridad */}
        <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft space-y-4">
          <h3 className="text-sm font-bold uppercase tracking-wider text-slate-500">
            Cumplimiento y Seguridad de Datos
          </h3>

          <div className="space-y-3 text-xs text-slate-600">
            <div className="p-3 rounded-xl bg-emerald-50/60 border border-emerald-200 text-emerald-900">
              <p className="font-semibold">Credenciales Excluidas de Git:</p>
              <p className="text-[11px] mt-0.5">El archivo .gitignore previene el versionado de secretos y archivos .env locales.</p>
            </div>

            <div className="p-3 rounded-xl bg-blue-50/60 border border-blue-200 text-blue-900">
              <p className="font-semibold">Aislamiento de Instancias Externas:</p>
              <p className="text-[11px] mt-0.5">La arquitectura opera en contenedores aislados sin interferir con ninguna instancia externa de Odoo ni bases de datos de terceros.</p>
            </div>

            <div className="p-3 rounded-xl bg-indigo-50/60 border border-indigo-200 text-indigo-900">
              <p className="font-semibold">Persistencia de Datos Garantizada:</p>
              <p className="text-[11px] mt-0.5">Volumen Docker <code className="font-mono">agile_talent_postgres_data</code> asegura que los datos se conserven entre reinicios.</p>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
