import React, { useEffect, useState } from 'react';
import {
  ActivateOrRegisterServicePayload,
  ServiceFormCatalogs,
  ServiceListItem,
  UpdateServiceOperationalInfoPayload,
} from '../../types/services';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';

interface ServiceActivationModalProps {
  mode: 'activate' | 'edit';
  catalogs: ServiceFormCatalogs;
  preselectedContractId?: number | null;
  initialService?: ServiceListItem | null;
  onSaveActivate: (payload: ActivateOrRegisterServicePayload) => Promise<void>;
  onSaveEdit: (id: number, payload: UpdateServiceOperationalInfoPayload) => Promise<void>;
  onClose: () => void;
}

function toDateInput(iso?: string | null, plusDays = 0): string {
  if (iso) return iso.slice(0, 10);
  const d = new Date();
  if (plusDays > 0) d.setDate(d.getDate() + plusDays);
  return d.toISOString().slice(0, 10);
}

export const ServiceActivationModal: React.FC<ServiceActivationModalProps> = ({
  mode,
  catalogs,
  preselectedContractId,
  initialService,
  onSaveActivate,
  onSaveEdit,
  onClose,
}) => {
  const defaultEligible =
    (preselectedContractId
      ? catalogs.eligibleContracts.find((c) => c.contractId === preselectedContractId)
      : null) ??
    catalogs.eligibleContracts[0] ??
    null;

  const [contractId, setContractId] = useState<number>(
    initialService?.contractId ?? defaultEligible?.contractId ?? 0
  );

  const selectedContract =
    catalogs.eligibleContracts.find((c) => c.contractId === contractId) ?? null;

  const [responsibleTeamMemberId, setResponsibleTeamMemberId] = useState<number>(
    initialService?.responsibleTeamMemberId ??
      defaultEligible?.suggestedResponsibleTeamMemberId ??
      catalogs.teamMembers[0]?.id ??
      0
  );

  const [description, setDescription] = useState<string>(
    initialService?.description ??
      (defaultEligible
        ? `Prestación de ${defaultEligible.catalogName} — ${defaultEligible.opportunityTitle}`
        : '')
  );

  const [operationalNotes, setOperationalNotes] = useState<string>(
    initialService?.operationalNotes ?? ''
  );

  const [startDate, setStartDate] = useState<string>(
    initialService
      ? toDateInput(initialService.startDateCostaRica, 0)
      : toDateInput(defaultEligible?.startDateCostaRica, 0)
  );

  const [endDate, setEndDate] = useState<string>(
    initialService?.endDateCostaRica
      ? toDateInput(initialService.endDateCostaRica, 0)
      : defaultEligible?.endDateCostaRica
      ? toDateInput(defaultEligible.endDateCostaRica, 0)
      : toDateInput(null, 60)
  );

  const [initialStatus, setInitialStatus] = useState<'Activo' | 'PendienteActivacion'>('Activo');

  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(
    initialService?.isSyntheticData ?? defaultEligible?.isSyntheticData ?? true
  );

  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (mode === 'activate' && selectedContract) {
      setDescription(
        `Prestación de ${selectedContract.catalogName} — ${selectedContract.opportunityTitle}`
      );
      if (selectedContract.suggestedResponsibleTeamMemberId) {
        setResponsibleTeamMemberId(selectedContract.suggestedResponsibleTeamMemberId);
      }
      setStartDate(toDateInput(selectedContract.startDateCostaRica, 0));
      setEndDate(
        selectedContract.endDateCostaRica
          ? toDateInput(selectedContract.endDateCostaRica, 0)
          : toDateInput(null, 60)
      );
      setIsSyntheticData(selectedContract.isSyntheticData);
      if (selectedContract.existingPendingServiceId) {
        setInitialStatus('Activo');
      }
    }
  }, [mode, selectedContract]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (mode === 'activate' && (!contractId || contractId <= 0)) {
      setError('Debe seleccionar un contrato comercial previamente aceptado.');
      return;
    }

    if (!responsibleTeamMemberId || responsibleTeamMemberId <= 0) {
      setError('Debe asignar un responsable operativo del equipo.');
      return;
    }

    if (description.trim().length < 5) {
      setError('La descripción o alcance del servicio contratado debe tener al menos 5 caracteres.');
      return;
    }

    if (!startDate) {
      setError('La fecha de inicio operativo es obligatoria.');
      return;
    }

    if (endDate && endDate < startDate) {
      setError('La fecha prevista de finalización no puede ser anterior a la fecha de inicio.');
      return;
    }

    const startIsoCr = `${startDate}T12:00:00-06:00`;
    const endIsoCr = endDate ? `${endDate}T12:00:00-06:00` : undefined;

    setSaving(true);
    try {
      if (mode === 'activate') {
        await onSaveActivate({
          contractId,
          responsibleTeamMemberId,
          description: description.trim(),
          operationalNotes: operationalNotes.trim() || undefined,
          startDate: startIsoCr,
          endDate: endIsoCr,
          initialStatus,
          isSyntheticData,
        });
      } else if (initialService) {
        await onSaveEdit(initialService.id, {
          responsibleTeamMemberId,
          description: description.trim(),
          operationalNotes: operationalNotes.trim() || undefined,
          startDate: startIsoCr,
          endDate: endIsoCr,
        });
      }
    } catch (err: any) {
      setError(err?.message || 'No fue posible guardar la orden de servicio en PostgreSQL.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl w-full max-w-2xl shadow-2xl border border-slate-200 overflow-hidden max-h-[92vh] flex flex-col">
        {/* Cabecera corporativa oscura */}
        <div className="px-6 py-5 bg-[#090A1A] text-white border-b border-slate-800 flex items-start justify-between gap-4 shrink-0">
          <div>
            <span className="inline-block px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider bg-[#6366F1]/25 text-indigo-300 border border-indigo-400/30 mb-1.5">
              {mode === 'activate'
                ? 'Bloque 3B · Activación Operativa Controlada'
                : `Edición Operativa · ${initialService?.serviceCode}`}
            </span>
            <h3 className="text-lg font-bold text-white">
              {mode === 'activate'
                ? 'Registrar y Activar Servicio desde Contrato Aceptado'
                : 'Actualizar Asignación y Seguimiento Operativo'}
            </h3>
            <p className="text-xs text-slate-400 mt-0.5">
              {mode === 'activate'
                ? 'Solo los contratos aceptados por el cliente habilitan una orden operativa en services, sin generar vacantes automáticamente.'
                : 'Actualice responsable operativo, cronograma previsto y notas de seguimiento.'}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar modal"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4 overflow-y-auto flex-1">
          {error && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-xs font-medium text-rose-700">
              {error}
            </div>
          )}

          {mode === 'activate' && catalogs.eligibleContracts.length === 0 ? (
            <div className="p-5 rounded-2xl bg-amber-50 border border-amber-200 text-xs text-amber-900 space-y-2">
              <p className="font-bold">
                No existen contratos aceptados pendientes de activación operativa en este momento.
              </p>
              <p className="text-amber-800 leading-relaxed">
                Cada contrato comercial aceptado (<code className="font-mono">IsAccepted = true</code>) admite una única orden operativa en <code className="font-mono">services</code>. Formalice primero un nuevo contrato en el módulo <strong>Contratos</strong> para habilitar otra prestación.
              </p>
            </div>
          ) : (
            <>
              {/* Selección de contrato aceptado (modo activación) o resumen fijo (modo edición) */}
              {mode === 'activate' ? (
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                    Contrato Comercial Aceptado <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={contractId}
                    onChange={(e) => setContractId(Number(e.target.value))}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-900 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    {catalogs.eligibleContracts.map((c) => (
                      <option key={c.contractId} value={c.contractId}>
                        {c.contractNumber} · {c.clientName} — {c.catalogName} (
                        {formatMoneyByCurrency(c.agreedAmount, c.currency)})
                        {c.existingPendingServiceCode
                          ? ` [Reutiliza ${c.existingPendingServiceCode}]`
                          : ''}
                      </option>
                    ))}
                  </select>

                  {selectedContract && (
                    <div className="mt-2.5 p-3.5 rounded-xl bg-[#F8FAFC] border border-slate-200/80 grid grid-cols-1 sm:grid-cols-3 gap-2.5 text-[11px]">
                      <div>
                        <span className="text-slate-400 block">Empresa Cliente</span>
                        <span className="font-bold text-slate-800">
                          {selectedContract.clientName} ({selectedContract.clientCode})
                        </span>
                      </div>
                      <div>
                        <span className="text-slate-400 block">Oportunidad Ganada</span>
                        <span className="font-mono font-semibold text-[#4F46E5]">
                          {selectedContract.opportunityCode}
                        </span>
                      </div>
                      <div>
                        <span className="text-slate-400 block">Servicio del Catálogo</span>
                        <span className="font-semibold text-slate-800">
                          {selectedContract.catalogName} ({selectedContract.catalogCode})
                        </span>
                      </div>
                      {selectedContract.existingPendingServiceCode && (
                        <div className="sm:col-span-3 pt-1.5 border-t border-slate-200 text-indigo-700 font-medium">
                          Ya existe el registro en preparación{' '}
                          <strong className="font-mono">
                            {selectedContract.existingPendingServiceCode}
                          </strong>
                          : al activar se reutilizará este mismo registro sin duplicar la orden.
                        </div>
                      )}
                    </div>
                  )}
                </div>
              ) : (
                initialService && (
                  <div className="p-3.5 rounded-xl bg-[#F8FAFC] border border-slate-200/80 grid grid-cols-1 sm:grid-cols-3 gap-2.5 text-[11px]">
                    <div>
                      <span className="text-slate-400 block">Empresa Cliente</span>
                      <span className="font-bold text-slate-800">
                        {initialService.clientName} ({initialService.clientCode})
                      </span>
                    </div>
                    <div>
                      <span className="text-slate-400 block">Contrato Aceptado</span>
                      <span className="font-mono font-semibold text-emerald-700">
                        {initialService.contractNumber}
                      </span>
                    </div>
                    <div>
                      <span className="text-slate-400 block">Línea del Catálogo</span>
                      <span className="font-semibold text-slate-800">
                        {initialService.catalogName} ({initialService.catalogCode})
                      </span>
                    </div>
                  </div>
                )
              )}

              {/* Descripción / Nombre operativo de la prestación */}
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                  Nombre / Alcance Operativo del Servicio <span className="text-rose-500">*</span>
                </label>
                <input
                  type="text"
                  required
                  maxLength={240}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="Ej. Prestación de Reclutamiento y Selección — Jefatura de Exportaciones"
                  className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              {/* Responsable operativo y Estado inicial */}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                    Responsable Operativo Asignado <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={responsibleTeamMemberId}
                    onChange={(e) => setResponsibleTeamMemberId(Number(e.target.value))}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    {catalogs.teamMembers.map((tm) => (
                      <option key={tm.id} value={tm.id}>
                        {tm.fullName} — {tm.roleTitle}
                      </option>
                    ))}
                  </select>
                </div>

                {mode === 'activate' && (
                  <div>
                    <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                      Acción Operativa Inicial <span className="text-rose-500">*</span>
                    </label>
                    <select
                      value={initialStatus}
                      disabled={Boolean(selectedContract?.existingPendingServiceId)}
                      onChange={(e) =>
                        setInitialStatus(e.target.value as 'Activo' | 'PendienteActivacion')
                      }
                      className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 bg-white focus:outline-none focus:ring-2 focus:ring-[#6366F1] disabled:bg-slate-100"
                    >
                      <option value="Activo">Activar Orden Operativa Ahora (Activo)</option>
                      <option value="PendienteActivacion">
                        Registrar en Preparación (PendienteActivacion)
                      </option>
                    </select>
                  </div>
                )}
              </div>

              {/* Fechas previstas de inicio y finalización */}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                    Fecha de Inicio Operativo <span className="text-rose-500">*</span>
                  </label>
                  <input
                    type="date"
                    required
                    value={startDate}
                    onChange={(e) => setStartDate(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                    Fecha de Finalización Prevista
                  </label>
                  <input
                    type="date"
                    value={endDate}
                    onChange={(e) => setEndDate(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>
              </div>

              {/* Notas de seguimiento operativo */}
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1.5">
                  Notas de Kickoff / Seguimiento Operativo
                </label>
                <textarea
                  rows={2}
                  maxLength={180}
                  value={operationalNotes}
                  onChange={(e) => setOperationalNotes(e.target.value)}
                  placeholder="Ej. Kickoff operativo validado con Gerencia de Capital Humano; perfil listo para apertura controlada en etapa de Vacantes."
                  className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              {mode === 'activate' && (
                <div className="flex items-center justify-between pt-1">
                  <label className="flex items-center gap-2 text-xs text-slate-700 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={isSyntheticData}
                      onChange={(e) => setIsSyntheticData(e.target.checked)}
                      className="rounded border-slate-300 text-[#6366F1] focus:ring-[#6366F1]"
                    />
                    <span>Identificar explícitamente como dato simulado de demostración</span>
                  </label>
                </div>
              )}
            </>
          )}

          {/* Pie de acciones */}
          <div className="pt-4 border-t border-slate-100 flex items-center justify-end gap-2.5">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50"
            >
              Cancelar
            </button>
            {(mode === 'edit' || catalogs.eligibleContracts.length > 0) && (
              <button
                type="submit"
                disabled={saving}
                className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 disabled:opacity-60 transition-all"
              >
                {saving
                  ? 'Guardando en PostgreSQL...'
                  : mode === 'edit'
                  ? 'Guardar Seguimiento Operativo'
                  : initialStatus === 'Activo'
                  ? 'Confirmar y Activar Servicio'
                  : 'Registrar en Preparación'}
              </button>
            )}
          </div>
        </form>
      </div>
    </div>
  );
};
