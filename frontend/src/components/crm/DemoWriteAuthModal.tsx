import React, { useState } from 'react';
import { verifyAndSaveDemoWriteKey } from '../../services/clientsApi';

interface DemoWriteAuthModalProps {
  onAuthorized: () => void;
  onClose: () => void;
}

export const DemoWriteAuthModal: React.FC<DemoWriteAuthModalProps> = ({
  onAuthorized,
  onClose,
}) => {
  const [writeKey, setWriteKey] = useState('');
  const [operatorRef, setOperatorRef] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [isVerifying, setIsVerifying] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsVerifying(true);

    try {
      await verifyAndSaveDemoWriteKey(writeKey, operatorRef);
      onAuthorized();
    } catch (err: any) {
      setError(err?.message || 'Clave inválida o no verificada por el servidor.');
    } finally {
      setIsVerifying(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl max-w-md w-full border border-slate-200 overflow-hidden">
        <div className="p-5 bg-[#090A1A] text-white flex items-center justify-between border-b border-slate-800">
          <div className="flex items-center gap-3">
            <div className="w-8 h-8 rounded-xl bg-[#6366F1]/20 text-[#A855F7] flex items-center justify-center border border-[#6366F1]/30">
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2">
                <path strokeLinecap="round" strokeLinejoin="round" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
              </svg>
            </div>
            <div>
              <h3 className="font-bold text-sm leading-tight">Autorizar Escritura en Modo Demo</h3>
              <p className="text-[11px] text-slate-400 mt-0.5">Protección temporal mientras se incorpora login individual</p>
            </div>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar ventana"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          <div className="p-3 rounded-xl bg-[#EEF2FF] border border-indigo-200/80 text-xs text-slate-700 leading-relaxed">
            Para evitar endpoints de escritura abiertos sin control, ingrese la clave definida en{' '}
            <code className="font-mono text-[11px] text-[#4F46E5] font-semibold">DEMO_WRITE_ACCESS_KEY</code>{' '}
            dentro de su archivo local <code className="font-mono text-[11px]">.env</code>. Se conservará solo en la pestaña actual.
          </div>

          {error && (
            <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-xs text-rose-700 font-medium">
              {error}
            </div>
          )}

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1.5">
              Clave de escritura local <span className="text-rose-500">*</span>
            </label>
            <input
              type="password"
              required
              autoFocus
              value={writeKey}
              onChange={(e) => setWriteKey(e.target.value)}
              placeholder="Ingrese DEMO_WRITE_ACCESS_KEY"
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1] focus:border-transparent"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1.5">
              Identificador de operador para bitácora (opcional)
            </label>
            <input
              type="text"
              maxLength={80}
              value={operatorRef}
              onChange={(e) => setOperatorRef(e.target.value)}
              placeholder="Ej: Equipo Académico BTI33"
              className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1] focus:border-transparent"
            />
            <p className="text-[11px] text-slate-400 mt-1">
              Quedará registrado transparentemente en <code className="font-mono">audit_logs</code> sin simular sesión autenticada.
            </p>
          </div>

          <div className="pt-2 flex items-center justify-end gap-2.5">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={isVerifying}
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 disabled:opacity-60 transition-all"
            >
              {isVerifying ? 'Verificando...' : 'Habilitar Edición'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
