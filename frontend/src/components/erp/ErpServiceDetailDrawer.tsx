import React, { useState } from 'react';
import { hasPermission } from '../../services/auth';
import {
  ErpCostEntry,
  ErpRevenueEntry,
  ErpServiceEconomicDetail,
} from '../../types/erp';
import { getServiceStatusBadgeStyle } from '../services/ServiceDetailDrawer';
import {
  formatErpMargin,
  formatErpMoney,
  getCostNatureBadgeClass,
  getProfitabilityBadgeClass,
  getRevenueStatusBadgeClass,
} from './erpUiHelpers';

interface ErpServiceDetailDrawerProps {
  detail: ErpServiceEconomicDetail;
  onRegisterRevenue: (serviceId: number) => void;
  onUpdateRevenueStatus: (entry: ErpRevenueEntry) => void;
  onRectifyRevenue: (entry: ErpRevenueEntry) => void;
  onRegisterCost: (serviceId: number) => void;
  onRectifyCost: (entry: ErpCostEntry) => void;
  onNavigateToClient?: (clientId: number) => void;
  onNavigateToOpportunity?: (opportunityId: number) => void;
  onNavigateToContract?: (contractId: number) => void;
  onNavigateToServiceOperational?: (serviceId: number) => void;
  onNavigateToVacancy?: (vacancyId: number) => void;
  onClose: () => void;
}

type DrawerTab = 'resumen' | 'ingresos' | 'costos' | 'auditoria';

export const ErpServiceDetailDrawer: React.FC<ErpServiceDetailDrawerProps> = ({
  detail,
  onRegisterRevenue,
  onUpdateRevenueStatus,
  onRectifyRevenue,
  onRegisterCost,
  onRectifyCost,
  onNavigateToClient,
  onNavigateToOpportunity,
  onNavigateToContract,
  onNavigateToServiceOperational,
  onNavigateToVacancy,
  onClose,
}) => {
  const [activeTab, setActiveTab] = useState<DrawerTab>('resumen');
  const s = detail.summary;
  const cur = s.contractCurrency;

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-slate-950/55 backdrop-blur-xs">
      <div className="w-full max-w-4xl bg-[#F8FAFC] h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Encabezado */}
        <div className="px-6 py-5 bg-gradient-to-r from-[#090A1A] via-[#161834] to-[#1E1B4B] text-white shrink-0">
          <div className="flex items-start justify-between gap-4">
            <div className="space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="text-[11px] font-bold px-2.5 py-0.5 rounded-full bg-indigo-500/30 text-indigo-100 border border-indigo-400/30">
                  {s.serviceCode}
                </span>
                <span
                  className={`text-[11px] font-semibold px-2.5 py-0.5 rounded-full border ${getServiceStatusBadgeStyle(
                    s.serviceStatus
                  )}`}
                >
                  {s.serviceStatusDisplayName}
                </span>
                <span
                  className={`text-[11px] font-semibold px-2.5 py-0.5 rounded-full border ${getProfitabilityBadgeClass(
                    s.profitabilityStatusCode
                  )}`}
                >
                  {s.profitabilityStatusLabel}
                </span>
                {s.isSyntheticData && (
                  <span className="text-[10px] font-semibold px-2 py-0.5 rounded-full bg-amber-500/20 text-amber-200 border border-amber-400/30">
                    Dato sintético demo
                  </span>
                )}
              </div>
              <h2 className="text-lg font-bold leading-snug">
                {s.catalogName} · {s.clientName}
              </h2>
              <p className="text-xs text-slate-300">
                Contrato aceptado <strong>{s.contractNumber}</strong> ({s.feeType}) ·
                Responsable: <strong>{s.responsibleName}</strong> · Moneda base:{' '}
                <strong>{cur}</strong>
              </p>
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-2 rounded-xl text-slate-300 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar expediente económico"
            >
              ✕
            </button>
          </div>

          {/* Botones de acción rápida */}
          <div className="mt-4 flex flex-wrap items-center gap-2">
            {s.isContractAccepted && (
              <>
                <button
                  type="button"
                  onClick={() => onRegisterRevenue(s.serviceId)}
                  disabled={!hasPermission('Finance.Write')}
                  className="px-3 py-1.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95"
                >
                  + Registrar ingreso
                </button>
                <button
                  type="button"
                  onClick={() => onRegisterCost(s.serviceId)}
                  disabled={!hasPermission('Finance.Write')}
                  className="px-3 py-1.5 rounded-xl bg-cyan-600 text-white text-xs font-semibold shadow-sm hover:bg-cyan-500"
                >
                  + Registrar costo operativo
                </button>
              </>
            )}
            {onNavigateToServiceOperational && (
              <button
                type="button"
                onClick={() => onNavigateToServiceOperational(s.serviceId)}
                className="px-3 py-1.5 rounded-xl bg-white/10 text-slate-100 border border-white/15 text-xs font-medium hover:bg-white/15"
              >
                Abrir ficha operativa del servicio ↗
              </button>
            )}
          </div>

          {/* Pestañas */}
          <div className="mt-4 flex items-center gap-1 border-b border-white/10 text-xs">
            {(
              [
                { id: 'resumen', label: 'Resumen económico' },
                { id: 'ingresos', label: `Ingresos (${detail.revenueEntries.length})` },
                { id: 'costos', label: `Costos (${detail.costEntries.length})` },
                { id: 'auditoria', label: `Historial y auditoría (${detail.auditTrail.length})` },
              ] as const
            ).map((tab) => (
              <button
                key={tab.id}
                type="button"
                onClick={() => setActiveTab(tab.id)}
                className={`px-3.5 py-2 font-semibold rounded-t-xl transition-colors ${
                  activeTab === tab.id
                    ? 'bg-[#F8FAFC] text-slate-900'
                    : 'text-slate-300 hover:text-white hover:bg-white/5'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>
        </div>

        {/* Contenido */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 text-xs">
          {!hasPermission('Finance.Write') && <p className="text-xs text-slate-600 bg-slate-100 rounded-xl p-3">Solo lectura · Sin permiso de escritura financiera.</p>}
          {!s.isComparableInContractCurrency && s.marginUnavailableReason && (
            <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-300 text-amber-950">
              <p className="font-bold">Advertencia de comparabilidad multimoneda</p>
              <p className="mt-0.5">{s.marginUnavailableReason}</p>
            </div>
          )}

          {activeTab === 'resumen' && (
            <>
              {/* Cadena de trazabilidad comercial -> operativa -> económica */}
              <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-3">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Trazabilidad integrada (Cliente → Oportunidad → Contrato → Servicio)
                </h3>
                <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] text-slate-500 block">1. Empresa cliente</span>
                    <button
                      type="button"
                      onClick={() => onNavigateToClient?.(s.clientId)}
                      className="font-bold text-indigo-700 hover:underline text-left"
                    >
                      {s.clientName}
                    </button>
                    <span className="text-[11px] text-slate-500 block">{s.clientCode}</span>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] text-slate-500 block">2. Oportunidad origen</span>
                    {s.opportunityId ? (
                      <button
                        type="button"
                        onClick={() => onNavigateToOpportunity?.(s.opportunityId)}
                        className="font-bold text-indigo-700 hover:underline text-left"
                      >
                        {s.opportunityCode}
                      </button>
                    ) : (
                      <span className="text-slate-600">Sin oportunidad vinculada</span>
                    )}
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] text-slate-500 block">3. Contrato aceptado</span>
                    <button
                      type="button"
                      onClick={() => onNavigateToContract?.(s.contractId)}
                      className="font-bold text-indigo-700 hover:underline text-left"
                    >
                      {s.contractNumber}
                    </button>
                    <span className="text-[11px] text-slate-600 block">
                      Valor contratado: <strong>{formatErpMoney(s.contractAgreedAmount, cur)}</strong>
                    </span>
                  </div>

                  <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                    <span className="text-[10px] text-slate-500 block">
                      4. Vacantes asociadas ({detail.linkedVacancies.length})
                    </span>
                    {detail.linkedVacancies.length === 0 ? (
                      <span className="text-slate-500">Sin vacantes individuales</span>
                    ) : (
                      <div className="flex flex-wrap gap-1 mt-1">
                        {detail.linkedVacancies.map((v) => (
                          <button
                            key={v.id}
                            type="button"
                            onClick={() => onNavigateToVacancy?.(v.id)}
                            disabled={!hasPermission('Recruitment.Read')}
                            className="px-2 py-0.5 rounded-md bg-indigo-50 text-indigo-700 border border-indigo-200 font-semibold hover:bg-indigo-100"
                          >
                            {v.jobCode}
                          </button>
                        ))}
                      </div>
                    )}
                  </div>
                </div>
              </div>

              {/* Comparación de Modelo Económico: Estimado vs Realizado vs Cobranza */}
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-indigo-600">
                    Horizonte Estimado (Comercial)
                  </span>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Valor contratado:</span>
                    <span className="font-bold text-slate-900">
                      {formatErpMoney(s.contractAgreedAmount, cur)}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Costos estimados:</span>
                    <span className="font-semibold text-amber-800">
                      {formatErpMoney(
                        s.comparableEstimatedCosts ??
                          (cur === 'CRC' ? s.estimatedCostsCrc : s.estimatedCostsUsd),
                        cur
                      )}
                    </span>
                  </div>
                  <div className="pt-2 border-t border-slate-100 flex justify-between">
                    <span className="font-semibold text-slate-700">Resultado estimado:</span>
                    <span className="font-bold text-slate-900">
                      {s.isComparableInContractCurrency
                        ? formatErpMoney(s.estimatedResult, cur)
                        : 'Moneda no comparable'}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Margen estimado:</span>
                    <span className="font-bold text-indigo-700">
                      {formatErpMargin(
                        s.estimatedMarginPercent,
                        s.hasSufficientDataForEstimatedMargin
                      )}
                    </span>
                  </div>
                </div>

                <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-emerald-700">
                    Rentabilidad Realizada (Ejecución)
                  </span>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Ingresos reconocidos:</span>
                    <span className="font-bold text-slate-900">
                      {formatErpMoney(
                        s.comparableRecognizedRevenue ??
                          (cur === 'CRC' ? s.recognizedRevenueCrc : s.recognizedRevenueUsd),
                        cur
                      )}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Costos reales incurridos:</span>
                    <span className="font-semibold text-cyan-800">
                      {formatErpMoney(
                        s.comparableRealCosts ??
                          (cur === 'CRC' ? s.realCostsCrc : s.realCostsUsd),
                        cur
                      )}
                    </span>
                  </div>
                  <div className="pt-2 border-t border-slate-100 flex justify-between">
                    <span className="font-semibold text-slate-700">Resultado realizado:</span>
                    <span
                      className={`font-bold ${
                        (s.realizedResult ?? 0) < 0 ? 'text-rose-700' : 'text-emerald-700'
                      }`}
                    >
                      {s.realizedResult !== null && s.realizedResult !== undefined
                        ? formatErpMoney(s.realizedResult, cur)
                        : 'Sin datos suficientes'}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Margen realizado:</span>
                    <span className="font-bold text-emerald-700">
                      {formatErpMargin(
                        s.realizedMarginPercent,
                        s.hasSufficientDataForRealizedMargin
                      )}
                    </span>
                  </div>
                </div>

                <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-2">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-sky-700">
                    Facturación y Cobro Efectivo
                  </span>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Ingresos reconocidos:</span>
                    <span className="font-bold text-slate-900">
                      {formatErpMoney(
                        s.comparableRecognizedRevenue ??
                          (cur === 'CRC' ? s.recognizedRevenueCrc : s.recognizedRevenueUsd),
                        cur
                      )}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Cobro efectivo recibido:</span>
                    <span className="font-bold text-emerald-700">
                      {formatErpMoney(
                        s.comparableCollectedRevenue ??
                          (cur === 'CRC' ? s.collectedRevenueCrc : s.collectedRevenueUsd),
                        cur
                      )}
                    </span>
                  </div>
                  <div className="pt-2 border-t border-slate-100 flex justify-between">
                    <span className="font-semibold text-slate-700">Pendiente por cobrar:</span>
                    <span className="font-bold text-amber-700">
                      {formatErpMoney(
                        s.comparablePendingCollection ??
                          (cur === 'CRC' ? s.pendingCollectionCrc : s.pendingCollectionUsd),
                        cur
                      )}
                    </span>
                  </div>
                  <p className="text-[11px] text-slate-500 pt-1">
                    Calculado únicamente sobre ingresos registrados menos cobros recibidos.
                  </p>
                </div>
              </div>

              {/* Desglose de costos por categoría */}
              <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs">
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-3">
                  Estructura de costos por categoría operativa
                </h3>
                {detail.costCategoryBreakdown.length === 0 ? (
                  <p className="text-slate-500 py-3">
                    Este servicio aún no registra costos estimados ni reales.
                  </p>
                ) : (
                  <div className="overflow-x-auto">
                    <table className="w-full text-left border-collapse">
                      <thead>
                        <tr className="border-b border-slate-200 text-[11px] text-slate-500">
                          <th className="py-2 pr-3">Categoría</th>
                          <th className="py-2 px-3">Moneda</th>
                          <th className="py-2 px-3 text-right">Costo estimado</th>
                          <th className="py-2 px-3 text-right">Costo real</th>
                          <th className="py-2 pl-3 text-right">Movimientos</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {detail.costCategoryBreakdown.map((item, idx) => (
                          <tr key={`${item.costCategory}-${item.currency}-${idx}`}>
                            <td className="py-2 pr-3 font-semibold text-slate-800">
                              {item.costCategoryLabel}
                            </td>
                            <td className="py-2 px-3 font-medium text-slate-600">
                              {item.currency}
                            </td>
                            <td className="py-2 px-3 text-right text-amber-800 font-medium">
                              {formatErpMoney(item.estimatedAmount, item.currency)}
                            </td>
                            <td className="py-2 px-3 text-right text-cyan-900 font-semibold">
                              {formatErpMoney(item.realAmount, item.currency)}
                            </td>
                            <td className="py-2 pl-3 text-right text-slate-600">
                              {item.entriesCount}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </>
          )}

          {activeTab === 'ingresos' && (
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-3">
              <div className="flex items-center justify-between">
                <h3 className="font-bold text-slate-800">
                  Movimientos de ingreso del servicio ({detail.revenueEntries.length})
                </h3>
                {s.isContractAccepted && (
                  <button
                    type="button"
                    onClick={() => onRegisterRevenue(s.serviceId)}
                    disabled={!hasPermission('Finance.Write')}
                    className="px-3 py-1.5 rounded-xl bg-indigo-600 text-white font-semibold hover:bg-indigo-700"
                  >
                    + Nuevo ingreso
                  </button>
                )}
              </div>

              {detail.revenueEntries.length === 0 ? (
                <p className="text-slate-500 py-6 text-center">
                  No existen ingresos registrados para este servicio. El contrato aceptado no se
                  contabiliza automáticamente como ingreso hasta que se registre un hito o cobro
                  real.
                </p>
              ) : (
                <div className="space-y-3">
                  {detail.revenueEntries.map((rev) => (
                    <div
                      key={rev.id}
                      className="p-3.5 rounded-xl border border-slate-200 bg-slate-50/60 space-y-2"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-bold text-slate-900">{rev.revenueCode}</span>
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getRevenueStatusBadgeClass(
                              rev.economicStatus
                            )}`}
                          >
                            {rev.economicStatusLabel}
                          </span>
                          {rev.entryType === 'AjusteRectificativo' && (
                            <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-amber-100 text-amber-900 border border-amber-300">
                              Rectifica a {rev.adjustmentOfRevenueCode}
                            </span>
                          )}
                          {rev.jobCode && (
                            <span className="px-2 py-0.5 rounded-md text-[10px] bg-indigo-50 text-indigo-700 border border-indigo-200">
                              Vacante {rev.jobCode}
                            </span>
                          )}
                        </div>
                        <div className="text-right">
                          <span className="font-bold text-sm text-slate-900">
                            {formatErpMoney(rev.amount, rev.currency)}
                          </span>
                          {rev.exchangeRate && (
                            <span className="block text-[10px] text-slate-500">
                              T.C.: ₡{rev.exchangeRate} ({rev.exchangeRateSource})
                            </span>
                          )}
                        </div>
                      </div>

                      <p className="text-slate-800 font-medium">{rev.concept}</p>

                      <div className="grid grid-cols-1 sm:grid-cols-3 gap-2 text-[11px] text-slate-600">
                        <div>Fecha efectiva: {rev.effectiveDateNaturalCr}</div>
                        <div>
                          Cobrado: <strong>{formatErpMoney(rev.collectedAmount, rev.currency)}</strong>{' '}
                          {rev.pendingAmount > 0 && (
                            <span className="text-amber-700">
                              (Pendiente: {formatErpMoney(rev.pendingAmount, rev.currency)})
                            </span>
                          )}
                        </div>
                        <div>Responsable: {rev.recordedByName}</div>
                      </div>

                      {rev.documentReference && (
                        <p className="text-[11px] text-slate-600">
                          Respaldo documental: <strong>{rev.documentReference}</strong>
                          {rev.paymentReference ? ` · Pago: ${rev.paymentReference}` : ''}
                        </p>
                      )}
                      {rev.adjustmentReason && (
                        <p className="text-[11px] text-amber-900 bg-amber-50 px-2.5 py-1.5 rounded-lg border border-amber-200">
                          Motivo de rectificación: {rev.adjustmentReason}
                        </p>
                      )}

                      {rev.economicStatus !== 'Anulado' && (
                        <div className="pt-1 flex flex-wrap items-center gap-2">
                          {rev.entryType === 'Registro' && (
                            <button
                              type="button"
                              onClick={() => onUpdateRevenueStatus(rev)}
                              disabled={!hasPermission('Finance.Write')}
                              className="px-2.5 py-1 rounded-lg bg-white border border-slate-300 text-slate-700 font-semibold hover:bg-slate-100"
                            >
                              Actualizar facturación / cobro
                            </button>
                          )}
                          {rev.entryType === 'Registro' && (
                            <button
                              type="button"
                              onClick={() => onRectifyRevenue(rev)}
                              disabled={!hasPermission('Finance.Write')}
                              className="px-2.5 py-1 rounded-lg bg-amber-50 border border-amber-300 text-amber-900 font-semibold hover:bg-amber-100"
                            >
                              Ajuste rectificativo
                            </button>
                          )}
                        </div>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          {activeTab === 'costos' && (
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-3">
              <div className="flex items-center justify-between">
                <h3 className="font-bold text-slate-800">
                  Costos estimados y reales del servicio ({detail.costEntries.length})
                </h3>
                {s.isContractAccepted && (
                  <button
                    type="button"
                    onClick={() => onRegisterCost(s.serviceId)}
                    disabled={!hasPermission('Finance.Write')}
                    className="px-3 py-1.5 rounded-xl bg-cyan-600 text-white font-semibold hover:bg-cyan-700"
                  >
                    + Nuevo costo
                  </button>
                )}
              </div>

              {detail.costEntries.length === 0 ? (
                <p className="text-slate-500 py-6 text-center">
                  No existen costos operativos registrados para este servicio.
                </p>
              ) : (
                <div className="space-y-3">
                  {detail.costEntries.map((cost) => (
                    <div
                      key={cost.id}
                      className="p-3.5 rounded-xl border border-slate-200 bg-slate-50/60 space-y-2"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-bold text-slate-900">{cost.costCode}</span>
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-semibold border ${getCostNatureBadgeClass(
                              cost.costNature
                            )}`}
                          >
                            {cost.costNatureLabel}
                          </span>
                          <span className="px-2 py-0.5 rounded-md text-[10px] bg-slate-200/70 text-slate-700 font-medium">
                            {cost.costCategoryLabel}
                          </span>
                          {cost.entryType === 'AjusteRectificativo' && (
                            <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-amber-100 text-amber-900 border border-amber-300">
                              Rectifica a {cost.adjustmentOfCostCode}
                            </span>
                          )}
                        </div>
                        <span className="font-bold text-sm text-slate-900">
                          {formatErpMoney(cost.amount, cost.currency)}
                        </span>
                      </div>

                      <p className="text-slate-800 font-medium">{cost.concept}</p>

                      <div className="grid grid-cols-1 sm:grid-cols-3 gap-2 text-[11px] text-slate-600">
                        <div>Fecha efectiva: {cost.effectiveDateNaturalCr}</div>
                        <div>
                          {cost.hoursWorked && cost.hourlyRate
                            ? `${cost.hoursWorked} h × ${formatErpMoney(
                                cost.hourlyRate,
                                cost.currency
                              )}/h`
                            : 'Importe directo documentado'}
                        </div>
                        <div>Responsable: {cost.recordedByName}</div>
                      </div>

                      {cost.adjustmentReason && (
                        <p className="text-[11px] text-amber-900 bg-amber-50 px-2.5 py-1.5 rounded-lg border border-amber-200">
                          Motivo de rectificación: {cost.adjustmentReason}
                        </p>
                      )}

                      {cost.entryType === 'Registro' && (
                        <div className="pt-1">
                          <button
                            type="button"
                            onClick={() => onRectifyCost(cost)}
                            disabled={!hasPermission('Finance.Write')}
                            className="px-2.5 py-1 rounded-lg bg-amber-50 border border-amber-300 text-amber-900 font-semibold hover:bg-amber-100"
                          >
                            Ajuste rectificativo
                          </button>
                        </div>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          {activeTab === 'auditoria' && (
            <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-xs space-y-3">
              <h3 className="font-bold text-slate-800">
                Trazabilidad e historial inmutable de auditoría ({detail.auditTrail.length})
              </h3>
              {detail.auditTrail.length === 0 ? (
                <p className="text-slate-500 py-4">Sin eventos de auditoría asociados.</p>
              ) : (
                <div className="space-y-2.5">
                  {detail.auditTrail.map((log) => (
                    <div
                      key={log.id}
                      className="p-3 rounded-xl border border-slate-200 bg-slate-50/70 space-y-1"
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <span className="font-bold text-slate-800">
                          {log.module} · {log.action}
                        </span>
                        <span className="text-[11px] text-slate-500">
                          {log.timestampNaturalCr}
                        </span>
                      </div>
                      <p className="text-slate-700">{log.details}</p>
                      <p className="text-[11px] text-slate-500">
                        Ejecutado por: <strong>{log.performedBy}</strong> ({log.actorType})
                      </p>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
