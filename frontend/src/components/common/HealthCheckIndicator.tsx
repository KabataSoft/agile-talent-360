import React from 'react';
import { HealthCheckData } from '../../types/health';

interface HealthCheckIndicatorProps {
  health: HealthCheckData | null;
  isLoading: boolean;
  onRefresh: () => void;
  onClose: () => void;
}
export const HealthCheckIndicator: React.FC<HealthCheckIndicatorProps> = ({ health, isLoading, onRefresh, onClose }) =>
  <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-night-950/70 backdrop-blur-sm">
    <div role="dialog" aria-modal="true" aria-label="Disponibilidad del sistema" className="bg-white rounded-2xl shadow-2xl max-w-xl w-full border border-slate-200 overflow-hidden">
      <div className="p-5 bg-[#0B0F1C] text-white font-bold">Disponibilidad del sistema</div>
      <div className="p-6 space-y-4">
        <p role="status" className={health?.status === 'Healthy' ? 'text-emerald-700' : 'text-amber-800'}>
          {isLoading ? 'Consultando…' : health?.status === 'Healthy' ? 'API disponible' : 'API no disponible'}
        </p>
        <p className="text-xs text-slate-600">El servidor publica únicamente su estado de disponibilidad, sin detalles internos de infraestructura.</p>
      </div>
      <div className="p-4 border-t flex justify-end gap-3 text-xs">
        <button disabled={isLoading} onClick={onRefresh} className="border rounded-xl px-4 py-2">Recomprobar</button>
        <button onClick={onClose} className="bg-slate-800 text-white rounded-xl px-4 py-2">Cerrar</button>
      </div>
    </div>
  </div>;
