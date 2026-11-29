import React, { useState } from 'react';
import {
  ClientDetail,
  CreateClientPayload,
  UpdateClientPayload,
} from '../../types/crm';

interface ClientFormModalProps {
  mode: 'create' | 'edit';
  initialClient?: ClientDetail | null;
  suggestedIndustries: string[];
  onSaveCreate: (payload: CreateClientPayload) => Promise<void>;
  onSaveEdit: (id: number, payload: UpdateClientPayload) => Promise<void>;
  onClose: () => void;
}

const DEFAULT_INDUSTRIES = [
  'Hotelería y Turismo',
  'Servicios Financieros',
  'Dispositivos Médicos',
  'Logística y Comercio Exterior',
  'Tecnología y Software',
  'Servicios Corporativos (Shared Services)',
  'Agroindustria',
  'Comercio y Retail',
];

export const ClientFormModal: React.FC<ClientFormModalProps> = ({
  mode,
  initialClient,
  suggestedIndustries,
  onSaveCreate,
  onSaveEdit,
  onClose,
}) => {
  const [name, setName] = useState(initialClient?.name ?? '');
  const [legalName, setLegalName] = useState(initialClient?.legalName ?? '');
  const [taxId, setTaxId] = useState(initialClient?.taxId ?? '');
  const [industry, setIndustry] = useState(initialClient?.industry ?? '');
  const [phone, setPhone] = useState(initialClient?.phone ?? '');
  const [email, setEmail] = useState(initialClient?.email ?? '');
  const [address, setAddress] = useState(initialClient?.address ?? '');
  const [city, setCity] = useState(initialClient?.city ?? 'San José');
  const [country, setCountry] = useState(initialClient?.country ?? 'Costa Rica');
  const [isSyntheticData, setIsSyntheticData] = useState(initialClient?.isSyntheticData ?? true);

  // Contacto inicial opcional al crear cliente
  const [includeInitialContact, setIncludeInitialContact] = useState(mode === 'create');
  const [contactFullName, setContactFullName] = useState('');
  const [contactJobTitle, setContactJobTitle] = useState('');
  const [contactEmail, setContactEmail] = useState('');
  const [contactPhone, setContactPhone] = useState('');

  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const industryOptions = Array.from(new Set([...DEFAULT_INDUSTRIES, ...suggestedIndustries])).sort();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (name.trim().length < 2) {
      setError('El nombre comercial debe contener al menos 2 caracteres.');
      return;
    }
    if (taxId.trim().length < 4) {
      setError('La cédula jurídica / identificación tributaria debe contener al menos 4 caracteres.');
      return;
    }
    if (industry.trim().length < 2) {
      setError('Debe especificar la industria o sector de la empresa.');
      return;
    }

    if (mode === 'create' && includeInitialContact) {
      if (contactFullName.trim().length < 2 || !contactEmail.trim()) {
        setError('Complete el nombre y correo del contacto principal, o desactive la casilla de contacto inicial.');
        return;
      }
    }

    setIsSaving(true);
    try {
      if (mode === 'create') {
        const payload: CreateClientPayload = {
          name: name.trim(),
          legalName: legalName.trim() || undefined,
          taxId: taxId.trim(),
          industry: industry.trim(),
          phone: phone.trim() || undefined,
          email: email.trim() || undefined,
          address: address.trim() || undefined,
          city: city.trim(),
          country: country.trim(),
          isSyntheticData,
          initialContact: includeInitialContact
            ? {
                fullName: contactFullName.trim(),
                jobTitle: contactJobTitle.trim() || undefined,
                email: contactEmail.trim(),
                phone: contactPhone.trim() || undefined,
                isPrimary: true,
                isSyntheticData,
              }
            : undefined,
        };
        await onSaveCreate(payload);
      } else if (initialClient) {
        const payload: UpdateClientPayload = {
          name: name.trim(),
          legalName: legalName.trim() || undefined,
          taxId: taxId.trim(),
          industry: industry.trim(),
          phone: phone.trim() || undefined,
          email: email.trim() || undefined,
          address: address.trim() || undefined,
          city: city.trim(),
          country: country.trim(),
        };
        await onSaveEdit(initialClient.id, payload);
      }
    } catch (err: any) {
      setError(err?.message || 'No fue posible guardar la información del cliente.');
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl max-w-2xl w-full border border-slate-200 overflow-hidden my-6">
        <div className="p-5 bg-[#090A1A] text-white flex items-center justify-between border-b border-slate-800">
          <div>
            <h3 className="font-bold text-base leading-tight">
              {mode === 'create' ? 'Registrar Nueva Empresa Cliente' : `Editar Empresa: ${initialClient?.name}`}
            </h3>
            <p className="text-xs text-slate-400 mt-0.5">
              {mode === 'create'
                ? 'Registro directo en PostgreSQL (tabla clients) con trazabilidad de auditoría'
                : `Código interno: ${initialClient?.clientCode}`}
            </p>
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

        <form onSubmit={handleSubmit} className="p-6 space-y-5 max-h-[80vh] overflow-y-auto">
          {error && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-xs text-rose-700 font-medium flex items-start gap-2.5">
              <span className="font-bold">!</span>
              <span>{error}</span>
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Nombre comercial <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                maxLength={200}
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Ej: Corporación cafetalera Brunca"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Cédula jurídica / Tax ID <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                maxLength={50}
                value={taxId}
                onChange={(e) => setTaxId(e.target.value)}
                placeholder="Ej: 3-101-884422-DEMO"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs font-mono text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div className="sm:col-span-2">
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Razón social legal
              </label>
              <input
                type="text"
                maxLength={250}
                value={legalName}
                onChange={(e) => setLegalName(e.target.value)}
                placeholder="Ej: Inversiones Brunca del Sur S.A. (Ficticia)"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Industria / Sector <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                list="crm-industries-list"
                maxLength={100}
                value={industry}
                onChange={(e) => setIndustry(e.target.value)}
                placeholder="Seleccione o escriba una industria"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
              <datalist id="crm-industries-list">
                {industryOptions.map((ind) => (
                  <option key={ind} value={ind} />
                ))}
              </datalist>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Teléfono corporativo
              </label>
              <input
                type="text"
                maxLength={50}
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                placeholder="Ej: +506 2250-0000"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Correo general de la empresa
              </label>
              <input
                type="email"
                maxLength={150}
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="Ej: talento.demo@empresa.example"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Ciudad / Provincia <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                maxLength={100}
                value={city}
                onChange={(e) => setCity(e.target.value)}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                País <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                maxLength={60}
                value={country}
                onChange={(e) => setCountry(e.target.value)}
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Dirección exacta / Parque empresarial
              </label>
              <input
                type="text"
                maxLength={300}
                value={address}
                onChange={(e) => setAddress(e.target.value)}
                placeholder="Ej: Oficentro Sabana Sur"
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>
          </div>

          {mode === 'create' && (
            <>
              <div className="pt-3 border-t border-slate-100">
                <label className="flex items-center gap-2.5 text-xs font-semibold text-slate-800 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={includeInitialContact}
                    onChange={(e) => setIncludeInitialContact(e.target.checked)}
                    className="rounded border-slate-300 text-[#6366F1] focus:ring-[#6366F1]"
                  />
                  <span>Registrar contacto principal asociado en este mismo paso</span>
                </label>

                {includeInitialContact && (
                  <div className="mt-3 p-4 rounded-xl bg-slate-50 border border-slate-200/80 grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Nombre completo del contacto <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="text"
                        maxLength={150}
                        value={contactFullName}
                        onChange={(e) => setContactFullName(e.target.value)}
                        placeholder="Ej: Irene Mora Castro (Simulado)"
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Cargo / Puesto
                      </label>
                      <input
                        type="text"
                        maxLength={120}
                        value={contactJobTitle}
                        onChange={(e) => setContactJobTitle(e.target.value)}
                        placeholder="Ej: Directora de Talento Humano"
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Correo del contacto <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="email"
                        maxLength={150}
                        value={contactEmail}
                        onChange={(e) => setContactEmail(e.target.value)}
                        placeholder="Ej: imora.demo@empresa.example"
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Teléfono directo
                      </label>
                      <input
                        type="text"
                        maxLength={50}
                        value={contactPhone}
                        onChange={(e) => setContactPhone(e.target.value)}
                        placeholder="Ej: +506 8800-9900"
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 bg-white text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                  </div>
                )}
              </div>

              <div className="p-3 rounded-xl bg-amber-50/70 border border-amber-200/80 flex items-center justify-between gap-3">
                <div>
                  <p className="text-xs font-semibold text-amber-900">Etiquetar como dato simulado (Demostración académica)</p>
                  <p className="text-[11px] text-amber-700">
                    Diferencia claramente los registros ficticios de prueba respecto a datos reales.
                  </p>
                </div>
                <input
                  type="checkbox"
                  checked={isSyntheticData}
                  onChange={(e) => setIsSyntheticData(e.target.checked)}
                  className="w-4 h-4 rounded border-amber-300 text-[#6366F1] focus:ring-[#6366F1]"
                />
              </div>
            </>
          )}

          <div className="pt-3 border-t border-slate-100 flex items-center justify-end gap-3">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50 transition-colors"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={isSaving}
              className="px-5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 disabled:opacity-60 transition-all"
            >
              {isSaving
                ? 'Guardando en PostgreSQL...'
                : mode === 'create'
                ? 'Guardar Empresa Cliente'
                : 'Guardar Cambios'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
