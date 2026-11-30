import React, { useMemo, useState } from 'react';
import {
  AlignmentDecisionOption,
  CandidateListItem,
  CandidateRecruiterOption,
  CreateApplicationPayload,
  OpenVacancyOption,
} from '../../types/candidates';
import { formatMoneyByCurrency } from '../opportunities/OpportunityDetailDrawer';

interface CreateApplicationModalProps {
  openVacancies: OpenVacancyOption[];
  availableCandidates: CandidateListItem[];
  recruiters: CandidateRecruiterOption[];
  alignmentDecisions: AlignmentDecisionOption[];
  fixedCandidate?: CandidateListItem | null;
  fixedVacancyId?: number | null;
  existingCandidateIdsOnVacancy?: number[];
  existingVacancyIdsOnCandidate?: number[];
  onSubmitApplication: (payload: CreateApplicationPayload) => Promise<void>;
  onClose: () => void;
}

export const CreateApplicationModal: React.FC<CreateApplicationModalProps> = ({
  openVacancies,
  availableCandidates,
  recruiters,
  alignmentDecisions,
  fixedCandidate,
  fixedVacancyId,
  existingCandidateIdsOnVacancy = [],
  existingVacancyIdsOnCandidate = [],
  onSubmitApplication,
  onClose,
}) => {
  const selectableVacancies = useMemo(() => {
    if (fixedVacancyId) {
      return openVacancies.filter((v) => v.id === fixedVacancyId);
    }
    return openVacancies.filter((v) => !existingVacancyIdsOnCandidate.includes(v.id));
  }, [openVacancies, fixedVacancyId, existingVacancyIdsOnCandidate]);

  const selectableCandidates = useMemo(() => {
    if (fixedCandidate) return [fixedCandidate];
    return availableCandidates.filter(
      (c) => c.isAvailable && !existingCandidateIdsOnVacancy.includes(c.id)
    );
  }, [availableCandidates, fixedCandidate, existingCandidateIdsOnVacancy]);

  const [jobPositionId, setJobPositionId] = useState<string>(() => {
    if (fixedVacancyId) return String(fixedVacancyId);
    return selectableVacancies[0] ? String(selectableVacancies[0].id) : '';
  });

  const [candidateId, setCandidateId] = useState<string>(() => {
    if (fixedCandidate) return String(fixedCandidate.id);
    return selectableCandidates[0] ? String(selectableCandidates[0].id) : '';
  });

  const [responsibleId, setResponsibleId] = useState<string>(
    recruiters[0] ? String(recruiters[0].id) : ''
  );
  const [alignmentDecision, setAlignmentDecision] = useState<string>('PendienteRevision');
  const [experienceNotes, setExperienceNotes] = useState<string>('');
  const [skillsEvaluation, setSkillsEvaluation] = useState<string>('');
  const [observations, setObservations] = useState<string>('');
  const [saving, setSaving] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const selectedVacancy = useMemo(
    () => openVacancies.find((v) => String(v.id) === jobPositionId) ?? null,
    [openVacancies, jobPositionId]
  );

  const selectedCandidate = useMemo(
    () =>
      (fixedCandidate && String(fixedCandidate.id) === candidateId
        ? fixedCandidate
        : availableCandidates.find((c) => String(c.id) === candidateId)) ?? null,
    [fixedCandidate, availableCandidates, candidateId]
  );

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    const parsedVac = Number(jobPositionId);
    const parsedCand = Number(candidateId);
    const parsedResp = responsibleId ? Number(responsibleId) : null;

    if (!parsedVac) {
      setErrorMsg('Seleccione una vacante abierta elegible.');
      return;
    }
    if (!parsedCand) {
      setErrorMsg('Seleccione un candidato disponible para postular.');
      return;
    }

    setSaving(true);
    try {
      await onSubmitApplication({
        jobPositionId: parsedVac,
        candidateId: parsedCand,
        responsibleTeamMemberId: parsedResp,
        alignmentDecision,
        experienceNotes: experienceNotes.trim() || undefined,
        skillsEvaluation: skillsEvaluation.trim() || undefined,
        observations: observations.trim() || undefined,
        isSyntheticData: Boolean(selectedCandidate?.isSyntheticData),
      });
      onClose();
    } catch (err: any) {
      setErrorMsg(
        err?.message || 'No fue posible registrar la postulación en PostgreSQL.'
      );
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center p-4 bg-[#090A1A]/70 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-2xl max-h-[92vh] flex flex-col overflow-hidden">
        <div className="px-6 py-5 bg-[#090A1A] text-white flex items-start justify-between gap-4 border-b border-slate-800 shrink-0">
          <div>
            <span className="px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider bg-[#6366F1]/25 text-indigo-300 border border-indigo-400/30">
              Asociación Candidato ↔ Vacante
            </span>
            <h2 className="text-lg font-bold tracking-tight mt-1">
              Registrar Nueva Postulación en Selección
            </h2>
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

        <form onSubmit={handleSubmit} className="flex-1 overflow-y-auto p-6 space-y-5 bg-[#F8FAFC]">
          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
              {errorMsg}
            </div>
          )}

          {/* Selección de Vacante y Candidato */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Vacante abierta destino *
              </label>
              <select
                value={jobPositionId}
                onChange={(e) => setJobPositionId(e.target.value)}
                disabled={Boolean(fixedVacancyId)}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1] disabled:bg-slate-100"
              >
                {selectableVacancies.length === 0 && (
                  <option value="">
                    No hay vacantes abiertas adicionales sin postulación de este candidato
                  </option>
                )}
                {selectableVacancies.map((v) => (
                  <option key={v.id} value={v.id}>
                    {v.jobCode} — {v.title} · Cliente: {v.clientName} ({v.statusDisplayName})
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Candidato disponible *
              </label>
              <select
                value={candidateId}
                onChange={(e) => setCandidateId(e.target.value)}
                disabled={Boolean(fixedCandidate)}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-xs text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1] disabled:bg-slate-100"
              >
                {selectableCandidates.length === 0 && (
                  <option value="">
                    No hay candidatos disponibles pendientes de asociar a esta vacante
                  </option>
                )}
                {selectableCandidates.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.candidateCode} — {c.fullName} ({c.headline || c.location})
                  </option>
                ))}
              </select>
            </div>

            {/* Contraste visual inmediato Requisitos Vacante vs Competencias Candidato */}
            {selectedVacancy && selectedCandidate && (
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-2 text-xs">
                <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 space-y-1">
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Requisitos de {selectedVacancy.jobCode} ({selectedVacancy.clientName})
                  </span>
                  <p className="text-slate-700 leading-relaxed line-clamp-4">
                    {selectedVacancy.requirements}
                  </p>
                  {(selectedVacancy.salaryMin != null || selectedVacancy.salaryMax != null) && (
                    <p className="text-[11px] font-semibold text-slate-600 pt-1">
                      Banda:{' '}
                      {selectedVacancy.salaryMin != null
                        ? formatMoneyByCurrency(selectedVacancy.salaryMin, selectedVacancy.currency)
                        : '—'}{' '}
                      –{' '}
                      {selectedVacancy.salaryMax != null
                        ? formatMoneyByCurrency(selectedVacancy.salaryMax, selectedVacancy.currency)
                        : '—'}
                    </p>
                  )}
                </div>

                <div className="p-3.5 rounded-xl bg-[#EEF2FF]/60 border border-indigo-200/80 space-y-1">
                  <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                    Perfil de {selectedCandidate.candidateCode}
                  </span>
                  <p className="font-semibold text-slate-900">
                    {selectedCandidate.headline || 'Perfil profesional'}
                  </p>
                  <p className="text-slate-700 leading-relaxed">
                    <strong>Competencias:</strong> {selectedCandidate.skills || 'No especificadas'}
                  </p>
                  {selectedCandidate.expectedSalary != null && (
                    <p className="text-[11px] font-semibold text-[#4F46E5] pt-1">
                      Expectativa:{' '}
                      {formatMoneyByCurrency(
                        selectedCandidate.expectedSalary,
                        selectedCandidate.expectedSalaryCurrency
                      )}
                    </p>
                  )}
                </div>
              </div>
            )}
          </div>

          {/* Evaluación inicial opcional bajo control humano */}
          <div className="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
            <h3 className="text-xs font-bold uppercase tracking-wider text-slate-500">
              Valoración Inicial Manual y Responsable (Etapa inicial: 1. Postulación Recibida · 15%)
            </h3>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Responsable de seguimiento (<code className="font-mono">team_members</code>)
                </label>
                <select
                  value={responsibleId}
                  onChange={(e) => setResponsibleId(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-white text-xs text-slate-800"
                >
                  {recruiters.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.fullName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Dictamen curricular inicial (control humano)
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
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Contraste inicial de experiencia frente al puesto (opcional)
              </label>
              <input
                type="text"
                value={experienceNotes}
                onChange={(e) => setExperienceNotes(e.target.value)}
                placeholder="Ej. Cuenta con 6 años liderando exportaciones agroindustriales..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Evaluación manual de competencias e idiomas (opcional)
              </label>
              <input
                type="text"
                value={skillsEvaluation}
                onChange={(e) => setSkillsEvaluation(e.target.value)}
                placeholder="Ej. Dominio verificado de Incoterms 2020 e Inglés C1..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Observaciones de postulación (opcional)
              </label>
              <input
                type="text"
                value={observations}
                onChange={(e) => setObservations(e.target.value)}
                placeholder="Fuente del perfil, disponibilidad para entrevistas o notas relevantes..."
                className="w-full px-3.5 py-2 rounded-xl border border-slate-200 text-xs text-slate-800"
              />
            </div>
          </div>

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={onClose}
              disabled={saving}
              className="px-4 py-2.5 rounded-xl border border-slate-200 bg-white text-xs font-semibold text-slate-700 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={saving || !selectedVacancy || !selectedCandidate}
              className="px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white text-xs font-bold shadow-sm hover:opacity-95 disabled:opacity-50"
            >
              {saving ? 'Asociando postulación...' : 'Registrar Postulación'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
