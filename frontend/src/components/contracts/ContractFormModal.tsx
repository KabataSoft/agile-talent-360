import React, { useEffect, useState } from 'react';
import {
  ContractFormCatalogs,
  ContractListItem,
  CreateContractPayload,
  UpdateContractPayload,
} from '../../types/contracts';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';

interface ContractFormModalProps {
  mode: 'create' | 'edit';
  catalogs: ContractFormCatalogs;
  preselectedOpportunityId?: number | null;
  initialContract?: ContractListItem | null;
  onSaveCreate: (payload: CreateContractPayload) => Promise<void>;
  onSaveEdit: (id: number, payload: UpdateContractPayload) => Promise<void>;
  onClose: () => void;
}

const FEE_TYPE_LABELS: Record<string, string> = {
  TarifaFija: 'Tarifa Fija por Proceso',
  PorcentajeSalarioAnual: 'Porcentaje sobre Salario Anual (% Fee)',
  RetainerMensual: 'Retainer / Iguala Mensual',
  ConsultoriaPorEtapa: 'Consultoría por Entregables / Etapas',
};

function toDateInput(iso?: string | null, plusDays = 0): string {
  if (iso) return iso.slice(0, 10);
  const d = new Date();
  if (plusDays > 0) d.setDate(d.getDate() + plusDays);
  return d.toISOString().slice(0, 10);
}

export const ContractFormModal: React.FC<ContractFormModalProps> = ({
  mode,
  catalogs,
  preselectedOpportunityId,
  initialContract,
  onSaveCreate,
  onSaveEdit,
  onClose,
}) => {
  const defaultOpp =
    (preselectedOpportunityId
      ? catalogs.eligibleOpportunities.find((o) => o.id === preselectedOpportunityId)
      : null) ?? catalogs.eligibleOpportunities[0] ?? null;

  const [opportunityId, setOpportunityId] = useState<number>(
    initialContract?.opportunityId ?? defaultOpp?.id ?? 0
  );

  const selectedOpp = catalogs.eligibleOpportunities.find((o) => o.id === opportunityId) ?? null;

  const [serviceCatalogItemId, setServiceCatalogItemId] = useState<number>(
    initialContract?.serviceCatalogItemId ??
      defaultOpp?.serviceCatalogItemId ??
      catalogs.serviceCatalogItems[0]?.id ??
      0
  );

  const [title, setTitle] = useState<string>(
    initialContract?.title ??
      (defaultOpp ? `Contrato Comercial — ${defaultOpp.title}` : '')
  );
  const [feeType, setFeeType] = useState<string>(
    initialContract?.feeType ?? 'TarifaFija'
  );
  const [agreedAmount, setAgreedAmount] = useState<string>(
    initialContract
      ? String(initialContract.agreedAmount)
      : defaultOpp
      ? String(defaultOpp.estimatedAmount)
      : '0'
  );
  const [startDate, setStartDate] = useState<string>(
    toDateInput(initialContract?.startDateCostaRica, 0)
  );
  const [endDate, setEndDate] = useState<string>(
    initialContract?.endDateCostaRica
      ? toDateInput(initialContract.endDateCostaRica, 0)
      : toDateInput(null, 60)
  );
  const [status, setStatus] = useState<'Borrador' | 'PendienteAceptacion' | 'Cancelado'>(
    initialContract && initialContract.status !== 'Aceptado'
      ? initialContract.status
      : 'Borrador'
  );
  const [termsSummary, setTermsSummary] = useState<string>(
    initialContract?.cleanTerms ??
      'Garantía de reposición de 60 días naturales. Facturación 50 % a la orden de inicio y 50 % contra presentación de terna / cierre.'
  );
  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(
    initialContract?.isSyntheticData ?? defaultOpp?.isSyntheticData ?? true
  );

  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  // Sincronizar valores sugeridos cuando cambia la oportunidad seleccionada en modo creación
  useEffect(() => {
    if (mode !== 'create' || !selectedOpp) return;
    setServiceCatalogItemId(selectedOpp.serviceCatalogItemId);
    setAgreedAmount(String(selectedOpp.estimatedAmount));
    setTitle(`Contrato Comercial — ${selectedOpp.title}`);
    setIsSyntheticData(selectedOpp.isSyntheticData);
  }, [mode, selectedOpp]);

  const effectiveCurrency =
    mode === 'edit'
      ? initialContract?.currency ?? 'CRC'
      : selectedOpp?.currency ?? 'CRC';

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (mode === 'create' && (!opportunityId || opportunityId <= 0)) {
      setError('Debe seleccionar una oportunidad comercial abierta sin contrato previo.');
      return;
    }

    if (title.trim().length < 4) {
      setError('El título del contrato debe tener al menos 4 caracteres.');
      return;
    }

    const parsedAmount = Number(agreedAmount);
    if (Number.isNaN(parsedAmount) || parsedAmount < 0) {
      setError('Ingrese un monto contractual válido mayor o igual a cero.');
      return;
    }

    if (!startDate) {
      setError('Indique la fecha de inicio de vigencia.');
      return;
    }

    if (endDate && endDate < startDate) {
      setError('La fecha de finalización no puede ser anterior a la fecha de inicio.');
      return;
    }

    const startIso = `${startDate}T12:00:00-06:00`;
    const endIso = endDate ? `${endDate}T12:00:00-06:00` : undefined;

    setIsSaving(true);
    try {
      if (mode === 'create') {
        await onSaveCreate({
          opportunityId,
          clientId: selectedOpp?.clientId,
          serviceCatalogItemId,
          title: title.trim(),
          feeType,
          agreedAmount: parsedAmount,
          currency: effectiveCurrency,
          startDate: startIso,
          endDate: endIso,
          initialStatus:
            status === 'PendienteAceptacion' ? 'PendienteAceptacion' : 'Borrador',
          termsSummary: termsSummary.trim() || undefined,
          isSyntheticData,
        });
      } else if (initialContract) {
        await onSaveEdit(initialContract.id, {
          serviceCatalogItemId,
          title: title.trim(),
          feeType,
          agreedAmount: parsedAmount,
          currency: effectiveCurrency,
          startDate: startIso,
          endDate: endIso,
          status,
          termsSummary: termsSummary.trim() || undefined,
        });
      }
    } catch (err: any) {
      setError(err?.message || 'No fue posible guardar el contrato comercial.');
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl max-w-2xl w-full border border-slate-200 overflow-hidden my-6">
        <div className="p-5 bg-[#090A1A] text-white flex items-center justify-between border-b border-slate-800">
          <div>
            <h3 className="font-bold text-base leading-tight">
              {mode === 'create'
                ? 'Registrar Nuevo Contrato Comercial'
                : `Editar Contrato: ${initialContract?.contractNumber}`}
            </h3>
            <p className="text-xs text-slate-400 mt-0.5">
              {mode === 'create'
                ? 'Todo contrato inicia sin aceptar (Borrador o Pendiente de Aceptación) y se vincula 1:1 con su oportunidad'
                : 'Actualización previa a la formalización de aceptación del cliente'}
            </p>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar formulario de contrato"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-5 max-h-[82vh] overflow-y-auto">
          {error && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-xs text-rose-700 font-medium flex items-start gap-2">
              <span className="font-bold">!</span>
              <span>{error}</span>
            </div>
          )}

          {mode === 'create' && catalogs.eligibleOpportunities.length === 0 ? (
            <div className="p-6 rounded-2xl bg-slate-50 border border-dashed border-slate-200 text-center space-y-2">
              <p className="text-xs font-bold text-slate-800">
                No hay oportunidades abiertas elegibles sin contrato asociado
              </p>
              <p className="text-xs text-slate-500">
                Cada oportunidad comercial admite únicamente un contrato (relación 1:1). Cree primero una nueva oportunidad en la sección <strong>Oportunidades</strong>.
              </p>
            </div>
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                {/* Oportunidad comercial origen */}
                {mode === 'create' ? (
                  <div className="sm:col-span-2">
                    <label className="block text-xs font-semibold text-slate-700 mb-1">
                      Oportunidad comercial origen <span className="text-rose-500">*</span>
                    </label>
                    <select
                      value={opportunityId}
                      onChange={(e) => setOpportunityId(Number(e.target.value))}
                      aria-label="Oportunidad comercial origen"
                      className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                    >
                      {catalogs.eligibleOpportunities.map((opp) => (
                        <option key={opp.id} value={opp.id}>
                          {opp.opportunityCode} · {opp.title} — {opp.clientName} ({opp.stageDisplayName} {opp.probability}% · {formatMoneyByCurrency(opp.estimatedAmount, opp.currency)})
                        </option>
                      ))}
                    </select>

                    {selectedOpp && (
                      <div className="mt-2 p-3 rounded-xl bg-[#EEF2FF] border border-indigo-200/80 text-[11px] text-slate-700 flex flex-wrap items-center justify-between gap-2">
                        <span>
                          <strong>Cliente titular:</strong> {selectedOpp.clientName} ({selectedOpp.clientCode})
                        </span>
                        <span>
                          <strong>Moneda vinculada:</strong>{' '}
                          <code className="font-mono font-bold text-[#4F46E5]">{selectedOpp.currency}</code>
                        </span>
                      </div>
                    )}
                  </div>
                ) : (
                  <div className="sm:col-span-2 p-3 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-700 flex flex-wrap justify-between gap-2">
                    <span>
                      <strong>Cliente:</strong> {initialContract?.clientName} ({initialContract?.clientCode})
                    </span>
                    <span>
                      <strong>Oportunidad:</strong> {initialContract?.opportunityCode} ({initialContract?.opportunityStageDisplayName})
                    </span>
                  </div>
                )}

                {/* Título del contrato */}
                <div className="sm:col-span-2">
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Título del contrato <span className="text-rose-500">*</span>
                  </label>
                  <input
                    type="text"
                    required
                    maxLength={200}
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>

                {/* Servicio comercial acordado (service_catalog_items) */}
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Servicio comercial acordado (Catálogo) <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={serviceCatalogItemId}
                    onChange={(e) => setServiceCatalogItemId(Number(e.target.value))}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    {catalogs.serviceCatalogItems.map((srv) => (
                      <option key={srv.id} value={srv.id}>
                        {srv.name} ({srv.code})
                      </option>
                    ))}
                  </select>
                </div>

                {/* Modalidad de tarifa */}
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Modalidad de honorarios <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={feeType}
                    onChange={(e) => setFeeType(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    {catalogs.supportedFeeTypes.map((ft) => (
                      <option key={ft} value={ft}>
                        {FEE_TYPE_LABELS[ft] || ft}
                      </option>
                    ))}
                  </select>
                </div>

                {/* Monto acordado (en la moneda exacta de la oportunidad) */}
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Monto acordado ({effectiveCurrency}) <span className="text-rose-500">*</span>
                  </label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    required
                    value={agreedAmount}
                    onChange={(e) => setAgreedAmount(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs font-mono text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>

                {/* Estado pre-aceptación */}
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Estado de preparación <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={status}
                    onChange={(e) =>
                      setStatus(
                        e.target.value as 'Borrador' | 'PendienteAceptacion' | 'Cancelado'
                      )
                    }
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    <option value="Borrador">Borrador (Revisión interna)</option>
                    <option value="PendienteAceptacion">
                      Pendiente de Aceptación (Enviado al cliente)
                    </option>
                    {mode === 'edit' && (
                      <option value="Cancelado">Cancelado (Sin formalizar)</option>
                    )}
                  </select>
                </div>

                {/* Vigencia */}
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Fecha inicio de vigencia <span className="text-rose-500">*</span>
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
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Fecha fin / plazo estimado
                  </label>
                  <input
                    type="date"
                    value={endDate}
                    onChange={(e) => setEndDate(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>

                {/* Condiciones contractuales */}
                <div className="sm:col-span-2">
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Condiciones contractuales, SLA y garantías
                  </label>
                  <textarea
                    rows={3}
                    maxLength={1600}
                    value={termsSummary}
                    onChange={(e) => setTermsSummary(e.target.value)}
                    className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>
              </div>

              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 text-[11px] text-slate-600 leading-relaxed">
                <strong>Nota de control interno:</strong> Crear o guardar este registro <strong>no</strong> marca el contrato como aceptado. La formalización de aceptación (`IsAccepted = true`) requiere un paso explícito posterior indicando quién y cómo aprobó por parte del cliente.
              </div>
            </>
          )}

          <div className="pt-3 border-t border-slate-100 flex items-center justify-end gap-3">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50 transition-colors"
            >
              Cancelar
            </button>
            {(mode === 'edit' || catalogs.eligibleOpportunities.length > 0) && (
              <button
                type="submit"
                disabled={isSaving}
                className="px-5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 disabled:opacity-60 transition-all"
              >
                {isSaving
                  ? 'Guardando en PostgreSQL...'
                  : mode === 'create'
                  ? 'Registrar Contrato'
                  : 'Guardar Cambios'}
              </button>
            )}
          </div>
        </form>
      </div>
    </div>
  );
};
