import React, { useEffect, useMemo, useState } from 'react';
import {
  CostNatureCode,
  CreateServiceCostPayload,
  CurrencyCode,
  ErpCatalogsResponse,
  ErpCostEntry,
  RectifyServiceCostPayload,
} from '../../types/erp';
import {
  costaRicaLocalInputToUtcIso,
  formatErpMoney,
  getCurrentCostaRicaDateTimeLocal,
} from './erpUiHelpers';

export type ErpCostModalMode = 'create' | 'rectify';

interface ErpCostModalProps {
  mode: ErpCostModalMode;
  catalogs: ErpCatalogsResponse;
  preselectedServiceId?: number | null;
  targetCost?: ErpCostEntry | null;
  onSubmitCreate: (payload: CreateServiceCostPayload) => Promise<void>;
  onSubmitRectification: (costId: number, payload: RectifyServiceCostPayload) => Promise<void>;
  onClose: () => void;
}

export const ErpCostModal: React.FC<ErpCostModalProps> = ({
  mode,
  catalogs,
  preselectedServiceId,
  targetCost,
  onSubmitCreate,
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
  const [costNature, setCostNature] = useState<CostNatureCode>('Real');
  const [costCategory, setCostCategory] = useState<string>(
    catalogs.costCategories[0]?.code ?? 'HorasReclutamiento'
  );
  const [concept, setConcept] = useState('');
  const [useHoursCalculation, setUseHoursCalculation] = useState(false);
  const [hoursWorked, setHoursWorked] = useState('');
  const [hourlyRate, setHourlyRate] = useState('');
  const [amount, setAmount] = useState('');
  const [currency, setCurrency] = useState<CurrencyCode>('CRC');
  const [effectiveDateLocal, setEffectiveDateLocal] = useState(getCurrentCostaRicaDateTimeLocal());
  const [documentReference, setDocumentReference] = useState('');
  const [includeExchangeRate, setIncludeExchangeRate] = useState(false);
  const [exchangeRate, setExchangeRate] = useState('');
  const [exchangeRateDateLocal, setExchangeRateDateLocal] = useState(
    getCurrentCostaRicaDateTimeLocal()
  );
  const [exchangeRateSource, setExchangeRateSource] = useState('');
  const [observations, setObservations] = useState('');
  const [isSyntheticData, setIsSyntheticData] = useState(false);

  // Rectificación
  const [signedAdjustmentAmount, setSignedAdjustmentAmount] = useState('');
  const [adjustmentReason, setAdjustmentReason] = useState('');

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

  useEffect(() => {
    if (useHoursCalculation) {
      const h = Number(hoursWorked);
      const r = Number(hourlyRate);
      if (!Number.isNaN(h) && h > 0 && !Number.isNaN(r) && r > 0) {
        setAmount((Math.round(h * r * 100) / 100).toFixed(2));
      }
    }
  }, [useHoursCalculation, hoursWorked, hourlyRate]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMessage(null);

    try {
      setIsSubmitting(true);

      if (mode === 'create') {
        if (!serviceId || serviceId <= 0) {
          throw new Error('Debe seleccionar un servicio activo con contrato aceptado.');
        }
        if (concept.trim().length < 5) {
          throw new Error('El concepto del costo debe tener al menos 5 caracteres.');
        }

        const parsedAmount = Number(amount);
        if (Number.isNaN(parsedAmount) || parsedAmount <= 0) {
          throw new Error('El importe del costo debe ser mayor que cero.');
        }

        let parsedHours: number | null = null;
        let parsedRate: number | null = null;
        if (useHoursCalculation) {
          parsedHours = Number(hoursWorked);
          parsedRate = Number(hourlyRate);
          if (
            Number.isNaN(parsedHours) ||
            parsedHours <= 0 ||
            Number.isNaN(parsedRate) ||
            parsedRate <= 0
          ) {
            throw new Error(
              'Si calcula el costo por horas, debe indicar tanto la cantidad de horas como la tarifa por hora mayores que cero.'
            );
          }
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
            throw new Error('Indique la fuente identificada del tipo de cambio.');
          }
        }

        await onSubmitCreate({
          serviceId,
          jobPositionId: jobPositionId ? Number(jobPositionId) : null,
          responsibleTeamMemberId: responsibleTeamMemberId
            ? Number(responsibleTeamMemberId)
            : null,
          costNature,
          costCategory,
          concept: concept.trim(),
          hoursWorked: useHoursCalculation ? parsedHours : null,
          hourlyRate: useHoursCalculation ? parsedRate : null,
          amount: parsedAmount,
          currency,
          effectiveDateUtc: costaRicaLocalInputToUtcIso(effectiveDateLocal),
          documentReference: documentReference.trim() || null,
          exchangeRate: includeExchangeRate ? parsedFx : null,
          exchangeRateDateUtc: includeExchangeRate
            ? costaRicaLocalInputToUtcIso(exchangeRateDateLocal)
            : null,
          exchangeRateSource: includeExchangeRate ? exchangeRateSource.trim() : null,
          observations: observations.trim() || null,
          isSyntheticData,
        });
      } else if (mode === 'rectify' && targetCost) {
        const parsedDelta = Number(signedAdjustmentAmount);
        if (Number.isNaN(parsedDelta) || parsedDelta === 0) {
          throw new Error(
            'El importe del ajuste rectificativo debe ser distinto de cero (positivo o negativo).'
          );
        }
        if (adjustmentReason.trim().length < 10) {
          throw new Error(
            'El motivo de la rectificación de costo es obligatorio (mínimo 10 caracteres).'
          );
        }

        await onSubmitRectification(targetCost.id, {
          adjustmentAmount: parsedDelta,
          adjustmentReason: adjustmentReason.trim(),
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
        err instanceof Error ? err.message : 'No fue posible procesar el registro de costo.'
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 backdrop-blur-xs p-4 overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-2xl max-h-[92vh] flex flex-col overflow-hidden">
        {/* Encabezado */}
        <div className="px-6 py-4 bg-gradient-to-r from-[#090A1A] via-[#161834] to-[#0F3D5E] text-white flex items-center justify-between">
          <div>
            <span className="inline-block text-[10px] font-semibold uppercase tracking-wider px-2 py-0.5 rounded-full bg-cyan-500/25 text-cyan-200 border border-cyan-400/30 mb-1">
              Operación ERP · Control de Costos Operativos
            </span>
            <h2 className="text-base font-bold">
              {mode === 'create'
                ? 'Registrar costo operativo por servicio'
                : `Emitir ajuste rectificativo · ${targetCost?.costCode ?? ''}`}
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
              <div className="p-3 rounded-xl bg-cyan-50/70 border border-cyan-200 text-slate-700 space-y-1">
                <p className="font-semibold text-cyan-950">
                  Separación entre Costo Estimado (presupuesto) y Costo Real Registrado
                </p>
                <p className="text-[11px] text-slate-600">
                  La rentabilidad realizada solo utiliza costos reales documentados; las
                  estimaciones se mantienen aisladas en el margen estimado del servicio.
                </p>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Servicio relacionado *
                </label>
                <select
                  value={serviceId}
                  onChange={(e) => setServiceId(Number(e.target.value))}
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                  required
                >
                  {eligibleServices.map((s) => (
                    <option key={s.serviceId} value={s.serviceId}>
                      {s.serviceCode} · {s.clientName} · {s.catalogName} ({s.contractNumber})
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Naturaleza del costo *
                  </label>
                  <select
                    value={costNature}
                    onChange={(e) => setCostNature(e.target.value as CostNatureCode)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                  >
                    {catalogs.costNatures.map((opt) => (
                      <option key={opt.code} value={opt.code}>
                        {opt.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Categoría operativa *
                  </label>
                  <select
                    value={costCategory}
                    onChange={(e) => setCostCategory(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                  >
                    {catalogs.costCategories.map((opt) => (
                      <option key={opt.code} value={opt.code}>
                        {opt.label}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Vacante asociada (opcional)
                  </label>
                  <select
                    value={jobPositionId}
                    onChange={(e) => setJobPositionId(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                  >
                    <option value="">Servicio general</option>
                    {(selectedService?.linkedVacancies ?? []).map((v) => (
                      <option key={v.id} value={v.id}>
                        {v.jobCode} · {v.title}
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
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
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
                  Concepto del costo *
                </label>
                <input
                  type="text"
                  value={concept}
                  onChange={(e) => setConcept(e.target.value)}
                  placeholder="Ej.: Batería psicométrica gerencial y validación de referencias internacionales"
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                  required
                />
              </div>

              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-2.5">
                <label className="inline-flex items-center gap-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={useHoursCalculation}
                    onChange={(e) => setUseHoursCalculation(e.target.checked)}
                    className="rounded border-slate-300 text-indigo-600"
                  />
                  <span className="font-semibold text-slate-700">
                    Calcular importe a partir de horas × tarifa profesional explícita
                  </span>
                </label>

                {useHoursCalculation && (
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1">
                    <div>
                      <label className="block font-semibold text-slate-700 mb-1">
                        Horas ({costNature === 'Estimado' ? 'estimadas' : 'reales incurridas'}) *
                      </label>
                      <input
                        type="number"
                        step="0.25"
                        min="0.25"
                        value={hoursWorked}
                        onChange={(e) => setHoursWorked(e.target.value)}
                        placeholder="Ej.: 14.5"
                        className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                        required
                      />
                    </div>
                    <div>
                      <label className="block font-semibold text-slate-700 mb-1">
                        Tarifa por hora ({currency}) *
                      </label>
                      <input
                        type="number"
                        step="0.01"
                        min="0.01"
                        value={hourlyRate}
                        onChange={(e) => setHourlyRate(e.target.value)}
                        placeholder="Ej.: 18500.00"
                        className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                        required
                      />
                    </div>
                  </div>
                )}
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Importe *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    value={amount}
                    onChange={(e) => setAmount(e.target.value)}
                    readOnly={useHoursCalculation}
                    placeholder="0.00"
                    className={`w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800 ${
                      useHoursCalculation ? 'bg-slate-100 font-semibold' : ''
                    }`}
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
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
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
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                    required
                  />
                </div>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Referencia de comprobante / proveedor (opcional)
                </label>
                <input
                  type="text"
                  value={documentReference}
                  onChange={(e) => setDocumentReference(e.target.value)}
                  placeholder="Ej.: Factura proveedor pruebas psicométricas #8821"
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                />
              </div>

              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-3">
                <div className="flex items-center justify-between">
                  <div>
                    <span className="font-semibold text-slate-800 block">
                      Tipo de cambio explícito (CRC / USD)
                    </span>
                    <span className="text-[11px] text-slate-500">
                      {selectedService && currency !== selectedService.contractCurrency
                        ? `Moneda distinta al contrato (${selectedService.contractCurrency}): registre T.C. oficial para habilitar conversión en el servicio.`
                        : 'Opcional si el costo está en la misma moneda del contrato.'}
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
                        placeholder="Ej.: BCCR compra/venta"
                        className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-slate-800"
                        required
                      />
                    </div>
                  </div>
                )}
              </div>

              <label className="inline-flex items-center gap-2 cursor-pointer">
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
            </>
          )}

          {mode === 'rectify' && targetCost && (
            <>
              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 grid grid-cols-2 sm:grid-cols-4 gap-2">
                <div>
                  <span className="text-[10px] text-slate-500 block">Costo origen</span>
                  <span className="font-bold text-slate-800">{targetCost.costCode}</span>
                </div>
                <div>
                  <span className="text-[10px] text-slate-500 block">Naturaleza</span>
                  <span className="font-semibold text-slate-800">{targetCost.costNatureLabel}</span>
                </div>
                <div>
                  <span className="text-[10px] text-slate-500 block">Categoría</span>
                  <span className="font-semibold text-slate-800">
                    {targetCost.costCategoryLabel}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] text-slate-500 block">Importe original</span>
                  <span className="font-bold text-cyan-800">
                    {formatErpMoney(targetCost.amount, targetCost.currency)}
                  </span>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    Importe del ajuste ({targetCost.currency}) * (negativo o positivo)
                  </label>
                  <input
                    type="number"
                    step="0.01"
                    value={signedAdjustmentAmount}
                    onChange={(e) => setSignedAdjustmentAmount(e.target.value)}
                    placeholder="Ej.: -45000.00 o 25000.00"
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
                  Motivo de la rectificación * (mínimo 10 caracteres)
                </label>
                <textarea
                  rows={2}
                  value={adjustmentReason}
                  onChange={(e) => setAdjustmentReason(e.target.value)}
                  placeholder="Ej.: Descuento por volumen aplicado en factura definitiva del proveedor..."
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
                  required
                />
              </div>
            </>
          )}

          <div>
            <label className="block font-semibold text-slate-700 mb-1">
              Observaciones (opcional)
            </label>
            <textarea
              rows={2}
              value={observations}
              onChange={(e) => setObservations(e.target.value)}
              placeholder="Notas operativas o referencia de respaldo..."
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-slate-800"
            />
          </div>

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
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#0284C7] to-[#4F46E5] text-white font-semibold shadow-sm hover:opacity-95 disabled:opacity-60"
            >
              {isSubmitting
                ? 'Guardando...'
                : mode === 'create'
                ? 'Registrar costo'
                : 'Emitir rectificación'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
