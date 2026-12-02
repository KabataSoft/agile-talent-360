import React from 'react';
import { ContractDetail } from '../../types/contracts';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';

interface ContractDetailDrawerProps {
  detail: ContractDetail;
  isWriteAuthorized: boolean;
  onRequireWriteAuth: () => void;
  onEditContract: () => void;
  onOpenAcceptModal: () => void;
  onNavigateToOpportunity?: (opportunityId: number) => void;
  onNavigateToClient?: (clientId: number) => void;
  onActivateServiceFromContract?: (contractId: number) => void;
  onOpenExistingService?: (serviceId: number) => void;
  onClose: () => void;
}

function formatCrDate(iso?: string | null): string {
  if (!iso) return 'No definida';
  try {
    return new Date(iso).toLocaleDateString('es-CR', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
    });
  } catch {
    return iso;
  }
}

function formatCrDateTime(iso?: string | null): string {
  if (!iso) return '—';
  try {
    return new Date(iso).toLocaleString('es-CR', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    });
  } catch {
    return iso;
  }
}

export const ContractDetailDrawer: React.FC<ContractDetailDrawerProps> = ({
  detail,
  isWriteAuthorized,
  onRequireWriteAuth,
  onEditContract,
  onOpenAcceptModal,
  onNavigateToOpportunity,
  onNavigateToClient,
  onActivateServiceFromContract,
  onOpenExistingService,
  onClose,
}) => {
  const { contract, auditTrail } = detail;

  const canModifyOrAccept =
    !contract.isAccepted &&
    contract.status !== 'Aceptado' &&
    contract.status !== 'Cancelado';

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-[#090A1A]/60 backdrop-blur-sm">
      <div className="bg-white w-full max-w-2xl h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Cabecera oscura corporativa */}
        <div className="p-6 bg-[#090A1A] text-white border-b border-slate-800 shrink-0">
          <div className="flex items-start justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-2 mb-1.5">
                <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300 border border-white/10">
                  {contract.contractNumber}
                </span>
                <span
                  className={`px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                    contract.isAccepted
                      ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-400/30'
                      : contract.status === 'PendienteAceptacion'
                      ? 'bg-amber-500/20 text-amber-200 border border-amber-400/30'
                      : contract.status === 'Cancelado'
                      ? 'bg-rose-500/20 text-rose-300 border border-rose-400/30'
                      : 'bg-slate-600/40 text-slate-200 border border-slate-500/30'
                  }`}
                >
                  {contract.isAccepted
                    ? 'Aceptado · Formalizado'
                    : contract.status === 'PendienteAceptacion'
                    ? 'Pendiente de Aceptación'
                    : contract.status}
                </span>
                {contract.isSyntheticData && (
                  <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                    Dato Simulado
                  </span>
                )}
              </div>

              <h2 className="text-lg sm:text-xl font-bold tracking-tight text-white">
                {contract.title}
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">
                Cliente: <strong className="text-slate-200">{contract.clientName}</strong> ({contract.clientCode}) · Oportunidad:{' '}
                <span className="font-mono text-indigo-300">{contract.opportunityCode}</span>
              </p>
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar detalle del contrato"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>
        </div>

        {/* Cuerpo desplazable */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {!isWriteAuthorized && <p className="text-xs text-slate-600 bg-slate-100 rounded-xl p-3">Solo lectura · Sin permiso de escritura comercial.</p>}
          {/* Acciones de formalización si aún no está aceptado */}
          {canModifyOrAccept && isWriteAuthorized && (
            <div className="bg-white rounded-2xl p-5 border border-indigo-200 shadow-xs flex flex-wrap items-center justify-between gap-3">
              <div>
                <h4 className="text-xs font-bold text-slate-900">
                  Pendiente de Formalización del Cliente
                </h4>
                <p className="text-[11px] text-slate-500 mt-0.5">
                  La oportunidad <strong className="font-mono">{contract.opportunityCode}</strong> solo podrá pasar a «Contrato Firmado (100 %)» tras registrar la aceptación.
                </p>
              </div>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => {
                    if (!isWriteAuthorized) {
                      onRequireWriteAuth();
                      return;
                    }
                    onEditContract();
                  }}
                  className="px-3.5 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                >
                  Editar Condiciones
                </button>
                <button
                  type="button"
                  onClick={() => {
                    if (!isWriteAuthorized) {
                      onRequireWriteAuth();
                      return;
                    }
                    onOpenAcceptModal();
                  }}
                  className="px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold shadow-sm transition-colors"
                >
                  Registrar Aceptación
                </button>
              </div>
            </div>
          )}

          {/* Bloque de Confirmación de Aceptación (cuando ya está aceptado) */}
          {contract.isAccepted && (
            <div className="bg-emerald-50/80 rounded-2xl p-5 border border-emerald-200 space-y-2 text-xs">
              <div className="flex items-center justify-between flex-wrap gap-2">
                <span className="font-bold text-emerald-900 uppercase tracking-wider text-[11px]">
                  {contract.isSyntheticData
                    ? 'Aceptación Simulada de Demostración Confirmada'
                    : 'Aceptación Contractual Registrada'}
                </span>
                <span className="font-mono text-[11px] text-emerald-800">
                  {formatCrDateTime(contract.acceptedAtCostaRica)}
                </span>
              </div>
              <p className="text-slate-900">
                <strong>Autorizado por parte del cliente:</strong> {contract.acceptedByClientContact}
              </p>
              {contract.acceptanceCondition && (
                <p className="text-emerald-900">
                  <strong>Condición / Respaldo:</strong> {contract.acceptanceCondition}
                </p>
              )}
            </div>
          )}

          {/* Condiciones financieras y vigencia */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
            <div>
              <span className="text-slate-400 block mb-0.5">Monto Contractual Acordado</span>
              <span className="text-base font-extrabold text-slate-900">
                {formatMoneyByCurrency(contract.agreedAmount, contract.currency)}
              </span>
            </div>
            <div>
              <span className="text-slate-400 block mb-0.5">Modalidad de Honorarios</span>
              <span className="font-semibold text-slate-900">{contract.feeType}</span>
            </div>
            <div>
              <span className="text-slate-400 block mb-0.5">Vigencia Contractual</span>
              <span className="font-medium text-slate-800">
                {formatCrDate(contract.startDateCostaRica)} → {formatCrDate(contract.endDateCostaRica)}
              </span>
            </div>
            <div>
              <span className="text-slate-400 block mb-0.5">Estado de Oportunidad Vinculada</span>
              <span className="font-semibold text-[#4F46E5]">
                {contract.opportunityStageDisplayName} · {contract.opportunityStatus}
              </span>
            </div>
            <div className="sm:col-span-2">
              <span className="text-slate-400 block mb-0.5">Cláusulas, Garantías y Condiciones</span>
              <p className="text-slate-700 whitespace-pre-line leading-relaxed">
                {contract.cleanTerms || 'Sin cláusulas específicas adicionales.'}
              </p>
            </div>
          </div>

          {/* Separación arquitectónica: Catálogo Comercial vs Servicio Operativo (Bloque 3B Operativo) */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
            <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              Catálogo Comercial vs. Orden de Servicio Contratado (Bloque 3B)
            </h4>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
              <div className="p-3.5 rounded-xl bg-[#EEF2FF]/70 border border-indigo-200/70">
                <span className="text-[10px] font-bold uppercase text-[#4F46E5] block mb-1">
                  1. Línea del Catálogo Comercial (service_catalog_items)
                </span>
                <p className="font-bold text-slate-900">{contract.serviceName}</p>
                <p className="font-mono text-[11px] text-slate-500 mt-0.5">
                  Código catálogo: {contract.serviceCode}
                </p>
              </div>

              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-col justify-between gap-2">
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-500 block mb-1">
                    2. Ejecución de Servicio Contratado (services)
                  </span>
                  {contract.operationalServiceCode ? (
                    <>
                      <p className="font-bold text-emerald-700">
                        {contract.operationalServiceCode} ({contract.operationalServiceStatusDisplayName || contract.operationalServiceStatus})
                      </p>
                      {contract.operationalServiceResponsibleName && (
                        <p className="text-[11px] text-slate-600 mt-0.5">
                          Responsable: <strong>{contract.operationalServiceResponsibleName}</strong>
                        </p>
                      )}
                    </>
                  ) : contract.isAccepted ? (
                    <>
                      <p className="font-bold text-amber-800">
                        Habilitado · Listo para Activación Operativa
                      </p>
                      <p className="text-[11px] text-slate-500 mt-0.5">
                        Contrato aceptado; puede generar y activar su orden operativa única en Servicios Contratados.
                      </p>
                    </>
                  ) : (
                    <>
                      <p className="font-bold text-slate-600">Bloqueado hasta aceptación</p>
                      <p className="text-[11px] text-slate-400 mt-0.5">
                        No puede activarse ningún servicio sin contrato aceptado.
                      </p>
                    </>
                  )}
                </div>

                {contract.operationalServiceId && onOpenExistingService ? (
                  <button
                    type="button"
                    onClick={() => onOpenExistingService(contract.operationalServiceId!)}
                    className="self-start px-3 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-[11px] font-semibold transition-colors"
                  >
                    Ver Servicio ({contract.operationalServiceCode}) →
                  </button>
                ) : (
                  contract.isAccepted &&
                  onActivateServiceFromContract && (
                    <button
                      type="button"
                      onClick={() => onActivateServiceFromContract(contract.id)}
                      disabled={!isWriteAuthorized}
                      className="self-start px-3 py-1.5 rounded-lg bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-[11px] font-semibold shadow-xs hover:opacity-95 transition-all"
                    >
                      Activar Servicio Contratado →
                    </button>
                  )
                )}
              </div>
            </div>

            {/* Enlaces rápidos de navegación integrada CRM */}
            <div className="pt-2 flex flex-wrap items-center gap-2">
              {onNavigateToClient && (
                <button
                  type="button"
                  onClick={() => onNavigateToClient(contract.clientId)}
                  className="px-3 py-1.5 rounded-lg border border-slate-200 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                >
                  Ir al Cliente ({contract.clientCode}) →
                </button>
              )}
              {onNavigateToOpportunity && (
                <button
                  type="button"
                  onClick={() => onNavigateToOpportunity(contract.opportunityId)}
                  className="px-3 py-1.5 rounded-lg bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 text-xs font-semibold"
                >
                  Ir a la Oportunidad ({contract.opportunityCode}) →
                </button>
              )}
            </div>
          </div>

          {/* Trazabilidad en audit_logs */}
          <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs space-y-3">
            <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              Bitácora Transaccional del Contrato ({auditTrail.length})
            </h4>
            {auditTrail.length === 0 ? (
              <p className="text-xs text-slate-400">
                Contrato creado durante el arranque controlado de datos base.
              </p>
            ) : (
              <div className="space-y-2.5">
                {auditTrail.map((entry) => (
                  <div
                    key={entry.id}
                    className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 text-xs space-y-1"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-bold text-slate-900">{entry.action}</span>
                      <span className="font-mono text-[11px] text-slate-400">
                        {formatCrDateTime(entry.timestampCostaRica)}
                      </span>
                    </div>
                    {entry.details && <p className="text-slate-600">{entry.details}</p>}
                    <p className="text-[11px] font-mono text-slate-400">
                      {entry.actorType}: {entry.performedBy}
                    </p>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
