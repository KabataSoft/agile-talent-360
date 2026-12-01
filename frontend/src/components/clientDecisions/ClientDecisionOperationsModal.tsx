import React, { useMemo, useState } from 'react';
import {
  ClientCommunicationChannelOption,
  ClientDecisionClientOption,
  ClientDecisionListItem,
  ClientDecisionOutcomeOption,
  ClientDecisionResponsibleOption,
  ClientFollowUpActionOption,
  RecordClientDecisionResponsePayload,
  RecordClientFollowUpActionPayload,
  UpdateCommitmentDeadlinePayload,
} from '../../types/clientDecisions';
import {
  formatCostaRicaDateTime,
  formatCostaRicaDateTimeLong,
  parseCostaRicaTimestamp,
} from '../interviews/costaRicaDateFormat';

export type ClientDecisionOperationType = 'decision' | 'deadline' | 'followup';

interface ClientDecisionOperationsModalProps {
  operation: ClientDecisionOperationType;
  decision: ClientDecisionListItem;
  outcomes: ClientDecisionOutcomeOption[];
  communicationChannels: ClientCommunicationChannelOption[];
  followUpActions: ClientFollowUpActionOption[];
  responsibles: ClientDecisionResponsibleOption[];
  clients: ClientDecisionClientOption[];
  defaultOperatorRef?: string;
  onRecordDecision: (id: number, payload: RecordClientDecisionResponsePayload) => Promise<void>;
  onUpdateDeadline: (id: number, payload: UpdateCommitmentDeadlinePayload) => Promise<void>;
  onRecordFollowUp: (id: number, payload: RecordClientFollowUpActionPayload) => Promise<void>;
  onSwitchOperation?: (nextOp: ClientDecisionOperationType) => void;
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

function toCostaRicaInputFromUtc(utcIso?: string | null): string {
  const parsed = parseCostaRicaTimestamp(utcIso);
  if (!parsed) return getCurrentCostaRicaInput();
  const crMs = parsed.getTime() - 6 * 60 * 60 * 1000;
  const crDate = new Date(crMs);
  const y = crDate.getUTCFullYear();
  const m = String(crDate.getUTCMonth() + 1).padStart(2, '0');
  const d = String(crDate.getUTCDate()).padStart(2, '0');
  const hh = String(crDate.getUTCHours()).padStart(2, '0');
  const mm = String(crDate.getUTCMinutes()).padStart(2, '0');
  return `${y}-${m}-${d}T${hh}:${mm}`;
}

export const ClientDecisionOperationsModal: React.FC<ClientDecisionOperationsModalProps> = ({
  operation,
  decision,
  outcomes,
  communicationChannels,
  followUpActions,
  responsibles,
  clients,
  defaultOperatorRef,
  onRecordDecision,
  onUpdateDeadline,
  onRecordFollowUp,
  onSwitchOperation,
  onClose,
}) => {
  const clientContacts = useMemo(() => {
    const cli = clients.find((c) => c.id === decision.clientId);
    return cli?.contacts || [];
  }, [clients, decision.clientId]);

  const defaultResponsible =
    decision.responsibleName || responsibles[0]?.fullName || defaultOperatorRef || '';

  // --- Estado: Registrar Respuesta del Cliente ---
  const selectableOutcomes = useMemo(
    () => outcomes.filter((o) => o.code !== 'Pendiente'),
    [outcomes]
  );
  const [outcomeCode, setOutcomeCode] = useState<string>(() => {
    if (decision.outcomeCode && decision.outcomeCode !== 'Pendiente') {
      return decision.outcomeCode;
    }
    return 'Aceptado';
  });
  const [responseDate, setResponseDate] = useState<string>(() =>
    decision.decisionDateUtc
      ? toCostaRicaInputFromUtc(decision.decisionDateUtc)
      : getCurrentCostaRicaInput()
  );
  const [decidedByContact, setDecidedByContact] = useState<string>(
    decision.decidedByContact || ''
  );
  const [communicationChannel, setCommunicationChannel] = useState<string>(
    decision.responseChannel || decision.presentationChannel || 'CorreoFormal'
  );
  const [reasonOrObservations, setReasonOrObservations] = useState<string>(
    decision.decisionReason || ''
  );
  const [recordedByName, setRecordedByName] = useState<string>(defaultResponsible);
  const [nextStep, setNextStep] = useState<string>(() => {
    if (decision.nextAction) return decision.nextAction;
    return 'Coordinar siguiente paso administrativo con candidato y cliente.';
  });
  const [confirmFormalCorrection, setConfirmFormalCorrection] = useState<boolean>(false);
  const [correctionJustification, setCorrectionJustification] = useState<string>('');
  const [transitionToOfertaPresentada, setTransitionToOfertaPresentada] = useState<boolean>(false);

  // --- Estado: Actualizar Fecha Compromiso ---
  const [newDecisionDeadline, setNewDecisionDeadline] = useState<string>(() =>
    toCostaRicaInputFromUtc(decision.decisionDeadlineUtc)
  );
  const [deadlineResponsibleName, setDeadlineResponsibleName] = useState<string>(defaultResponsible);
  const [deadlineClientContact, setDeadlineClientContact] = useState<string>(
    decision.decidedByContact || ''
  );
  const [deadlineReason, setDeadlineReason] = useState<string>('');
  const [deadlineNextAction, setDeadlineNextAction] = useState<string>(decision.nextAction || '');

  // --- Estado: Registrar Acción de Seguimiento ---
  const [actionTypeCode, setActionTypeCode] = useState<string>(
    followUpActions[0]?.code || 'ContactoCliente'
  );
  const [occurredAt, setOccurredAt] = useState<string>(getCurrentCostaRicaInput);
  const [performedByName, setPerformedByName] = useState<string>(defaultResponsible);
  const [followUpChannel, setFollowUpChannel] = useState<string>('CorreoFormal');
  const [followUpContact, setFollowUpContact] = useState<string>(decision.decidedByContact || '');
  const [followUpNotes, setFollowUpNotes] = useState<string>('');
  const [followUpNewDeadline, setFollowUpNewDeadline] = useState<string>('');
  const [followUpNextAction, setFollowUpNextAction] = useState<string>(decision.nextAction || '');

  const [submitting, setSubmitting] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const selectedOutcomeDef = useMemo(
    () => outcomes.find((o) => o.code === outcomeCode) || null,
    [outcomes, outcomeCode]
  );

  const selectedFollowUpDef = useMemo(
    () => followUpActions.find((a) => a.code === actionTypeCode) || null,
    [followUpActions, actionTypeCode]
  );

  // Coherencia temporal en vivo para el registro de respuesta
  const responseTemporalWarning = useMemo(() => {
    if (operation !== 'decision') return null;
    const parsedPresented = parseCostaRicaTimestamp(decision.presentedAtUtc);
    const parsedResponse = parseCostaRicaTimestamp(responseDate);
    if (!parsedResponse) return 'Indique una fecha y hora efectiva de respuesta válida.';

    if (parsedResponse.getTime() > Date.now() + 60 * 1000) {
      return 'La fecha efectiva de respuesta del cliente no puede ser futura.';
    }
    if (parsedPresented && parsedResponse.getTime() < parsedPresented.getTime()) {
      return `Inconsistencia temporal: la fecha de respuesta (${formatCostaRicaDateTime(
        responseDate
      )}) es anterior a la presentación al cliente (${formatCostaRicaDateTime(
        decision.presentedAtUtc
      )}). Verifique la fecha efectiva comunicada.`;
    }
    return null;
  }, [operation, responseDate, decision.presentedAtUtc]);

  const followUpTemporalWarning = useMemo(() => {
    if (operation !== 'followup') return null;
    const parsedPresented = parseCostaRicaTimestamp(decision.presentedAtUtc);
    const parsedOccurred = parseCostaRicaTimestamp(occurredAt);
    if (!parsedOccurred) return 'Indique cuándo se realizó la acción de seguimiento.';
    if (parsedOccurred.getTime() > Date.now() + 60 * 1000) {
      return 'La fecha de la acción de seguimiento no puede estar en el futuro.';
    }
    if (parsedPresented && parsedOccurred.getTime() < parsedPresented.getTime()) {
      return 'La acción de seguimiento no puede ser anterior a la presentación del finalista.';
    }
    if (selectedFollowUpDef?.allowsNewDeadline && followUpNewDeadline.trim()) {
      const parsedNewDl = parseCostaRicaTimestamp(followUpNewDeadline);
      if (!parsedNewDl || (parsedPresented && parsedNewDl.getTime() <= parsedPresented.getTime())) {
        return 'La nueva fecha de compromiso debe ser posterior a la presentación.';
      }
    }
    return null;
  }, [operation, occurredAt, decision.presentedAtUtc, selectedFollowUpDef, followUpNewDeadline]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    if (operation === 'decision') {
      if (responseTemporalWarning) {
        setErrorMsg(responseTemporalWarning);
        return;
      }
      if (!reasonOrObservations.trim() || reasonOrObservations.trim().length < 5) {
        setErrorMsg('Documente el motivo u observaciones comunicadas por el cliente.');
        return;
      }
      if (!recordedByName.trim()) {
        setErrorMsg('Indique el responsable interno que registra la decisión.');
        return;
      }
      if (!nextStep.trim()) {
        setErrorMsg('Especifique el próximo paso del proceso.');
        return;
      }
      if (decision.isDefinitiveDecision) {
        if (!confirmFormalCorrection || correctionJustification.trim().length < 10) {
          setErrorMsg(
            'Esta postulación ya cuenta con una decisión definitiva registrada. Para rectificarla con trazabilidad debe marcar la confirmación formal y explicar el motivo (mínimo 10 caracteres).'
          );
          return;
        }
      }

      setSubmitting(true);
      try {
        await onRecordDecision(decision.id, {
          outcomeCode,
          responseDate,
          decidedByContact: decidedByContact.trim() || undefined,
          communicationChannel,
          reasonOrObservations: reasonOrObservations.trim(),
          recordedByName: recordedByName.trim(),
          nextStep: nextStep.trim(),
          confirmFormalCorrection: decision.isDefinitiveDecision
            ? confirmFormalCorrection
            : false,
          correctionJustification: decision.isDefinitiveDecision
            ? correctionJustification.trim()
            : undefined,
          transitionApplicationToOfertaPresentada:
            outcomeCode === 'Aceptado' ? transitionToOfertaPresentada : false,
        });
        onClose();
      } catch (err: any) {
        setErrorMsg(err?.message || 'No fue posible registrar la decisión del cliente.');
      } finally {
        setSubmitting(false);
      }
      return;
    }

    if (operation === 'deadline') {
      const parsedPresented = parseCostaRicaTimestamp(decision.presentedAtUtc);
      const parsedNewDl = parseCostaRicaTimestamp(newDecisionDeadline);
      if (!parsedNewDl || (parsedPresented && parsedNewDl.getTime() <= parsedPresented.getTime())) {
        setErrorMsg(
          'La nueva fecha límite de compromiso debe ser posterior a la fecha de presentación.'
        );
        return;
      }
      if (deadlineReason.trim().length < 6) {
        setErrorMsg('Indique el motivo del ajuste en la fecha de compromiso (mínimo 6 caracteres).');
        return;
      }

      setSubmitting(true);
      try {
        await onUpdateDeadline(decision.id, {
          newDecisionDeadline,
          responsibleName: deadlineResponsibleName.trim(),
          reason: deadlineReason.trim(),
          clientContactName: deadlineClientContact.trim() || undefined,
          nextAction: deadlineNextAction.trim() || undefined,
        });
        onClose();
      } catch (err: any) {
        setErrorMsg(err?.message || 'No fue posible actualizar la fecha límite de compromiso.');
      } finally {
        setSubmitting(false);
      }
      return;
    }

    // operation === 'followup'
    if (followUpTemporalWarning) {
      setErrorMsg(followUpTemporalWarning);
      return;
    }
    if (followUpNotes.trim().length < 5) {
      setErrorMsg('Describa el detalle de la acción de seguimiento realizada (mínimo 5 caracteres).');
      return;
    }

    setSubmitting(true);
    try {
      await onRecordFollowUp(decision.id, {
        actionTypeCode,
        occurredAt,
        performedByName: performedByName.trim(),
        communicationChannel: followUpChannel,
        clientContactName: followUpContact.trim() || undefined,
        notes: followUpNotes.trim(),
        newCommitmentDeadline:
          selectedFollowUpDef?.allowsNewDeadline && followUpNewDeadline.trim()
            ? followUpNewDeadline
            : null,
        nextAction: followUpNextAction.trim() || undefined,
      });
      onClose();
    } catch (err: any) {
      setErrorMsg(err?.message || 'No fue posible registrar la acción de seguimiento.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/55 backdrop-blur-xs p-4 overflow-y-auto">
      <div className="bg-white rounded-2xl border border-slate-200 shadow-2xl w-full max-w-2xl my-6 overflow-hidden">
        {/* Header */}
        <div className="px-6 py-4 bg-gradient-to-r from-[#0F172A] via-[#1E293B] to-[#312E81] text-white flex items-start justify-between gap-4">
          <div>
            <div className="flex items-center gap-2">
              <span className="px-2 py-0.5 rounded-full bg-cyan-500/25 border border-cyan-300/30 text-[10px] font-bold uppercase tracking-wider text-cyan-100">
                {decision.decisionCode} · Postulación #{decision.jobApplicationId}
              </span>
              <span className="text-[11px] text-slate-300">{decision.clientName}</span>
            </div>
            <h2 className="text-lg font-bold mt-1">
              {operation === 'decision' && 'Registrar Decisión Formal del Cliente'}
              {operation === 'deadline' && 'Actualizar Fecha Compromiso de Respuesta'}
              {operation === 'followup' && 'Registrar Acción de Seguimiento Auditada'}
            </h2>
            <p className="text-xs text-slate-300 mt-0.5">
              {decision.candidateCode} · {decision.candidateFullName} — {decision.jobCode}{' '}
              {decision.jobTitle}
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

        {/* Selector rápido de operación */}
        {onSwitchOperation && (
          <div className="px-6 pt-3 pb-2 bg-slate-50 border-b border-slate-200 flex flex-wrap gap-2">
            <button
              type="button"
              onClick={() => {
                setErrorMsg(null);
                onSwitchOperation('decision');
              }}
              className={`px-3 py-1.5 rounded-lg text-xs font-bold transition-colors ${
                operation === 'decision'
                  ? 'bg-indigo-600 text-white'
                  : 'bg-white text-slate-600 border border-slate-200 hover:bg-slate-100'
              }`}
            >
              Respuesta del cliente
            </button>
            <button
              type="button"
              onClick={() => {
                setErrorMsg(null);
                onSwitchOperation('followup');
              }}
              className={`px-3 py-1.5 rounded-lg text-xs font-bold transition-colors ${
                operation === 'followup'
                  ? 'bg-indigo-600 text-white'
                  : 'bg-white text-slate-600 border border-slate-200 hover:bg-slate-100'
              }`}
            >
              Acción de seguimiento
            </button>
            {!decision.isDefinitiveDecision && (
              <button
                type="button"
                onClick={() => {
                  setErrorMsg(null);
                  onSwitchOperation('deadline');
                }}
                className={`px-3 py-1.5 rounded-lg text-xs font-bold transition-colors ${
                  operation === 'deadline'
                    ? 'bg-indigo-600 text-white'
                    : 'bg-white text-slate-600 border border-slate-200 hover:bg-slate-100'
                }`}
              >
                Fecha compromiso
              </button>
            )}
          </div>
        )}

        <form onSubmit={handleSubmit} className="p-6 space-y-4 max-h-[80vh] overflow-y-auto">
          {/* Contexto temporal actual */}
          <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
            <div>
              <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                Presentación registrada (CR)
              </span>
              <span className="font-bold text-slate-900 block mt-0.5">
                {formatCostaRicaDateTimeLong(decision.presentedAtUtc)}
              </span>
            </div>
            <div>
              <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                Fecha límite vigente · Estado actual
              </span>
              <span className="font-bold text-slate-900 block mt-0.5">
                {formatCostaRicaDateTime(decision.decisionDeadlineUtc)} ·{' '}
                <span className="text-indigo-700">{decision.outcomeDisplayName}</span>
              </span>
            </div>
          </div>

          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-medium">
              {errorMsg}
            </div>
          )}

          {operation === 'decision' && (
            <>
              {decision.isDefinitiveDecision && (
                <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-300 text-amber-950 text-xs space-y-2">
                  <p className="font-bold">
                    Protección contra sobrescritura silenciosa ({decision.outcomeDisplayName})
                  </p>
                  <p>
                    Esta postulación ya cuenta con una decisión definitiva registrada. Cualquier
                    rectificación quedará respaldada en el historial de auditoría con los valores
                    anteriores.
                  </p>
                  <label className="flex items-center gap-2 font-semibold cursor-pointer">
                    <input
                      type="checkbox"
                      checked={confirmFormalCorrection}
                      onChange={(e) => setConfirmFormalCorrection(e.target.checked)}
                      className="rounded border-amber-400 text-amber-700"
                    />
                    Confirmo que se trata de una rectificación formal documentada
                  </label>
                  <input
                    type="text"
                    value={correctionJustification}
                    onChange={(e) => setCorrectionJustification(e.target.value)}
                    placeholder="Motivo auditable de la rectificación (obligatorio)..."
                    className="w-full px-3 py-2 rounded-lg border border-amber-300 bg-white text-xs"
                  />
                </div>
              )}

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Resultado comunicado por el cliente *
                  </label>
                  <select
                    value={outcomeCode}
                    onChange={(e) => setOutcomeCode(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs font-semibold bg-white"
                  >
                    {selectableOutcomes.map((o) => (
                      <option key={o.code} value={o.code}>
                        {o.displayName}
                      </option>
                    ))}
                  </select>
                  {selectedOutcomeDef && (
                    <p className="text-[11px] text-slate-500 mt-1">{selectedOutcomeDef.guidance}</p>
                  )}
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Fecha y hora efectiva de respuesta (CR) *
                  </label>
                  <input
                    type="datetime-local"
                    value={responseDate}
                    onChange={(e) => setResponseDate(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                  <p className="text-[11px] text-slate-500 mt-1">
                    Vista natural:{' '}
                    <span className="font-semibold">{formatCostaRicaDateTime(responseDate)}</span>
                  </p>
                </div>
              </div>

              {responseTemporalWarning && (
                <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-900 text-xs font-medium">
                  {responseTemporalWarning}
                </div>
              )}

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Representante del cliente que comunicó la decisión
                  </label>
                  <input
                    type="text"
                    list="client-contacts-datalist"
                    value={decidedByContact}
                    onChange={(e) => setDecidedByContact(e.target.value)}
                    placeholder="Dejar en blanco si aún no se especificó nombre"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  />
                  <datalist id="client-contacts-datalist">
                    {clientContacts.map((contact, idx) => (
                      <option key={idx} value={contact} />
                    ))}
                  </datalist>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Medio de comunicación *
                  </label>
                  <select
                    value={communicationChannel}
                    onChange={(e) => setCommunicationChannel(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs bg-white"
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
                  Motivo u observaciones de la decisión *
                </label>
                <textarea
                  rows={3}
                  value={reasonOrObservations}
                  onChange={(e) => setReasonOrObservations(e.target.value)}
                  placeholder="Detalle los argumentos recibidos del cliente, condiciones solicitadas o motivo de rechazo..."
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  required
                />
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Responsable interno que registra *
                  </label>
                  <input
                    type="text"
                    list="decision-responsibles-datalist"
                    value={recordedByName}
                    onChange={(e) => setRecordedByName(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                  <datalist id="decision-responsibles-datalist">
                    {responsibles.map((r) => (
                      <option key={r.teamMemberId} value={r.fullName} />
                    ))}
                  </datalist>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Próximo paso del proceso *
                  </label>
                  <input
                    type="text"
                    value={nextStep}
                    onChange={(e) => setNextStep(e.target.value)}
                    placeholder="Ej. Preparar carta oferta salarial / Retroalimentar candidato"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                </div>
              </div>

              {outcomeCode === 'Aceptado' && (
                <div className="p-3.5 rounded-xl bg-emerald-50/80 border border-emerald-200 space-y-2 text-xs text-emerald-950">
                  <p>
                    <span className="font-bold">Separación de actos formales:</span> Registrar al
                    candidato como <span className="font-semibold">Aprobado / seleccionado</span>{' '}
                    documenta la conformidad del cliente, pero{' '}
                    <span className="font-semibold">
                      no cierra automáticamente la vacante ni registra la contratación final
                    </span>
                    .
                  </p>
                  {decision.applicationStatus === 'TernaFinal' && (
                    <label className="flex items-center gap-2 font-semibold cursor-pointer pt-1">
                      <input
                        type="checkbox"
                        checked={transitionToOfertaPresentada}
                        onChange={(e) => setTransitionToOfertaPresentada(e.target.checked)}
                        className="rounded border-emerald-400 text-emerald-700"
                      />
                      Avanzar explícitamente la postulación a «Oferta Presentada» (con historial
                      auditado)
                    </label>
                  )}
                </div>
              )}
            </>
          )}

          {operation === 'deadline' && (
            <>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Nueva fecha límite de compromiso (CR) *
                  </label>
                  <input
                    type="datetime-local"
                    value={newDecisionDeadline}
                    onChange={(e) => setNewDecisionDeadline(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                  <p className="text-[11px] text-slate-500 mt-1">
                    Nuevo plazo:{' '}
                    <span className="font-semibold">
                      {formatCostaRicaDateTime(newDecisionDeadline)}
                    </span>
                  </p>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Responsable interno *
                  </label>
                  <input
                    type="text"
                    value={deadlineResponsibleName}
                    onChange={(e) => setDeadlineResponsibleName(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Contacto del cliente que solicitó ampliación
                  </label>
                  <input
                    type="text"
                    value={deadlineClientContact}
                    onChange={(e) => setDeadlineClientContact(e.target.value)}
                    placeholder="Opcional"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Próxima acción de seguimiento
                  </label>
                  <input
                    type="text"
                    value={deadlineNextAction}
                    onChange={(e) => setDeadlineNextAction(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">
                  Justificación del nuevo compromiso *
                </label>
                <textarea
                  rows={3}
                  value={deadlineReason}
                  onChange={(e) => setDeadlineReason(e.target.value)}
                  placeholder="Ej. Gerencia regional solicitó 48 horas adicionales por cierre contable."
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  required
                />
              </div>
            </>
          )}

          {operation === 'followup' && (
            <>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Tipo de acción de seguimiento *
                  </label>
                  <select
                    value={actionTypeCode}
                    onChange={(e) => setActionTypeCode(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs bg-white font-semibold"
                  >
                    {followUpActions.map((act) => (
                      <option key={act.code} value={act.code}>
                        {act.displayName}
                      </option>
                    ))}
                  </select>
                  {selectedFollowUpDef && (
                    <p className="text-[11px] text-slate-500 mt-1">
                      {selectedFollowUpDef.guidance}
                    </p>
                  )}
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Fecha y hora de la gestión (CR) *
                  </label>
                  <input
                    type="datetime-local"
                    value={occurredAt}
                    onChange={(e) => setOccurredAt(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                </div>
              </div>

              {followUpTemporalWarning && (
                <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-900 text-xs font-medium">
                  {followUpTemporalWarning}
                </div>
              )}

              <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Realizado por *
                  </label>
                  <input
                    type="text"
                    value={performedByName}
                    onChange={(e) => setPerformedByName(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                    required
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Medio</label>
                  <select
                    value={followUpChannel}
                    onChange={(e) => setFollowUpChannel(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs bg-white"
                  >
                    {communicationChannels.map((ch) => (
                      <option key={ch.code} value={ch.code}>
                        {ch.displayName}
                      </option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Interlocutor cliente
                  </label>
                  <input
                    type="text"
                    value={followUpContact}
                    onChange={(e) => setFollowUpContact(e.target.value)}
                    placeholder="Opcional"
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  />
                </div>
              </div>

              {selectedFollowUpDef?.allowsNewDeadline && !decision.isDefinitiveDecision && (
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">
                    Nueva fecha compromiso acordada (opcional, actualiza SLA)
                  </label>
                  <input
                    type="datetime-local"
                    value={followUpNewDeadline}
                    onChange={(e) => setFollowUpNewDeadline(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  />
                </div>
              )}

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">
                  Detalle de la gestión realizada *
                </label>
                <textarea
                  rows={3}
                  value={followUpNotes}
                  onChange={(e) => setFollowUpNotes(e.target.value)}
                  placeholder="Documente acuerdos, recordatorios efectuados o requerimientos adicionales..."
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                  required
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">
                  Próxima acción prevista
                </label>
                <input
                  type="text"
                  value={followUpNextAction}
                  onChange={(e) => setFollowUpNextAction(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs"
                />
              </div>
            </>
          )}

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
              disabled={submitting}
              className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 disabled:opacity-50"
            >
              {submitting ? 'Guardando en PostgreSQL...' : 'Guardar y auditar'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
