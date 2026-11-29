import React, { useState } from 'react';
import {
  AcceptContractPayload,
  ContractClientContact,
  ContractListItem,
} from '../../types/contracts';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';

interface ContractAcceptanceModalProps {
  contract: ContractListItem;
  clientContacts: ContractClientContact[];
  onConfirmAccept: (id: number, payload: AcceptContractPayload) => Promise<void>;
  onClose: () => void;
}

export const ContractAcceptanceModal: React.FC<ContractAcceptanceModalProps> = ({
  contract,
  clientContacts,
  onConfirmAccept,
  onClose,
}) => {
  const defaultContact = clientContacts.find((c) => c.isPrimary) ?? clientContacts[0] ?? null;

  const [acceptedBy, setAcceptedBy] = useState<string>(
    defaultContact
      ? `${defaultContact.fullName}${defaultContact.jobTitle ? ` - ${defaultContact.jobTitle}` : ''}`
      : ''
  );
  const [acceptanceCondition, setAcceptanceCondition] = useState<string>('');
  const [advanceOpportunityToSigned, setAdvanceOpportunityToSigned] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (acceptedBy.trim().length < 3) {
      setError('Debe indicar el representante del cliente que confirmó la aceptación.');
      return;
    }
    if (acceptanceCondition.trim().length < 5) {
      setError(
        'Describa la condición o respaldo de aceptación (ej. número de orden de compra o correo corporativo).'
      );
      return;
    }

    setIsSubmitting(true);
    try {
      await onConfirmAccept(contract.id, {
        acceptedByClientContact: acceptedBy.trim(),
        acceptanceCondition: acceptanceCondition.trim(),
        advanceOpportunityToSigned,
      });
    } catch (err: any) {
      setError(err?.message || 'No fue posible formalizar la aceptación del contrato.');
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/75 backdrop-blur-sm overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl max-w-lg w-full border border-slate-200 overflow-hidden my-6">
        <div className="p-5 bg-[#090A1A] text-white flex items-center justify-between border-b border-slate-800">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300">
                {contract.contractNumber}
              </span>
              {contract.isSyntheticData && (
                <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                  Escenario Simulado
                </span>
              )}
            </div>
            <h3 className="font-bold text-base leading-tight">
              Formalizar Aceptación del Contrato
            </h3>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar modal de aceptación"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-xs space-y-1">
            <div className="flex items-center justify-between">
              <span className="text-slate-500">Empresa cliente:</span>
              <strong className="text-slate-900">{contract.clientName}</strong>
            </div>
            <div className="flex items-center justify-between">
              <span className="text-slate-500">Oportunidad vinculada:</span>
              <span className="font-mono text-slate-800">{contract.opportunityCode}</span>
            </div>
            <div className="flex items-center justify-between">
              <span className="text-slate-500">Importe contractual acordado:</span>
              <strong className="text-emerald-700 font-bold">
                {formatMoneyByCurrency(contract.agreedAmount, contract.currency)}
              </strong>
            </div>
          </div>

          {contract.isSyntheticData ? (
            <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-[11px] text-amber-900 leading-relaxed">
              <strong>Transparencia académica:</strong> Este registro quedará identificado como <em>Aceptación Simulada de Demostración</em> (`IsSyntheticData = true`), sin simular firmas digitales criptográficas ni documentos firmados inexistentes.
            </div>
          ) : (
            <div className="p-3 rounded-xl bg-indigo-50 border border-indigo-200 text-[11px] text-indigo-900 leading-relaxed">
              Registre el respaldo administrativo verificable de aceptación del cliente (no sustituye firma electrónica certificada).
            </div>
          )}

          {error && (
            <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-xs text-rose-700 font-medium">
              {error}
            </div>
          )}

          {/* Representante del cliente */}
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Representante del cliente que confirmó aceptación <span className="text-rose-500">*</span>
            </label>
            <input
              type="text"
              required
              maxLength={150}
              value={acceptedBy}
              onChange={(e) => setAcceptedBy(e.target.value)}
              placeholder="Nombre completo y cargo del contacto autorizador"
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />

            {clientContacts.length > 0 && (
              <div className="mt-2 flex flex-wrap gap-1.5">
                {clientContacts.map((ct) => {
                  const formatted = `${ct.fullName}${ct.jobTitle ? ` - ${ct.jobTitle}` : ''}`;
                  return (
                    <button
                      key={ct.id}
                      type="button"
                      onClick={() => setAcceptedBy(formatted)}
                      className="px-2.5 py-1 rounded-lg bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 text-[10px] font-semibold transition-colors"
                    >
                      Usar: {ct.fullName}
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          {/* Condición / respaldo de confirmación */}
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Condición o medio de confirmación <span className="text-rose-500">*</span>
            </label>
            <textarea
              rows={2}
              required
              maxLength={350}
              value={acceptanceCondition}
              onChange={(e) => setAcceptanceCondition(e.target.value)}
              placeholder="Ej: Orden de compra OC-2026-104 y correo de aprobación de Gerencia de Capital Humano"
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
          </div>

          {/* Sincronización transaccional con Kanban */}
          <label className="p-3 rounded-xl bg-emerald-50/70 border border-emerald-200 flex items-start gap-2.5 cursor-pointer">
            <input
              type="checkbox"
              checked={advanceOpportunityToSigned}
              onChange={(e) => setAdvanceOpportunityToSigned(e.target.checked)}
              className="mt-0.5 rounded border-emerald-300 text-emerald-600 focus:ring-emerald-500"
            />
            <span className="text-xs text-emerald-950 leading-snug">
              <strong>Avanzar automáticamente la oportunidad {contract.opportunityCode}</strong> a la etapa{' '}
              <em>«Contrato Firmado (100 %) · Ganada»</em> dentro de esta misma transacción en PostgreSQL.
            </span>
          </label>

          <div className="pt-2 flex items-center justify-end gap-2.5">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold shadow-sm disabled:opacity-60 transition-colors"
            >
              {isSubmitting ? 'Formalizando...' : 'Confirmar Aceptación Contractual'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
