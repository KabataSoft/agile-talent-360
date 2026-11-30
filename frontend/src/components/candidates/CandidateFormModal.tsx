import React, { useState } from 'react';
import {
  CandidateListItem,
  CreateCandidatePayload,
  UpdateCandidatePayload,
} from '../../types/candidates';

interface CandidateFormModalProps {
  mode: 'create' | 'edit';
  initialCandidate?: CandidateListItem | null;
  onSaveCreate: (payload: CreateCandidatePayload) => Promise<void>;
  onSaveUpdate: (id: number, payload: UpdateCandidatePayload) => Promise<void>;
  onClose: () => void;
}

export const CandidateFormModal: React.FC<CandidateFormModalProps> = ({
  mode,
  initialCandidate,
  onSaveCreate,
  onSaveUpdate,
  onClose,
}) => {
  const [fullName, setFullName] = useState<string>(initialCandidate?.fullName ?? '');
  const [email, setEmail] = useState<string>(initialCandidate?.email ?? '');
  const [phone, setPhone] = useState<string>(initialCandidate?.phone ?? '');
  const [location, setLocation] = useState<string>(
    initialCandidate?.location ?? 'San José, Costa Rica'
  );
  const [headline, setHeadline] = useState<string>(initialCandidate?.headline ?? '');
  const [skills, setSkills] = useState<string>(initialCandidate?.skills ?? '');
  const [experienceSummary, setExperienceSummary] = useState<string>(
    initialCandidate?.experienceSummary ?? ''
  );
  const [educationSummary, setEducationSummary] = useState<string>(
    initialCandidate?.educationSummary ?? ''
  );
  const [expectedSalary, setExpectedSalary] = useState<string>(
    initialCandidate?.expectedSalary != null ? String(initialCandidate.expectedSalary) : ''
  );
  const [expectedSalaryCurrency, setExpectedSalaryCurrency] = useState<string>(
    initialCandidate?.expectedSalaryCurrency ?? 'CRC'
  );
  const [isAvailable, setIsAvailable] = useState<boolean>(
    initialCandidate?.isAvailable ?? true
  );
  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(
    initialCandidate?.isSyntheticData ?? true
  );

  const [saving, setSaving] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    if (fullName.trim().length < 3) {
      setErrorMsg('El nombre completo del candidato debe tener al menos 3 caracteres.');
      return;
    }
    if (!email.trim().includes('@')) {
      setErrorMsg('Ingrese un correo electrónico válido.');
      return;
    }
    if (skills.trim().length < 3) {
      setErrorMsg('Indique al menos las competencias o habilidades principales del perfil.');
      return;
    }

    const parsedSalary = expectedSalary.trim() !== '' ? Number(expectedSalary) : null;
    if (parsedSalary != null && (Number.isNaN(parsedSalary) || parsedSalary < 0)) {
      setErrorMsg('La expectativa salarial no puede ser un valor negativo.');
      return;
    }

    setSaving(true);
    try {
      if (mode === 'create') {
        await onSaveCreate({
          fullName: fullName.trim(),
          email: email.trim(),
          phone: phone.trim() || undefined,
          location: location.trim() || 'San José, Costa Rica',
          headline: headline.trim() || undefined,
          skills: skills.trim(),
          experienceSummary: experienceSummary.trim() || undefined,
          educationSummary: educationSummary.trim() || undefined,
          expectedSalary: parsedSalary,
          expectedSalaryCurrency,
          isAvailable,
          isSyntheticData,
        });
      } else if (initialCandidate) {
        await onSaveUpdate(initialCandidate.id, {
          fullName: fullName.trim(),
          email: email.trim(),
          phone: phone.trim() || undefined,
          location: location.trim() || 'San José, Costa Rica',
          headline: headline.trim() || undefined,
          skills: skills.trim(),
          experienceSummary: experienceSummary.trim() || undefined,
          educationSummary: educationSummary.trim() || undefined,
          expectedSalary: parsedSalary,
          expectedSalaryCurrency,
          isAvailable,
        });
      }
      onClose();
    } catch (err: any) {
      setErrorMsg(err?.message || 'No fue posible guardar el perfil del candidato en PostgreSQL.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-2xl max-h-[92vh] flex flex-col overflow-hidden">
        {/* Cabecera corporativa */}
        <div className="px-6 py-5 bg-[#090A1A] text-white flex items-start justify-between gap-4 border-b border-slate-800 shrink-0">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider bg-[#6366F1]/25 text-indigo-300 border border-indigo-400/30">
                {mode === 'create'
                  ? 'Registro en Directorio de Talento'
                  : `Edición · ${initialCandidate?.candidateCode}`}
              </span>
              <span className="text-[11px] text-slate-400">
                Sin almacenamiento de documentos sensibles innecesarios
              </span>
            </div>
            <h2 className="text-lg font-bold tracking-tight">
              {mode === 'create'
                ? 'Registrar Nuevo Candidato'
                : `Actualizar Perfil — ${initialCandidate?.fullName}`}
            </h2>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar formulario"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
              {errorMsg}
            </div>
          )}

          {/* Bloque 1: Identificación y Contacto Profesional */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              1. Información General y Disponibilidad
            </h3>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Nombre completo *
                </label>
                <input
                  type="text"
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  placeholder="Ej. Roberto Solís Navarro (Simulado)"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Correo electrónico profesional *
                </label>
                <input
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="roberto.solis.demo@candidatos-sinteticos.example"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Teléfono
                </label>
                <input
                  type="text"
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  placeholder="+506 8800-0000"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Ubicación
                </label>
                <input
                  type="text"
                  value={location}
                  onChange={(e) => setLocation(e.target.value)}
                  placeholder="Heredia, Costa Rica"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Estado de disponibilidad
                </label>
                <select
                  value={isAvailable ? 'true' : 'false'}
                  onChange={(e) => setIsAvailable(e.target.value === 'true')}
                  className="w-full px-3 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  <option value="true">Disponible para procesos</option>
                  <option value="false">No disponible actualmente</option>
                </select>
              </div>
            </div>
          </div>

          {/* Bloque 2: Perfil Profesional, Competencias, Formación y Expectativa Salarial */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              2. Competencias, Experiencia, Formación y Expectativa Salarial
            </h3>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
              <div className="md:col-span-2">
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Titular o especialidad profesional
                </label>
                <input
                  type="text"
                  value={headline}
                  onChange={(e) => setHeadline(e.target.value)}
                  placeholder="Ej. Especialista en Comercio Exterior y Agroexportación"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Expectativa salarial
                </label>
                <div className="flex gap-1.5">
                  <input
                    type="number"
                    min={0}
                    step="any"
                    value={expectedSalary}
                    onChange={(e) => setExpectedSalary(e.target.value)}
                    placeholder="Opcional"
                    className="w-full px-3 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                  <select
                    value={expectedSalaryCurrency}
                    onChange={(e) => setExpectedSalaryCurrency(e.target.value)}
                    className="px-2 py-2.5 rounded-xl border border-slate-200 bg-white text-xs font-semibold text-slate-700"
                  >
                    <option value="CRC">CRC</option>
                    <option value="USD">USD</option>
                  </select>
                </div>
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Habilidades, competencias e idiomas (separados por coma) *
              </label>
              <input
                type="text"
                value={skills}
                onChange={(e) => setSkills(e.target.value)}
                placeholder="Ej. Comercio Internacional, Incoterms 2020, Inglés C1, Logística Aduanera"
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Resumen de experiencia profesional
              </label>
              <textarea
                rows={3}
                value={experienceSummary}
                onChange={(e) => setExperienceSummary(e.target.value)}
                placeholder="Trayectoria relevante, sectores atendidos y logros operativos..."
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Formación académica y certificaciones
              </label>
              <input
                type="text"
                maxLength={340}
                value={educationSummary}
                onChange={(e) => setEducationSummary(e.target.value)}
                placeholder="Ej. Licenciatura en Comercio Internacional, Certificación Aduanera PROCOMER..."
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            {mode === 'create' && (
              <label className="flex items-center gap-2 text-xs text-slate-600 pt-1 cursor-pointer">
                <input
                  type="checkbox"
                  checked={isSyntheticData}
                  onChange={(e) => setIsSyntheticData(e.target.checked)}
                  className="rounded border-slate-300 text-[#6366F1] focus:ring-[#6366F1]"
                />
                <span>
                  Identificar perfil como dato simulado controlado (<code className="font-mono">IsSyntheticData</code>)
                </span>
              </label>
            )}
          </div>

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={onClose}
              disabled={saving}
              className="px-4 py-2.5 rounded-xl border border-slate-200 bg-white text-xs font-semibold text-slate-700 hover:bg-slate-50 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving}
              className="px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 disabled:opacity-50 transition-all"
            >
              {saving
                ? 'Guardando en PostgreSQL...'
                : mode === 'create'
                ? 'Registrar Candidato'
                : 'Guardar Cambios'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
