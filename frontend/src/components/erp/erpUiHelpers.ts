import { CostNatureCode, CurrencyCode, RevenueEconomicStatusCode } from '../../types/erp';

export function formatErpMoney(
  amount: number | null | undefined,
  currency: CurrencyCode | string
): string {
  if (amount === null || amount === undefined || Number.isNaN(amount)) {
    return 'Sin datos suficientes';
  }
  const normalizedCurrency = currency === 'USD' ? 'USD' : 'CRC';
  const prefix = normalizedCurrency === 'USD' ? 'US$ ' : '₡ ';
  const absFormatted = Math.abs(amount).toLocaleString('es-CR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
  return amount < 0 ? `−${prefix}${absFormatted}` : `${prefix}${absFormatted}`;
}

export function formatErpMargin(
  percent: number | null | undefined,
  hasSufficientData = true
): string {
  if (!hasSufficientData || percent === null || percent === undefined || Number.isNaN(percent)) {
    return 'Sin datos suficientes';
  }
  const formatted = percent.toLocaleString('es-CR', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
  return `${formatted} %`;
}

export function getCurrentCostaRicaDateTimeLocal(): string {
  const now = new Date();
  // Costa Rica es UTC-6 todo el año (sin horario de verano)
  const crMs = now.getTime() - 6 * 60 * 60 * 1000;
  const crDate = new Date(crMs);
  return crDate.toISOString().slice(0, 16);
}

export function costaRicaLocalInputToUtcIso(localInput: string): string {
  const trimmed = localInput.trim();
  if (!trimmed) {
    return new Date().toISOString();
  }
  const normalized = trimmed.length === 16 ? `${trimmed}:00` : trimmed;
  return new Date(`${normalized}-06:00`).toISOString();
}

export function getRevenueStatusBadgeClass(status: RevenueEconomicStatusCode | string): string {
  switch (status) {
    case 'Cobrado':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'ParcialmenteCobrado':
      return 'bg-sky-50 text-sky-700 border-sky-200';
    case 'Facturado':
      return 'bg-indigo-50 text-indigo-700 border-indigo-200';
    case 'Registrado':
      return 'bg-violet-50 text-violet-700 border-violet-200';
    case 'Anulado':
      return 'bg-slate-100 text-slate-600 border-slate-300 line-through';
    default:
      return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}

export function getCostNatureBadgeClass(nature: CostNatureCode | string): string {
  if (nature === 'Estimado') {
    return 'bg-amber-50 text-amber-800 border-amber-200';
  }
  return 'bg-cyan-50 text-cyan-800 border-cyan-200';
}

export function getProfitabilityBadgeClass(code: string): string {
  switch (code) {
    case 'Rentable':
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    case 'Equilibrio':
      return 'bg-sky-50 text-sky-700 border-sky-200';
    case 'EnPerdida':
    case 'SoloCostosSinIngreso':
    case 'PerdidaRealizada':
      return 'bg-rose-50 text-rose-700 border-rose-200';
    case 'DesviacionCostoEstimado':
    case 'SobrecostoRespectoEstimacion':
      return 'bg-amber-50 text-amber-800 border-amber-200';
    case 'MonedaMixtaSinTipoCambio':
    case 'MonedaNoComparable':
      return 'bg-orange-50 text-orange-800 border-orange-200';
    case 'SinIngresosReconocidos':
    case 'SinMovimientos':
    default:
      return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}
