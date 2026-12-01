import React, { useMemo, useState } from 'react';
import {
  CancelInterviewPayload,
  InterviewCatalogCodeLabel,
  InterviewerOption,
  InterviewListItem,
  RecordInterviewResultPayload,
  RescheduleInterviewPayload,
} from '../../types/interviews';
import {
  formatCostaRicaDateTime,
  formatCostaRicaDateTimeLong,
  INTERVIEW_EARLY_COMPLETION_TOLERANCE_MINUTES,
  parseCostaRicaTimestamp,
} from './costaRicaDateFormat';

export type InterviewOperationType = 'reschedule' | 'cancel' | 'result';

interface InterviewOperationsModalProps {
  operation: InterviewOperationType;
  interview: InterviewListItem;
  interviewers: InterviewerOption[];
  modalities: InterviewCatalogCodeLabel[];
  resultOutcomes: InterviewCatalogCodeLabel[];
  cancellationOutcomes: InterviewCatalogCodeLabel[];
  onReschedule: (id: number, payload: RescheduleInterviewPayload) => Promise<void>;
  onCancel: (id: number, payload: CancelInterviewPayload) => Promise<void>;
  onRecordResult: (id: number, payload: RecordInterviewResultPayload) => Promise<void>;
  onSwitchOperation?: (nextOperation: InterviewOperationType) => void;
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

export const InterviewOperationsModal: React.FC<InterviewOperationsModalProps> = ({
  operation,
  interview,
  interviewers,
  modalities,
  resultOutcomes,
  cancellationOutcomes,
  onReschedule,
  onCancel,
  onRecordResult,
  onSwitchOperation,
  onClose,
}) => {
  const activeInterviewers = useMemo(
    () => interviewers.filter((i) => i.isActiveTeamMember && i.teamMemberId),
    [interviewers]
  );

  // Reschedule state
  const [newScheduledAt, setNewScheduledAt] = useState<string>(
    interview.scheduledInputLocalCr || getCurrentCostaRicaInput()
  );
  const [rescheduleInterviewerId, setRescheduleInterviewerId] = useState<string>(
    interview.interviewerTeamMemberId ? String(interview.interviewerTeamMemberId) : ''
  );
  const [rescheduleModality, setRescheduleModality] = useState<string>(
    interview.modality || 'Virtual'
  );
  const [rescheduleLocation, setRescheduleLocation] = useState<string>(
    interview.locationOrLinkDetail || ''
  );
  const [rescheduleReason, setRescheduleReason] = useState<string>('');

  // Cancel / No-show state
  const [cancellationType, setCancellationType] = useState<string>(
    cancellationOutcomes[0]?.code || 'CanceladaOperativamente'
  );
  const [cancellationReason, setCancellationReason] = useState<string>('');

  // Result state (human manual evaluation)
  const completedResultOutcomes = useMemo(
    () => resultOutcomes.filter((r) => r.code !== 'AusenciaCandidato'),
    [resultOutcomes]
  );
  const [resultOutcome, setResultOutcome] = useState<string>(
    completedResultOutcomes[0]?.code || 'Favorable'
  );
  const [completedAtInput, setCompletedAtInput] = useState<string>(getCurrentCostaRicaInput());
  const [recordedByTeamMemberId, setRecordedByTeamMemberId] = useState<string>(
    interview.interviewerTeamMemberId
      ? String(interview.interviewerTeamMemberId)
      : activeInterviewers[0]?.teamMemberId
      ? String(activeInterviewers[0].teamMemberId)
      : ''
  );
  const [manualEvaluation, setManualEvaluation] = useState<string>(
    interview.manualEvaluation || ''
  );
  const [reviewedCompetencies, setReviewedCompetencies] = useState<string>(
    interview.reviewedCompetencies || ''
  );
  const [feedbackNotes, setFeedbackNotes] = useState<string>(interview.feedbackNotes || '');
  const [suggestedNextStep, setSuggestedNextStep] = useState<string>(
    interview.suggestedNextStep || ''
  );

  const [saving, setSaving] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const resultTemporalValidation = useMemo(() => {
    const scheduledDate = parseCostaRicaTimestamp(interview.scheduledAtCostaRica);
    const earliestAllowedDate =
      parseCostaRicaTimestamp(interview.earliestAllowedCompletionCostaRica) ??
      (scheduledDate
        ? new Date(
            scheduledDate.getTime() - INTERVIEW_EARLY_COMPLETION_TOLERANCE_MINUTES * 60 * 1000
          )
        : null);
    const selectedDate = parseCostaRicaTimestamp(completedAtInput);
    const createdDate = parseCostaRicaTimestamp(interview.createdAtCostaRica);
    const nowMs = Date.now();

    const scheduledFormattedLong = formatCostaRicaDateTimeLong(interview.scheduledAtCostaRica);
    const scheduledFormattedShort = formatCostaRicaDateTime(interview.scheduledAtCostaRica);
    const earliestFormatted = earliestAllowedDate
      ? formatCostaRicaDateTime(earliestAllowedDate.toISOString())
      : scheduledFormattedShort;

    if (!completedAtInput || !selectedDate) {
      return {
        isValid: false,
        requiresRescheduleFirst: false,
        scheduledFormattedLong,
        earliestFormatted,
        warningMessage: 'Indique la fecha y hora efectiva de realización en horario de Costa Rica.',
      };
    }

    if (selectedDate.getTime() > nowMs + 60_000) {
      return {
        isValid: false,
        requiresRescheduleFirst: false,
        scheduledFormattedLong,
        earliestFormatted,
        warningMessage: `La fecha efectiva seleccionada (${formatCostaRicaDateTime(
          completedAtInput
        )} CR) se ubica en el futuro. Solo se pueden registrar entrevistas que ya ocurrieron.`,
      };
    }

    if (earliestAllowedDate && selectedDate.getTime() < earliestAllowedDate.getTime()) {
      const slotStillInFuture = earliestAllowedDate.getTime() > nowMs;
      return {
        isValid: false,
        requiresRescheduleFirst: true,
        scheduledFormattedLong,
        earliestFormatted,
        warningMessage: slotStillInFuture
          ? `Esta entrevista está programada para el ${scheduledFormattedLong} (CR) y aún no alcanza su ventana permitida de realización (a partir de ${earliestFormatted} CR, con tolerancia máxima de ${INTERVIEW_EARLY_COMPLETION_TOLERANCE_MINUTES} minutos). Si la sesión se adelantó a otra fecha u hora, primero debe reprogramar formalmente la entrevista con motivo auditado.`
          : `La fecha efectiva indicada (${formatCostaRicaDateTime(
              completedAtInput
            )} CR) es anterior al horario permitido (${earliestFormatted} CR, hasta ${INTERVIEW_EARLY_COMPLETION_TOLERANCE_MINUTES} minutos antes de la cita programada del ${scheduledFormattedShort} CR). Si la entrevista se adelantó de horario, primero debe reprogramarla formalmente.`,
      };
    }

    if (!interview.isBaselineSeed && createdDate) {
      const createdFloorMs = Math.floor(createdDate.getTime() / 60_000) * 60_000;
      if (selectedDate.getTime() < createdFloorMs) {
        return {
          isValid: false,
          requiresRescheduleFirst: false,
          scheduledFormattedLong,
          earliestFormatted,
          warningMessage: `La fecha efectiva (${formatCostaRicaDateTime(
            completedAtInput
          )} CR) no puede ser anterior al registro de la entrevista en el sistema (${formatCostaRicaDateTime(
            interview.createdAtCostaRica
          )} CR) para evitar intervalos BPM inconsistentes.`,
        };
      }
    }

    return {
      isValid: true,
      requiresRescheduleFirst: false,
      scheduledFormattedLong,
      earliestFormatted,
      warningMessage: null as string | null,
    };
  }, [
    completedAtInput,
    interview.createdAtCostaRica,
    interview.earliestAllowedCompletionCostaRica,
    interview.isBaselineSeed,
    interview.scheduledAtCostaRica,
  ]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);
    setSaving(true);

    try {
      if (operation === 'reschedule') {
        if (!newScheduledAt) {
          throw new Error('Debe indicar la nueva fecha y hora de la entrevista.');
        }
        if (rescheduleReason.trim().length < 5) {
          throw new Error(
            'El motivo de reprogramación debe tener al menos 5 caracteres para preservar la trazabilidad.'
          );
        }
        await onReschedule(interview.id, {
          newScheduledAt,
          interviewerTeamMemberId: rescheduleInterviewerId
            ? Number(rescheduleInterviewerId)
            : undefined,
          modality: rescheduleModality,
          locationOrLinkDetail: rescheduleLocation.trim() || undefined,
          reason: rescheduleReason.trim(),
        });
      } else if (operation === 'cancel') {
        if (cancellationReason.trim().length < 5) {
          throw new Error(
            'Debe registrar el motivo de cancelación o inasistencia (mínimo 5 caracteres).'
          );
        }
        await onCancel(interview.id, {
          cancellationType,
          cancellationReason: cancellationReason.trim(),
        });
      } else {
        if (!resultTemporalValidation.isValid && resultTemporalValidation.warningMessage) {
          throw new Error(resultTemporalValidation.warningMessage);
        }
        if (feedbackNotes.trim().length < 8) {
          throw new Error(
            'Registre las observaciones detalladas de la entrevista realizada (mínimo 8 caracteres).'
          );
        }
        await onRecordResult(interview.id, {
          resultOutcome,
          completedAt: completedAtInput || undefined,
          recordedByTeamMemberId: recordedByTeamMemberId
            ? Number(recordedByTeamMemberId)
            : undefined,
          manualEvaluation: manualEvaluation.trim() || undefined,
          reviewedCompetencies: reviewedCompetencies.trim() || undefined,
          feedbackNotes: feedbackNotes.trim(),
          suggestedNextStep: suggestedNextStep.trim() || undefined,
        });
      }

      onClose();
    } catch (err: any) {
      setErrorMsg(err?.message || 'No fue posible ejecutar la operación en PostgreSQL.');
    } finally {
      setSaving(false);
    }
  };

  const titleByOperation: Record<InterviewOperationType, string> = {
    reschedule: 'Reprogramar Entrevista con Trazabilidad',
    cancel: 'Cancelar Entrevista o Registrar «No asistió»',
    result: 'Registrar Entrevista Realizada y Evaluación Humana',
  };

  const badgeByOperation: Record<InterviewOperationType, string> = {
    reschedule: 'Control de Reprogramación · Bitácora Auditada',
    cancel: 'Cierre Operativo / Incumplimiento de Asistencia',
    result: 'Valoración Humana Manual · Sin Calificación Automática IA',
  };

  return (
    <div className="fixed inset-0 z-[65] flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-2xl max-h-[92vh] flex flex-col overflow-hidden">
        <div className="px-6 py-5 bg-[#090A1A] text-white flex items-start justify-between gap-4 border-b border-slate-800 shrink-0">
          <div>
            <span className="px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider bg-[#6366F1]/25 text-indigo-300 border border-indigo-400/30">
              {badgeByOperation[operation]}
            </span>
            <h2 className="text-lg font-bold tracking-tight mt-1">
              {titleByOperation[operation]}
            </h2>
            <p className="text-xs text-slate-400 mt-0.5">
              Ronda #{interview.roundNumber} · {interview.candidateFullName} →{' '}
              {interview.jobCode} {interview.jobTitle} ({interview.clientName})
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar modal"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 overflow-y-auto space-y-4 text-xs">
          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 font-medium">
              {errorMsg}
            </div>
          )}

          {operation === 'reschedule' && (
            <>
              <div className="p-3.5 rounded-xl bg-amber-50/80 border border-amber-200 text-amber-900">
                <p className="font-bold">Cita anterior registrada (Costa Rica · UTC-6):</p>
                <p className="mt-0.5">
                  {formatCostaRicaDateTimeLong(interview.scheduledAtCostaRica)} · Responsable:{' '}
                  {interview.interviewerName} ·{' '}
                  {interview.modalityOrLocation || interview.modalityDisplayName}
                </p>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block font-bold text-slate-700 mb-1">
                    Nueva fecha y hora (Costa Rica · UTC-6) *
                  </label>
                  <input
                    type="datetime-local"
                    value={newScheduledAt}
                    onChange={(e) => setNewScheduledAt(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 font-mono text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>

                <div>
                  <label className="block font-bold text-slate-700 mb-1">
                    Responsable / Entrevistador
                  </label>
                  <select
                    value={rescheduleInterviewerId}
                    onChange={(e) => setRescheduleInterviewerId(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    <option value="">
                      Conservar entrevistador actual ({interview.interviewerName})
                    </option>
                    {activeInterviewers.map((m) => (
                      <option key={m.teamMemberId!} value={m.teamMemberId!}>
                        {m.fullName} — {m.roleTitle}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
                <div>
                  <label className="block font-bold text-slate-700 mb-1">Modalidad</label>
                  <select
                    value={rescheduleModality}
                    onChange={(e) => setRescheduleModality(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    {modalities.map((m) => (
                      <option key={m.code} value={m.code}>
                        {m.displayName}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="sm:col-span-2">
                  <label className="block font-bold text-slate-700 mb-1">
                    Sala o referencia de sesión (opcional)
                  </label>
                  <input
                    type="text"
                    value={rescheduleLocation}
                    onChange={(e) => setRescheduleLocation(e.target.value)}
                    maxLength={220}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>
              </div>

              <div>
                <label className="block font-bold text-slate-700 mb-1">
                  Motivo obligatorio de reprogramación *
                </label>
                <textarea
                  rows={3}
                  value={rescheduleReason}
                  onChange={(e) => setRescheduleReason(e.target.value)}
                  maxLength={500}
                  placeholder="Ej. Solicitud del candidato por compromiso laboral previo; se conserva trazabilidad en audit_logs."
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>
            </>
          )}

          {operation === 'cancel' && (
            <>
              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-slate-700">
                Seleccione si se trata de una <strong>cancelación acordada</strong> o de un evento
                de <strong>«No asistió»</strong> (ausencia del candidato a la cita programada). La
                operación queda auditada y bloquea que una entrevista cancelada se marque como
                realizada sin autorización.
              </div>

              <div>
                <label className="block font-bold text-slate-700 mb-1">
                  Clasificación del evento *
                </label>
                <select
                  value={cancellationType}
                  onChange={(e) => setCancellationType(e.target.value)}
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 font-semibold focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                >
                  {cancellationOutcomes.map((c) => (
                    <option key={c.code} value={c.code}>
                      {c.displayName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block font-bold text-slate-700 mb-1">
                  Motivo detallado de cancelación o inasistencia *
                </label>
                <textarea
                  rows={4}
                  value={cancellationReason}
                  onChange={(e) => setCancellationReason(e.target.value)}
                  maxLength={500}
                  placeholder="Describa de forma clara y verificable la causa de cancelación o inasistencia..."
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>
            </>
          )}

          {operation === 'result' && (
            <>
              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-slate-800 space-y-1">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">
                    Cita programada vigente (Horario Costa Rica · UTC-6)
                  </span>
                  <span className="px-2 py-0.5 rounded-full bg-[#EEF2FF] text-[#4F46E5] font-semibold text-[10px] border border-indigo-200">
                    Tolerancia operativa: hasta {INTERVIEW_EARLY_COMPLETION_TOLERANCE_MINUTES} min antes
                  </span>
                </div>
                <p className="text-sm font-bold text-slate-900">
                  {resultTemporalValidation.scheduledFormattedLong}
                </p>
                <p className="text-[11px] text-slate-500">
                  Responsable: <strong className="text-slate-700">{interview.interviewerName}</strong>{' '}
                  · Modalidad: <strong className="text-slate-700">{interview.modalityDisplayName}</strong>{' '}
                  · Habilitada desde: <strong>{resultTemporalValidation.earliestFormatted} (CR)</strong>
                </p>
              </div>

              {!resultTemporalValidation.isValid && resultTemporalValidation.warningMessage && (
                <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-300 text-amber-950 space-y-2.5">
                  <div className="flex items-start gap-2">
                    <span className="font-extrabold text-amber-700 text-sm leading-none mt-0.5">
                      ⚠
                    </span>
                    <div className="space-y-1">
                      <p className="font-bold text-amber-900">
                        Horario de realización fuera de la ventana permitida
                      </p>
                      <p className="leading-relaxed text-amber-900/95">
                        {resultTemporalValidation.warningMessage}
                      </p>
                    </div>
                  </div>
                  {resultTemporalValidation.requiresRescheduleFirst && onSwitchOperation && (
                    <div className="pt-1 flex justify-end">
                      <button
                        type="button"
                        onClick={() => {
                          setErrorMsg(null);
                          onSwitchOperation('reschedule');
                        }}
                        className="px-3.5 py-1.5 rounded-lg bg-amber-600 hover:bg-amber-700 text-white font-bold text-xs shadow-xs transition-colors"
                      >
                        Reprogramar entrevista primero →
                      </button>
                    </div>
                  )}
                </div>
              )}

              <div className="p-3.5 rounded-xl bg-[#EEF2FF]/70 border border-indigo-200 text-slate-700">
                Registre la evaluación humana posterior a la entrevista. Esta acción actualiza el
                estado de la entrevista a <strong>Realizada</strong>, pero{' '}
                <strong>no avanza automáticamente</strong> la etapa de la postulación ni genera
                puntajes automáticos con IA.
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
                <div>
                  <label className="block font-bold text-slate-700 mb-1">Resultado humano *</label>
                  <select
                    value={resultOutcome}
                    onChange={(e) => setResultOutcome(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 font-semibold focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    {completedResultOutcomes.map((r) => (
                      <option key={r.code} value={r.code}>
                        {r.displayName}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block font-bold text-slate-700 mb-1">
                    Fecha efectiva (CR · UTC-6) *
                  </label>
                  <input
                    type="datetime-local"
                    value={completedAtInput}
                    onChange={(e) => setCompletedAtInput(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 font-mono text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>

                <div>
                  <label className="block font-bold text-slate-700 mb-1">
                    Responsable evaluador
                  </label>
                  <select
                    value={recordedByTeamMemberId}
                    onChange={(e) => setRecordedByTeamMemberId(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  >
                    <option value="">Conservar responsable ({interview.interviewerName})</option>
                    {activeInterviewers.map((m) => (
                      <option key={m.teamMemberId!} value={m.teamMemberId!}>
                        {m.fullName} — {m.roleTitle}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block font-bold text-slate-700 mb-1">
                    Evaluación manual síntesis
                  </label>
                  <input
                    type="text"
                    value={manualEvaluation}
                    onChange={(e) => setManualEvaluation(e.target.value)}
                    maxLength={240}
                    placeholder="Ej. Dominio técnico sólido y comunicación ejecutiva clara"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>

                <div>
                  <label className="block font-bold text-slate-700 mb-1">
                    Competencias revisadas
                  </label>
                  <input
                    type="text"
                    value={reviewedCompetencies}
                    onChange={(e) => setReviewedCompetencies(e.target.value)}
                    maxLength={240}
                    placeholder="Ej. Arquitectura SQL, Liderazgo técnico, Trabajo con clientes"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                </div>
              </div>

              <div>
                <label className="block font-bold text-slate-700 mb-1">
                  Observaciones detalladas de la entrevista *
                </label>
                <textarea
                  rows={4}
                  value={feedbackNotes}
                  onChange={(e) => setFeedbackNotes(e.target.value)}
                  maxLength={1200}
                  placeholder="Evidencias observadas durante la entrevista, fortalezas, alertas y contexto relevante para el proceso..."
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>

              <div>
                <label className="block font-bold text-slate-700 mb-1">
                  Próximo paso sugerido (recomendación humana)
                </label>
                <input
                  type="text"
                  value={suggestedNextStep}
                  onChange={(e) => setSuggestedNextStep(e.target.value)}
                  maxLength={220}
                  placeholder="Ej. Programar ronda técnica final o avanzar manualmente a terna cliente"
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                />
              </div>
            </>
          )}

          <div className="flex items-center justify-end gap-2.5 pt-3 border-t border-slate-200">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-xl border border-slate-200 text-slate-700 font-semibold hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving}
              className={`px-5 py-2.5 rounded-xl text-white font-bold shadow-sm hover:opacity-95 disabled:opacity-50 ${
                operation === 'cancel'
                  ? 'bg-rose-600'
                  : operation === 'reschedule'
                  ? 'bg-amber-600'
                  : 'bg-gradient-to-r from-[#6366F1] to-[#7C3AED]'
              }`}
            >
              {saving
                ? 'Guardando...'
                : operation === 'reschedule'
                ? 'Confirmar reprogramación'
                : operation === 'cancel'
                ? cancellationType === 'AusenciaCandidato'
                  ? 'Registrar «No asistió»'
                  : 'Confirmar cancelación'
                : 'Registrar entrevista realizada'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
