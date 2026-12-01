import React, { useEffect, useMemo, useState } from 'react';
import {
  EligibleApplicationOption,
  InterviewCatalogCodeLabel,
  InterviewerOption,
  InterviewListItem,
  ScheduleInterviewPayload,
  UpdateInterviewPayload,
} from '../../types/interviews';

interface InterviewScheduleModalProps {
  mode: 'create' | 'edit';
  eligibleApplications: EligibleApplicationOption[];
  interviewers: InterviewerOption[];
  interviewTypes: string[];
  modalities: InterviewCatalogCodeLabel[];
  preselectedApplicationId?: number | null;
  editingInterview?: InterviewListItem | null;
  onSchedule: (payload: ScheduleInterviewPayload) => Promise<void>;
  onUpdate?: (id: number, payload: UpdateInterviewPayload) => Promise<void>;
  onClose: () => void;
}

function getDefaultCostaRicaSlotInput(): string {
  const now = new Date();
  const crMs = now.getTime() - 6 * 60 * 60 * 1000 + 24 * 60 * 60 * 1000;
  const crTomorrow = new Date(crMs);
  const y = crTomorrow.getUTCFullYear();
  const m = String(crTomorrow.getUTCMonth() + 1).padStart(2, '0');
  const d = String(crTomorrow.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}T10:00`;
}

export const InterviewScheduleModal: React.FC<InterviewScheduleModalProps> = ({
  mode,
  eligibleApplications,
  interviewers,
  interviewTypes,
  modalities,
  preselectedApplicationId,
  editingInterview,
  onSchedule,
  onUpdate,
  onClose,
}) => {
  const activeInterviewers = useMemo(
    () => interviewers.filter((i) => i.isActiveTeamMember && i.teamMemberId),
    [interviewers]
  );

  const [applicationSearch, setApplicationSearch] = useState('');
  const filteredApplications = useMemo(() => {
    const q = applicationSearch.trim().toLowerCase();
    if (!q) return eligibleApplications;
    return eligibleApplications.filter(
      (a) =>
        a.candidateFullName.toLowerCase().includes(q) ||
        a.candidateCode.toLowerCase().includes(q) ||
        a.jobCode.toLowerCase().includes(q) ||
        a.jobTitle.toLowerCase().includes(q) ||
        a.clientName.toLowerCase().includes(q)
    );
  }, [eligibleApplications, applicationSearch]);

  const [jobApplicationId, setJobApplicationId] = useState<string>(() => {
    if (mode === 'edit' && editingInterview) return String(editingInterview.jobApplicationId);
    if (preselectedApplicationId) return String(preselectedApplicationId);
    return eligibleApplications[0] ? String(eligibleApplications[0].applicationId) : '';
  });

  const selectedApplication = useMemo(
    () =>
      eligibleApplications.find((a) => String(a.applicationId) === jobApplicationId) ?? null,
    [eligibleApplications, jobApplicationId]
  );

  const [roundNumber, setRoundNumber] = useState<number>(() => {
    if (mode === 'edit' && editingInterview) return editingInterview.roundNumber;
    return selectedApplication?.suggestedNextRoundNumber ?? 1;
  });

  const [interviewType, setInterviewType] = useState<string>(() => {
    if (mode === 'edit' && editingInterview) return editingInterview.interviewType;
    return interviewTypes[1] || interviewTypes[0] || 'Entrevista Técnica y Competencias';
  });

  const [interviewerTeamMemberId, setInterviewerTeamMemberId] = useState<string>(() => {
    if (mode === 'edit' && editingInterview?.interviewerTeamMemberId) {
      return String(editingInterview.interviewerTeamMemberId);
    }
    if (selectedApplication?.suggestedInterviewerTeamMemberId) {
      return String(selectedApplication.suggestedInterviewerTeamMemberId);
    }
    return activeInterviewers[0]?.teamMemberId
      ? String(activeInterviewers[0].teamMemberId)
      : '';
  });

  const [scheduledAtInput, setScheduledAtInput] = useState<string>(() => {
    if (mode === 'edit' && editingInterview?.scheduledInputLocalCr) {
      return editingInterview.scheduledInputLocalCr;
    }
    return getDefaultCostaRicaSlotInput();
  });

  const [modality, setModality] = useState<string>(() => {
    if (mode === 'edit' && editingInterview) return editingInterview.modality;
    return modalities[0]?.code || 'Virtual';
  });

  const [locationOrLinkDetail, setLocationOrLinkDetail] = useState<string>(() => {
    if (mode === 'edit' && editingInterview) return editingInterview.locationOrLinkDetail || '';
    return '';
  });

  const [preparationNotes, setPreparationNotes] = useState<string>(() => {
    if (mode === 'edit' && editingInterview) return editingInterview.feedbackNotes || '';
    return '';
  });

  const [isSyntheticData, setIsSyntheticData] = useState<boolean>(true);
  const [saving, setSaving] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  useEffect(() => {
    if (mode === 'create' && selectedApplication) {
      setRoundNumber(selectedApplication.suggestedNextRoundNumber || 1);
      if (selectedApplication.suggestedInterviewerTeamMemberId) {
        setInterviewerTeamMemberId(
          String(selectedApplication.suggestedInterviewerTeamMemberId)
        );
      }
    }
  }, [mode, selectedApplication]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setErrorMsg(null);

    const parsedInterviewerId = Number(interviewerTeamMemberId);
    if (!parsedInterviewerId) {
      setErrorMsg('Debe asignar un entrevistador o responsable activo del equipo.');
      return;
    }
    if (!scheduledAtInput) {
      setErrorMsg('Indique la fecha y hora programada en horario de Costa Rica.');
      return;
    }
    if (!interviewType.trim() || interviewType.trim().length < 4) {
      setErrorMsg('Indique un tipo o denominación de entrevista válido.');
      return;
    }

    setSaving(true);
    try {
      if (mode === 'edit' && editingInterview && onUpdate) {
        await onUpdate(editingInterview.id, {
          roundNumber: Number(roundNumber) || 1,
          interviewType: interviewType.trim(),
          scheduledAt: scheduledAtInput,
          interviewerTeamMemberId: parsedInterviewerId,
          modality,
          locationOrLinkDetail: locationOrLinkDetail.trim() || undefined,
          preparationNotes: preparationNotes.trim() || undefined,
        });
      } else {
        const parsedAppId = Number(jobApplicationId);
        if (!parsedAppId) {
          setErrorMsg(
            'Seleccione la postulación específica (Candidato + Vacante) para programar la entrevista.'
          );
          setSaving(false);
          return;
        }

        await onSchedule({
          jobApplicationId: parsedAppId,
          roundNumber: Number(roundNumber) || undefined,
          interviewType: interviewType.trim(),
          scheduledAt: scheduledAtInput,
          interviewerTeamMemberId: parsedInterviewerId,
          modality,
          locationOrLinkDetail: locationOrLinkDetail.trim() || undefined,
          preparationNotes: preparationNotes.trim() || undefined,
          isSyntheticData,
        });
      }
      onClose();
    } catch (err: any) {
      setErrorMsg(
        err?.message || 'No fue posible guardar la programación de la entrevista en PostgreSQL.'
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
              {mode === 'edit'
                ? `Edición Controlada · INT-${String(editingInterview?.id ?? 0).padStart(4, '0')}`
                : 'Coordinación Caso por Caso · Postulación → Entrevista'}
            </span>
            <h2 className="text-lg font-bold tracking-tight mt-1">
              {mode === 'edit'
                ? 'Ajustar Entrevista Pendiente'
                : 'Programar Nueva Entrevista de Selección'}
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

        <form onSubmit={handleSubmit} className="p-6 overflow-y-auto space-y-5 text-xs">
          {errorMsg && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 font-medium">
              {errorMsg}
            </div>
          )}

          {/* Vinculación obligatoria con postulación */}
          {mode === 'create' ? (
            <div className="space-y-2.5">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <label className="font-bold text-slate-700">
                  Postulación asociada (Candidato ↔ Vacante ↔ Cliente) *
                </label>
                {!preselectedApplicationId && eligibleApplications.length > 5 && (
                  <input
                    type="text"
                    value={applicationSearch}
                    onChange={(e) => setApplicationSearch(e.target.value)}
                    placeholder="Filtrar por candidato, vacante o cliente..."
                    className="px-2.5 py-1 rounded-lg border border-slate-200 text-[11px] text-slate-700 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
                  />
                )}
              </div>

              {eligibleApplications.length === 0 ? (
                <div className="p-3.5 rounded-xl bg-amber-50 border border-amber-200 text-amber-900">
                  No existen postulaciones activas en vacantes abiertas para programar entrevistas.
                </div>
              ) : (
                <select
                  value={jobApplicationId}
                  onChange={(e) => setJobApplicationId(e.target.value)}
                  disabled={Boolean(preselectedApplicationId)}
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 font-medium focus:outline-none focus:ring-2 focus:ring-[#6366F1] disabled:bg-slate-100"
                >
                  {filteredApplications.map((app) => (
                    <option key={app.applicationId} value={app.applicationId}>
                      #{app.applicationId} · {app.candidateFullName} ({app.candidateCode}) →{' '}
                      {app.jobCode} {app.jobTitle} [{app.clientName}]
                    </option>
                  ))}
                </select>
              )}

              {selectedApplication && (
                <div className="p-3.5 rounded-xl bg-[#EEF2FF]/65 border border-indigo-200/80 grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                  <div>
                    <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                      Candidato Postulado
                    </span>
                    <p className="font-bold text-slate-900 mt-0.5">
                      {selectedApplication.candidateFullName}
                    </p>
                    <p className="font-mono text-[11px] text-slate-500">
                      {selectedApplication.candidateCode}
                    </p>
                  </div>
                  <div>
                    <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                      Vacante y Empresa Cliente
                    </span>
                    <p className="font-bold text-slate-900 mt-0.5">
                      {selectedApplication.jobCode} · {selectedApplication.jobTitle}
                    </p>
                    <p className="text-[11px] text-slate-600">{selectedApplication.clientName}</p>
                  </div>
                  <div>
                    <span className="text-[10px] font-bold uppercase text-[#4F46E5] block">
                      Etapa Actual (Independiente)
                    </span>
                    <p className="font-bold text-slate-900 mt-0.5">
                      {selectedApplication.applicationStageName} (
                      {selectedApplication.stageProgressPercentage}%)
                    </p>
                    <p className="text-[11px] text-slate-500">
                      Entrevistas previas: {selectedApplication.existingInterviewsCount}
                    </p>
                  </div>
                </div>
              )}
            </div>
          ) : (
            editingInterview && (
              <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 grid grid-cols-1 sm:grid-cols-3 gap-2">
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Candidato
                  </span>
                  <p className="font-bold text-slate-900">
                    {editingInterview.candidateFullName} ({editingInterview.candidateCode})
                  </p>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Vacante
                  </span>
                  <p className="font-bold text-slate-900">
                    {editingInterview.jobCode} · {editingInterview.jobTitle}
                  </p>
                </div>
                <div>
                  <span className="text-[10px] font-bold uppercase text-slate-400 block">
                    Empresa Cliente
                  </span>
                  <p className="font-bold text-slate-900">{editingInterview.clientName}</p>
                </div>
              </div>
            )
          )}

          {/* Ronda y Tipo de Entrevista */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label className="block font-bold text-slate-700 mb-1">Número de ronda *</label>
              <input
                type="number"
                min={1}
                max={20}
                value={roundNumber}
                onChange={(e) => setRoundNumber(Number(e.target.value) || 1)}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 font-semibold focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>

            <div className="sm:col-span-2">
              <label className="block font-bold text-slate-700 mb-1">
                Tipo o enfoque de la entrevista *
              </label>
              <input
                type="text"
                list="agile-interview-types"
                value={interviewType}
                onChange={(e) => setInterviewType(e.target.value)}
                maxLength={80}
                placeholder="Ej. Entrevista Técnica y Competencias"
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
              <datalist id="agile-interview-types">
                {interviewTypes.map((t) => (
                  <option key={t} value={t} />
                ))}
              </datalist>
            </div>
          </div>

          {/* Entrevistador y Fecha/Hora CR */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block font-bold text-slate-700 mb-1">
                Responsable / Entrevistador asignado *
              </label>
              <select
                value={interviewerTeamMemberId}
                onChange={(e) => setInterviewerTeamMemberId(e.target.value)}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-white text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              >
                <option value="">Seleccione un integrante activo...</option>
                {activeInterviewers.map((m) => (
                  <option key={m.teamMemberId!} value={m.teamMemberId!}>
                    {m.fullName} — {m.roleTitle}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block font-bold text-slate-700 mb-1">
                Fecha y hora (Costa Rica · UTC-6) *
              </label>
              <input
                type="datetime-local"
                value={scheduledAtInput}
                onChange={(e) => setScheduledAtInput(e.target.value)}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 font-mono focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>
          </div>

          {/* Modalidad y Detalle de sala / enlace */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label className="block font-bold text-slate-700 mb-1">Modalidad *</label>
              <select
                value={modality}
                onChange={(e) => setModality(e.target.value)}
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
                Sala presencial o referencia interna de sesión (opcional)
              </label>
              <input
                type="text"
                value={locationOrLinkDetail}
                onChange={(e) => setLocationOrLinkDetail(e.target.value)}
                maxLength={220}
                placeholder={
                  modality === 'Presencial'
                    ? 'Ej. Sala Ejecutiva Sabana Sur, Piso 3'
                    : 'Ej. Sala virtual corporativa Teams / Meet (sin envío externo)'
                }
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
              />
            </div>
          </div>

          {/* Observaciones */}
          <div>
            <label className="block font-bold text-slate-700 mb-1">
              Observaciones y guía de preparación
            </label>
            <textarea
              rows={3}
              value={preparationNotes}
              onChange={(e) => setPreparationNotes(e.target.value)}
              maxLength={1200}
              placeholder="Puntos clave del perfil curricular a validar durante esta ronda..."
              className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 text-slate-800 focus:outline-none focus:ring-2 focus:ring-[#6366F1]"
            />
          </div>

          {mode === 'create' && (
            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200/80 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
              <label className="inline-flex items-center gap-2 cursor-pointer">
                <input
                  type="checkbox"
                  checked={isSyntheticData}
                  onChange={(e) => setIsSyntheticData(e.target.checked)}
                  className="rounded border-slate-300 text-[#4F46E5] focus:ring-[#6366F1]"
                />
                <span className="text-slate-700 font-medium">
                  Identificar como dato de demostración / prueba controlada (<code className="font-mono">IsSyntheticData</code>)
                </span>
              </label>
              <span className="text-[11px] text-slate-500">
                No avanza automáticamente la etapa de la postulación.
              </span>
            </div>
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
              disabled={saving || (mode === 'create' && eligibleApplications.length === 0)}
              className="px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#6366F1] to-[#7C3AED] text-white font-bold shadow-sm hover:opacity-95 disabled:opacity-50"
            >
              {saving
                ? 'Guardando en PostgreSQL...'
                : mode === 'edit'
                ? 'Guardar cambios'
                : 'Programar entrevista'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
