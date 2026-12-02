import React from 'react';

interface DemoWriteAuthModalProps {
  onAuthorized: () => void;
  onClose: () => void;
}
export const DemoWriteAuthModal: React.FC<DemoWriteAuthModalProps> = ({ onClose }) =>
  <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
    <div role="dialog" aria-modal="true" aria-label="Acceso denegado" className="bg-white rounded-2xl shadow-2xl p-6 max-w-md space-y-4">
      <h3 className="font-bold text-slate-900">Acceso denegado</h3>
      <p className="text-sm text-slate-600">Su sesión individual no dispone de permiso para esta operación. No se utilizan claves compartidas.</p>
      <button onClick={onClose} className="px-4 py-2 rounded-xl bg-[#6366F1] text-white text-sm">Cerrar</button>
    </div>
  </div>;
