import React, { useState } from 'react';
import {
  CreateOpportunityPayload,
  CurrencyCode,
  OpportunityCard,
  OpportunityFormCatalogs,
  OpportunityStageCode,
  UpdateOpportunityPayload,
} from '../../types/opportunities';

interface OpportunityFormModalProps {
  mode: 'create' | 'edit';
  catalogs: OpportunityFormCatalogs;
  initialOpportunity?: OpportunityCard | null;
  onSaveCreate: (payload: CreateOpportunityPayload) => Promise<void>;
  onSaveEdit: (id: number, payload: UpdateOpportunityPayload) => Promise<void>;
  onClose: () => void;
}

function toDateInputValue(isoString?: string | null): string {
  if (!isoString) {
    const future = new Date();
    future.setDate(future.getDate() + 21);
    return future.toISOString().slice(0, 10);
  }
  return isoString.slice(0, 10);
}

export const OpportunityFormModal: React.FC<OpportunityFormModalProps> = ({
  mode,
  catalogs,
  initialOpportunity,
  onSaveCreate,
  onSaveEdit,
  onClose,
}) => {
  const selectableClients = catalogs.activeClients.filter(
    (c) => c.isActive || c.id === initialOpportunity?.clientId
  );

  const [clientId, setClientId] = useState<number>(
    initialOpportunity?.clientId ?? selectableClients[0]?.id ?? 0
  );
  const [serviceCatalogItemId, setServiceCatalogItemId] = useState<number>(
    initialOpportunity?.serviceCatalogItemId ?? catalogs.serviceCatalogItems[0]?.id ?? 0
  );
  const [responsibleTeamMemberId, setResponsibleTeamMemberId] = useState<string>(
    initialOpportunity?.responsibleTeamMemberId
      ? String(initialOpportunity.responsibleTeamMemberId)
      : catalogs.teamMembers[0]?.id
      ? String(catalogs.teamMembers[0].id)
      : 'custom'
  );
  const [customResponsibleName, setCustomResponsibleName] = useState<string>(
    initialOpportunity && !initialOpportunity.responsibleTeamMemberId
      ? initialOpportunity.responsibleName
      : ''
  );

  const [title, setTitle] = useState(initialOpportunity?.title ?? '');
  const [stage, setStage] = useState<OpportunityStageCode>(
    initialOpportunity?.stage && initialOpportunity.stage !== 'ContratoFirmado'
      ? initialOpportunity.stage
      : 'Contacto'
  );
  const [currency, setCurrency] = useState<CurrencyCode>(
    initialOpportunity?.currency ?? 'CRC'
  );
  const [estimatedAmount, setEstimatedAmount] = useState<string>(
    initialOpportunity !== undefined && initialOpportunity !== null
      ? String(initialOpportunity.estimatedAmount)
      : '1500000'
  );
  const [expectedCloseDate, setExpectedCloseDate] = useState<string>(
    toDateInputValue(initialOpportunity?.expectedCloseDateCostaRica)
  );
  const [notes, setNotes] = useState<string>(initialOpportunity?.notes ?? '');
  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(
    initialOpportunity?.isSyntheticData ?? true
  );

  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const openStages = catalogs.stageDefinitions.filter((s) => !s.requiresAcceptedContract);
  const selectedStageDef = openStages.find((s) => s.code === stage) ?? openStages[0];
  const isLockedByAcceptedContract = Boolean(
    mode === 'edit' && initialOpportunity?.isContractAccepted
  );

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (!clientId || clientId <= 0) {
      setError('Debe seleccionar una empresa cliente activa.');
      return;
    }
    if (!serviceCatalogItemId || serviceCatalogItemId <= 0) {
      setError('Debe seleccionar el servicio propuesto del catálogo.');
      return;
    }
    if (title.trim().length < 3) {
      setError('El nombre de la oportunidad comercial debe tener al menos 3 caracteres.');
      return;
    }

    const parsedAmount = Number(estimatedAmount);
    if (Number.isNaN(parsedAmount) || parsedAmount < 0) {
      setError('Ingrese un monto estimado válido mayor o igual a cero.');
      return;
    }

    const isCustomResponsible = responsibleTeamMemberId === 'custom';
    const parsedMemberId = isCustomResponsible ? null : Number(responsibleTeamMemberId);
    if (isCustomResponsible && customResponsibleName.trim().length < 2) {
      setError('Indique el nombre del responsable comercial.');
      return;
    }

    if (!expectedCloseDate) {
      setError('Seleccione la fecha prevista de cierre.');
      return;
    }

    // Fijar mediodía en hora de Costa Rica (-06:00) para evitar desfases de día por zona horaria
    const expectedCloseIso = `${expectedCloseDate}T12:00:00-06:00`;

    setIsSaving(true);
    try {
      if (mode === 'create') {
        await onSaveCreate({
          clientId,
          serviceCatalogItemId,
          responsibleTeamMemberId: parsedMemberId,
          responsibleName: isCustomResponsible ? customResponsibleName.trim() : undefined,
          title: title.trim(),
          stage,
          estimatedAmount: parsedAmount,
          currency,
          expectedCloseDate: expectedCloseIso,
          notes: notes.trim() || undefined,
          isSyntheticData,
        });
      } else if (initialOpportunity) {
        await onSaveEdit(initialOpportunity.id, {
          clientId,
          serviceCatalogItemId,
          responsibleTeamMemberId: parsedMemberId,
          responsibleName: isCustomResponsible ? customResponsibleName.trim() : undefined,
          title: title.trim(),
          estimatedAmount: parsedAmount,
          currency,
          expectedCloseDate: expectedCloseIso,
          notes: notes.trim() || undefined,
        });
      }
    } catch (err: any) {
      setError(err?.message || 'No fue posible guardar la oportunidad comercial.');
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
                ? 'Registrar Nueva Oportunidad Comercial'
                : `Editar Oportunidad: ${initialOpportunity?.opportunityCode}`}
            </h3>
            <p className="text-xs text-slate-400 mt-0.5">
              {mode === 'create'
                ? 'Vinculación directa con clientes activos y catálogo de servicios en PostgreSQL'
                : 'Actualización con trazabilidad en bitácora transaccional audit_logs'}
            </p>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar modal de oportunidad"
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

          {isLockedByAcceptedContract && (
            <div className="p-3.5 rounded-xl bg-indigo-50 border border-indigo-200 text-xs text-indigo-900">
              Esta oportunidad cuenta con el contrato aceptado{' '}
              <strong className="font-mono">{initialOpportunity?.contractNumber}</strong>. Por integridad financiera, el cliente, servicio, moneda e importe están protegidos; puede actualizar responsable, fecha u observaciones.
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            {/* Título / Nombre de la oportunidad */}
            <div className="sm:col-span-2">
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Nombre / Título de la oportunidad <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                maxLength={200}
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                placeholder="Ej: Reclutamiento Jefatura de Calidad y Procesos"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            {/* Empresa Cliente vinculada */}
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Empresa cliente <span className="text-rose-500">*</span>
              </label>
              <select
                disabled={isLockedByAcceptedContract}
                value={clientId}
                onChange={(e) => setClientId(Number(e.target.value))}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 disabled:bg-slate-100 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              >
                {selectableClients.map((cl) => (
                  <option key={cl.id} value={cl.id}>
                    {cl.name} ({cl.clientCode}) · {cl.industry}
                  </option>
                ))}
              </select>
            </div>

            {/* Servicio propuesto */}
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Servicio propuesto <span className="text-rose-500">*</span>
              </label>
              <select
                disabled={isLockedByAcceptedContract}
                value={serviceCatalogItemId}
                onChange={(e) => setServiceCatalogItemId(Number(e.target.value))}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 disabled:bg-slate-100 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              >
                {catalogs.serviceCatalogItems.map((srv) => (
                  <option key={srv.id} value={srv.id}>
                    {srv.name} ({srv.code})
                  </option>
                ))}
              </select>
            </div>

            {/* Moneda */}
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Moneda <span className="text-rose-500">*</span>
              </label>
              <select
                disabled={isLockedByAcceptedContract}
                value={currency}
                onChange={(e) => setCurrency(e.target.value as CurrencyCode)}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 disabled:bg-slate-100 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              >
                <option value="CRC">CRC — Colón costarricense (₡) [Predeterminada]</option>
                <option value="USD">USD — Dólar estadounidense ($)</option>
              </select>
            </div>

            {/* Monto estimado */}
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Monto estimado ({currency}) <span className="text-rose-500">*</span>
              </label>
              <input
                type="number"
                step="0.01"
                min="0"
                required
                disabled={isLockedByAcceptedContract}
                value={estimatedAmount}
                onChange={(e) => setEstimatedAmount(e.target.value)}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs font-mono text-slate-900 disabled:bg-slate-100 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            {/* Etapa comercial inicial (solo al crear; en edición se gestiona con trazabilidad de transición) */}
            {mode === 'create' && (
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Etapa inicial y probabilidad de referencia <span className="text-rose-500">*</span>
                </label>
                <select
                  value={stage}
                  onChange={(e) => setStage(e.target.value as OpportunityStageCode)}
                  className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  {openStages.map((st) => (
                    <option key={st.code} value={st.code}>
                      {st.sequenceOrder}. {st.displayName} ({st.referenceProbability}% ref.)
                    </option>
                  ))}
                </select>
                <p className="text-[10px] text-slate-400 mt-1">
                  «Contrato Firmado (100 %)» requiere contrato formalmente aceptado y no puede asignarse sin él.
                </p>
              </div>
            )}

            {/* Fecha prevista de cierre */}
            <div className={mode === 'edit' ? 'sm:col-span-1' : ''}>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Fecha prevista de cierre <span className="text-rose-500">*</span>
              </label>
              <input
                type="date"
                required
                value={expectedCloseDate}
                onChange={(e) => setExpectedCloseDate(e.target.value)}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            {/* Responsable */}
            <div className={mode === 'create' ? 'sm:col-span-2' : 'sm:col-span-1'}>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Ejecutivo / Consultor responsable <span className="text-rose-500">*</span>
              </label>
              <select
                value={responsibleTeamMemberId}
                onChange={(e) => setResponsibleTeamMemberId(e.target.value)}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              >
                {catalogs.teamMembers.map((tm) => (
                  <option key={tm.id} value={String(tm.id)}>
                    {tm.fullName} — {tm.roleTitle}
                  </option>
                ))}
                <option value="custom">Otro ejecutivo responsable (ingreso manual)...</option>
              </select>

              {responsibleTeamMemberId === 'custom' && (
                <input
                  type="text"
                  required
                  maxLength={150}
                  value={customResponsibleName}
                  onChange={(e) => setCustomResponsibleName(e.target.value)}
                  placeholder="Nombre completo del responsable comercial"
                  className="mt-2 w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              )}
            </div>

            {/* Observaciones */}
            <div className="sm:col-span-2">
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Observaciones y requerimientos comerciales
              </label>
              <textarea
                rows={3}
                maxLength={2000}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                placeholder="Detalle del perfil requerido, alcance preliminar, condiciones o acuerdos de reunión..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>
          </div>

          {mode === 'create' && selectedStageDef && (
            <div className="p-3.5 rounded-xl bg-[#EEF2FF] border border-indigo-200/80 flex items-center justify-between gap-3 text-xs">
              <div>
                <span className="font-bold text-slate-900">
                  Ponderación académica de referencia ({selectedStageDef.referenceProbability}%):
                </span>{' '}
                <span className="text-slate-600">
                  Pronóstico ponderado inicial en {currency}:{' '}
                  <strong className="font-mono text-[#4F46E5]">
                    {((Number(estimatedAmount) || 0) * (selectedStageDef.referenceProbability / 100)).toLocaleString(
                      currency === 'USD' ? 'en-US' : 'es-CR',
                      { minimumFractionDigits: 2, maximumFractionDigits: 2 }
                    )}{' '}
                    {currency}
                  </strong>
                </span>
              </div>
            </div>
          )}

          {mode === 'create' && (
            <div className="p-3 rounded-xl bg-amber-50/70 border border-amber-200/80 flex items-center justify-between gap-3">
              <div>
                <p className="text-xs font-semibold text-amber-900">
                  Etiquetar como dato simulado (Demostración académica)
                </p>
                <p className="text-[11px] text-amber-700">
                  Identifica explícitamente los escenarios sintéticos frente a registros operativos reales.
                </p>
              </div>
              <input
                type="checkbox"
                checked={isSyntheticData}
                onChange={(e) => setIsSyntheticData(e.target.checked)}
                className="w-4 h-4 rounded border-amber-300 text-[#6366F1] focus:ring-[#6366F1]"
              />
            </div>
          )}

          <div className="pt-3 border-t border-slate-100 flex items-center justify-end gap-3">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={isSaving}
              className="px-5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 disabled:opacity-60 transition-all"
            >
              {isSaving
                ? 'Guardando en PostgreSQL...'
                : mode === 'create'
                ? 'Crear Oportunidad'
                : 'Guardar Cambios'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
