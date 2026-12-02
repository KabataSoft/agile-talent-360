import React, { useState } from 'react';
import {
  ClientContact,
  ClientDetail,
  CreateClientContactPayload,
  UpdateClientContactPayload,
} from '../../types/crm';

interface ClientDetailDrawerProps {
  client: ClientDetail;
  isWriteAuthorized: boolean;
  onRequireWriteAuth: () => void;
  onEditClient: () => void;
  onToggleClientStatus: (nextActive: boolean) => Promise<void>;
  onCreateContact: (payload: CreateClientContactPayload) => Promise<void>;
  onUpdateContact: (contactId: number, payload: UpdateClientContactPayload) => Promise<void>;
  onOpenContract?: (contractId: number) => void;
  onOpenService?: (serviceId: number) => void;
  onClose: () => void;
}

type DetailTab = 'general' | 'contacts' | 'history';

function formatCurrency(amount: number, currency: string): string {
  if (currency === 'USD') {
    return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(amount);
  }
  return `₡${new Intl.NumberFormat('es-CR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount)} CRC`;
}

function formatDateShort(isoDate: string): string {
  try {
    return new Date(isoDate).toLocaleDateString('es-CR', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
    });
  } catch {
    return isoDate;
  }
}

export const ClientDetailDrawer: React.FC<ClientDetailDrawerProps> = ({
  client,
  isWriteAuthorized,
  onRequireWriteAuth,
  onEditClient,
  onToggleClientStatus,
  onCreateContact,
  onUpdateContact,
  onOpenContract,
  onOpenService,
  onClose,
}) => {
  const [activeTab, setActiveTab] = useState<DetailTab>('general');
  const [statusLoading, setStatusLoading] = useState(false);

  // Estado de formulario de contacto (crear o editar)
  const [showContactForm, setShowContactForm] = useState(false);
  const [editingContact, setEditingContact] = useState<ClientContact | null>(null);
  const [fullName, setFullName] = useState('');
  const [jobTitle, setJobTitle] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [isPrimary, setIsPrimary] = useState(false);
  const [isActive, setIsActive] = useState(true);
  const [contactSaving, setContactSaving] = useState(false);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const openNewContactForm = () => {
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    setEditingContact(null);
    setFullName('');
    setJobTitle('');
    setEmail('');
    setPhone('');
    setIsPrimary(client.contacts.filter((c) => c.isActive).length === 0);
    setIsActive(true);
    setFeedback(null);
    setShowContactForm(true);
  };

  const openEditContactForm = (ct: ClientContact) => {
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    setEditingContact(ct);
    setFullName(ct.fullName);
    setJobTitle(ct.jobTitle ?? '');
    setEmail(ct.email);
    setPhone(ct.phone ?? '');
    setIsPrimary(ct.isPrimary);
    setIsActive(ct.isActive);
    setFeedback(null);
    setShowContactForm(true);
  };

  const handleContactSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);

    if (fullName.trim().length < 2) {
      setFeedback({ type: 'error', text: 'El nombre del contacto debe contener al menos 2 caracteres.' });
      return;
    }
    if (!email.trim()) {
      setFeedback({ type: 'error', text: 'El correo electrónico del contacto es obligatorio.' });
      return;
    }

    setContactSaving(true);
    try {
      if (editingContact) {
        await onUpdateContact(editingContact.id, {
          fullName: fullName.trim(),
          jobTitle: jobTitle.trim() || undefined,
          email: email.trim(),
          phone: phone.trim() || undefined,
          isPrimary,
          isActive,
        });
        setFeedback({ type: 'success', text: 'Contacto actualizado correctamente en PostgreSQL.' });
      } else {
        await onCreateContact({
          fullName: fullName.trim(),
          jobTitle: jobTitle.trim() || undefined,
          email: email.trim(),
          phone: phone.trim() || undefined,
          isPrimary,
          isSyntheticData: client.isSyntheticData,
        });
        setFeedback({ type: 'success', text: 'Nuevo contacto registrado y asociado a la empresa.' });
      }
      setShowContactForm(false);
      setEditingContact(null);
    } catch (err: any) {
      setFeedback({ type: 'error', text: err?.message || 'Error al guardar el contacto.' });
    } finally {
      setContactSaving(false);
    }
  };

  const handleStatusToggle = async () => {
    if (!isWriteAuthorized) {
      onRequireWriteAuth();
      return;
    }
    setStatusLoading(true);
    setFeedback(null);
    try {
      await onToggleClientStatus(!client.isActive);
      setFeedback({
        type: 'success',
        text: !client.isActive
          ? 'Empresa cliente reactivada correctamente.'
          : 'Empresa cliente marcada como inactiva.',
      });
    } catch (err: any) {
      setFeedback({ type: 'error', text: err?.message || 'Error al actualizar estado.' });
    } finally {
      setStatusLoading(false);
    }
  };

  const historyTotalCount =
    client.commercialHistory.opportunities.length +
    client.commercialHistory.contracts.length +
    client.commercialHistory.services.length +
    client.commercialHistory.jobPositions.length;

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-[#090A1A]/60 backdrop-blur-sm">
      <div className="bg-white w-full max-w-2xl h-full shadow-2xl border-l border-slate-200 flex flex-col overflow-hidden">
        {/* Cabecera oscura con estilo corporativo */}
        <div className="p-6 bg-[#090A1A] text-white border-b border-slate-800 shrink-0">
          <div className="flex items-start justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-2 mb-1.5">
                <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300 border border-white/10">
                  {client.clientCode}
                </span>
                <span
                  className={`px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                    client.isActive
                      ? 'bg-emerald-500/20 text-emerald-300 border border-emerald-400/30'
                      : 'bg-slate-600/30 text-slate-300 border border-slate-500/30'
                  }`}
                >
                  {client.isActive ? 'Cliente Activo' : 'Inactivo'}
                </span>
                {client.isSyntheticData && (
                  <span className="px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-500/20 text-amber-300 border border-amber-400/30">
                    Dato Simulado
                  </span>
                )}
              </div>

              <h2 className="text-xl font-bold tracking-tight text-white">{client.name}</h2>
              <p className="text-xs text-slate-400 mt-0.5">
                {client.legalName || 'Sin razón social adicional'} · {client.industry}
              </p>
            </div>

            <button
              type="button"
              onClick={onClose}
              className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              aria-label="Cerrar detalle"
            >
              <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>

          {/* Pestañas */}
          <div className="flex items-center gap-2 mt-5">
            <button
              type="button"
              onClick={() => setActiveTab('general')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all ${
                activeTab === 'general'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-300 hover:text-white hover:bg-white/5'
              }`}
            >
              Ficha Corporativa
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('contacts')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
                activeTab === 'contacts'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-300 hover:text-white hover:bg-white/5'
              }`}
            >
              <span>Contactos</span>
              <span className="px-1.5 py-0.2 rounded-full bg-white/15 text-[10px]">
                {client.contacts.length}
              </span>
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('history')}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
                activeTab === 'history'
                  ? 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white shadow-sm'
                  : 'text-slate-300 hover:text-white hover:bg-white/5'
              }`}
            >
              <span>Historial Comercial</span>
              <span className="px-1.5 py-0.2 rounded-full bg-white/15 text-[10px]">
                {historyTotalCount}
              </span>
            </button>
          </div>
        </div>

        {/* Cuerpo desplazable */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {!isWriteAuthorized && <p className="text-xs text-slate-600 bg-slate-100 rounded-xl p-3">Solo lectura · Sin permiso de escritura comercial.</p>}
          {feedback && (
            <div
              className={`p-3.5 rounded-xl border text-xs font-medium flex items-center justify-between ${
                feedback.type === 'success'
                  ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
                  : 'bg-rose-50 border-rose-200 text-rose-700'
              }`}
            >
              <span>{feedback.text}</span>
              <button
                type="button"
                onClick={() => setFeedback(null)}
                className="text-slate-400 hover:text-slate-600 ml-2 font-bold"
              >
                ×
              </button>
            </div>
          )}

          {/* TAB 1: FICHA CORPORATIVA */}
          {activeTab === 'general' && (
            <div className="space-y-4">
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-sm grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
                <div>
                  <span className="text-slate-400 block mb-0.5">Identificación Tributaria (Tax ID)</span>
                  <span className="font-mono font-semibold text-slate-900">{client.taxId}</span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Industria / Sector</span>
                  <span className="font-semibold text-slate-900">{client.industry}</span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Correo Corporativo</span>
                  <span className="font-medium text-slate-800">{client.email || 'No registrado'}</span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Teléfono</span>
                  <span className="font-medium text-slate-800">{client.phone || 'No registrado'}</span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Ubicación</span>
                  <span className="font-medium text-slate-800">
                    {client.city}, {client.country}
                  </span>
                </div>
                <div>
                  <span className="text-slate-400 block mb-0.5">Registro en Sistema (Costa Rica)</span>
                  <span className="font-mono text-[11px] text-slate-700">
                    {formatDateShort(client.createdAtCostaRica)}
                  </span>
                </div>
                <div className="sm:col-span-2">
                  <span className="text-slate-400 block mb-0.5">Dirección Física</span>
                  <span className="font-medium text-slate-800">{client.address || 'Sin dirección registrada'}</span>
                </div>
              </div>

              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-sm flex flex-wrap items-center justify-between gap-3">
                <div>
                  <h4 className="text-xs font-bold text-slate-900">Acciones Administrativas</h4>
                  <p className="text-[11px] text-slate-500 mt-0.5">
                    Toda modificación queda registrada en la bitácora transaccional <code className="font-mono">audit_logs</code>.
                  </p>
                </div>

                <div className="flex items-center gap-2.5">
                  <button
                    type="button"
                    disabled={!isWriteAuthorized}
                    onClick={() => {
                      if (!isWriteAuthorized) {
                        onRequireWriteAuth();
                        return;
                      }
                      onEditClient();
                    }}
                    className="px-3.5 py-2 rounded-xl bg-[#EEF2FF] text-[#4F46E5] hover:bg-indigo-100 text-xs font-semibold transition-colors"
                  >
                    Editar Información
                  </button>

                  <button
                    type="button"
                    disabled={!isWriteAuthorized || statusLoading}
                    onClick={handleStatusToggle}
                    className={`px-3.5 py-2 rounded-xl text-xs font-semibold border transition-colors ${
                      client.isActive
                        ? 'bg-white border-rose-200 text-rose-600 hover:bg-rose-50'
                        : 'bg-emerald-50 border-emerald-200 text-emerald-700 hover:bg-emerald-100'
                    }`}
                  >
                    {statusLoading
                      ? 'Actualizando...'
                      : client.isActive
                      ? 'Desactivar Cliente'
                      : 'Reactivar Cliente'}
                  </button>
                </div>
              </div>
            </div>
          )}

          {/* TAB 2: CONTACTOS ASOCIADOS */}
          {activeTab === 'contacts' && (
            <div className="space-y-4">
              <div className="flex items-center justify-between">
                <div>
                  <h4 className="text-sm font-bold text-slate-900">Contactos de la Cuenta</h4>
                  <p className="text-xs text-slate-500">Personas enlace para oportunidades, entrevistas y contratos</p>
                </div>
                <button
                  type="button"
                  onClick={openNewContactForm}
                  disabled={!isWriteAuthorized}
                  className="px-3.5 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-semibold shadow-sm hover:opacity-95 transition-all"
                >
                  + Agregar Contacto
                </button>
              </div>

              {showContactForm && (
                <form
                  onSubmit={handleContactSubmit}
                  className="bg-white rounded-2xl p-5 border border-indigo-200 shadow-sm space-y-3.5"
                >
                  <div className="flex items-center justify-between">
                    <h5 className="text-xs font-bold text-slate-900">
                      {editingContact ? `Editar Contacto: ${editingContact.fullName}` : 'Nuevo Contacto Corporativo'}
                    </h5>
                    <button
                      type="button"
                      onClick={() => {
                        setShowContactForm(false);
                        setEditingContact(null);
                      }}
                      className="text-xs text-slate-400 hover:text-slate-600"
                    >
                      Cancelar
                    </button>
                  </div>

                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Nombre completo <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="text"
                        required
                        maxLength={150}
                        value={fullName}
                        onChange={(e) => setFullName(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Cargo / Rol
                      </label>
                      <input
                        type="text"
                        maxLength={120}
                        value={jobTitle}
                        onChange={(e) => setJobTitle(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Correo electrónico <span className="text-rose-500">*</span>
                      </label>
                      <input
                        type="email"
                        required
                        maxLength={150}
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-semibold text-slate-700 mb-1">
                        Teléfono
                      </label>
                      <input
                        type="text"
                        maxLength={50}
                        value={phone}
                        onChange={(e) => setPhone(e.target.value)}
                        className="w-full px-3 py-1.5 rounded-lg border border-slate-200 text-xs text-slate-900 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                      />
                    </div>
                  </div>

                  <div className="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-slate-100">
                    <div className="flex items-center gap-4">
                      <label className="flex items-center gap-2 text-xs text-slate-700 cursor-pointer">
                        <input
                          type="checkbox"
                          checked={isPrimary}
                          onChange={(e) => setIsPrimary(e.target.checked)}
                          className="rounded border-slate-300 text-[#6366F1] focus:ring-[#6366F1]"
                        />
                        <span>Contacto principal</span>
                      </label>

                      {editingContact && (
                        <label className="flex items-center gap-2 text-xs text-slate-700 cursor-pointer">
                          <input
                            type="checkbox"
                            checked={isActive}
                            onChange={(e) => setIsActive(e.target.checked)}
                            className="rounded border-slate-300 text-[#6366F1] focus:ring-[#6366F1]"
                          />
                          <span>Contacto activo</span>
                        </label>
                      )}
                    </div>

                    <button
                      type="submit"
                      disabled={!isWriteAuthorized || contactSaving}
                      className="px-4 py-1.5 rounded-xl bg-[#6366F1] hover:bg-[#4F46E5] text-white text-xs font-semibold disabled:opacity-60"
                    >
                      {contactSaving ? 'Guardando...' : editingContact ? 'Actualizar Contacto' : 'Guardar Contacto'}
                    </button>
                  </div>
                </form>
              )}

              {client.contacts.length === 0 ? (
                <div className="bg-white rounded-2xl p-8 border border-slate-100 text-center text-xs text-slate-500">
                  No hay contactos registrados todavía para esta empresa cliente.
                </div>
              ) : (
                <div className="space-y-2.5">
                  {client.contacts.map((ct) => (
                    <div
                      key={ct.id}
                      className={`bg-white rounded-2xl p-4 border shadow-xs flex items-center justify-between gap-4 ${
                        ct.isActive ? 'border-slate-100' : 'border-slate-200 bg-slate-50/70 opacity-75'
                      }`}
                    >
                      <div className="min-w-0">
                        <div className="flex items-center gap-2 flex-wrap">
                          <span className="text-xs font-bold text-slate-900">{ct.fullName}</span>
                          {ct.isPrimary && (
                            <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                              Principal
                            </span>
                          )}
                          {!ct.isActive && (
                            <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-slate-200 text-slate-600">
                              Inactivo
                            </span>
                          )}
                        </div>
                        <p className="text-[11px] text-slate-500 mt-0.5">{ct.jobTitle || 'Contacto corporativo'}</p>
                        <p className="text-[11px] font-mono text-slate-600 mt-1">
                          {ct.email} {ct.phone ? `· ${ct.phone}` : ''}
                        </p>
                      </div>

                      <button
                        type="button"
                        onClick={() => openEditContactForm(ct)}
                        disabled={!isWriteAuthorized}
                        className="px-3 py-1.5 rounded-lg border border-slate-200 text-xs font-semibold text-slate-600 hover:bg-slate-50 shrink-0"
                      >
                        Editar
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          {/* TAB 3: HISTORIAL COMERCIAL REAL DESDE POSTGRESQL */}
          {activeTab === 'history' && (
            <div className="space-y-4">
              {/* Oportunidades */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-3">
                  Oportunidades Comerciales ({client.commercialHistory.opportunities.length})
                </h4>
                {client.commercialHistory.opportunities.length === 0 ? (
                  <p className="text-xs text-slate-400">Sin oportunidades registradas para este cliente.</p>
                ) : (
                  <div className="space-y-2.5">
                    {client.commercialHistory.opportunities.map((opp) => (
                      <div key={opp.id} className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 flex items-center justify-between gap-3 text-xs">
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="font-mono text-[10px] text-slate-400">{opp.opportunityCode}</span>
                            <span className="font-bold text-slate-900">{opp.title}</span>
                          </div>
                          <p className="text-[11px] text-slate-500 mt-0.5">
                            Etapa: <strong>{opp.stage}</strong> ({opp.probability}%) · Estado: {opp.status}
                          </p>
                        </div>
                        <span className="font-bold text-slate-900 whitespace-nowrap">
                          {formatCurrency(opp.estimatedAmount, opp.currency)}
                        </span>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Contratos Comerciales */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-3">
                  Contratos Comerciales ({client.commercialHistory.contracts.length})
                </h4>
                {client.commercialHistory.contracts.length === 0 ? (
                  <p className="text-xs text-slate-400">Sin contratos registrados todavía.</p>
                ) : (
                  <div className="space-y-2.5">
                    {client.commercialHistory.contracts.map((ctr) => (
                      <div key={ctr.id} className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 flex items-center justify-between gap-3 text-xs">
                        <div>
                          <span className="font-mono text-[10px] text-slate-500 block">{ctr.contractNumber}</span>
                          <span className="font-bold text-slate-900">{ctr.title}</span>
                          <span className="block text-[11px] text-emerald-700 font-medium mt-0.5">
                            Estado: {ctr.status} {ctr.isAccepted ? '(Aceptado por cliente)' : ''}
                          </span>
                        </div>
                        <div className="flex items-center gap-2">
                          <span className="font-bold text-slate-900 whitespace-nowrap">
                            {formatCurrency(ctr.agreedAmount, ctr.currency)}
                          </span>
                          {onOpenContract && (
                            <button
                              type="button"
                              onClick={() => onOpenContract(ctr.id)}
                              className="px-2.5 py-1 rounded-lg bg-white border border-slate-200 text-[11px] font-semibold text-[#4F46E5] hover:bg-indigo-50"
                            >
                              Ver →
                            </button>
                          )}
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Servicios Contratados y Ejecución Operativa (Bloque 3B) */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-3">
                  Servicios Contratados y Ejecución Operativa ({client.commercialHistory.services.length})
                </h4>
                {client.commercialHistory.services.length === 0 ? (
                  <p className="text-xs text-slate-400">
                    Sin servicios operativos activados todavía para esta cuenta.
                  </p>
                ) : (
                  <div className="space-y-2.5">
                    {client.commercialHistory.services.map((svc) => (
                      <div
                        key={svc.id}
                        className="p-3 rounded-xl bg-[#EEF2FF]/50 border border-indigo-200/70 flex items-center justify-between gap-3 text-xs"
                      >
                        <div>
                          <div className="flex items-center gap-2 flex-wrap">
                            <span className="font-mono text-[11px] font-bold text-[#4F46E5]">
                              {svc.serviceCode}
                            </span>
                            <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-white border border-indigo-200 text-slate-700">
                              {svc.statusDisplayName || svc.status}
                            </span>
                            {svc.contractNumber && (
                              <span className="font-mono text-[10px] text-emerald-700">
                                {svc.contractNumber}
                              </span>
                            )}
                          </div>
                          <p className="font-bold text-slate-900 mt-0.5">{svc.description}</p>
                          <p className="text-[11px] text-slate-500 mt-0.5">
                            {svc.serviceTypeName}
                            {svc.responsibleName ? ` · Resp.: ${svc.responsibleName}` : ''} · Inicio:{' '}
                            {formatDateShort(svc.startDateCostaRica)}
                          </p>
                        </div>
                        {onOpenService && (
                          <button
                            type="button"
                            onClick={() => onOpenService(svc.id)}
                            className="px-3 py-1.5 rounded-lg bg-white border border-indigo-200 text-[#4F46E5] hover:bg-indigo-100 font-semibold text-[11px] shrink-0"
                          >
                            Ver Servicio →
                          </button>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Vacantes vinculadas */}
              <div className="bg-white rounded-2xl p-5 border border-slate-100 shadow-xs">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-3">
                  Vacantes Solicitadas ({client.commercialHistory.jobPositions.length})
                </h4>
                {client.commercialHistory.jobPositions.length === 0 ? (
                  <p className="text-xs text-slate-400">Sin vacantes registradas para este cliente.</p>
                ) : (
                  <div className="space-y-2.5">
                    {client.commercialHistory.jobPositions.map((vac) => (
                      <div key={vac.id} className="p-3 rounded-xl bg-slate-50 border border-slate-200/70 flex items-center justify-between gap-3 text-xs">
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="font-mono text-[10px] text-slate-500">{vac.jobCode}</span>
                            <span className="font-bold text-slate-900">{vac.title}</span>
                          </div>
                          <p className="text-[11px] text-slate-500 mt-0.5">
                            Prioridad: {vac.priority} · Plazas: {vac.plazasCount} · Apertura: {formatDateShort(vac.openedAtCostaRica)}
                          </p>
                        </div>
                        <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#EEF2FF] text-[#6366F1]">
                          {vac.status}
                        </span>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
