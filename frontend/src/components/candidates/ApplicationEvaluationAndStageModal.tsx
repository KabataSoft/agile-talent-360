import React, { useState } from 'react';
import {
  AlignmentDecisionOption,
  ApplicationStageHistoryItem,
  CandidateRecruiterOption,
  EvaluateApplicationProfilePayload,
  SelectionStageOption,
  TransitionApplicationStagePayload,
} from '../../types/candidates';

export interface EvaluatableApplicationTarget {
  id: number;
  jobCode: string;
  jobTitle: string;
  clientName: string;
  jobRequirements: string;
  candidateCode: string;
  candidateFullName: string;
  candidateHeadline?: string | null;
  candidateSkills?: string | null;
  status: string;
  stageName: string;
  stageProgressPercentage: number;
  isTerminalStage: boolean;
  allowedNextStageCodes: string[];
  alignmentDecision: string;
  alignmentDecisionDisplayName: string;
  reviewedByName?: string | null;
  reviewedAtDate?: string | null;
  experienceNotes?: string | null;
  skillsEvaluation?: string | null;
  observations?: string | null;
  discardReason?: string | null;
  stageHistories: ApplicationStageHistoryItem[];
}

interface ApplicationEvaluationAndStageModalProps {
  target: EvaluatableApplicationTarget;
  selectionStages: SelectionStageOption[];
  alignmentDecisions: AlignmentDecisionOption[];
  recruiters: CandidateRecruiterOption[];
  onSaveEvaluation: (
    applicationId: number,
    payload: EvaluateApplicationProfilePayload
  ) => Promise<void>;
  onTransitionStage: (
    applicationId: number,
    payload: TransitionApplicationStagePayload
  ) => Promise<void>;
  onClose: () => void;
}

export function getAlignmentBadgeStyle(code: string): { pill: string; dot: string } {
  switch (code) {
    case 'CumpleRequisitos':
      return {
        pill: 'bg-emerald-50 text-emerald-700 border-emerald-200',
        dot: 'bg-emerald-500',
      };
    case 'CumpleParcialmente':
      return {
        pill: 'bg-amber-50 text-amber-800 border-amber-200',
        dot: 'bg-amber-500',
      };
    case 'NoCumplePerfil':
      return {
        pill: 'bg-rose-50 text-rose-700 border-rose-200',
        dot: 'bg-rose-500',
      };
    default:
      return {
        pill: 'bg-slate-100 text-slate-700 border-slate-200',
        dot: 'bg-slate-400',
      };
  }
}

function formatCrDateTime(iso?: string | null): string {
  if (!iso) return '—';
  try {
    return new Date(iso).toLocaleString('es-CR', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    });
  } catch {
    return iso;
  }
}

export const ApplicationEvaluationAndStageModal: React.FC<
  ApplicationEvaluationAndStageModalProps
> = ({
  target,
  selectionStages,
  alignmentDecisions,
  recruiters,
  onSaveEvaluation,
  onTransitionStage,
  onClose,
}) => {
  const [alignmentDecision, setAlignmentDecision] = useState<string>(
    target.alignmentDecision || 'PendienteRevision'
  );
  const [reviewerId, setReviewerId] = useState<string>(() => {
    const matched = recruiters.find((r) => r.fullName === target.reviewedByName);
    return matched ? String(matched.id) : recruiters[0] ? String(recruiters[0].id) : '';
  });
  const [experienceNotes, setExperienceNotes] = useState<string>(
    target.experienceNotes ?? ''
  );
  const [skillsEvaluation, setSkillsEvaluation] = useState<string>(
    target.skillsEvaluation ?? ''
  );
  const [observations, setObservations] = useState<string>(target.observations ?? '');

  const [targetStageCode, setTargetStageCode] = useState<string>(
    target.allowedNextStageCodes[0] ?? ''
  );
  const [stageNotes, setStageNotes] = useState<string>('');
  const [discardReason, setDiscardReason] = useState<string>('');

  const [savingEval, setSavingEval] = useState(false);
  const [savingStage, setSavingStage] = useState(false);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null
  );

  const handleEvalSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    setSavingEval(true);
    try {
      await onSaveEvaluation(target.id, {
        alignmentDecision,
        reviewedByTeamMemberId: reviewerId ? Number(reviewerId) : null,
        experienceNotes: experienceNotes.trim() || undefined,
        skillsEvaluation: skillsEvaluation.trim() || undefined,
        observations: observations.trim() || undefined,
      });
      setFeedback({
        type: 'success',
        text: 'Evaluación manual de perfil guardada y registrada en audit_logs.',
      });
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'No fue posible guardar la evaluación manual.',
      });
    } finally {
      setSavingEval(false);
    }
  };

  const handleStageSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);

    if (!targetStageCode) {
      setFeedback({ type: 'error', text: 'Seleccione una etapa destino autorizada.' });
      return;
    }
    if (targetStageCode === 'Descartado' && discardReason.trim().length < 5) {
      setFeedback({
        type: 'error',
        text: 'Para descartar una postulación es obligatorio registrar el motivo explícito (mínimo 5 caracteres).',
      });
      return;
    }

    setSavingStage(true);
    try {
      await onTransitionStage(target.id, {
        targetStageCode,
        responsibleTeamMemberId: reviewerId ? Number(reviewerId) : null,
        notes: stageNotes.trim() || undefined,
        discardReason:
          targetStageCode === 'Descartado' ? discardReason.trim() : undefined,
      });
      onClose();
    } catch (err: any) {
      setFeedback({
        type: 'error',
        text: err?.message || 'No fue posible cambiar la etapa de selección.',
      });
    } finally {
      setSavingStage(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[65] flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-3xl max-h-[92vh] flex flex-col overflow-hidden">
        {/* Cabecera */}
        <div className="px-6 py-5 bg-[#090A1A] text-white flex items-start justify-between gap-4 border-b border-slate-800 shrink-0">
          <div>
            <div className="flex flex-wrap items-center gap-2 mb-1">
              <span className="font-mono text-[11px] px-2 py-0.5 rounded bg-white/10 text-indigo-300">
                {target.jobCode} · {target.candidateCode}
              </span>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#6366F1]/30 text-indigo-200 border border-indigo-400/30">
                {target.stageName} ({target.stageProgressPercentage}%)
              </span>
            </div>
            <h2 className="text-lg font-bold tracking-tight">
              Evaluación Manual y Etapa — {target.candidateFullName}
            </h2>
            <p className="text-xs text-slate-400">
              Vacante: <strong className="text-slate-200">{target.jobTitle}</strong> · Cliente:{' '}
              {target.clientName}
            </p>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
            aria-label="Cerrar evaluación"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <div className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {feedback && (
            <div
              className={`p-3.5 rounded-xl border text-xs font-medium ${
                feedback.type === 'success'
                  ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
                  : 'bg-rose-50 border-rose-200 text-rose-700'
              }`}
            >
              {feedback.text}
            </div>
          )}

          {/* Contraste explícito Requisitos del Puesto vs Competencias del Candidato */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3.5 text-xs">
            <div className="bg-white rounded-2xl p-4 border border-slate-200/80 shadow-xs space-y-1.5">
              <span className="text-[10px] font-bold uppercase tracking-wider text-slate-400 block">
                Requisitos Exigidos en {target.jobCode}
              </span>
              <p className="text-slate-700 leading-relaxed whitespace-pre-line">
                {target.jobRequirements || 'Requisitos registrados en el expediente de la vacante.'}
              </p>
            </div>

            <div className="bg-white rounded-2xl p-4 border border-indigo-200/80 shadow-xs space-y-1.5">
              <span className="text-[10px] font-bold uppercase tracking-wider text-[#4F46E5] block">
                Competencias Declaradas ({target.candidateCode})
              </span>
              {target.candidateHeadline && (
                <p className="font-bold text-slate-900">{target.candidateHeadline}</p>
              )}
              <p className="text-slate-700 leading-relaxed">
                {target.candidateSkills || 'Sin etiquetas registradas.'}
              </p>
            </div>
          </div>

          {/* 1. Formulario de Evaluación Manual Verificable (Control Humano, sin puntajes automáticos) */}
          <form
            onSubmit={handleEvalSubmit}
            className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4"
          >
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div>
                <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  1. Evaluación Manual de Perfil frente a Requisitos
                </h3>
                <p className="text-[11px] text-slate-500">
                  Criterio humano verificable sin porcentajes automáticos ni calificaciones artificiales.
                </p>
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Dictamen de adecuación al puesto *
                </label>
                <select
                  value={alignmentDecision}
                  onChange={(e) => setAlignmentDecision(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
                >
                  {alignmentDecisions.map((d) => (
                    <option key={d.code} value={d.code}>
                      {d.displayName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Responsable evaluador (<code className="font-mono">team_members</code>)
                </label>
                <select
                  value={reviewerId}
                  onChange={(e) => setReviewerId(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
                >
                  {recruiters.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.fullName}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Validación manual de experiencia y formación (<code className="font-mono">ExperienceNotes</code>)
              </label>
              <textarea
                rows={2}
                value={experienceNotes}
                onChange={(e) => setExperienceNotes(e.target.value)}
                placeholder="Detalle qué experiencia o formación del candidato respalda el perfil solicitado..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Validación de competencias técnicas e idiomas (<code className="font-mono">SkillsEvaluation</code>)
              </label>
              <textarea
                rows={2}
                value={skillsEvaluation}
                onChange={(e) => setSkillsEvaluation(e.target.value)}
                placeholder="Verificación de herramientas, normativas, idiomas o brechas detectadas..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Observaciones y recomendación de seguimiento (<code className="font-mono">Observations</code>)
              </label>
              <input
                type="text"
                value={observations}
                onChange={(e) => setObservations(e.target.value)}
                placeholder="Conclusión del reclutador para la siguiente etapa..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
              />
            </div>

            <div className="flex justify-end">
              <button
                type="submit"
                disabled={savingEval}
                className="px-4 py-2 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-xs hover:opacity-95 disabled:opacity-50"
              >
                {savingEval ? 'Guardando evaluación...' : 'Guardar Evaluación Manual'}
              </button>
            </div>
          </form>

          {/* 2. Avance por Etapas de Selección (selection_stages) */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <div>
              <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                2. Avance de Etapa de la Postulación (<code className="font-mono">selection_stages</code>)
              </h3>
              <p className="text-[11px] text-slate-500">
                El avance actualiza esta postulación e inserta trazabilidad en{' '}
                <code className="font-mono">job_application_histories</code> sin alterar el estado general de la vacante.
              </p>
            </div>

            {target.allowedNextStageCodes.length === 0 ? (
              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-600">
                {target.isTerminalStage
                  ? `Esta postulación se encuentra en etapa terminal (${target.stageName}) y conserva su historial cerrado.`
                  : 'La vacante asociada se encuentra cerrada o cancelada, por lo que sus postulaciones no admiten cambios de etapa.'}
              </div>
            ) : (
              <form onSubmit={handleStageSubmit} className="space-y-3">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  <div>
                    <label className="block text-xs font-semibold text-slate-700 mb-1">
                      Siguiente etapa autorizada *
                    </label>
                    <select
                      value={targetStageCode}
                      onChange={(e) => setTargetStageCode(e.target.value)}
                      className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
                    >
                      {target.allowedNextStageCodes.map((code) => {
                        const st = selectionStages.find((s) => s.stageCode === code);
                        return (
                          <option key={code} value={code}>
                            {st ? `${st.stageName} (${st.progressPercentage}%)` : code}
                          </option>
                        );
                      })}
                    </select>
                  </div>

                  <div>
                    <label className="block text-xs font-semibold text-slate-700 mb-1">
                      Nota de avance (opcional)
                    </label>
                    <input
                      type="text"
                      value={stageNotes}
                      onChange={(e) => setStageNotes(e.target.value)}
                      placeholder="Comentario registrado en el historial de etapas..."
                      className="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
                    />
                  </div>
                </div>

                {targetStageCode === 'Descartado' && (
                  <div>
                    <label className="block text-xs font-semibold text-rose-700 mb-1">
                      Motivo explícito de descarte (obligatorio *)
                    </label>
                    <input
                      type="text"
                      value={discardReason}
                      onChange={(e) => setDiscardReason(e.target.value)}
                      placeholder="Indique el criterio objetivo por el cual no continúa en esta vacante..."
                      className="w-full px-3.5 py-2 rounded-xl border border-rose-300 bg-rose-50/40 text-xs text-slate-800"
                    />
                  </div>
                )}

                <div className="flex justify-end">
                  <button
                    type="submit"
                    disabled={savingStage}
                    className="px-4 py-2 rounded-xl bg-[#090A1A] text-white text-xs font-semibold hover:bg-slate-800 disabled:opacity-50"
                  >
                    {savingStage ? 'Registrando etapa...' : 'Confirmar Cambio de Etapa'}
                  </button>
                </div>
              </form>
            )}

            {/* Línea de tiempo real de job_application_histories */}
            {target.stageHistories.length > 0 && (
              <div className="pt-3 border-t border-slate-100 space-y-2">
                <span className="text-[11px] font-bold text-slate-600 block">
                  Historial de etapas registrado ({target.stageHistories.length})
                </span>
                <div className="space-y-1.5 max-h-44 overflow-y-auto pr-1">
                  {target.stageHistories.map((h) => (
                    <div
                      key={h.id}
                      className="p-2.5 rounded-xl bg-slate-50 border border-slate-200/70 text-[11px] flex flex-col sm:flex-row sm:items-center justify-between gap-1"
                    >
                      <div>
                        <span className="font-semibold text-slate-800">
                          {h.previousStatusDisplayName
                            ? `${h.previousStatusDisplayName} → ${h.stageName}`
                            : h.stageName}
                        </span>
                        {h.notes && <span className="text-slate-600"> · {h.notes}</span>}
                        <p className="text-[10px] text-slate-400">{h.changedByActor}</p>
                      </div>
                      <span className="font-mono text-[10px] text-slate-500 shrink-0">
                        {formatCrDateTime(h.changedAtCostaRica)}
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
