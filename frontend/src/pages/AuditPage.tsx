import React, { useEffect, useState } from 'react';

interface AuditLogItem {
  id: number;
  module: string;
  action: string;
  performedBy: string;
  timestamp: string;
  ipAddress: string;
  details?: string;
  isSyntheticData: boolean;
}

export const AuditPage: React.FC = () => {
  const [logs, setLogs] = useState<AuditLogItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    const fetchLogs = async () => {
      try {
        const res = await fetch('/api/systeminfo/audit-logs');
        if (res.ok) {
          const data = await res.json();
          setLogs(data);
        } else {
          throw new Error('API returned non-200');
        }
      } catch {
        // Fallback demostrativo seguro con etiqueta sintética
        setLogs([
          {
            id: 1,
            module: 'Sistema',
            action: 'Inicialización de Base de Datos',
            performedBy: 'admin@agiletalentpartner.cr',
            timestamp: new Date().toISOString(),
            ipAddress: '192.168.1.10',
            details: 'Despliegue inicial de arquitectura Agile Talent 360 - Fase 1.',
            isSyntheticData: true,
          },
          {
            id: 2,
            module: 'Infraestructura',
            action: 'Verificación de Docker Compose y Red',
            performedBy: 'devops@agiletalentpartner.cr',
            timestamp: new Date(Date.now() - 1000 * 60 * 15).toISOString(),
            ipAddress: '127.0.0.1',
            details: 'Comprobación de salud de contenedores: backend, db, frontend.',
            isSyntheticData: true,
          },
          {
            id: 3,
            module: 'Seguridad',
            action: 'Validación de Variables de Entorno',
            performedBy: 'security@agiletalentpartner.cr',
            timestamp: new Date(Date.now() - 1000 * 60 * 45).toISOString(),
            ipAddress: '192.168.1.20',
            details: 'Comprobación de que no existan credenciales en código ni Git.',
            isSyntheticData: true,
          },
        ]);
      } finally {
        setIsLoading(false);
      }
    };

    fetchLogs();
  }, []);

  return (
    <div className="space-y-6">
      {/* Cabecera del módulo */}
      <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="px-2.5 py-0.5 rounded-full text-xs font-bold uppercase tracking-wider bg-emerald-100 text-emerald-800 border border-emerald-200">
                Módulo Base Activo (Fase 1)
              </span>
              <span className="text-xs text-slate-500 font-medium">
                Tabla PostgreSQL: <code className="text-slate-700 bg-slate-100 px-1 py-0.5 rounded">audit_logs</code>
              </span>
            </div>
            <h2 className="text-xl font-bold text-slate-900">Auditoría, Usuarios y Trazabilidad</h2>
            <p className="text-xs text-slate-500 mt-1">
              Registro inmutable de acciones críticas para cumplimiento normativo y trazabilidad empresarial.
            </p>
          </div>

          <div className="text-xs text-slate-500 bg-slate-50 p-3 rounded-xl border border-slate-200">
            <span className="font-semibold block text-slate-700">Normativa de Datos:</span>
            Aislamiento de credenciales y trazabilidad por usuario & IP.
          </div>
        </div>
      </div>

      {/* Tabla de Registros */}
      <div className="bg-white rounded-2xl p-6 border border-slate-100 shadow-soft">
        <div className="flex items-center justify-between mb-4">
          <h3 className="font-bold text-slate-900 text-sm">Eventos Recientes de Auditoría</h3>
          <span className="text-[11px] font-semibold text-slate-500">
            Total mostrados: {logs.length}
          </span>
        </div>

        {isLoading ? (
          <div className="py-12 text-center text-xs text-slate-500">
            Cargando registros de auditoría...
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead>
                <tr className="border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-400">
                  <th className="pb-3">Fecha / Hora</th>
                  <th className="pb-3">Módulo</th>
                  <th className="pb-3">Acción Realizada</th>
                  <th className="pb-3">Usuario</th>
                  <th className="pb-3">Dirección IP</th>
                  <th className="pb-3">Detalle</th>
                  <th className="pb-3 text-right">Tipo de Dato</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 font-medium">
                {logs.map((log) => (
                  <tr key={log.id} className="hover:bg-slate-50/70 transition-colors">
                    <td className="py-3 font-mono text-[11px] text-slate-500 whitespace-nowrap">
                      {new Date(log.timestamp).toLocaleString('es-CR')}
                    </td>
                    <td className="py-3 font-semibold text-slate-800">
                      <span className="px-2 py-0.5 rounded bg-slate-100 text-slate-700">
                        {log.module}
                      </span>
                    </td>
                    <td className="py-3 font-medium text-slate-900">{log.action}</td>
                    <td className="py-3 text-slate-600 font-mono text-[11px]">{log.performedBy}</td>
                    <td className="py-3 text-slate-500 font-mono text-[11px]">{log.ipAddress}</td>
                    <td className="py-3 text-slate-500 max-w-xs truncate" title={log.details}>
                      {log.details || '—'}
                    </td>
                    <td className="py-3 text-right">
                      {log.isSyntheticData ? (
                        <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-50 text-amber-700 border border-amber-200">
                          Sintético (Prueba)
                        </span>
                      ) : (
                        <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-emerald-50 text-emerald-700 border border-emerald-200">
                          Real
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
};
