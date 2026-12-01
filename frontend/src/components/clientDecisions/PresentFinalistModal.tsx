import React, { useEffect, useMemo, useState } from 'react';
import {
  ClientCommunicationChannelOption,
  ClientDecisionResponsibleOption,
  FinalistEligibleApplicationOption,
  PresentFinalistPayload,
} from '../../types/clientDecisions';
import {
  formatCostaRicaDateTime,
  parseCostaRicaTimestamp,
} from '../interviews/costaRicaDateFormat';

interface PresentFinalistModalProps {
  eligibleApplications: FinalistEligibleApplicationOption[];
  responsibles: ClientDecisionResponsibleOption[];
  communicationChannels: ClientCommunicationChannelOption[];
  preselectedApplicationId?: number | null;
  defaultOperatorRef?: string;
  onPresent: (payload: PresentFinalistPayload) => Promise<void>;
  onClose: () => void;
}

function getCurrentCostaRicaInput(): string {
  const now = new Date();
  const crMs = now.getTime() - 6 * 60 * 60 * 1000;
  const crDate = new Date(crMs);
  const y = crDate.getUTCFullYear();
  const m = String(crDate.getUTCMonth() + 1).padStart(2, '0');
  const d = String(crDate.getUTCDate()).padStart(2, '0');
  const hh = String(crDate.getUTCHours()).padStart(2, '0');
  const mm = String(crDate.getUTCMinutes()).padStart(2, '0');
  return `${y}-${m}-${d}T${hh}:${mm}`;
}

function getDefaultDeadlineInput(): string {
  const now = new Date();
  // +48 horas hábiles sugeridas para respuesta formal
  const crMs = now.getTime() - 6 * 60 * 60 * 1000 + 48 * 60 * 60 * 1000;
  const crDate = new Date(crMs);
  const y = crDate.getUTCFullYear();
  const m = String(crDate.getUTCMonth() + 1).padStart(2, '0');
  const d = String(crDate.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}T17:00`;
}

export const PresentFinalistModal: React.FC<PresentFinalistModalProps> = ({
  eligibleApplications,
  responsibles,
  communicationChannels,
  preselectedApplicationId,
  defaultOperatorRef,
  onPresent,
  onClose,
}) => {
  const [applicationSearch, setApplicationSearch] = useState('');
  const [onlyAvailableToPresent, setOnlyAvailableToPresent] = useState(true);

  const filteredApplications = useMemo(() => {
    const q = applicationSearch.trim().toLowerCase();
    return eligibleApplications.filter((app) => {
      if (onlyAvailableToPresent && app.hasExistingClientDecision) {
        if (!preselectedApplicationId || app.jobApplicationId !== preselectedApplicationId) {
          return false;
        }
      }
      if (!q) return true;
      return (
        app.candidateFullName.toLowerCase().includes(q) ||
        app.candidateCode.toLowerCase().includes(q) ||
        app.jobCode.toLowerCase().includes(q) ||
        app.jobTitle.toLowerCase().includes(q) ||
        app.clientName.toLowerCase().includes(q) ||
        String(app.jobApplicationId).includes(q)
      );
    });
  }, [eligibleApplications, applicationSearch, onlyAvailableToPresent, preselectedApplicationId]);

  const [jobApplicationId, setJobApplicationId] = useState<string>(() => {
    if (preselectedApplicationId) return String(preselectedApplicationId);
    const firstEligible = eligibleApplications.find(
      (a) => a.isEligibleToPresent && !a.hasExistingClientDecision
    );
    return firstEligible ? String(firstEligible.jobApplicationId) : '';
  });

  const selectedApplication = useMemo(
    () =>
      eligibleApplications.find((a) => String(a.jobApplicationId) === jobApplicationId) || null,
    [eligibleApplications, jobApplicationId]
  );

  const [presentedAt, setPresentedAt] = useState<string>(getCurrentCostaRicaInput);
  const [decisionDeadline, setDecisionDeadline] = useState<string>(getDefaultDeadlineInput);
  const [responsibleCoordinatorName, setResponsibleCoordinatorName] = useState<string>(() => {
    if (selectedApplication?.vacancyResponsibleName) {
      return selectedApplication.vacancyResponsibleName;
    }
    if (responsibles.length > 0) return responsibles[0].fullName;
    return defaultOperatorRef || '';
  });
  const [presentationChannel, setPresentationChannel] = useState<string>(
    communicationChannels[0]?.code || 'CorreoFormal'
  );
  const [presentationSummary, setPresentationSummary] = useState<string>('');
  const [internalNotes, setInternalNotes] = useState<string>('');
  const [nextAction, setNextAction] = useState<string>(
    'Confirmar recepción de expediente y dar seguimiento antes del vencimiento.'
  );
  const [promoteToTernaFinal, setPromoteToTernaFinal] = useState<boolean>(false);
  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(
    selectedApplication?.isSyntheticData ?? false
  );

  const [submitting, setSubmitting] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  useEffect(() => {
    if (selectedApplication) {
      if (selectedApplication.vacancyResponsibleName) {
        setResponsibleCoordinatorName(selectedApplication.vacancyResponsibleName);
      }
      setIsSyntheticData(selectedApplication.isSyntheticData);
      setPromoteToTernaFinal(false);
    }
  }, [selectedApplication?.jobApplicationId]);

  const temporalValidationWarning = useMemo(() => {
    const parsedPresented = parseCostaRicaTimestamp(presentedAt);
    const parsedDeadline = parseCostaRicaTimestamp(decisionDeadline);
    if (!parsedPresented) return 'Indique una fecha y hora válida de presentación.';

    const nowPlusToleranceMs = Date.now() + 60 * 1000;
    if (parsedPresented.getTime() > nowPlusToleranceMs) {
      return 'La fecha efectiva de presentación al cliente no puede ser futura.';
    }

    if (!parsedDeadline) return 'Indique una fecha límite esperada para recibir respuesta.';
    if (parsedDeadline.getTime() <= parsedPresented.getTime()) {
      return 'La fecha límite de respuesta debe ser posterior a la fecha y hora de presentación.';
    }

    return null;
  }, [presentedAt, decisionDeadline]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    if (!selectedApplication) {
      setErrorMsg('Seleccione una postulación válida para presentar como finalista.');
      return;
    }

    if (selectedApplication.hasExistingClientDecision) {
      setErrorMsg(
        `La postulación #${selectedApplication.jobApplicationId} ya cuenta con un seguimiento de decisión activo (${selectedApplication.existingClientDecisionStatus}). Abra ese expediente en lugar de duplicarlo.`
      );
      return;
    }

    if (!selectedApplication.isEligibleToPresent) {
      setErrorMsg(
        selectedApplication.eligibilityReason ||
          'La postulación seleccionada no es elegible para presentación al cliente.'
      );
      return;
    }

    if (selectedApplication.requiresPromotionToTernaFinal && !promoteToTernaFinal) {
      setErrorMsg(
        `La postulación se encuentra en «${selectedApplication.applicationStatusDisplayName}». Debe autorizar explícitamente su transición formal y auditada a «Terna Final» antes de presentar al cliente.`
      );
      return;
    }

    if (temporalValidationWarning) {
      setErrorMsg(temporalValidationWarning);
      return;
    }

    if (!responsibleCoordinatorName.trim()) {
      setErrorMsg('Indique la persona responsable interna de coordinar la presentación.');
      return;
    }

    if (presentationSummary.trim().length < 8) {
      setErrorMsg(
        'Documente un resumen ejecutivo claro de la presentación del candidato finalista (mínimo 8 caracteres).'
      );
      return;
    }

    setSubmitting(true);
    try {
      await onPresent({
        jobApplicationId: selectedApplication.jobApplicationId,
        clientId: selectedApplication.clientId,
        jobPositionId: selectedApplication.jobPositionId,
        candidateId: selectedApplication.candidateId,
        presentedAt,
        decisionDeadline,
        responsibleCoordinatorName: responsibleCoordinatorName.trim(),
        presentationChannel,
        presentationSummary: presentationSummary.trim(),
        internalNotes: internalNotes.trim() || undefined,
        nextAction: nextAction.trim() || undefined,
        promoteApplicationToTernaFinalIfEligible: promoteToTernaFinal,
        isSyntheticData,
      });
      onClose();
    } catch (err: any) {
      setErrorMsg(
        err?.message || 'No fue posible registrar la presentación del candidato finalista.'
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/55 backdrop-blur-xs p-4 overflow-y-auto">
      <div className="bg-white rounded-2xl border border-slate-200 shadow-2xl w-full max-w-3xl my-6 overflow-hidden">
        {/* Header */}
        <div className="px-6 py-4 bg-gradient-to-r from-[#0F172A] via-[#1E293B] to-[#312E81] text-white flex items-start justify-between gap-4">
          <div>
            <div className="flex items-center gap-2">
              <span className="px-2 py-0.5 rounded-full bg-indigo-500/30 border border-indigo-300/30 text-[10px] font-bold uppercase tracking-wider text-indigo-100">
                Presentación Formal a Cliente
              </span>
              <span className="text-[11px] text-slate-300">Horario Costa Rica (UTC-6)</span>
            </div>
            <h2 className="text-lg font-bold mt-1">
              Registrar Presentación de Candidato Finalista
            </h2>
            <p className="text-xs text-slate-300 mt-0.5">
              Documenta el envío de terna o candidato finalista a la empresa cliente e inicia el
              control de plazo de respuesta.
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="text-slate-300 hover:text-white text-sm font-bold px-2 py-1"
          >
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-5 max-h-[82vh] overflow-y-auto">
          {/* Aviso de separación conceptual de etapas */}
          <div className="p-3.5 rounded-xl bg-indigo-50/80 border border-indigo-200/80 text-xs text-indigo-950">
            <span className="font-bold">Criterio operativo RRHH:</span> Presentar un finalista al
            cliente inicia la espera formal de decisión;{' '}
            <span className="font-semibold">
              no equivale a aprobación del cliente ni a contratación
            </span>
            . Se permiten varios finalistas para una misma vacante (uno por postulación).
          </div>

          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-medium">
              {errorMsg}
            </div>
          )}

          {/* Selección de postulación */}
          <div className="space-y-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <label className="block text-xs font-bold text-slate-700">
                1. Postulación del candidato finalista *
              </label>
              <label className="inline-flex items-center gap-1.5 text-[11px] text-slate-600 cursor-pointer">
                <input
                  type="checkbox"
                  checked={onlyAvailableToPresent}
                  onChange={(e) => setOnlyAvailableToPresent(e.target.checked)}
                  className="rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
                />
                Ocultar postulaciones ya presentadas
              </label>
            </div>

            <input
              type="text"
              value={applicationSearch}
              onChange={(e) => setApplicationSearch(e.target.value)}
              placeholder="Filtrar por candidato, código de vacante o empresa cliente..."
              className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
            />

            <select
              value={jobApplicationId}
              onChange={(e) => setJobApplicationId(e.target.value)}
              className="w-full px-3 py-2.5 rounded-xl border border-slate-300 text-xs font-medium bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/40"
              required
            >
              <option value="">Seleccione una postulación...</option>
              {filteredApplications.map((app) => (
                <option key={app.jobApplicationId} value={String(app.jobApplicationId)}>
                  #{app.jobApplicationId} · {app.candidateCode} {app.candidateFullName} →{' '}
                  {app.jobCode} ({app.clientName}) [{app.applicationStatusDisplayName}]
                  {app.hasExistingClientDecision ? ' · YA PRESENTADO' : ''}
                </option>
              ))}
            </select>
          </div>

          {/* Tarjeta de contexto cruzado verificado */}
          {selectedApplication && (
            <div className="p-4 rounded-xl bg-slate-50 border border-slate-200/90 space-y-3">
              <div className="grid grid-cols-1 md:grid-cols-3 gap-3 text-xs">
                <div>
                  <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                    Empresa Cliente Vinculada
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {selectedApplication.clientName}
                  </span>
                  <span className="text-[11px] text-slate-500">
                    {selectedApplication.clientCode}
                    {selectedApplication.clientPrimaryContact
                      ? ` · Contacto: ${selectedApplication.clientPrimaryContact}`
                      : ''}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                    Vacante Relacionada
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    {selectedApplication.jobCode} — {selectedApplication.jobTitle}
                  </span>
                  <span className="text-[11px] text-slate-500">
                    Estado vacante: {selectedApplication.jobStatusDisplayName}
                  </span>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                    Evaluación y Entrevistas
                  </span>
                  <span className="font-bold text-slate-900 block mt-0.5">
                    Etapa: {selectedApplication.applicationStatusDisplayName} (
                    {selectedApplication.stageProgressPercentage}%)
                  </span>
                  <span className="text-[11px] text-slate-600 block">
                    Perfil: {selectedApplication.alignmentDecisionDisplayName} · Entrevistas
                    completadas: {selectedApplication.completedInterviewsCount}/
                    {selectedApplication.interviewsCount} (Favorables:{' '}
                    {selectedApplication.favorableInterviewsCount})
                  </span>
                  {selectedApplication.latestInterviewValidCompletedAtUtc && (
                    <span className="text-[11px] text-emerald-700 font-medium block mt-0.5">
                      Última entrevista válida:{' '}
                      {formatCostaRicaDateTime(
                        selectedApplication.latestInterviewValidCompletedAtUtc
                      )}
                    </span>
                  )}
                </div>
              </div>

              {selectedApplication.hasInterviewWithTemporalAnomaly && (
                <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-[11px] text-amber-900">
                  <span className="font-bold">Aviso de trazabilidad BPM:</span> Esta postulación
                  posee una entrevista con anomalía temporal histórica conocida; dicho registro se
                  conserva para consulta pero no se usa para calcular tiempos observados entrevista
                  → presentación.
                </div>
              )}

              {selectedApplication.hasExistingClientDecision && (
                <div className="p-2.5 rounded-lg bg-rose-50 border border-rose-200 text-[11px] text-rose-800 font-medium">
                  Esta postulación ya tiene un registro de decisión ({' '}
                  {selectedApplication.existingClientDecisionStatus}). El sistema bloquea duplicados
                  activos para la misma postulación.
                </div>
              )}

              {!selectedApplication.isEligibleToPresent &&
                selectedApplication.eligibilityReason && (
                  <div className="p-2.5 rounded-lg bg-rose-50 border border-rose-200 text-[11px] text-rose-800 font-medium">
                    {selectedApplication.eligibilityReason}
                  </div>
                )}

              {selectedApplication.requiresPromotionToTernaFinal &&
                !selectedApplication.hasExistingClientDecision && (
                  <label className="flex items-start gap-2.5 p-3 rounded-xl bg-violet-50 border border-violet-200 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={promoteToTernaFinal}
                      onChange={(e) => setPromoteToTernaFinal(e.target.checked)}
                      className="mt-0.5 rounded border-violet-300 text-violet-600 focus:ring-violet-500"
                    />
                    <span className="text-xs text-violet-950">
                      <span className="font-bold block">
                        Autorizar transición explícita a «Terna Final» (auditada)
                      </span>
                      La postulación está actualmente en «
                      {selectedApplication.applicationStatusDisplayName}». Marque esta casilla para
                      registrar formalmente el paso a «Terna Final» junto con la presentación al
                      cliente.
                    </span>
                  </label>
                )}
            </div>
          )}

          {/* Fechas y responsables */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">
                2. Fecha y hora efectiva de presentación (CR) *
              </label>
              <input
                type="datetime-local"
                value={presentedAt}
                onChange={(e) => setPresentedAt(e.target.value)}
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
                required
              />
              <p className="text-[11px] text-slate-500 mt-1">
                Vista natural: <span className="font-semibold">{formatCostaRicaDateTime(presentedAt)}</span>
              </p>
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">
                3. Fecha límite esperada de respuesta (SLA cliente) *
              </label>
              <input
                type="datetime-local"
                value={decisionDeadline}
                onChange={(e) => setDecisionDeadline(e.target.value)}
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
                required
              />
              <p className="text-[11px] text-slate-500 mt-1">
                Compromiso: <span className="font-semibold">{formatCostaRicaDateTime(decisionDeadline)}</span>
              </p>
            </div>
          </div>

          {temporalValidationWarning && (
            <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-900 text-xs font-medium">
              {temporalValidationWarning}
            </div>
          )}

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">
                4. Responsable interno de coordinación *
              </label>
              <input
                type="text"
                list="client-decision-responsibles-list"
                value={responsibleCoordinatorName}
                onChange={(e) => setResponsibleCoordinatorName(e.target.value)}
                placeholder="Ej. Valeria Méndez Soto"
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
                required
              />
              <datalist id="client-decision-responsibles-list">
                {responsibles.map((r) => (
                  <option key={r.teamMemberId} value={r.fullName}>
                    {r.roleTitle}
                  </option>
                ))}
              </datalist>
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">
                5. Medio de presentación al cliente *
              </label>
              <select
                value={presentationChannel}
                onChange={(e) => setPresentationChannel(e.target.value)}
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
              >
                {communicationChannels.map((ch) => (
                  <option key={ch.code} value={ch.code}>
                    {ch.displayName}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 mb-1">
              6. Resumen ejecutivo de la presentación *
            </label>
            <textarea
              rows={3}
              value={presentationSummary}
              onChange={(e) => setPresentationSummary(e.target.value)}
              placeholder="Ej. Envío de informe comparativo de competencias, pretensiones salariales verificadas y disponibilidad de incorporación."
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
              required
            />
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">
                7. Próxima acción programada
              </label>
              <input
                type="text"
                value={nextAction}
                onChange={(e) => setNextAction(e.target.value)}
                placeholder="Ej. Seguimiento telefónico con gerencia de área"
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
              />
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 mb-1">
                8. Observaciones internas (uso Agile Talent)
              </label>
              <input
                type="text"
                value={internalNotes}
                onChange={(e) => setInternalNotes(e.target.value)}
                placeholder="Notas confidenciales de reclutamiento..."
                className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500/30"
              />
            </div>
          </div>

          <label className="inline-flex items-center gap-2 text-xs text-slate-600 cursor-pointer">
            <input
              type="checkbox"
              checked={isSyntheticData}
              onChange={(e) => setIsSyntheticData(e.target.checked)}
              className="rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
            />
            Identificar registro como dato sintético de demostración académica
          </label>

          {/* Footer */}
          <div className="pt-3 border-t border-slate-200 flex items-center justify-end gap-2.5">
            <button
              type="button"
              onClick={onClose}
              disabled={submitting}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold text-slate-700 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={
                submitting ||
                Boolean(selectedApplication?.hasExistingClientDecision) ||
                Boolean(selectedApplication && !selectedApplication.isEligibleToPresent)
              }
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 disabled:opacity-50"
            >
              {submitting ? 'Registrando presentación...' : 'Confirmar presentación al cliente'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
