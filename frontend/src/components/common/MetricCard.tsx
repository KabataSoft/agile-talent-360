import React from 'react';

interface MetricCardProps {
  label: string;
  value: string | number;
  change?: string;
  isPositive?: boolean;
  category: string;
  subtext: string;
  isSynthetic?: boolean;
  icon?: React.ReactNode;
}

export const MetricCard: React.FC<MetricCardProps> = ({
  label,
  value,
  change,
  isPositive = true,
  category,
  subtext,
  isSynthetic = true,
  icon,
}) => {
  return (
    <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-soft hover:shadow-soft-lg transition-all duration-200 relative group flex flex-col justify-between">
      {/* Indicador superior de categoría e icono */}
      <div className="flex items-center justify-between mb-3">
        <span className="text-xs font-semibold uppercase tracking-wider text-slate-400 group-hover:text-brand-violet transition-colors">
          {category}
        </span>
        {icon && (
          <div className="p-2 rounded-xl bg-slate-50 text-slate-500 group-hover:bg-indigo-50 group-hover:text-brand-violet transition-colors">
            {icon}
          </div>
        )}
      </div>

      {/* Valor principal */}
      <div className="mb-2">
        <h3 className="text-2xl sm:text-3xl font-extrabold text-slate-900 tracking-tight">
          {value}
        </h3>
        <p className="text-xs sm:text-sm font-medium text-slate-600 mt-1">
          {label}
        </p>
      </div>

      {/* Métricas de variación y aviso sintético */}
      <div className="pt-3 border-t border-slate-100 flex items-center justify-between text-xs">
        {change && (
          <span
            className={`inline-flex items-center gap-1 font-semibold ${
              isPositive ? 'text-emerald-600' : 'text-rose-600'
            }`}
          >
            <svg
              className={`w-3.5 h-3.5 ${isPositive ? '' : 'rotate-180'}`}
              fill="none"
              viewBox="0 0 24 24"
              stroke="currentColor"
            >
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.5" d="M5 10l7-7m0 0l7 7m-7-7v18" />
            </svg>
            {change}
          </span>
        )}

        <span className="text-[11px] text-slate-400 truncate max-w-[170px]" title={subtext}>
          {subtext}
        </span>
      </div>

      {/* Badge discreto de datos sintéticos */}
      {isSynthetic && (
        <div className="mt-2 text-right">
          <span className="text-[9px] uppercase tracking-wider font-semibold text-amber-600/80 bg-amber-50 px-1.5 py-0.5 rounded border border-amber-200/50">
            Sintético
          </span>
        </div>
      )}
    </div>
  );
};
