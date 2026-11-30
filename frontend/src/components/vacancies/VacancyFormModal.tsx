import React, { useEffect, useMemo, useState } from 'react';
import {
  CreateVacancyPayload,
  UpdateVacancyPayload,
  VacancyFormCatalogs,
  VacancyListItem,
} from '../../types/vacancies';

interface VacancyFormModalProps {
  mode: 'create' | 'edit';
  catalogs: VacancyFormCatalogs;
  initialVacancy?: VacancyListItem | null;
  preselectedServiceId?: number | null;
  onSaveCreate: (payload: CreateVacancyPayload) => Promise<void>;
  onSaveUpdate: (id: number, payload: UpdateVacancyPayload) => Promise<void>;
  onClose: () => void;
}

function todayCostaRicaIsoDate(): string {
  const crNow = new Date(Date.now() - 6 * 60 * 60 * 1000);
  return crNow.toISOString().slice(0, 10);
}

function addDaysIsoDate(baseIsoDate: string, days: number): string {
  const [y, m, d] = baseIsoDate.split('-').map(Number);
  const dt = new Date(Date.UTC(y, (m || 1) - 1, (d || 1) + days));
  return dt.toISOString().slice(0, 10);
}

export const VacancyFormModal: React.FC<VacancyFormModalProps> = ({
  mode,
  catalogs,
  initialVacancy,
  preselectedServiceId,
  onSaveCreate,
  onSaveUpdate,
  onClose,
}) => {
  const activeClients = useMemo(
    () => catalogs.clients.filter((c) => c.isActive),
    [catalogs.clients]
  );

  const defaultService = useMemo(() => {
    if (mode === 'edit' && initialVacancy?.serviceId) {
      return catalogs.services.find((s) => s.id === initialVacancy.serviceId) ?? null;
    }
    if (preselectedServiceId) {
      return (
        catalogs.services.find(
          (s) => s.id === preselectedServiceId && s.eligibleForNewVacancies
        ) ?? null
      );
    }
    return catalogs.services.find((s) => s.eligibleForNewVacancies) ?? null;
  }, [mode, initialVacancy, preselectedServiceId, catalogs.services]);

  const todayIso = todayCostaRicaIsoDate();

  const [clientId, setClientId] = useState<string>(() => {
    if (mode === 'edit' && initialVacancy) return String(initialVacancy.clientId);
    if (defaultService) return String(defaultService.clientId);
    return activeClients[0] ? String(activeClients[0].id) : '';
  });

  const [serviceId, setServiceId] = useState<string>(() => {
    if (mode === 'edit' && initialVacancy) {
      return initialVacancy.serviceId ? String(initialVacancy.serviceId) : '';
    }
    return defaultService ? String(defaultService.id) : '';
  });

  const [responsibleId, setResponsibleId] = useState<string>(() => {
    if (mode === 'edit' && initialVacancy?.responsibleTeamMemberId) {
      return String(initialVacancy.responsibleTeamMemberId);
    }
    if (defaultService?.suggestedResponsibleTeamMemberId) {
      return String(defaultService.suggestedResponsibleTeamMemberId);
    }
    return catalogs.recruiters[0] ? String(catalogs.recruiters[0].teamMemberId) : '';
  });

  const [title, setTitle] = useState<string>(initialVacancy?.title ?? '');
  const [plazasCount, setPlazasCount] = useState<string>(
    String(initialVacancy?.plazasCount ?? 1)
  );
  const [priority, setPriority] = useState<string>(initialVacancy?.priority ?? 'Alta');
  const [initialStatus, setInitialStatus] = useState<string>(
    initialVacancy?.status ?? 'Activa'
  );
  const [openedAt, setOpenedAt] = useState<string>(
    initialVacancy?.openedDateCostaRica ?? todayIso
  );
  const [targetFillDate, setTargetFillDate] = useState<string>(
    initialVacancy?.targetDateCostaRica ?? addDaysIsoDate(todayIso, 21)
  );
  const [location, setLocation] = useState<string>(
    initialVacancy?.location ?? 'San José, Costa Rica'
  );
  const [currency, setCurrency] = useState<string>(initialVacancy?.currency ?? 'CRC');
  const [salaryMin, setSalaryMin] = useState<string>(
    initialVacancy?.salaryMin != null ? String(initialVacancy.salaryMin) : ''
  );
  const [salaryMax, setSalaryMax] = useState<string>(
    initialVacancy?.salaryMax != null ? String(initialVacancy.salaryMax) : ''
  );
  const [description, setDescription] = useState<string>(
    initialVacancy?.description ?? ''
  );
  const [requirements, setRequirements] = useState<string>(
    initialVacancy?.requirements ?? ''
  );
  const [operationalNotes, setOperationalNotes] = useState<string>(
    initialVacancy?.operationalNotes ?? ''
  );
  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(
    initialVacancy?.isSyntheticData ?? true
  );

  const [saving, setSaving] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  // Servicios elegibles filtrados por la empresa cliente seleccionada
  const clientServices = useMemo(() => {
    const parsedClient = Number(clientId);
    if (!parsedClient) return [];
    return catalogs.services.filter(
      (s) =>
        s.clientId === parsedClient &&
        (s.eligibleForNewVacancies ||
          (mode === 'edit' && initialVacancy?.serviceId === s.id))
    );
  }, [catalogs.services, clientId, mode, initialVacancy]);

  useEffect(() => {
    if (mode !== 'create') return;
    const parsedClient = Number(clientId);
    if (!parsedClient) {
      setServiceId('');
      return;
    }
    const matching = catalogs.services.filter(
      (s) => s.clientId === parsedClient && s.eligibleForNewVacancies
    );
    if (!matching.some((s) => String(s.id) === serviceId)) {
      const firstSvc = matching[0];
      setServiceId(firstSvc ? String(firstSvc.id) : '');
      if (firstSvc?.suggestedResponsibleTeamMemberId) {
        setResponsibleId(String(firstSvc.suggestedResponsibleTeamMemberId));
      }
    }
  }, [clientId, catalogs.services, mode, serviceId]);

  const selectedServiceObj = useMemo(
    () => catalogs.services.find((s) => String(s.id) === serviceId) ?? null,
    [catalogs.services, serviceId]
  );

  const isLegacyWithoutService =
    mode === 'edit' &&
    Boolean(initialVacancy?.isBaselineBti29) &&
    !initialVacancy?.serviceId;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    const parsedClient = Number(clientId);
    const parsedService = serviceId ? Number(serviceId) : 0;
    const parsedResp = Number(responsibleId);
    const parsedPlazas = Number(plazasCount);
    const parsedSalMin = salaryMin.trim() !== '' ? Number(salaryMin) : null;
    const parsedSalMax = salaryMax.trim() !== '' ? Number(salaryMax) : null;

    if (mode === 'create' && !parsedClient) {
      setErrorMsg('Seleccione una empresa cliente activa.');
      return;
    }
    if (mode === 'create' && !parsedService) {
      setErrorMsg(
        'Para abrir una nueva vacante operativa, seleccione un servicio contratado activo o en ejecución del cliente.'
      );
      return;
    }
    if (!parsedResp) {
      setErrorMsg('Seleccione un responsable de reclutamiento del equipo.');
      return;
    }
    if (title.trim().length < 4) {
      setErrorMsg('El nombre del puesto debe tener al menos 4 caracteres.');
      return;
    }
    if (!Number.isInteger(parsedPlazas) || parsedPlazas < 1) {
      setErrorMsg('La cantidad de plazas solicitadas debe ser un entero mayor o igual a 1.');
      return;
    }
    if (targetFillDate && openedAt && targetFillDate < openedAt) {
      setErrorMsg(
        'La fecha objetivo de cobertura no puede ser anterior a la fecha de apertura.'
      );
      return;
    }
    if (
      parsedSalMin != null &&
      parsedSalMax != null &&
      parsedSalMax < parsedSalMin
    ) {
      setErrorMsg('El salario máximo referencial no puede ser menor al salario mínimo.');
      return;
    }
    if (description.trim().length < 10) {
      setErrorMsg('La descripción del puesto debe tener al menos 10 caracteres.');
      return;
    }
    if (requirements.trim().length < 10) {
      setErrorMsg('Los requisitos del perfil deben tener al menos 10 caracteres.');
      return;
    }

    setSaving(true);
    try {
      if (mode === 'create') {
        await onSaveCreate({
          clientId: parsedClient,
          serviceId: parsedService,
          responsibleTeamMemberId: parsedResp,
          title: title.trim(),
          description: description.trim(),
          requirements: requirements.trim(),
          operationalNotes: operationalNotes.trim() || undefined,
          location: location.trim() || 'San José, Costa Rica',
          plazasCount: parsedPlazas,
          salaryMin: parsedSalMin,
          salaryMax: parsedSalMax,
          currency,
          priority,
          initialStatus,
          openedAt,
          targetFillDate: targetFillDate || null,
          isSyntheticData,
        });
      } else if (initialVacancy) {
        await onSaveUpdate(initialVacancy.id, {
          serviceId: parsedService > 0 ? parsedService : null,
          responsibleTeamMemberId: parsedResp,
          title: title.trim(),
          description: description.trim(),
          requirements: requirements.trim(),
          operationalNotes: operationalNotes.trim() || undefined,
          location: location.trim() || 'San José, Costa Rica',
          plazasCount: parsedPlazas,
          salaryMin: parsedSalMin,
          salaryMax: parsedSalMax,
          currency,
          priority,
          openedAt,
          targetFillDate: targetFillDate || null,
        });
      }
      onClose();
    } catch (err: any) {
      setErrorMsg(err?.message || 'No fue posible guardar la vacante en PostgreSQL.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-3xl max-h-[92vh] flex flex-col overflow-hidden">
        {/* Cabecera oscura corporativa */}
        <div className="px-6 py-5 bg-[#090A1A] text-white flex items-start justify-between gap-4 border-b border-slate-800 shrink-0">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider bg-[#6366F1]/25 text-indigo-300 border border-indigo-400/30">
                {mode === 'create' ? 'Nueva Vacante Operativa' : `Edición · ${initialVacancy?.jobCode}`}
              </span>
              <span className="text-[11px] text-slate-400">
                Zona horaria: Costa Rica (UTC-6)
              </span>
            </div>
            <h2 className="text-lg font-bold tracking-tight">
              {mode === 'create'
                ? 'Apertura de Vacante vinculada a Servicio Contratado'
                : `Actualizar Vacante — ${initialVacancy?.title}`}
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

        {/* Formulario desplazable */}
        <form onSubmit={handleSubmit} className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
              {errorMsg}
            </div>
          )}

          {/* Bloque 1: Relación Cliente -> Servicio -> Responsable */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              1. Vinculación Empresarial y Responsable de Reclutamiento
            </h3>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Cliente solicitante *
                </label>
                <select
                  value={clientId}
                  onChange={(e) => setClientId(e.target.value)}
                  disabled={mode === 'edit'}
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1] disabled:bg-slate-100 disabled:text-slate-500"
                >
                  <option value="">Seleccione un cliente activo...</option>
                  {(mode === 'create' ? activeClients : catalogs.clients).map((cli) => (
                    <option key={cli.id} value={cli.id}>
                      {cli.clientCode} — {cli.name} ({cli.industry})
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Servicio contratado habilitado {isLegacyWithoutService ? '(Histórico BTI29)' : '*'}
                </label>
                <select
                  value={serviceId}
                  onChange={(e) => {
                    const nextVal = e.target.value;
                    setServiceId(nextVal);
                    const svc = catalogs.services.find((s) => String(s.id) === nextVal);
                    if (svc?.suggestedResponsibleTeamMemberId && mode === 'create') {
                      setResponsibleId(String(svc.suggestedResponsibleTeamMemberId));
                    }
                  }}
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  {isLegacyWithoutService && (
                    <option value="">
                      Conservar registro histórico sin orden asociada (Línea base BTI29)
                    </option>
                  )}
                  {!isLegacyWithoutService && clientServices.length === 0 && (
                    <option value="">
                      Sin servicios Activos / En Ejecución para este cliente
                    </option>
                  )}
                  {clientServices.map((svc) => (
                    <option key={svc.id} value={svc.id}>
                      {svc.serviceCode} · Contrato {svc.contractNumber} ({svc.statusDisplayName})
                    </option>
                  ))}
                </select>
              </div>
            </div>

            {selectedServiceObj ? (
              <div className="p-3 rounded-xl bg-[#EEF2FF]/70 border border-indigo-200/80 text-[11px] text-slate-700 flex flex-wrap items-center justify-between gap-2">
                <span>
                  <strong className="text-[#4F46E5]">Orden vinculada:</strong>{' '}
                  <span className="font-mono font-semibold">{selectedServiceObj.serviceCode}</span> ·
                  Contrato aceptado{' '}
                  <span className="font-mono font-semibold">{selectedServiceObj.contractNumber}</span>{' '}
                  · Catálogo: {selectedServiceObj.catalogName}
                </span>
                <span className="px-2 py-0.5 rounded-full text-[10px] font-semibold bg-emerald-100 text-emerald-800">
                  Habilitado ({selectedServiceObj.status})
                </span>
              </div>
            ) : (
              mode === 'create' && (
                <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-[11px] text-amber-800">
                  El cliente seleccionado no tiene todavía un servicio contratado en estado{' '}
                  <strong>Activo</strong> o <strong>En ejecución</strong>. Primero debe aceptarse su
                  contrato y activarse el servicio en el módulo Servicios Contratados.
                </div>
              )
            )}

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Responsable de reclutamiento (<code className="font-mono">team_members</code>) *
              </label>
              <select
                value={responsibleId}
                onChange={(e) => setResponsibleId(e.target.value)}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              >
                <option value="">Seleccione un responsable activo...</option>
                {catalogs.recruiters.map((rec) => (
                  <option key={rec.teamMemberId} value={rec.teamMemberId}>
                    {rec.fullName} ({rec.roleTitle}) — Carga abierta: {rec.openLoadCount} vacante(s)
                  </option>
                ))}
              </select>
            </div>
          </div>

          {/* Bloque 2: Datos del puesto, plazas, prioridad y fechas */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              2. Definición del Puesto, Prioridad y Plazos
            </h3>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
              <div className="md:col-span-2">
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Nombre del puesto *
                </label>
                <input
                  type="text"
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                  placeholder="Ej. Jefatura de Exportaciones"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Plazas solicitadas *
                </label>
                <input
                  type="number"
                  min={1}
                  max={100}
                  value={plazasCount}
                  onChange={(e) => setPlazasCount(e.target.value)}
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Prioridad *
                </label>
                <select
                  value={priority}
                  onChange={(e) => setPriority(e.target.value)}
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  {catalogs.priorities.map((p) => (
                    <option key={p.code} value={p.code}>
                      {p.displayName}
                    </option>
                  ))}
                </select>
              </div>

              {mode === 'create' ? (
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Estado inicial *
                  </label>
                  <select
                    value={initialStatus}
                    onChange={(e) => setInitialStatus(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    <option value="Activa">Activa</option>
                    <option value="Borrador">Borrador</option>
                    <option value="EnEvaluacion">En evaluación</option>
                  </select>
                </div>
              ) : (
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Estado actual
                  </label>
                  <div className="px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-100 text-xs font-semibold text-slate-700">
                    {initialVacancy?.statusDisplayName}
                  </div>
                </div>
              )}

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Fecha de apertura (CR) *
                </label>
                <input
                  type="date"
                  value={openedAt}
                  onChange={(e) => setOpenedAt(e.target.value)}
                  className="w-full px-3 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Fecha objetivo cobertura
                </label>
                <input
                  type="date"
                  value={targetFillDate}
                  min={openedAt}
                  onChange={(e) => setTargetFillDate(e.target.value)}
                  className="w-full px-3 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
              <div className="md:col-span-2">
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Ubicación del puesto
                </label>
                <input
                  type="text"
                  value={location}
                  onChange={(e) => setLocation(e.target.value)}
                  placeholder="San José, Costa Rica"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Salario mín. ({currency})
                </label>
                <input
                  type="number"
                  min={0}
                  step="any"
                  value={salaryMin}
                  onChange={(e) => setSalaryMin(e.target.value)}
                  placeholder="Opcional"
                  className="w-full px-3 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Salario máx. / Moneda
                </label>
                <div className="flex gap-1.5">
                  <input
                    type="number"
                    min={0}
                    step="any"
                    value={salaryMax}
                    onChange={(e) => setSalaryMax(e.target.value)}
                    placeholder="Opcional"
                    className="w-full px-2.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                  <select
                    value={currency}
                    onChange={(e) => setCurrency(e.target.value)}
                    className="px-2 py-2.5 rounded-xl border border-slate-200 bg-white text-xs font-semibold text-slate-700"
                  >
                    <option value="CRC">CRC</option>
                    <option value="USD">USD</option>
                  </select>
                </div>
              </div>
            </div>
          </div>

          {/* Bloque 3: Descripción, Requisitos y Observaciones Operativas */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              3. Perfil Técnico y Observaciones Operativas
            </h3>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Descripción y responsabilidades del puesto *
              </label>
              <textarea
                rows={3}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="Describa el alcance del cargo, equipo al que reporta y objetivos principales..."
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Requisitos académicos, técnicos e idiomas *
              </label>
              <textarea
                rows={3}
                value={requirements}
                onChange={(e) => setRequirements(e.target.value)}
                placeholder="Formación requerida, años de experiencia, certificaciones, idiomas..."
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Observaciones operativas de reclutamiento (opcional)
              </label>
              <input
                type="text"
                maxLength={220}
                value={operationalNotes}
                onChange={(e) => setOperationalNotes(e.target.value)}
                placeholder="Acuerdos de horario de entrevistas, terna objetivo, observaciones con el cliente..."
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
                  Marcar registro como dato simulado controlado (<code className="font-mono">IsSyntheticData</code>)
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
              disabled={saving || (mode === 'create' && !selectedServiceObj)}
              className="px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 disabled:opacity-50 transition-all"
            >
              {saving
                ? 'Guardando en PostgreSQL...'
                : mode === 'create'
                ? 'Registrar Vacante'
                : 'Guardar Cambios'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
