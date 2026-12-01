using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Models;

namespace AgileTalent360.WebApi.Domain;

public sealed record InterviewTemporalCoherenceAnalysis(
    bool HasTemporalAnomaly,
    bool IsExcludedFromBpmMetrics,
    string? AnomalyCode,
    string? AnomalySummary);

/// <summary>
/// Reglas de dominio críticas para garantizar las invariantes de negocio desde el Bloque 1.
/// </summary>
public static class DomainWorkflowRules
{
    public const int InterviewEarlyCompletionToleranceMinutes = 15;
    public const int ClockSkewToleranceMinutes = 1;
    public static OpportunityStageHistory TransitionOpportunityStage(
        CommercialOpportunity opportunity,
        string targetStage,
        string actorIdentifier,
        Contract? associatedContract = null,
        string? notes = null,
        bool isSynthetic = false)
    {
        ArgumentNullException.ThrowIfNull(opportunity);

        if (opportunity.Status == OpportunityStatuses.Perdida)
        {
            throw new InvalidOperationException("No se puede cambiar la etapa de una oportunidad cerrada como perdida.");
        }

        if (!OpportunityStages.TryGetProbability(targetStage, out var targetProbability))
        {
            throw new ArgumentException($"La etapa '{targetStage}' no pertenece a las 5 etapas comerciales válidas.", nameof(targetStage));
        }

        var contract = associatedContract ?? opportunity.Contract;

        // Ajuste obligatorio #2: «Contrato Firmado» exige un contrato registrado y formalmente aceptado.
        if (targetStage == OpportunityStages.ContratoFirmado)
        {
            if (contract is null || !contract.IsAccepted || contract.Status != ContractStatuses.Aceptado || !contract.AcceptedAtUtc.HasValue)
            {
                throw new InvalidOperationException(
                    "La etapa 'Contrato Firmado' requiere un contrato previamente registrado y formalmente aceptado por el cliente.");
            }
        }

        var previousStage = opportunity.Stage;
        var nowUtc = DateTime.UtcNow;

        opportunity.Stage = targetStage;
        opportunity.Probability = targetProbability;
        opportunity.UpdatedAtUtc = nowUtc;

        if (targetStage == OpportunityStages.ContratoFirmado)
        {
            opportunity.Status = OpportunityStatuses.Ganada;
            opportunity.ClosedAtUtc = nowUtc;
        }

        var history = new OpportunityStageHistory
        {
            Opportunity = opportunity,
            OpportunityId = opportunity.Id,
            PreviousStage = previousStage,
            NewStage = targetStage,
            NewProbability = targetProbability,
            ChangedByActor = string.IsNullOrWhiteSpace(actorIdentifier)
                ? "Operador Local (Sesión Sin Autenticar)"
                : actorIdentifier.Trim(),
            Notes = notes,
            ChangedAtUtc = nowUtc,
            IsSyntheticData = isSynthetic
        };

        opportunity.StageHistories.Add(history);
        return history;
    }

    public static void MarkOpportunityAsLost(
        CommercialOpportunity opportunity,
        string lossReason)
    {
        ArgumentNullException.ThrowIfNull(opportunity);

        if (string.IsNullOrWhiteSpace(lossReason))
        {
            throw new InvalidOperationException("Es obligatorio especificar el motivo de pérdida al cerrar una oportunidad como perdida.");
        }

        if (opportunity.Status == OpportunityStatuses.Ganada)
        {
            throw new InvalidOperationException("No se puede marcar como perdida una oportunidad que ya tiene contrato firmado.");
        }

        opportunity.Status = OpportunityStatuses.Perdida;
        opportunity.LossReason = lossReason.Trim();
        opportunity.ClosedAtUtc = DateTime.UtcNow;
        opportunity.UpdatedAtUtc = DateTime.UtcNow;
    }

    public static Service CreateActivatedServiceFromAcceptedContract(
        Contract contract,
        string serviceCode,
        string description,
        bool isSynthetic = false)
    {
        return RegisterOrActivateServiceFromAcceptedContract(
            contract,
            serviceCode,
            description,
            ServiceStatuses.Activo,
            contract?.StartDateUtc ?? DateTime.UtcNow,
            contract?.EndDateUtc,
            isSynthetic);
    }

    public static Service RegisterOrActivateServiceFromAcceptedContract(
        Contract contract,
        string serviceCode,
        string description,
        string initialStatus,
        DateTime startDateUtc,
        DateTime? endDateUtc,
        bool isSynthetic = false)
    {
        ArgumentNullException.ThrowIfNull(contract);

        if (string.IsNullOrWhiteSpace(serviceCode))
        {
            throw new InvalidOperationException("El código operativo del servicio es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new InvalidOperationException("La descripción operativa del servicio contratado es obligatoria.");
        }

        if (!contract.IsAccepted || contract.Status != ContractStatuses.Aceptado || !contract.AcceptedAtUtc.HasValue)
        {
            throw new InvalidOperationException(
                "No se puede generar ni activar un servicio mientras el contrato no haya sido aceptado y formalizado.");
        }

        if (initialStatus != ServiceStatuses.PendienteActivacion &&
            initialStatus != ServiceStatuses.Activo)
        {
            throw new InvalidOperationException(
                $"El estado inicial '{initialStatus}' no es válido para una nueva orden de servicio. Utilice 'PendienteActivacion' o 'Activo'.");
        }

        if (contract.Service is not null)
        {
            throw new InvalidOperationException(
                "Este contrato ya cuenta con un servicio asociado. No se permiten servicios duplicados para la misma oportunidad/contrato.");
        }

        var normalizedStartUtc = CostaRicaTimeHelper.EnsureUtc(startDateUtc);
        var normalizedEndUtc = CostaRicaTimeHelper.EnsureUtc(endDateUtc);

        if (normalizedEndUtc.HasValue && normalizedEndUtc.Value < normalizedStartUtc)
        {
            throw new InvalidOperationException(
                "La fecha prevista de finalización del servicio no puede ser anterior a su fecha de inicio.");
        }

        var service = new Service
        {
            ServiceCode = serviceCode.Trim(),
            ClientId = contract.ClientId,
            OpportunityId = contract.OpportunityId,
            ContractId = contract.Id,
            Contract = contract,
            ServiceCatalogItemId = contract.ServiceCatalogItemId,
            Description = description.Trim(),
            Status = initialStatus,
            StartDateUtc = normalizedStartUtc,
            EndDateUtc = normalizedEndUtc,
            IsSyntheticData = isSynthetic,
            CreatedAtUtc = DateTime.UtcNow
        };

        contract.Service = service;
        return service;
    }

    public static IReadOnlyList<string> GetAllowedNextServiceStatuses(string currentStatus) =>
        currentStatus switch
        {
            ServiceStatuses.PendienteActivacion => new[]
            {
                ServiceStatuses.Activo,
                ServiceStatuses.Suspendido
            },
            ServiceStatuses.Activo => new[]
            {
                ServiceStatuses.EnEjecucion,
                ServiceStatuses.Suspendido,
                ServiceStatuses.Finalizado
            },
            ServiceStatuses.EnEjecucion => new[]
            {
                ServiceStatuses.Finalizado,
                ServiceStatuses.Suspendido
            },
            ServiceStatuses.Suspendido => new[]
            {
                ServiceStatuses.Activo,
                ServiceStatuses.EnEjecucion,
                ServiceStatuses.Finalizado
            },
            ServiceStatuses.Finalizado => Array.Empty<string>(),
            _ => Array.Empty<string>()
        };

    public static void TransitionServiceStatus(
        Service service,
        string targetStatus,
        string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(service);

        if (!ServiceStatuses.IsValid(targetStatus))
        {
            throw new InvalidOperationException(
                $"El estado '{targetStatus}' no es compatible con los estados permitidos del servicio contratado.");
        }

        if (string.Equals(service.Status, targetStatus, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"El servicio {service.ServiceCode} ya se encuentra en el estado '{targetStatus}'.");
        }

        if (service.Status == ServiceStatuses.Finalizado)
        {
            throw new InvalidOperationException(
                $"El servicio {service.ServiceCode} ya se encuentra Finalizado y su cierre operativo es definitivo.");
        }

        var allowed = GetAllowedNextServiceStatuses(service.Status);
        if (!allowed.Contains(targetStatus, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"Transición no permitida para el servicio {service.ServiceCode}: no se puede pasar directamente de '{service.Status}' a '{targetStatus}'.");
        }

        if ((targetStatus == ServiceStatuses.Suspendido || targetStatus == ServiceStatuses.Finalizado) &&
            (string.IsNullOrWhiteSpace(notes) || notes.Trim().Length < 5))
        {
            var actionLabel = targetStatus == ServiceStatuses.Suspendido ? "suspender" : "finalizar";
            throw new InvalidOperationException(
                $"Para {actionLabel} el servicio {service.ServiceCode} es obligatorio registrar una nota o justificación operativa (mínimo 5 caracteres).");
        }

        var nowUtc = DateTime.UtcNow;
        service.Status = targetStatus;
        service.UpdatedAtUtc = nowUtc;

        if (targetStatus == ServiceStatuses.Finalizado && !service.EndDateUtc.HasValue)
        {
            service.EndDateUtc = nowUtc >= service.StartDateUtc ? nowUtc : service.StartDateUtc;
        }
    }

    public static IReadOnlyList<string> GetAllowedNextApplicationStages(string currentStatus) =>
        currentStatus switch
        {
            JobApplicationStatuses.Postulado => new[]
            {
                JobApplicationStatuses.FiltroCurricular,
                JobApplicationStatuses.EnEntrevistas,
                JobApplicationStatuses.Descartado
            },
            JobApplicationStatuses.FiltroCurricular => new[]
            {
                JobApplicationStatuses.EnEntrevistas,
                JobApplicationStatuses.Referencias,
                JobApplicationStatuses.Descartado
            },
            JobApplicationStatuses.EnEntrevistas => new[]
            {
                JobApplicationStatuses.Referencias,
                JobApplicationStatuses.TernaFinal,
                JobApplicationStatuses.OfertaPresentada,
                JobApplicationStatuses.Descartado
            },
            JobApplicationStatuses.Referencias => new[]
            {
                JobApplicationStatuses.TernaFinal,
                JobApplicationStatuses.OfertaPresentada,
                JobApplicationStatuses.Descartado
            },
            JobApplicationStatuses.TernaFinal => new[]
            {
                JobApplicationStatuses.OfertaPresentada,
                JobApplicationStatuses.Contratado,
                JobApplicationStatuses.Descartado
            },
            JobApplicationStatuses.OfertaPresentada => new[]
            {
                JobApplicationStatuses.Contratado,
                JobApplicationStatuses.Descartado
            },
            JobApplicationStatuses.Contratado => Array.Empty<string>(),
            JobApplicationStatuses.Descartado => Array.Empty<string>(),
            _ => Array.Empty<string>()
        };

    public static JobApplicationHistory TransitionApplicationStatus(
        JobApplication application,
        string newStatus,
        string actorIdentifier,
        string? notes = null,
        string? discardReason = null,
        bool isSynthetic = false,
        long? selectionStageId = null)
    {
        ArgumentNullException.ThrowIfNull(application);

        if (!JobApplicationStatuses.IsValid(newStatus))
        {
            throw new InvalidOperationException(
                $"La etapa '{newStatus}' no pertenece al catálogo válido de etapas de selección (selection_stages).");
        }

        var previousStatus = application.Status;
        if (string.Equals(previousStatus, newStatus, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"La postulación ya se encuentra actualmente en la etapa '{newStatus}'.");
        }

        if (JobApplicationStatuses.IsTerminal(previousStatus))
        {
            throw new InvalidOperationException(
                $"La postulación se encuentra en etapa terminal '{previousStatus}' y no admite nuevas transiciones de selección.");
        }

        var allowedNext = GetAllowedNextApplicationStages(previousStatus);
        if (!allowedNext.Contains(newStatus, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"Transición de etapa no permitida: no es válido pasar de '{previousStatus}' directamente a '{newStatus}'.");
        }

        if (newStatus == JobApplicationStatuses.Descartado &&
            (string.IsNullOrWhiteSpace(discardReason) || discardReason.Trim().Length < 5))
        {
            throw new InvalidOperationException(
                "Es obligatorio registrar un motivo explícito (mínimo 5 caracteres) al descartar una postulación.");
        }

        var nowUtc = DateTime.UtcNow;

        application.Status = newStatus;
        if (selectionStageId.HasValue)
        {
            application.CurrentSelectionStageId = selectionStageId.Value;
        }

        if (newStatus == JobApplicationStatuses.Descartado)
        {
            application.DiscardReason = discardReason!.Trim();
        }

        application.UpdatedAtUtc = nowUtc;

        var history = new JobApplicationHistory
        {
            JobApplication = application,
            JobApplicationId = application.Id,
            SelectionStageId = selectionStageId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedByActor = string.IsNullOrWhiteSpace(actorIdentifier)
                ? "Operador Local (Sesión Sin Autenticar)"
                : actorIdentifier.Trim(),
            Notes = notes,
            ChangedAtUtc = nowUtc,
            IsSyntheticData = isSynthetic
        };

        application.Histories.Add(history);
        return history;
    }

    public static void ValidateServiceForVacancy(Service service, long expectedClientId)
    {
        ArgumentNullException.ThrowIfNull(service);

        if (service.ClientId != expectedClientId)
        {
            throw new InvalidOperationException(
                $"El servicio {service.ServiceCode} pertenece a otra empresa cliente y no puede asociarse a esta vacante.");
        }

        if (!ServiceStatuses.CanReceiveVacancies(service.Status))
        {
            throw new InvalidOperationException(
                $"El servicio {service.ServiceCode} se encuentra en estado '{service.Status}' y no está habilitado para abrir nuevas vacantes. Debe estar 'Activo' o 'EnEjecucion'.");
        }
    }

    public static IReadOnlyList<string> GetAllowedNextJobPositionStatuses(string currentStatus) =>
        currentStatus switch
        {
            JobPositionStatuses.Borrador => new[]
            {
                JobPositionStatuses.Activa,
                JobPositionStatuses.Cancelada
            },
            JobPositionStatuses.Activa => new[]
            {
                JobPositionStatuses.EnEvaluacion,
                JobPositionStatuses.Cerrada,
                JobPositionStatuses.Cancelada
            },
            JobPositionStatuses.EnEvaluacion => new[]
            {
                JobPositionStatuses.Activa,
                JobPositionStatuses.Cerrada,
                JobPositionStatuses.Cancelada
            },
            JobPositionStatuses.Cerrada => Array.Empty<string>(),
            JobPositionStatuses.Cancelada => Array.Empty<string>(),
            _ => Array.Empty<string>()
        };

    public static void TransitionJobPositionStatus(
        JobPosition jobPosition,
        string targetStatus,
        string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(jobPosition);

        if (!JobPositionStatuses.IsValid(targetStatus))
        {
            throw new InvalidOperationException(
                $"El estado '{targetStatus}' no pertenece a los estados permitidos de vacantes en PostgreSQL.");
        }

        if (string.Equals(jobPosition.Status, targetStatus, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"La vacante {jobPosition.JobCode} ya se encuentra en el estado '{targetStatus}'.");
        }

        if (JobPositionStatuses.IsClosedOrCancelled(jobPosition.Status))
        {
            throw new InvalidOperationException(
                $"La vacante {jobPosition.JobCode} se encuentra '{jobPosition.Status}' y no puede modificarse arbitrariamente sin ejecutar una acción formal de reapertura.");
        }

        var allowed = GetAllowedNextJobPositionStatuses(jobPosition.Status);
        if (!allowed.Contains(targetStatus, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"Transición no permitida para la vacante {jobPosition.JobCode}: no se puede pasar directamente de '{jobPosition.Status}' a '{targetStatus}'.");
        }

        if (JobPositionStatuses.IsClosedOrCancelled(targetStatus) &&
            (string.IsNullOrWhiteSpace(notes) || notes.Trim().Length < 5))
        {
            var actionVerb = targetStatus == JobPositionStatuses.Cerrada ? "cerrar" : "cancelar";
            throw new InvalidOperationException(
                $"Para {actionVerb} la vacante {jobPosition.JobCode} es obligatorio registrar una nota o justificación operativa (mínimo 5 caracteres).");
        }

        var nowUtc = DateTime.UtcNow;
        jobPosition.Status = targetStatus;
        jobPosition.UpdatedAtUtc = nowUtc;

        if (JobPositionStatuses.IsClosedOrCancelled(targetStatus))
        {
            jobPosition.ClosedAtUtc = nowUtc >= jobPosition.OpenedAtUtc ? nowUtc : jobPosition.OpenedAtUtc;
        }
        else
        {
            jobPosition.ClosedAtUtc = null;
        }
    }

    public static void ReopenJobPosition(
        JobPosition jobPosition,
        string reopeningReason)
    {
        ArgumentNullException.ThrowIfNull(jobPosition);

        if (!JobPositionStatuses.IsClosedOrCancelled(jobPosition.Status))
        {
            throw new InvalidOperationException(
                $"La acción formal de reapertura solo aplica a vacantes 'Cerrada' o 'Cancelada'. Estado actual de {jobPosition.JobCode}: '{jobPosition.Status}'.");
        }

        if (string.IsNullOrWhiteSpace(reopeningReason) || reopeningReason.Trim().Length < 5)
        {
            throw new InvalidOperationException(
                $"Para reabrir formalmente la vacante {jobPosition.JobCode} es obligatorio indicar el motivo de reapertura (mínimo 5 caracteres).");
        }

        jobPosition.Status = JobPositionStatuses.Activa;
        jobPosition.ClosedAtUtc = null;
        jobPosition.UpdatedAtUtc = DateTime.UtcNow;
    }

    public static void ValidateApplicationEligibleForInterview(JobApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);

        if (JobApplicationStatuses.IsTerminal(application.Status))
        {
            throw new InvalidOperationException(
                $"La postulación #{application.Id} se encuentra en etapa terminal '{application.Status}' y no admite programar nuevas entrevistas.");
        }

        if (application.JobPosition is not null)
        {
            if (application.JobPosition.Status != JobPositionStatuses.Activa &&
                application.JobPosition.Status != JobPositionStatuses.EnEvaluacion)
            {
                throw new InvalidOperationException(
                    $"La vacante {application.JobPosition.JobCode} se encuentra en estado '{application.JobPosition.Status}' y no admite programar entrevistas.");
            }
        }
    }

    public static void RescheduleInterview(
        Interview interview,
        DateTime newScheduledAtUtc,
        string reason)
    {
        ArgumentNullException.ThrowIfNull(interview);

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new InvalidOperationException(
                $"Solo se pueden reprogramar entrevistas en estado 'Programada' o 'Reprogramada'. Estado actual: '{interview.Status}'.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            throw new InvalidOperationException(
                "Es obligatorio registrar el motivo de reprogramación (mínimo 5 caracteres).");
        }

        var normalizedNewUtc = CostaRicaTimeHelper.EnsureUtc(newScheduledAtUtc);
        if (Math.Abs((normalizedNewUtc - interview.ScheduledAtUtc).TotalMinutes) < 1)
        {
            throw new InvalidOperationException(
                "La nueva fecha y hora de reprogramación debe ser distinta al horario actual.");
        }

        interview.ScheduledAtUtc = normalizedNewUtc;
        interview.Status = InterviewStatuses.Reprogramada;
        interview.UpdatedAtUtc = DateTime.UtcNow;
    }

    public static void CancelInterview(
        Interview interview,
        string cancellationReason,
        string? cancellationType = null)
    {
        ArgumentNullException.ThrowIfNull(interview);

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new InvalidOperationException(
                $"No se puede cancelar una entrevista que ya se encuentra en estado '{interview.Status}'.");
        }

        if (string.IsNullOrWhiteSpace(cancellationReason) || cancellationReason.Trim().Length < 5)
        {
            throw new InvalidOperationException(
                "Es obligatorio registrar el motivo de cancelación o ausencia (mínimo 5 caracteres).");
        }

        interview.Status = InterviewStatuses.Cancelada;
        interview.ResultOutcome = string.IsNullOrWhiteSpace(cancellationType)
            ? InterviewOutcomes.CanceladaOperativamente
            : cancellationType.Trim();
        interview.CompletedAtUtc = null;
        interview.UpdatedAtUtc = DateTime.UtcNow;
    }

    public static void MarkInterviewNoShow(
        Interview interview,
        string absenceNotes)
    {
        ArgumentNullException.ThrowIfNull(interview);

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new InvalidOperationException(
                $"No se puede registrar inasistencia sobre una entrevista en estado '{interview.Status}'.");
        }

        if (string.IsNullOrWhiteSpace(absenceNotes) || absenceNotes.Trim().Length < 5)
        {
            throw new InvalidOperationException(
                "Es obligatorio registrar el motivo u observaciones de inasistencia del candidato (mínimo 5 caracteres).");
        }

        interview.Status = InterviewStatuses.Cancelada;
        interview.ResultOutcome = InterviewOutcomes.AusenciaCandidato;
        interview.CompletedAtUtc = null;
        interview.UpdatedAtUtc = DateTime.UtcNow;
    }

    public static InterviewTemporalCoherenceAnalysis EvaluateInterviewTemporalCoherence(
        Interview interview,
        bool isBaselineSeed = false,
        DateTime? curriculumFilterReachedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(interview);

        if (interview.Status != InterviewStatuses.Completada || !interview.CompletedAtUtc.HasValue)
        {
            return new InterviewTemporalCoherenceAnalysis(false, false, null, null);
        }

        var scheduledUtc = CostaRicaTimeHelper.EnsureUtc(interview.ScheduledAtUtc);
        var completedUtc = CostaRicaTimeHelper.EnsureUtc(interview.CompletedAtUtc.Value);
        var earliestAllowedByScheduleUtc = scheduledUtc.AddMinutes(-InterviewEarlyCompletionToleranceMinutes);

        if (completedUtc < earliestAllowedByScheduleUtc)
        {
            var scheduledCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(scheduledUtc);
            var completedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(completedUtc);
            return new InterviewTemporalCoherenceAnalysis(
                HasTemporalAnomaly: true,
                IsExcludedFromBpmMetrics: true,
                AnomalyCode: "COMPLETED_BEFORE_SCHEDULED_SLOT",
                AnomalySummary:
                    $"Inconsistencia temporal histórica detectada: la realización efectiva ({completedCr} CR) fue registrada antes del horario programado ({scheduledCr} CR), fuera de la tolerancia operativa de {InterviewEarlyCompletionToleranceMinutes} minutos. El registro se conserva íntegro para trazabilidad y auditoría, pero se excluye de cálculos de secuencia BPM.");
        }

        if (!isBaselineSeed && interview.CreatedAtUtc != default)
        {
            var createdFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(interview.CreatedAtUtc);
            if (completedUtc < createdFloorUtc)
            {
                var createdCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(interview.CreatedAtUtc);
                var completedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(completedUtc);
                return new InterviewTemporalCoherenceAnalysis(
                    HasTemporalAnomaly: true,
                    IsExcludedFromBpmMetrics: true,
                    AnomalyCode: "COMPLETED_BEFORE_REGISTRATION",
                    AnomalySummary:
                        $"Inconsistencia temporal histórica detectada: la realización efectiva ({completedCr} CR) antecede al registro de la entrevista en el sistema ({createdCr} CR). El registro se conserva íntegro, pero se excluye de cálculos de secuencia BPM.");
            }
        }

        if (!isBaselineSeed && curriculumFilterReachedAtUtc.HasValue)
        {
            var filterFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(curriculumFilterReachedAtUtc.Value);
            if (completedUtc < filterFloorUtc)
            {
                var filterCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(curriculumFilterReachedAtUtc.Value);
                var completedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(completedUtc);
                return new InterviewTemporalCoherenceAnalysis(
                    HasTemporalAnomaly: true,
                    IsExcludedFromBpmMetrics: true,
                    AnomalyCode: "COMPLETED_BEFORE_CURRICULUM_FILTER",
                    AnomalySummary:
                        $"Inconsistencia temporal histórica detectada: la realización efectiva ({completedCr} CR) antecede a la etapa de Evaluación Curricular ({filterCr} CR). El registro se conserva íntegro, pero se excluye de cálculos de secuencia BPM.");
            }
        }

        return new InterviewTemporalCoherenceAnalysis(false, false, null, null);
    }

    public static void CompleteInterviewWithManualResult(
        Interview interview,
        string resultOutcome,
        string feedbackNotes,
        DateTime completedAtUtc,
        DateTime? referenceNowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(interview);

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new InvalidOperationException(
                $"No se puede registrar realización sobre una entrevista en estado '{interview.Status}'.");
        }

        if (!InterviewOutcomes.IsValidCompletionOutcome(resultOutcome))
        {
            throw new InvalidOperationException(
                $"El resultado '{resultOutcome}' no es válido. Utilice Favorable, FavorableConObservaciones, NoFavorable o AusenciaCandidato.");
        }

        if (resultOutcome.Trim() == InterviewOutcomes.AusenciaCandidato)
        {
            MarkInterviewNoShow(interview, feedbackNotes);
            return;
        }

        if (string.IsNullOrWhiteSpace(feedbackNotes) || feedbackNotes.Trim().Length < 8)
        {
            throw new InvalidOperationException(
                "Es obligatorio registrar las observaciones manuales del entrevistador (mínimo 8 caracteres).");
        }

        var nowUtc = CostaRicaTimeHelper.EnsureUtc(referenceNowUtc ?? DateTime.UtcNow);
        var normalizedCompleted = CostaRicaTimeHelper.EnsureUtc(completedAtUtc);
        var normalizedScheduled = CostaRicaTimeHelper.EnsureUtc(interview.ScheduledAtUtc);

        if (normalizedCompleted > nowUtc.AddMinutes(ClockSkewToleranceMinutes))
        {
            var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedCompleted);
            var currentCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(nowUtc);
            throw new InvalidOperationException(
                $"La fecha efectiva de realización ({attemptedCr} CR) no puede ubicarse en el futuro respecto al horario actual de Costa Rica ({currentCr} CR).");
        }

        var earliestAllowedByScheduleUtc = normalizedScheduled.AddMinutes(-InterviewEarlyCompletionToleranceMinutes);
        if (normalizedCompleted < earliestAllowedByScheduleUtc)
        {
            var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedCompleted);
            var scheduledCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedScheduled);
            var earliestCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(earliestAllowedByScheduleUtc);
            throw new InvalidOperationException(
                $"No se puede registrar la entrevista como realizada el {attemptedCr} (CR) porque está programada para el {scheduledCr} (CR). " +
                $"Solo se admite una tolerancia operativa justificada de hasta {InterviewEarlyCompletionToleranceMinutes} minutos antes del horario agendado (a partir de {earliestCr} CR). " +
                "Si la entrevista se adelantó a otra fecha u horario, ejecute primero una reprogramación formal y auditada.");
        }

        if (interview.JobApplication?.JobPosition != null)
        {
            var completedCrDate = CostaRicaTimeHelper.ToCostaRicaTime(normalizedCompleted).Date;
            var openedCrDate = CostaRicaTimeHelper.ToCostaRicaTime(interview.JobApplication.JobPosition.OpenedAtUtc).Date;
            if (completedCrDate < openedCrDate)
            {
                throw new InvalidOperationException(
                    "La fecha efectiva de realización no puede ser anterior a la fecha de apertura de la vacante.");
            }
        }

        if (interview.JobApplication != null && interview.JobApplication.ApplicationDateUtc != default)
        {
            var appFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(interview.JobApplication.ApplicationDateUtc);
            if (normalizedCompleted < appFloorUtc)
            {
                var appCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(interview.JobApplication.ApplicationDateUtc);
                throw new InvalidOperationException(
                    $"Inconsistencia temporal BPM: la fecha efectiva de realización no puede ser anterior al registro de la postulación ({appCr} CR).");
            }

            var filterHistory = interview.JobApplication.Histories?
                .Where(h => h.NewStatus == JobApplicationStatuses.FiltroCurricular)
                .OrderBy(h => h.ChangedAtUtc)
                .FirstOrDefault();

            if (filterHistory != null)
            {
                var normalizedFilterUtc = CostaRicaTimeHelper.EnsureUtc(filterHistory.ChangedAtUtc);
                var filterFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(normalizedFilterUtc);
                if (normalizedCompleted < filterFloorUtc)
                {
                    var filterCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedFilterUtc);
                    throw new InvalidOperationException(
                        $"Inconsistencia temporal BPM: la fecha efectiva de realización no puede ser anterior a la etapa de Evaluación Curricular ({filterCr} CR).");
                }

                if (normalizedCompleted < normalizedFilterUtc && normalizedFilterUtc <= nowUtc.AddMinutes(ClockSkewToleranceMinutes))
                {
                    normalizedCompleted = normalizedFilterUtc;
                }
            }
        }

        var isBaselineSeed = interview.Id > 0 && interview.Id <= 2 && interview.IsSyntheticData;
        if (!isBaselineSeed && interview.CreatedAtUtc != default)
        {
            var normalizedCreated = CostaRicaTimeHelper.EnsureUtc(interview.CreatedAtUtc);
            var createdFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(normalizedCreated);
            if (normalizedCompleted < createdFloorUtc)
            {
                var createdCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedCreated);
                var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedCompleted);
                throw new InvalidOperationException(
                    $"Inconsistencia temporal BPM: la fecha efectiva de realización ({attemptedCr} CR) no puede ser anterior al registro de programación de la entrevista en el sistema ({createdCr} CR).");
            }

            // Si el selector HTML (precisión por minuto) coincide en el mismo minuto de creación, alinear al segundo real para evitar intervalos negativos.
            if (normalizedCompleted < normalizedCreated && normalizedCreated <= nowUtc.AddMinutes(ClockSkewToleranceMinutes))
            {
                normalizedCompleted = normalizedCreated;
            }
        }

        interview.Status = InterviewStatuses.Completada;
        interview.ResultOutcome = resultOutcome.Trim();
        interview.CompletedAtUtc = normalizedCompleted;
        interview.UpdatedAtUtc = nowUtc;
    }

    public readonly record struct ClientDecisionTemporalCoherenceAnalysis(
        bool HasTemporalAnomaly,
        bool IsExcludedFromBpmMetrics,
        string? AnomalyCode,
        string? AnomalySummary);

    private static readonly IReadOnlySet<string> EligibleFinalistPresentationStages = new HashSet<string>(StringComparer.Ordinal)
    {
        JobApplicationStatuses.TernaFinal,
        JobApplicationStatuses.OfertaPresentada
    };

    private static readonly IReadOnlySet<string> PromotableToFinalistStages = new HashSet<string>(StringComparer.Ordinal)
    {
        JobApplicationStatuses.EnEntrevistas,
        JobApplicationStatuses.Referencias
    };

    public static bool IsDirectlyEligibleForFinalistPresentation(string? applicationStatus) =>
        !string.IsNullOrWhiteSpace(applicationStatus) && EligibleFinalistPresentationStages.Contains(applicationStatus.Trim());

    public static bool CanExplicitlyPromoteToFinalistStage(string? applicationStatus) =>
        !string.IsNullOrWhiteSpace(applicationStatus) && PromotableToFinalistStages.Contains(applicationStatus.Trim());

    public static void ValidateApplicationEligibleForClientPresentation(
        JobApplication application,
        long? expectedJobPositionId = null,
        long? expectedClientId = null,
        long? expectedCandidateId = null)
    {
        ArgumentNullException.ThrowIfNull(application);

        if (expectedJobPositionId.HasValue && expectedJobPositionId.Value != application.JobPositionId)
        {
            throw new InvalidOperationException(
                $"Relación inconsistente: la postulación #{application.Id} pertenece a la vacante #{application.JobPositionId} y no a la vacante #{expectedJobPositionId.Value}.");
        }

        if (expectedCandidateId.HasValue && expectedCandidateId.Value != application.CandidateId)
        {
            throw new InvalidOperationException(
                $"Relación inconsistente: la postulación #{application.Id} pertenece al candidato #{application.CandidateId} y no al candidato #{expectedCandidateId.Value}.");
        }

        if (application.JobPosition is null)
        {
            throw new InvalidOperationException("La postulación debe tener su vacante asociada cargada para validar elegibilidad.");
        }

        if (expectedClientId.HasValue && expectedClientId.Value != application.JobPosition.ClientId)
        {
            throw new InvalidOperationException(
                $"Relación inconsistente: la vacante '{application.JobPosition.JobCode}' pertenece al cliente #{application.JobPosition.ClientId} y no al cliente #{expectedClientId.Value}.");
        }

        if (application.JobPosition.Client is { IsActive: false })
        {
            throw new InvalidOperationException(
                $"No se puede presentar un finalista a la empresa cliente '{application.JobPosition.Client.Name}' porque su ficha se encuentra inactiva.");
        }

        if (application.JobPosition.Status != JobPositionStatuses.Activa &&
            application.JobPosition.Status != JobPositionStatuses.EnEvaluacion)
        {
            throw new InvalidOperationException(
                $"La vacante '{application.JobPosition.JobCode}' se encuentra en estado '{application.JobPosition.Status}'. Solo se pueden presentar finalistas en vacantes 'Activa' o 'EnEvaluacion'.");
        }

        if (JobApplicationStatuses.IsTerminal(application.Status))
        {
            throw new InvalidOperationException(
                $"La postulación #{application.Id} ya se encuentra cerrada en estado '{application.Status}' y no admite presentación a cliente.");
        }

        if (!IsDirectlyEligibleForFinalistPresentation(application.Status))
        {
            if (CanExplicitlyPromoteToFinalistStage(application.Status))
            {
                throw new InvalidOperationException(
                    $"La postulación #{application.Id} se encuentra en etapa '{application.Status}' y aún no figura como finalista. Debe promoverse explícitamente a 'TernaFinal' u 'OfertaPresentada' (sin transición automática silenciosa) antes de presentarla al cliente.");
            }

            throw new InvalidOperationException(
                $"La postulación #{application.Id} se encuentra en etapa temprana '{application.Status}'. Debe completar evaluación curricular y entrevistas, y alcanzar 'TernaFinal' antes de presentarse al cliente.");
        }
    }

    public static (DateTime NormalizedPresentedUtc, DateTime NormalizedDeadlineUtc) ValidateAndNormalizeClientPresentationTimestamps(
        DateTime presentedAtUtc,
        DateTime decisionDeadlineUtc,
        JobApplication application,
        DateTime? referenceNowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(application);

        var nowUtc = CostaRicaTimeHelper.EnsureUtc(referenceNowUtc ?? DateTime.UtcNow);
        var normalizedPresented = CostaRicaTimeHelper.EnsureUtc(presentedAtUtc);
        var normalizedDeadline = CostaRicaTimeHelper.EnsureUtc(decisionDeadlineUtc);

        if (normalizedPresented > nowUtc.AddMinutes(ClockSkewToleranceMinutes))
        {
            var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
            var currentCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(nowUtc);
            throw new InvalidOperationException(
                $"La fecha efectiva de presentación al cliente ({attemptedCr} CR) no puede ubicarse en el futuro respecto al horario actual ({currentCr} CR).");
        }

        if (application.JobPosition != null)
        {
            var presentedCrDate = CostaRicaTimeHelper.ToCostaRicaTime(normalizedPresented).Date;
            var openedCrDate = CostaRicaTimeHelper.ToCostaRicaTime(application.JobPosition.OpenedAtUtc).Date;
            if (presentedCrDate < openedCrDate)
            {
                throw new InvalidOperationException(
                    "La fecha de presentación al cliente no puede ser anterior a la fecha de apertura de la vacante.");
            }
        }

        if (application.ApplicationDateUtc != default)
        {
            var normalizedAppDate = CostaRicaTimeHelper.EnsureUtc(application.ApplicationDateUtc);
            var appFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(normalizedAppDate);
            if (normalizedPresented < appFloorUtc)
            {
                var appCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedAppDate);
                var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
                throw new InvalidOperationException(
                    $"Inconsistencia temporal BPM: la presentación al cliente ({attemptedCr} CR) no puede anteceder al registro de la postulación ({appCr} CR).");
            }

            if (normalizedPresented < normalizedAppDate && normalizedAppDate <= nowUtc.AddMinutes(ClockSkewToleranceMinutes))
            {
                normalizedPresented = normalizedAppDate;
            }
        }

        if (normalizedDeadline <= normalizedPresented.AddMinutes(14))
        {
            var presentedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
            var deadlineCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDeadline);
            throw new InvalidOperationException(
                $"La fecha límite esperada de respuesta ({deadlineCr} CR) debe ser posterior a la fecha de presentación al cliente ({presentedCr} CR) por al menos 15 minutos.");
        }

        return (normalizedPresented, normalizedDeadline);
    }

    public static DateTime ValidateAndApplyClientDecisionResponse(
        ClientDecision decision,
        DateTime presentedAtUtc,
        string outcomeCode,
        DateTime decisionDateUtc,
        string? decidedByContact,
        string reasonOrNotes,
        bool isCurrentlyDefinitive,
        bool isFormalCorrection = false,
        string? correctionReason = null,
        DateTime? referenceNowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(decision);

        if (!ClientDecisionOutcomeCodes.IsValidResponseOutcome(outcomeCode))
        {
            throw new InvalidOperationException(
                $"El resultado '{outcomeCode}' no es válido. Utilice Aceptado, Rechazado, SolicitaInformacion, SolicitaEvaluacion, EnEspera o CanceladoRetirado.");
        }

        if (isCurrentlyDefinitive && !isFormalCorrection)
        {
            throw new InvalidOperationException(
                $"Esta presentación ya cuenta con una decisión definitiva registrada ('{decision.DecisionStatus}'). No se permite sobrescribirla silenciosamente; si requiere rectificar un error material, utilice una corrección formal auditada indicando la justificación.");
        }

        if (isFormalCorrection && (string.IsNullOrWhiteSpace(correctionReason) || correctionReason.Trim().Length < 10))
        {
            throw new InvalidOperationException(
                "Para rectificar formalmente una decisión definitiva es obligatorio documentar el motivo de corrección (mínimo 10 caracteres).");
        }

        if (string.IsNullOrWhiteSpace(reasonOrNotes) || reasonOrNotes.Trim().Length < 6)
        {
            throw new InvalidOperationException(
                "Es obligatorio documentar el motivo u observaciones de la respuesta del cliente (mínimo 6 caracteres).");
        }

        var nowUtc = CostaRicaTimeHelper.EnsureUtc(referenceNowUtc ?? DateTime.UtcNow);
        var normalizedPresented = CostaRicaTimeHelper.EnsureUtc(presentedAtUtc);
        var normalizedDecisionDate = CostaRicaTimeHelper.EnsureUtc(decisionDateUtc);

        if (normalizedDecisionDate > nowUtc.AddMinutes(ClockSkewToleranceMinutes))
        {
            var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDecisionDate);
            var currentCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(nowUtc);
            throw new InvalidOperationException(
                $"La fecha efectiva de respuesta ({attemptedCr} CR) no puede ubicarse en el futuro respecto al horario actual ({currentCr} CR).");
        }

        var presentedFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(normalizedPresented);
        if (normalizedDecisionDate < presentedFloorUtc)
        {
            var attemptedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDecisionDate);
            var presentedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
            throw new InvalidOperationException(
                $"Inconsistencia temporal BPM: la fecha efectiva de respuesta del cliente ({attemptedCr} CR) no puede ser anterior a la presentación del finalista ({presentedCr} CR).");
        }

        if (normalizedDecisionDate < normalizedPresented && normalizedPresented <= nowUtc.AddMinutes(ClockSkewToleranceMinutes))
        {
            normalizedDecisionDate = normalizedPresented;
        }

        var trimmedOutcome = outcomeCode.Trim();
        decision.DecisionStatus = ClientDecisionOutcomeCodes.MapToDatabaseStatus(trimmedOutcome);
        decision.DecisionDateUtc = normalizedDecisionDate;
        decision.DecidedByContact = string.IsNullOrWhiteSpace(decidedByContact) ? null : decidedByContact.Trim();
        decision.UpdatedAtUtc = nowUtc;

        return normalizedDecisionDate;
    }

    public static DateTime ValidateAndUpdateClientDecisionDeadline(
        ClientDecision decision,
        DateTime presentedAtUtc,
        DateTime newDeadlineUtc,
        string reason,
        bool isCurrentlyDefinitiveOrClosed,
        DateTime? referenceNowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(decision);

        if (isCurrentlyDefinitiveOrClosed)
        {
            throw new InvalidOperationException(
                "No se puede actualizar la fecha límite de compromiso de un caso que ya cuenta con decisión definitiva o cierre administrativo.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            throw new InvalidOperationException(
                "Es obligatorio documentar el motivo de actualización de la fecha compromiso (mínimo 5 caracteres).");
        }

        var nowUtc = CostaRicaTimeHelper.EnsureUtc(referenceNowUtc ?? DateTime.UtcNow);
        var normalizedPresented = CostaRicaTimeHelper.EnsureUtc(presentedAtUtc);
        var normalizedDeadline = CostaRicaTimeHelper.EnsureUtc(newDeadlineUtc);

        if (normalizedDeadline <= normalizedPresented)
        {
            var presentedCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
            throw new InvalidOperationException(
                $"La nueva fecha límite de respuesta debe ser posterior a la fecha de presentación ({presentedCr} CR).");
        }

        if (Math.Abs((normalizedDeadline - decision.DecisionDeadlineUtc).TotalMinutes) < 1)
        {
            throw new InvalidOperationException(
                "La nueva fecha límite de compromiso debe ser distinta a la fecha límite actual.");
        }

        decision.DecisionDeadlineUtc = normalizedDeadline;
        decision.UpdatedAtUtc = nowUtc;
        return normalizedDeadline;
    }

    public static ClientDecisionTemporalCoherenceAnalysis EvaluateClientDecisionTemporalCoherence(
        ClientDecision decision,
        DateTime presentedAtUtc,
        DateTime? applicationDateUtc = null,
        bool isBaselineSeed = false)
    {
        ArgumentNullException.ThrowIfNull(decision);

        var normalizedPresented = CostaRicaTimeHelper.EnsureUtc(presentedAtUtc);
        var presentedFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(normalizedPresented);
        var normalizedDeadline = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDeadlineUtc);

        if (!isBaselineSeed && applicationDateUtc.HasValue && applicationDateUtc.Value != default)
        {
            var appFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(applicationDateUtc.Value);
            if (normalizedPresented < appFloorUtc)
            {
                var presCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
                var appCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(applicationDateUtc.Value);
                return new ClientDecisionTemporalCoherenceAnalysis(
                    HasTemporalAnomaly: true,
                    IsExcludedFromBpmMetrics: true,
                    AnomalyCode: "PRESENTED_BEFORE_APPLICATION",
                    AnomalySummary:
                        $"Inconsistencia temporal histórica detectada: la presentación al cliente ({presCr} CR) antecede al registro de la postulación ({appCr} CR). El registro se conserva íntegro, pero se excluye de promedios BPM.");
            }
        }

        if (normalizedDeadline < presentedFloorUtc)
        {
            var presCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
            var deadCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDeadline);
            return new ClientDecisionTemporalCoherenceAnalysis(
                HasTemporalAnomaly: true,
                IsExcludedFromBpmMetrics: true,
                AnomalyCode: "DEADLINE_BEFORE_PRESENTATION",
                AnomalySummary:
                    $"Inconsistencia temporal histórica detectada: la fecha límite ({deadCr} CR) antecede a la presentación ({presCr} CR). El registro se excluye de promedios BPM.");
        }

        if (decision.DecisionDateUtc.HasValue)
        {
            var normalizedResponse = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDateUtc.Value);
            if (normalizedResponse < presentedFloorUtc)
            {
                var presCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresented);
                var respCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedResponse);
                return new ClientDecisionTemporalCoherenceAnalysis(
                    HasTemporalAnomaly: true,
                    IsExcludedFromBpmMetrics: true,
                    AnomalyCode: "RESPONSE_BEFORE_PRESENTATION",
                    AnomalySummary:
                        $"Inconsistencia temporal histórica detectada: la fecha de respuesta ({respCr} CR) antecede a la presentación del finalista ({presCr} CR). El registro se conserva para auditoría, pero se excluye de promedios BPM.");
            }
        }

        return new ClientDecisionTemporalCoherenceAnalysis(false, false, null, null);
    }
}
