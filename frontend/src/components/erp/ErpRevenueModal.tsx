import React, { useEffect, useMemo, useState } from 'react';
import {
  CreateServiceRevenuePayload,
  CurrencyCode,
  ErpCatalogsResponse,
  ErpRevenueEntry,
  RectifyServiceRevenuePayload,
  RevenueEconomicStatusCode,
  UpdateRevenueCollectionStatusPayload,
} from '../../types/erp';
import {
  costaRicaLocalInputToUtcIso,
  formatErpMoney,
  getCurrentCostaRicaDateTimeLocal,
} from './erpUiHelpers';

export type ErpRevenueModalMode = 'create' | 'status' | 'rectify';

interface ErpRevenueModalProps {
  mode: ErpRevenueModalMode;
  catalogs: ErpCatalogsResponse;
  preselectedServiceId?: number | null;
  targetRevenue?: ErpRevenueEntry | null;
  onSubmitCreate: (payload: CreateServiceRevenuePayload) => Promise<void>;
  onSubmitStatusUpdate: (
    revenueId: number,
    payload: UpdateRevenueCollectionStatusPayload
  ) => Promise<void>;
  onSubmitRectification: (
    revenueId: number,
    payload: RectifyServiceRevenuePayload
  ) => Promise<void>;
  onClose: () => void;
}

export const ErpRevenueModal: React.FC<ErpRevenueModalProps> = ({
  mode,
  catalogs,
  preselectedServiceId,
  targetRevenue,
  onSubmitCreate,
  onSubmitStatusUpdate,
  onSubmitRectification,
  onClose,
}) => {
  const eligibleServices = catalogs.eligibleServices;

  const initialServiceId = useMemo(() => {
    if (preselectedServiceId && eligibleServices.some((s) => s.serviceId === preselectedServiceId)) {
      return preselectedServiceId;
    }
    return eligibleServices[0]?.serviceId ?? 0;
  }, [eligibleServices, preselectedServiceId]);

  const [serviceId, setServiceId] = useState<number>(initialServiceId);
  const [jobPositionId, setJobPositionId] = useState<string>('');
  const [responsibleTeamMemberId, setResponsibleTeamMemberId] = useState<string>(
    catalogs.teamMembers[0]?.id ? String(catalogs.teamMembers[0].id) : ''
  );
  const [concept, setConcept] = useState('');
  const [amount, setAmount] = useState('');
  const [currency, setCurrency] = useState<CurrencyCode>('CRC');
  const [economicStatus, setEconomicStatus] = useState<RevenueEconomicStatusCode>(
    mode === 'status' && targetRevenue ? targetRevenue.economicStatus : 'Registrado'
  );
  const [effectiveDateLocal, setEffectiveDateLocal] = useState(getCurrentCostaRicaDateTimeLocal());
  const [documentReference, setDocumentReference] = useState(
    targetRevenue?.documentReference ?? ''
  );
  const [billedAtLocal, setBilledAtLocal] = useState(getCurrentCostaRicaDateTimeLocal());
  const [collectedAmount, setCollectedAmount] = useState(
    targetRevenue ? String(targetRevenue.collectedAmount) : '0'
  );
  const [collectedAtLocal, setCollectedAtLocal] = useState(getCurrentCostaRicaDateTimeLocal());
  const [paymentReference, setPaymentReference] = useState(targetRevenue?.paymentReference ?? '');
  const [includeExchangeRate, setIncludeExchangeRate] = useState(false);
  const [exchangeRate, setExchangeRate] = useState('');
  const [exchangeRateDateLocal, setExchangeRateDateLocal] = useState(
    getCurrentCostaRicaDateTimeLocal()
  );
  const [exchangeRateSource, setExchangeRateSource] = useState('');
  const [observations, setObservations] = useState('');
  const [isSyntheticData, setIsSyntheticData] = useState(false);

  // Estado específico para anulación o rectificación
  const [reasonOrNotes, setReasonOrNotes] = useState('');
  const [signedAdjustmentAmount, setSignedAdjustmentAmount] = useState('');

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const selectedService = useMemo(
    () => catalogs.eligibleServices.find((s) => s.serviceId === serviceId) ?? null,
    [catalogs.eligibleServices, serviceId]
  );

  useEffect(() => {
    if (mode === 'create' && selectedService) {
      setCurrency(selectedService.contractCurrency);
      setIsSyntheticData(selectedService.isSyntheticData);
      if (selectedService.responsibleTeamMemberId) {
        setResponsibleTeamMemberId(String(selectedService.responsibleTeamMemberId));
      }
      setJobPositionId('');
    }
  }, [mode, selectedService]);

  useEffect(() => {
    if (mode === 'create' && selectedService && currency !== selectedService.contractCurrency) {
      setIncludeExchangeRate(true);
    }
  }, [mode, selectedService, currency]);

  const requiresBillingRef =
    economicStatus === 'Facturado' ||
    economicStatus === 'ParcialmenteCobrado' ||
    economicStatus === 'Cobrado';

  const requiresCollectionFields =
    economicStatus === 'ParcialmenteCobrado' || economicStatus === 'Cobrado';

  const handleStatusSelectionChange = (nextStatus: RevenueEconomicStatusCode) => {
    setEconomicStatus(nextStatus);
    if (nextStatus === 'Cobrado') {
      const targetTotal = mode === 'status' && targetRevenue ? targetRevenue.amount : Number(amount);
      if (!Number.isNaN(targetTotal) && targetTotal > 0) {
        setCollectedAmount(targetTotal.toFixed(2));
      }
    } else if (nextStatus === 'Registrado' || nextStatus === 'Facturado') {
      if (mode === 'create') {
        setCollectedAmount('0');
      }
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMessage(null);

    try {
      setIsSubmitting(true);

      if (mode === 'create') {
        if (!serviceId || serviceId <= 0) {
          throw new Error('Debe seleccionar un servicio activo con contrato aceptado.');
        }
        const parsedAmount = Number(amount);
        if (Number.isNaN(parsedAmount) || parsedAmount <= 0) {
          throw new Error('El monto del ingreso debe ser mayor que cero.');
        }
        if (concept.trim().length < 5) {
          throw new Error('El concepto del ingreso debe tener al menos 5 caracteres.');
        }

        const parsedCollected = requiresCollectionFields ? Number(collectedAmount) : 0;
        if (requiresCollectionFields && (Number.isNaN(parsedCollected) || parsedCollected <= 0)) {
          throw new Error('Indique el monto efectivamente cobrado.');
        }

        let parsedFx: number | null = null;
        if (includeExchangeRate) {
          parsedFx = Number(exchangeRate);
          if (Number.isNaN(parsedFx) || parsedFx <= 0) {
            throw new Error(
              'Indique un tipo de cambio válido (colones por 1 dólar, CRC/USD) mayor que cero.'
            );
          }
          if (exchangeRateSource.trim().length < 3) {
            throw new Error(
              'Indique la fuente oficial o contractual del tipo de cambio (p. ej., BCCR venta).'
            );
          }
        }

        await onSubmitCreate({
          serviceId,
          jobPositionId: jobPositionId ? Number(jobPositionId) : null,
          responsibleTeamMemberId: responsibleTeamMemberId
            ? Number(responsibleTeamMemberId)
            : null,
          concept: concept.trim(),
          amount: parsedAmount,
          currency,
          economicStatus,
          effectiveDateUtc: costaRicaLocalInputToUtcIso(effectiveDateLocal),
          documentReference: documentReference.trim() || null,
          billedAtUtc: requiresBillingRef ? costaRicaLocalInputToUtcIso(billedAtLocal) : null,
          collectedAmount: requiresCollectionFields ? parsedCollected : 0,
          collectedAtUtc: requiresCollectionFields
            ? costaRicaLocalInputToUtcIso(collectedAtLocal)
            : null,
          paymentReference: requiresCollectionFields ? paymentReference.trim() || null : null,
          exchangeRate: includeExchangeRate ? parsedFx : null,
          exchangeRateDateUtc: includeExchangeRate
            ? costaRicaLocalInputToUtcIso(exchangeRateDateLocal)
            : null,
          exchangeRateSource: includeExchangeRate ? exchangeRateSource.trim() : null,
          observations: observations.trim() || null,
          isSyntheticData,
        });
      } else if (mode === 'status' && targetRevenue) {
        const parsedCollected =
          economicStatus === 'Anulado'
            ? 0
            : requiresCollectionFields
            ? Number(collectedAmount)
            : targetRevenue.collectedAmount;

        if (economicStatus === 'Anulado' && reasonOrNotes.trim().length < 10) {
          throw new Error(
            'Para anular formalmente un ingreso sin cobros debe registrar un motivo de al menos 10 caracteres.'
          );
        }

        await onSubmitStatusUpdate(targetRevenue.id, {
          targetEconomicStatus: economicStatus,
          documentReference: documentReference.trim() || null,
          billedAtUtc: requiresBillingRef ? costaRicaLocalInputToUtcIso(billedAtLocal) : null,
          collectedAmount: parsedCollected,
          collectedAtUtc: requiresCollectionFields
            ? costaRicaLocalInputToUtcIso(collectedAtLocal)
            : null,
          paymentReference: requiresCollectionFields ? paymentReference.trim() || null : null,
          reasonOrNotes: reasonOrNotes.trim() || null,
          responsibleTeamMemberId: responsibleTeamMemberId
            ? Number(responsibleTeamMemberId)
            : null,
        });
      } else if (mode === 'rectify' && targetRevenue) {
        const parsedDelta = Number(signedAdjustmentAmount);
        if (Number.isNaN(parsedDelta) || parsedDelta === 0) {
          throw new Error(
            'El monto del ajuste rectificativo debe ser distinto de cero (positivo o negativo).'
          );
        }
        if (reasonOrNotes.trim().length < 10) {
          throw new Error(
            'El motivo de la rectificación auditada es obligatorio (mínimo 10 caracteres).'
          );
        }

        await onSubmitRectification(targetRevenue.id, {
          adjustmentAmount: parsedDelta,
          adjustmentReason: reasonOrNotes.trim(),
          effectiveDateUtc: costaRicaLocalInputToUtcIso(effectiveDateLocal),
          concept: concept.trim() || null,
          documentReference: documentReference.trim() || null,
          responsibleTeamMemberId: responsibleTeamMemberId
            ? Number(responsibleTeamMemberId)
            : null,
        });
      }
    } catch (err) {
      setErrorMessage(
        err instanceof Error ? err.message : 'No fue posible procesar la operación de ingreso.'
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 backdrop-blur-xs p-4 overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-2xl max-h-[92vh] flex flex-col overflow-hidden">
        {/* Encabezado */}
        <div className="px-6 py-4 bg-gradient-to-r from-[#090A1A] via-[#161834] to-[#1E1B4B] text-white flex items-center justify-between">
          <div>
            <span className="inline-block text-[10px] font-semibold uppercase tracking-wider px-2 py-0.5 rounded-full bg-violet-500/25 text-violet-200 border border-violet-400/30 mb-1">
              Operación ERP · Control de Ingresos
            </span>
            <h2 className="text-base font-bold">
              {mode === 'create' && 'Registrar ingreso operativo por servicio'}
              {mode === 'status' &&
                `Actualizar facturación / cobro · ${targetRevenue?.revenueCode ?? ''}`}
              {mode === 'rectify' &&
                `Emitir ajuste rectificativo · ${targetRevenue?.revenueCode ?? ''}`}
            </h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-300 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar modal"
          >
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 overflow-y-auto space-y-4 text-xs">
          {errorMessage && (
            <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 font-medium">
              {errorMessage}
            </div>
          )}

          {mode === 'create' && (
            <>
              <div className="p-3 rounded-xl bg-indigo-50/70 border border-indigo-100 text-slate-700 space-y-1">
                <p className="font-semibold text-indigo-950">
                  Separación estricta entre valor contratado, ingreso reconocido y cobro efectivo
                </p>
                <p className="text-[11px] text-slate-600">
                  Este registro no altera el monto acordado del contrato aceptado ni asume cobros
                  automáticos si no existe comprobante de pago real.
                </p>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Servicio contratado y activo *
                </label>
                <select
                  value={serviceId}
                  onChange={(e) => setServiceId(Number(e.target.value))}
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                  required
                >
                  {eligibleServices.length === 0 && (
                    <option value={0}>No hay servicios elegibles disponibles</option>
                  )}
                  {eligibleServices.map((s) => (
                    <option key={s.serviceId} value={s.serviceId}>
                      {s.serviceCode} · {s.clientName} · {s.catalogName} ({s.contractNumber})
                    </option>
                  ))}
                </select>
              </div>

              {selectedService && (
                <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 p-3 rounded-xl bg-slate-50 border border-slate-200">
                  <div>
                    <span className="text-[10px] uppercase tracking-wider text-slate-500 block">
                      Cliente vinculado
                    </span>
                    <span className="font-semibold text-slate-800">
                      {selectedService.clientName}
                    </span>
                  </div>
                  <div>
                    <span className="text-[10px] uppercase tracking-wider text-slate-500 block">
                      Contrato aceptado
                    </span>
                    <span className="font-semibold text-slate-800">
                      {selectedService.contractNumber} ({selectedService.feeType})
                    </span>
                  </div>
                  <div>
                    <span className="text-[10px] uppercase tracking-wider text-slate-500 block">
                      Valor contratado (referencia)
                    </span>
                    <span className="font-bold text-indigo-700">
                      {formatErpMoney(
                        selectedService.contractAgreedAmount,
                        selectedService.contractCurrency
                      )}
                    </span>
                  </div>
                </div>
              )}

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Vacante o proceso asociado (opcional)
                  </label>
                  <select
                    value={jobPositionId}
                    onChange={(e) => setJobPositionId(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                  >
                    <option value="">Servicio completo (sin vacante individual)</option>
                    {(selectedService?.linkedVacancies ?? []).map((v) => (
                      <option key={v.id} value={v.id}>
                        {v.jobCode} · {v.title} ({v.status})
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Responsable del registro *
                  </label>
                  <select
                    value={responsibleTeamMemberId}
                    onChange={(e) => setResponsibleTeamMemberId(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                  >
                    {catalogs.teamMembers.map((tm) => (
                      <option key={tm.id} value={tm.id}>
                        {tm.fullName} · {tm.roleTitle}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Concepto del ingreso *
                </label>
                <input
                  type="text"
                  value={concept}
                  onChange={(e) => setConcept(e.target.value)}
                  placeholder="Ej.: Hito 1 de búsqueda ejecutiva — presentación de terna validada"
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                  required
                />
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Monto *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    value={amount}
                    onChange={(e) => {
                      setAmount(e.target.value);
                      if (economicStatus === 'Cobrado') {
                        setCollectedAmount(e.target.value);
                      }
                    }}
                    placeholder="0.00"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                    required
                  />
                </div>

                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Moneda original *
                  </label>
                  <select
                    value={currency}
                    onChange={(e) => setCurrency(e.target.value as CurrencyCode)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                  >
                    <option value="CRC">CRC — Colones costarricenses (₡)</option>
                    <option value="USD">USD — Dólares estadounidenses (US$)</option>
                  </select>
                </div>

                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Fecha efectiva (Costa Rica) *
                  </label>
                  <input
                    type="datetime-local"
                    value={effectiveDateLocal}
                    onChange={(e) => setEffectiveDateLocal(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                    required
                  />
                </div>
              </div>
            </>
          )}

          {(mode === 'status' || mode === 'rectify') && targetRevenue && (
            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 grid grid-cols-2 sm:grid-cols-4 gap-2">
              <div>
                <span className="text-[10px] text-slate-500 block">Registro</span>
                <span className="font-bold text-slate-800">{targetRevenue.revenueCode}</span>
              </div>
              <div>
                <span className="text-[10px] text-slate-500 block">Servicio</span>
                <span className="font-semibold text-slate-800">{targetRevenue.serviceCode}</span>
              </div>
              <div>
                <span className="text-[10px] text-slate-500 block">Importe reconocido</span>
                <span className="font-bold text-indigo-700">
                  {formatErpMoney(targetRevenue.amount, targetRevenue.currency)}
                </span>
              </div>
              <div>
                <span className="text-[10px] text-slate-500 block">Cobrado actual</span>
                <span className="font-semibold text-emerald-700">
                  {formatErpMoney(targetRevenue.collectedAmount, targetRevenue.currency)}
                </span>
              </div>
            </div>
          )}

          {(mode === 'create' || mode === 'status') && (
            <>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Estado económico *
                </label>
                <select
                  value={economicStatus}
                  onChange={(e) =>
                    handleStatusSelectionChange(e.target.value as RevenueEconomicStatusCode)
                  }
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                >
                  {catalogs.revenueEconomicStatuses
                    .filter((opt) => (mode === 'create' ? opt.code !== 'Anulado' : true))
                    .map((opt) => (
                      <option key={opt.code} value={opt.code}>
                        {opt.label}
                      </option>
                    ))}
                </select>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Referencia documental / factura {requiresBillingRef ? '*' : '(opcional)'}
                  </label>
                  <input
                    type="text"
                    value={documentReference}
                    onChange={(e) => setDocumentReference(e.target.value)}
                    placeholder="Ej.: FAC-ATP-2026-014 / Orden de compra"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                    required={requiresBillingRef}
                  />
                </div>

                {requiresBillingRef && (
                  <div>
                    <label className="block font-semibold text-slate-700 mb-1">
                      Fecha de facturación (Costa Rica)
                    </label>
                    <input
                      type="datetime-local"
                      value={billedAtLocal}
                      onChange={(e) => setBilledAtLocal(e.target.value)}
                      className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                    />
                  </div>
                )}
              </div>

              {requiresCollectionFields && (
                <div className="p-3 rounded-xl bg-emerald-50/60 border border-emerald-200 grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div>
                    <label className="block font-semibold text-emerald-900 mb-1">
                      Monto cobrado ({mode === 'status' ? targetRevenue?.currency : currency}) *
                    </label>
                    <input
                      type="number"
                      step="0.01"
                      min="0.01"
                      value={collectedAmount}
                      onChange={(e) => setCollectedAmount(e.target.value)}
                      disabled={economicStatus === 'Cobrado'}
                      className="w-full px-3 py-2 rounded-xl border border-emerald-300 bg-white text-slate-800 disabled:bg-slate-100"
                      required
                    />
                  </div>
                  <div>
                    <label className="block font-semibold text-emerald-900 mb-1">
                      Fecha de cobro (CR) *
                    </label>
                    <input
                      type="datetime-local"
                      value={collectedAtLocal}
                      onChange={(e) => setCollectedAtLocal(e.target.value)}
                      className="w-full px-3 py-2 rounded-xl border border-emerald-300 bg-white text-slate-800"
                      required
                    />
                  </div>
                  <div>
                    <label className="block font-semibold text-emerald-900 mb-1">
                      Comprobante de pago
                    </label>
                    <input
                      type="text"
                      value={paymentReference}
                      onChange={(e) => setPaymentReference(e.target.value)}
                      placeholder="SINPE / Transferencia"
                      className="w-full px-3 py-2 rounded-xl border border-emerald-300 bg-white text-slate-800"
                    />
                  </div>
                </div>
              )}

              {mode === 'status' && (
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Motivo o nota de seguimiento {economicStatus === 'Anulado' ? '*' : '(opcional)'}
                  </label>
                  <textarea
                    rows={2}
                    value={reasonOrNotes}
                    onChange={(e) => setReasonOrNotes(e.target.value)}
                    placeholder={
                      economicStatus === 'Anulado'
                        ? 'Explique formalmente el motivo de anulación del ingreso no cobrado (mínimo 10 caracteres)...'
                        : 'Detalle de recepción de pago o envío de factura...'
                    }
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                    required={economicStatus === 'Anulado'}
                  />
                </div>
              )}
            </>
          )}

          {mode === 'create' && (
            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-3">
              <div className="flex items-center justify-between">
                <div>
                  <span className="font-semibold text-slate-800 block">
                    Tipo de cambio explícito (CRC / USD)
                  </span>
                  <span className="text-[11px] text-slate-500">
                    {selectedService && currency !== selectedService.contractCurrency
                      ? `Moneda distinta al contrato (${selectedService.contractCurrency}): registre tipo de cambio documentado si desea comparabilidad en el servicio.`
                      : 'Opcional cuando la transacción ya está en la misma moneda del contrato.'}
                  </span>
                </div>
                <label className="inline-flex items-center gap-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={includeExchangeRate}
                    onChange={(e) => setIncludeExchangeRate(e.target.checked)}
                    className="rounded border-slate-300 text-indigo-600"
                  />
                  <span className="font-medium text-slate-700">Documentar T.C.</span>
                </label>
              </div>

              {includeExchangeRate && (
                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 pt-1">
                  <div>
                    <label className="block font-semibold text-slate-700 mb-1">
                      T.C. (₡ por 1 US$) *
                    </label>
                    <input
                      type="number"
                      step="0.0001"
                      min="0.0001"
                      value={exchangeRate}
                      onChange={(e) => setExchangeRate(e.target.value)}
                      placeholder="Ej.: 512.45"
                      className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                      required
                    />
                  </div>
                  <div>
                    <label className="block font-semibold text-slate-700 mb-1">
                      Fecha del T.C. *
                    </label>
                    <input
                      type="datetime-local"
                      value={exchangeRateDateLocal}
                      onChange={(e) => setExchangeRateDateLocal(e.target.value)}
                      className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                      required
                    />
                  </div>
                  <div>
                    <label className="block font-semibold text-slate-700 mb-1">
                      Fuente identificada *
                    </label>
                    <input
                      type="text"
                      value={exchangeRateSource}
                      onChange={(e) => setExchangeRateSource(e.target.value)}
                      placeholder="Ej.: BCCR referencia venta"
                      className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                      required
                    />
                  </div>
                </div>
              )}
            </div>
          )}

          {mode === 'rectify' && (
            <>
              <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-900 text-[11px]">
                Los ingresos históricos no se sobrescriben ni eliminan silenciosamente. Este ajuste
                creará un movimiento vinculado (<strong>Ajuste rectificativo</strong>) en{' '}
                <strong>{targetRevenue?.currency}</strong> con trazabilidad completa en auditoría.
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Importe del ajuste ({targetRevenue?.currency}) * (admite negativo o positivo)
                  </label>
                  <input
                    type="number"
                    step="0.01"
                    value={signedAdjustmentAmount}
                    onChange={(e) => setSignedAdjustmentAmount(e.target.value)}
                    placeholder="Ej.: -150000.00 o 75000.00"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                    required
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Fecha efectiva del ajuste (CR) *
                  </label>
                  <input
                    type="datetime-local"
                    value={effectiveDateLocal}
                    onChange={(e) => setEffectiveDateLocal(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                    required
                  />
                </div>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Motivo documentado de la rectificación * (mínimo 10 caracteres)
                </label>
                <textarea
                  rows={2}
                  value={reasonOrNotes}
                  onChange={(e) => setReasonOrNotes(e.target.value)}
                  placeholder="Ej.: Nota de crédito parcial acordada con gerencia del cliente..."
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                  required
                />
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Documento de soporte (opcional)
                </label>
                <input
                  type="text"
                  value={documentReference}
                  onChange={(e) => setDocumentReference(e.target.value)}
                  placeholder="Ej.: NC-ATP-2026-002"
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                />
              </div>
            </>
          )}

          {(mode === 'create' || mode === 'rectify') && (
            <div>
              <label className="block font-semibold text-slate-700 mb-1">
                Observaciones adicionales (opcional)
              </label>
              <textarea
                rows={2}
                value={observations}
                onChange={(e) => setObservations(e.target.value)}
                placeholder="Contexto económico o contractual adicional..."
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
              />
            </div>
          )}

          {mode === 'create' && (
            <label className="inline-flex items-center gap-2 cursor-pointer pt-1">
              <input
                type="checkbox"
                checked={isSyntheticData}
                onChange={(e) => setIsSyntheticData(e.target.checked)}
                className="rounded border-slate-300 text-indigo-600"
              />
              <span className="text-[11px] text-slate-600">
                Identificar explícitamente como dato sintético de demostración
              </span>
            </label>
          )}

          <div className="pt-3 border-t border-slate-200 flex items-center justify-end gap-2.5">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="px-4 py-2 rounded-xl border border-slate-300 text-slate-700 font-semibold hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white font-semibold shadow-sm hover:opacity-95 disabled:opacity-60"
            >
              {isSubmitting
                ? 'Guardando...'
                : mode === 'create'
                ? 'Registrar ingreso'
                : mode === 'status'
                ? 'Guardar estado económico'
                : 'Emitir rectificación'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
