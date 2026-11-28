using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Models;

namespace AgileTalent360.WebApi.Domain;

/// <summary>
/// Reglas de dominio críticas para garantizar las invariantes de negocio desde el Bloque 1.
/// </summary>
public static class DomainWorkflowRules
{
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
        ArgumentNullException.ThrowIfNull(contract);

        if (!contract.IsAccepted || contract.Status != ContractStatuses.Aceptado || !contract.AcceptedAtUtc.HasValue)
        {
            throw new InvalidOperationException(
                "No se puede generar ni activar un servicio mientras el contrato no haya sido aceptado y formalizado.");
        }

        if (contract.Service is not null)
        {
            throw new InvalidOperationException(
                "Este contrato ya cuenta con un servicio asociado. No se permiten servicios duplicados para la misma oportunidad/contrato.");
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
            Status = ServiceStatuses.Activo,
            StartDateUtc = CostaRicaTimeHelper.EnsureUtc(contract.StartDateUtc),
            EndDateUtc = CostaRicaTimeHelper.EnsureUtc(contract.EndDateUtc),
            IsSyntheticData = isSynthetic,
            CreatedAtUtc = DateTime.UtcNow
        };

        contract.Service = service;
        return service;
    }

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

        if (newStatus == JobApplicationStatuses.Descartado && string.IsNullOrWhiteSpace(discardReason))
        {
            throw new InvalidOperationException("Debe indicar una observación o motivo al descartar una postulación.");
        }

        var previousStatus = application.Status;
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
}
