import React from 'react';
import { MetricCard } from '../components/common/MetricCard';
import { SYNTHETIC_METRICS, SYNTHETIC_CANDIDATES, SYNTHETIC_CLIENTS, IS_DEMO_DATA_NOTICE } from '../mock/syntheticData';
import { HealthCheckData } from '../types/health';

interface DashboardPageProps {
  health: HealthCheckData | null;
  onNavigateToModule: (moduleId: any) => void;
}

export const DashboardPage: React.FC<DashboardPageProps> = ({ health, onNavigateToModule }) => {
  return (
    <div className="space-y-6">
      {/* Banner de Aviso de Datos Sintéticos */}
      <div className="bg-gradient-to-r from-amber-50 to-orange-50 border-l-4 border-amber-400 p-4 rounded-xl shadow-xs">
        <div className="flex items-center gap-3">
          <svg className="w-5 h-5 text-amber-500 shrink-0" fill="currentColor" viewBox="0 0 20 20">
            <path fillRule="evenodd" d="M18 10a8 8 0 11-16 0 8 8 0 0116 0zm-7-4a1 1 0 11-2 0 1 1 0 012 0zM9 9a1 1 0 000 2v3a1 1 0 001 1h1a1 1 0 100-2v-3a1 1 0 00-1-1H9z" clipRule="evenodd" />
          </svg>
          <div className="flex-1">
            <p className="text-xs sm:text-sm font-semibold text-amber-900">
              Ambiente de Demostración y Validación Arquitectónica (Fase 1)
            </p>
            <p className="text-xs text-amber-700 mt-0.5">
              {IS_DEMO_DATA_NOTICE}
            </p>
          </div>
        </div>
      </div>

      {/* Grid de Métricas Principales (Tarjetas Blancas con Sombras Suaves) */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
        {SYNTHETIC_METRICS.map((metric) => (
          <MetricCard
            key={metric.id}
            label={metric.label}
            value={metric.value}
            change={metric.change}
            isPositive={metric.isPositive}
            category={metric.category}
            subtext={metric.subtext}
            isSynthetic={metric.isSynthetic}
          />
        ))}
      </div>

      {/* Sección Doble: Pipeline de Candidatos y Estado de Infraestructura */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Tabla de Candidatos en Pipeline (Demostración de Estilo y Tipografía) */}
        <div className="lg:col-span-2 bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
          <div className="flex items-center justify-between mb-5">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="font-bold text-slate-900 text-base">Pipeline de Talento Humano</h3>
                <span className="text-[10px] uppercase font-bold px-2 py-0.5 bg-amber-100 text-amber-800 rounded">
                  Sintético
                </span>
              </div>
              <p className="text-xs text-slate-500 mt-0.5">
                Procesos de selección gestionados para clientes en Costa Rica
              </p>
            </div>
            <button
              onClick={() => onNavigateToModule('recruitment')}
              className="text-xs font-semibold text-brand-electric hover:text-brand-electricDark flex items-center gap-1"
            >
              Ver Reclutamiento
              <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 5l7 7-7 7" />
              </svg>
            </button>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead>
                <tr className="border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-400">
                  <th className="pb-3">Candidato</th>
                  <th className="pb-3">Perfil Profesional</th>
                  <th className="pb-3">Ubicación</th>
                  <th className="pb-3">Estado</th>
                  <th className="pb-3 text-right">Compatibilidad</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 font-medium">
                {SYNTHETIC_CANDIDATES.map((cand) => (
                  <tr key={cand.id} className="hover:bg-slate-50/70 transition-colors">
                    <td className="py-3 font-semibold text-slate-900">
                      {cand.nombre}
                      <span className="block text-[10px] font-mono text-slate-400 font-normal">
                        {cand.id}
                      </span>
                    </td>
                    <td className="py-3">{cand.rol}</td>
                    <td className="py-3 text-slate-500">{cand.pais}</td>
                    <td className="py-3">
                      <span className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                        cand.estado === 'Contratado'
                          ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                          : cand.estado === 'Oferta Presentada'
                          ? 'bg-blue-50 text-blue-700 border border-blue-200'
                          : cand.estado === 'Entrevista Técnica'
                          ? 'bg-violet-50 text-violet-700 border border-violet-200'
                          : 'bg-amber-50 text-amber-700 border border-amber-200'
                      }`}>
                        {cand.estado}
                      </span>
                    </td>
                    <td className="py-3 text-right font-bold text-slate-800">
                      <span className="inline-block px-2 py-0.5 rounded bg-slate-100 text-slate-800">
                        {cand.compatibilidad}%
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {/* Panel de Infraestructura del Sistema (Fase 1 Verificación) */}
        <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft flex flex-col justify-between">
          <div>
            <div className="flex items-center justify-between mb-4">
              <h3 className="font-bold text-slate-900 text-base">Estado de Plataforma</h3>
              <span className="text-[11px] font-bold px-2 py-0.5 rounded bg-indigo-50 text-indigo-700 border border-indigo-100">
                Fase 1 Base
              </span>
            </div>
            <p className="text-xs text-slate-500 mb-4">
              Verificación de componentes y contenedores Docker
            </p>

            <div className="space-y-3 text-xs">
              {/* Frontend */}
              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/60 flex items-center justify-between">
                <div>
                  <p className="font-semibold text-slate-800">Frontend (Vite + React)</p>
                  <p className="text-[11px] text-slate-500">Puerto 3000 • Tailwind CSS</p>
                </div>
                <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-emerald-100 text-emerald-800">
                  Activo
                </span>
              </div>

              {/* ASP.NET Core API */}
              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/60 flex items-center justify-between">
                <div>
                  <p className="font-semibold text-slate-800">Backend Web API</p>
                  <p className="text-[11px] text-slate-500">Puerto 5000 • ASP.NET Core 8</p>
                </div>
                <span className={`px-2 py-0.5 rounded text-[10px] font-bold ${
                  health?.status === 'Healthy'
                    ? 'bg-emerald-100 text-emerald-800'
                    : 'bg-amber-100 text-amber-800'
                }`}>
                  {health?.status === 'Healthy' ? 'Respondiendo' : 'En Espera'}
                </span>
              </div>

              {/* PostgreSQL */}
              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/60 flex items-center justify-between">
                <div>
                  <p className="font-semibold text-slate-800">PostgreSQL (EF Core)</p>
                  <p className="text-[11px] text-slate-500">Puerto 5432 • agile_talent_360_db</p>
                </div>
                <span className={`px-2 py-0.5 rounded text-[10px] font-bold ${
                  health?.database.connected
                    ? 'bg-emerald-100 text-emerald-800'
                    : 'bg-slate-200 text-slate-700'
                }`}>
                  {health?.database.connected ? 'Conectado' : 'Configurado'}
                </span>
              </div>
            </div>
          </div>

          <div className="mt-5 pt-4 border-t border-slate-100">
            <button
              onClick={() => onNavigateToModule('audit')}
              className="w-full py-2 px-3 rounded-xl bg-[#0B0F1C] hover:bg-slate-800 text-white text-xs font-semibold text-center transition-colors shadow-sm"
            >
              Ver Trazabilidad y Auditoría
            </button>
          </div>
        </div>
      </div>

      {/* Clientes Corporativos Sintéticos */}
      <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
        <div className="flex items-center justify-between mb-4">
          <div>
            <h3 className="font-bold text-slate-900 text-base">Cuentas Clientes Registradas</h3>
            <p className="text-xs text-slate-500 mt-0.5">
              Empresas contratantes con procesos activos en Costa Rica (Datos sintéticos)
            </p>
          </div>
          <button
            onClick={() => onNavigateToModule('crm')}
            className="text-xs font-semibold text-brand-electric hover:text-brand-electricDark"
          >
            Ver Módulo CRM (Fase 2)
          </button>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
          {SYNTHETIC_CLIENTS.map((client) => (
            <div key={client.id} className="p-4 rounded-xl border border-slate-200/80 bg-slate-50/50">
              <div className="flex justify-between items-start">
                <h4 className="font-bold text-xs text-slate-900">{client.nombre}</h4>
                <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                  {client.estadoContrato}
                </span>
              </div>
              <p className="text-[11px] text-slate-500 mt-1">{client.contacto}</p>
              <div className="mt-3 flex items-center justify-between text-xs text-slate-600">
                <span>Vacantes abiertas:</span>
                <span className="font-bold text-slate-800">{client.vacantesAbiertas}</span>
              </div>
              <p className="text-[10px] text-slate-400 mt-1 font-mono">{client.origen}</p>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};
