using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Contracts;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public interface IContractManagementService
{
    Task<ContractFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default);

    Task<ContractsListResponseDto> GetContractsAsync(
        string? search = null,
        long? clientId = null,
        long? opportunityId = null,
        string? status = null,
        string? currency = null,
        CancellationToken cancellationToken = default);

    Task<ContractDetailDto> GetContractDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<ContractDetailDto> CreateContractAsync(
        CreateContractRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ContractDetailDto> UpdateContractAsync(
        long id,
        UpdateContractRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ContractDetailDto> AcceptContractAsync(
        long id,
        AcceptContractRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class ContractManagementService : IContractManagementService
{
    private const string AuditModule = "CRM - Contratos";
    private const string AcceptanceMarkerPrefix = "[Confirmación de Aceptación";

    private static readonly IReadOnlyList<string> SupportedFeeTypesList = new[]
    {
        "TarifaFija",
        "PorcentajeSalarioAnual",
        "RetainerMensual",
        "ConsultoriaPorEtapa",
        "TarifaMensualPorRecurso",
        "TarifaPorHora",
        "AdministracionNomina"
    };

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"(\d+)$", RegexOptions.Compiled)]
    private static partial Regex TrailingDigitsRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IActorContextResolver _actorResolver;

    public ContractManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        IActorContextResolver actorResolver)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _actorResolver = actorResolver;
    }

    public async Task<ContractFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default)
    {
        // Oportunidades abiertas que todavía NO tienen contrato registrado (1:0..1 por IX_contracts_OpportunityId)
        var eligibleOpps = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Include(o => o.Client!)
                .ThenInclude(c => c.Contacts)
            .Include(o => o.ServiceCatalogItem)
            .Include(o => o.Contract)
            .Where(o => o.Status == OpportunityStatuses.Abierta && o.Contract == null && o.Client != null && o.Client.IsActive)
            .OrderByDescending(o => o.Probability)
            .ThenByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new ContractClientFilterOptionDto
            {
                Id = c.Id,
                ClientCode = c.ClientCode,
                Name = c.Name,
                IsActive = c.IsActive
            })
            .ToListAsync(cancellationToken);

        var services = await _dbContext.ServiceCatalogItems
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.IsOperationalInCurrentPhase)
            .ThenBy(s => s.Id)
            .Select(s => new ContractServiceOptionDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name,
                IsOperationalInCurrentPhase = s.IsOperationalInCurrentPhase
            })
            .ToListAsync(cancellationToken);

        return new ContractFormCatalogsDto
        {
            EligibleOpportunities = eligibleOpps
                .Select(o =>
                {
                    var primaryContact = o.Client?.Contacts
                        .Where(ct => ct.IsActive)
                        .OrderByDescending(ct => ct.IsPrimary)
                        .ThenBy(ct => ct.Id)
                        .FirstOrDefault();

                    return new ContractEligibleOpportunityOptionDto
                    {
                        Id = o.Id,
                        OpportunityCode = o.OpportunityCode,
                        Title = o.Title,
                        Stage = o.Stage,
                        StageDisplayName = OpportunityManagementService.GetStageDisplayName(o.Stage),
                        Probability = o.Probability,
                        ClientId = o.ClientId,
                        ClientCode = o.Client?.ClientCode ?? string.Empty,
                        ClientName = o.Client?.Name ?? string.Empty,
                        PrimaryContactName = primaryContact?.FullName,
                        ServiceCatalogItemId = o.ServiceCatalogItemId,
                        ServiceCode = o.ServiceCatalogItem?.Code ?? string.Empty,
                        ServiceName = o.ServiceCatalogItem?.Name ?? string.Empty,
                        EstimatedAmount = o.EstimatedAmount,
                        Currency = o.Currency,
                        IsSyntheticData = o.IsSyntheticData
                    };
                })
                .ToList(),
            Clients = clients,
            ServiceCatalogItems = services,
            SupportedFeeTypes = SupportedFeeTypesList
        };
    }

    public async Task<ContractsListResponseDto> GetContractsAsync(
        string? search = null,
        long? clientId = null,
        long? opportunityId = null,
        string? status = null,
        string? currency = null,
        CancellationToken cancellationToken = default)
    {
        var allContracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Opportunity)
            .Include(c => c.ServiceCatalogItem)
            .Include(c => c.Service)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

        // KPIs globales sobre la base real antes de filtros visuales (separados estrictamente por moneda CRC vs USD)
        var acceptedList = allContracts.Where(c => c.IsAccepted && c.Status == ContractStatuses.Aceptado).ToList();
        var pendingList = allContracts.Where(c =>
            !c.IsAccepted &&
            (c.Status == ContractStatuses.Borrador || c.Status == ContractStatuses.PendienteAceptacion)).ToList();

        var acceptedCrc = acceptedList.Where(c => c.Currency == CurrencyCodes.CRC).Sum(c => c.AgreedAmount);
        var pendingCrc = pendingList.Where(c => c.Currency == CurrencyCodes.CRC).Sum(c => c.AgreedAmount);

        var acceptedUsd = acceptedList.Where(c => c.Currency == CurrencyCodes.USD).Sum(c => c.AgreedAmount);
        var pendingUsd = pendingList.Where(c => c.Currency == CurrencyCodes.USD).Sum(c => c.AgreedAmount);

        var readyForServiceActivation = acceptedList.Count(c =>
            c.Service is null || c.Service.Status == ServiceStatuses.PendienteActivacion);

        IEnumerable<Contract> filtered = allContracts;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(c =>
                c.ContractNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Client?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Client?.ClientCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Opportunity?.OpportunityCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Opportunity?.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.ServiceCatalogItem?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (clientId.HasValue && clientId.Value > 0)
        {
            filtered = filtered.Where(c => c.ClientId == clientId.Value);
        }

        if (opportunityId.HasValue && opportunityId.Value > 0)
        {
            filtered = filtered.Where(c => c.OpportunityId == opportunityId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = filtered.Where(c => string.Equals(c.Status, status.Trim(), StringComparison.Ordinal));
        }

        if (!string.IsNullOrWhiteSpace(currency))
        {
            filtered = filtered.Where(c => string.Equals(c.Currency, currency.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        return new ContractsListResponseDto
        {
            Items = filtered.Select(MapToItemDto).ToList(),
            TotalCount = allContracts.Count,
            DraftCount = allContracts.Count(c => c.Status == ContractStatuses.Borrador),
            PendingAcceptanceCount = allContracts.Count(c => c.Status == ContractStatuses.PendienteAceptacion),
            AcceptedCount = acceptedList.Count,
            CancelledCount = allContracts.Count(c => c.Status == ContractStatuses.Cancelado),
            ReadyForServiceActivationCount = readyForServiceActivation,
            AcceptedAmountCrc = Math.Round(acceptedCrc, 2, MidpointRounding.AwayFromZero),
            PendingFormalizationAmountCrc = Math.Round(pendingCrc, 2, MidpointRounding.AwayFromZero),
            AcceptedAmountUsd = Math.Round(acceptedUsd, 2, MidpointRounding.AwayFromZero),
            PendingFormalizationAmountUsd = Math.Round(pendingUsd, 2, MidpointRounding.AwayFromZero)
        };
    }

    public async Task<ContractDetailDto> GetContractDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var contract = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client!)
                .ThenInclude(cl => cl.Contacts)
            .Include(c => c.Opportunity)
            .Include(c => c.ServiceCatalogItem)
            .Include(c => c.Service)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el contrato comercial con identificador #{id}.");

        var contacts = (contract.Client?.Contacts ?? Array.Empty<ClientContact>())
            .Where(ct => ct.IsActive)
            .OrderByDescending(ct => ct.IsPrimary)
            .ThenBy(ct => ct.FullName)
            .Select(ct => new ContractClientContactDto
            {
                Id = ct.Id,
                FullName = ct.FullName,
                JobTitle = ct.JobTitle,
                Email = ct.Email,
                IsPrimary = ct.IsPrimary
            })
            .ToList();

        var auditTrail = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityName == "Contract" && a.EntityId == contract.ContractNumber)
            .OrderByDescending(a => a.Timestamp)
            .ThenByDescending(a => a.Id)
            .Take(20)
            .Select(a => new ContractAuditEntryDto
            {
                Id = a.Id,
                Action = a.Action,
                ActorType = a.ActorType,
                PerformedBy = a.PerformedBy,
                TimestampCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(a.Timestamp),
                Details = a.Details,
                IsSyntheticData = a.IsSyntheticData
            })
            .ToListAsync(cancellationToken);

        return new ContractDetailDto
        {
            Contract = MapToItemDto(contract),
            ClientContacts = contacts,
            AuditTrail = auditTrail
        };
    }

    public async Task<ContractDetailDto> CreateContractAsync(
        CreateContractRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanTitle = CollapseSpaces(request.Title);
        if (cleanTitle.Length < 4)
        {
            throw new DomainValidationException("El título del contrato comercial debe contener al menos 4 caracteres.");
        }

        var initialStatus = CollapseSpaces(request.InitialStatus);
        if (initialStatus == ContractStatuses.Aceptado)
        {
            throw new DomainValidationException(
                "Un contrato no puede crearse directamente como Aceptado. Regístrelo en estado Borrador o PendienteAceptacion y luego formalice explícitamente la aceptación del cliente.");
        }

        if (initialStatus != ContractStatuses.Borrador &&
            initialStatus != ContractStatuses.PendienteAceptacion)
        {
            throw new DomainValidationException(
                $"El estado inicial '{request.InitialStatus}' no es válido. Use Borrador o PendienteAceptacion.");
        }

        var cleanFeeType = NormalizeFeeType(request.FeeType);

        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? CurrencyCodes.Default
            : request.Currency.Trim().ToUpperInvariant();

        if (!CurrencyCodes.IsValid(currency))
        {
            throw new DomainValidationException($"La moneda '{request.Currency}' no está soportada. Utilice CRC o USD.");
        }

        if (request.AgreedAmount < 0)
        {
            throw new DomainValidationException("El monto contractual acordado no puede ser negativo.");
        }

        var opportunity = await _dbContext.CommercialOpportunities
            .Include(o => o.Client)
            .Include(o => o.Contract)
            .FirstOrDefaultAsync(o => o.Id == request.OpportunityId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe la oportunidad comercial con identificador #{request.OpportunityId}.");

        if (opportunity.Contract is not null)
        {
            throw new DomainConflictException(
                $"La oportunidad comercial {opportunity.OpportunityCode} ya cuenta con el contrato {opportunity.Contract.ContractNumber}. No se permiten contratos duplicados para la misma oportunidad.");
        }

        if (opportunity.Status == OpportunityStatuses.Perdida)
        {
            throw new DomainValidationException(
                "No se puede generar un contrato para una oportunidad cerrada como Perdida.");
        }

        if (opportunity.Client is null || !opportunity.Client.IsActive)
        {
            throw new DomainValidationException(
                "La empresa cliente asociada a la oportunidad se encuentra inactiva.");
        }

        if (request.ClientId.HasValue && request.ClientId.Value > 0 && request.ClientId.Value != opportunity.ClientId)
        {
            throw new DomainValidationException(
                "El cliente indicado en el contrato debe coincidir estrictamente con la empresa cliente titular de la oportunidad comercial.");
        }

        if (!string.Equals(opportunity.Currency, currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException(
                $"La moneda del contrato ({currency}) debe coincidir con la moneda de la oportunidad comercial ({opportunity.Currency}) para evitar mezclar monedas sin conversión explícita.");
        }

        var serviceItem = await _dbContext.ServiceCatalogItems
            .FirstOrDefaultAsync(s => s.Id == request.ServiceCatalogItemId && s.IsActive, cancellationToken)
            ?? throw new DomainNotFoundException("El servicio comercial acordado no existe o no está activo en el catálogo.");

        var startUtc = CostaRicaTimeHelper.EnsureUtc(request.StartDate);
        var endUtc = CostaRicaTimeHelper.EnsureUtc(request.EndDate);
        if (endUtc.HasValue && endUtc.Value < startUtc)
        {
            throw new DomainValidationException(
                "La fecha de finalización de vigencia no puede ser anterior a la fecha de inicio del contrato.");
        }

        var monetary = new MonetaryAmount(request.AgreedAmount, currency);
        var cleanTerms = NullIfWhiteSpace(request.TermsSummary);
        var isSynthetic = request.IsSyntheticData || opportunity.IsSyntheticData;

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextNumber = await GenerateNextContractNumberAsync(cancellationToken);
                var nowUtc = DateTime.UtcNow;

                var contract = new Contract
                {
                    ContractNumber = nextNumber,
                    ClientId = opportunity.ClientId,
                    OpportunityId = opportunity.Id,
                    ServiceCatalogItemId = serviceItem.Id,
                    Title = cleanTitle,
                    FeeType = cleanFeeType,
                    AgreedAmount = monetary.Amount,
                    Currency = monetary.Currency,
                    StartDateUtc = startUtc,
                    EndDateUtc = endUtc,
                    Status = initialStatus,
                    IsAccepted = false,
                    AcceptedAtUtc = null,
                    AcceptedByClientContact = null,
                    TermsSummary = cleanTerms,
                    IsSyntheticData = isSynthetic,
                    CreatedAtUtc = nowUtc
                };

                _dbContext.Contracts.Add(contract);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: contract.Id,
                    EntityId: contract.ContractNumber,
                    Details: $"Contrato registrado en estado {initialStatus} (sin aceptar aún) para oportunidad {opportunity.OpportunityCode} y cliente {opportunity.Client.Name} por {monetary.Amount:N2} {monetary.Currency}.");
            },
            module: AuditModule,
            entityName: "Contract",
            action: "Creación de Contrato Comercial",
            isSyntheticData: isSynthetic,
            cancellationToken: cancellationToken);

        return await GetContractDetailAsync(createdId, cancellationToken);
    }

    public async Task<ContractDetailDto> UpdateContractAsync(
        long id,
        UpdateContractRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanTitle = CollapseSpaces(request.Title);
        if (cleanTitle.Length < 4)
        {
            throw new DomainValidationException("El título del contrato comercial debe contener al menos 4 caracteres.");
        }

        var targetStatus = CollapseSpaces(request.Status);
        if (targetStatus == ContractStatuses.Aceptado)
        {
            throw new DomainValidationException(
                "No se puede establecer el estado Aceptado mediante edición ordinaria. Utilice el proceso explícito de formalización de aceptación.");
        }

        if (targetStatus != ContractStatuses.Borrador &&
            targetStatus != ContractStatuses.PendienteAceptacion &&
            targetStatus != ContractStatuses.Cancelado)
        {
            throw new DomainValidationException(
                $"El estado '{request.Status}' no es válido. Use Borrador, PendienteAceptacion o Cancelado.");
        }

        var contract = await _dbContext.Contracts
            .Include(c => c.Opportunity)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el contrato comercial con identificador #{id}.");

        if (contract.IsAccepted || contract.Status == ContractStatuses.Aceptado)
        {
            throw new DomainConflictException(
                $"El contrato {contract.ContractNumber} ya fue aceptado y formalizado por el cliente; sus condiciones e importes son inmutables.");
        }

        var cleanFeeType = NormalizeFeeType(request.FeeType);
        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? CurrencyCodes.Default
            : request.Currency.Trim().ToUpperInvariant();

        if (!CurrencyCodes.IsValid(currency))
        {
            throw new DomainValidationException($"La moneda '{request.Currency}' no está soportada. Utilice CRC o USD.");
        }

        if (contract.Opportunity is not null &&
            !string.Equals(contract.Opportunity.Currency, currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException(
                $"La moneda del contrato ({currency}) debe coincidir con la moneda de la oportunidad vinculada ({contract.Opportunity.Currency}).");
        }

        if (request.AgreedAmount < 0)
        {
            throw new DomainValidationException("El monto contractual acordado no puede ser negativo.");
        }

        var serviceItem = await _dbContext.ServiceCatalogItems
            .FirstOrDefaultAsync(s => s.Id == request.ServiceCatalogItemId && s.IsActive, cancellationToken)
            ?? throw new DomainNotFoundException("El servicio comercial acordado no existe o no está activo en el catálogo.");

        var startUtc = CostaRicaTimeHelper.EnsureUtc(request.StartDate);
        var endUtc = CostaRicaTimeHelper.EnsureUtc(request.EndDate);
        if (endUtc.HasValue && endUtc.Value < startUtc)
        {
            throw new DomainValidationException(
                "La fecha de finalización de vigencia no puede ser anterior a la fecha de inicio del contrato.");
        }

        var monetary = new MonetaryAmount(request.AgreedAmount, currency);
        var cleanTerms = NullIfWhiteSpace(request.TermsSummary);

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                contract.ServiceCatalogItemId = serviceItem.Id;
                contract.Title = cleanTitle;
                contract.FeeType = cleanFeeType;
                contract.AgreedAmount = monetary.Amount;
                contract.Currency = monetary.Currency;
                contract.StartDateUtc = startUtc;
                contract.EndDateUtc = endUtc;
                contract.Status = targetStatus;
                contract.TermsSummary = cleanTerms;
                contract.UpdatedAtUtc = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                var actionNote = targetStatus == ContractStatuses.Cancelado
                    ? $"Contrato {contract.ContractNumber} marcado como Cancelado antes de aceptación."
                    : $"Contrato {contract.ContractNumber} actualizado ({targetStatus}, {monetary.Amount:N2} {monetary.Currency}).";

                return (
                    Result: contract.Id,
                    EntityId: contract.ContractNumber,
                    Details: actionNote);
            },
            module: AuditModule,
            entityName: "Contract",
            action: targetStatus == ContractStatuses.Cancelado
                ? "Cancelación de Contrato Comercial"
                : "Edición de Contrato Comercial",
            isSyntheticData: contract.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetContractDetailAsync(id, cancellationToken);
    }

    public async Task<ContractDetailDto> AcceptContractAsync(
        long id,
        AcceptContractRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanRepresentative = CollapseSpaces(request.AcceptedByClientContact);
        if (cleanRepresentative.Length < 3)
        {
            throw new DomainValidationException(
                "Para formalizar la aceptación del contrato debe indicar el nombre y cargo del representante del cliente (mínimo 3 caracteres).");
        }

        var cleanCondition = CollapseSpaces(request.AcceptanceCondition);
        if (cleanCondition.Length < 5)
        {
            throw new DomainValidationException(
                "Debe detallar bajo qué condición o medio se confirmó la aceptación contractual (mínimo 5 caracteres).");
        }

        var nowUtc = DateTime.UtcNow;
        var resolvedAcceptedUtc = request.AcceptedAt.HasValue
            ? CostaRicaTimeHelper.EnsureUtc(request.AcceptedAt.Value)
            : nowUtc;

        if (resolvedAcceptedUtc > nowUtc.AddMinutes(5))
        {
            throw new DomainValidationException(
                "La fecha y hora de confirmación de aceptación no puede registrarse en el futuro.");
        }

        var contract = await _dbContext.Contracts
            .Include(c => c.Client)
            .Include(c => c.Opportunity)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el contrato comercial con identificador #{id}.");

        if (contract.IsAccepted || contract.Status == ContractStatuses.Aceptado)
        {
            throw new DomainConflictException(
                $"El contrato {contract.ContractNumber} ya fue aceptado y formalizado anteriormente; no se permite formalizar dos veces el mismo acuerdo.");
        }

        if (contract.Status == ContractStatuses.Cancelado)
        {
            throw new DomainValidationException(
                $"No es posible registrar aceptación para el contrato {contract.ContractNumber} porque se encuentra en estado Cancelado.");
        }

        var opportunity = contract.Opportunity
            ?? throw new DomainNotFoundException("No se encontró la oportunidad comercial asociada a este contrato.");

        if (opportunity.Status == OpportunityStatuses.Perdida)
        {
            throw new DomainValidationException(
                $"No se puede aceptar el contrato porque la oportunidad vinculada ({opportunity.OpportunityCode}) fue cerrada como Perdida.");
        }

        var actor = _actorResolver.ResolveCurrentActor();
        var acceptanceModeLabel = contract.IsSyntheticData
            ? "Aceptación Simulada de Demostración"
            : "Aceptación Contractual Registrada";

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                // 1. Formalización explícita usando la regla de dominio de Contract
                contract.RegisterClientAcceptance(cleanRepresentative, resolvedAcceptedUtc);
                contract.TermsSummary = AppendAcceptanceMetadata(
                    contract.TermsSummary,
                    acceptanceModeLabel,
                    cleanCondition);

                // 2. Si se solicitó avanzar la oportunidad a «Contrato Firmado (100 % · Ganada)», ocurre dentro de la misma transacción atómica
                if (request.AdvanceOpportunityToSigned &&
                    opportunity.Stage != OpportunityStages.ContratoFirmado)
                {
                    var history = DomainWorkflowRules.TransitionOpportunityStage(
                        opportunity,
                        OpportunityStages.ContratoFirmado,
                        actor.ActorIdentifier,
                        contract,
                        notes: $"Contrato {contract.ContractNumber} aceptado por {cleanRepresentative} ({acceptanceModeLabel}: {cleanCondition}).",
                        isSynthetic: contract.IsSyntheticData);

                    _dbContext.OpportunityStageHistories.Add(history);

                    _auditService.StageEvent(
                        module: "CRM - Oportunidades",
                        entityName: "CommercialOpportunity",
                        entityId: opportunity.OpportunityCode,
                        action: "Cierre de Oportunidad como Ganada (Contrato Firmado)",
                        details: $"Oportunidad {opportunity.OpportunityCode} avanzó a Contrato Firmado (100 %) tras aceptación del contrato {contract.ContractNumber}.",
                        result: "Success",
                        isSyntheticData: opportunity.IsSyntheticData,
                        explicitActor: actor);
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: contract.Id,
                    EntityId: contract.ContractNumber,
                    Details: $"{acceptanceModeLabel} confirmada para {contract.ContractNumber} por '{cleanRepresentative}'. Condición: {cleanCondition}. Importe: {contract.AgreedAmount:N2} {contract.Currency}.");
            },
            module: AuditModule,
            entityName: "Contract",
            action: "Aceptación y Formalización de Contrato",
            isSyntheticData: contract.IsSyntheticData,
            explicitActor: actor,
            cancellationToken: cancellationToken);

        return await GetContractDetailAsync(id, cancellationToken);
    }

    private async Task<string> GenerateNextContractNumberAsync(CancellationToken cancellationToken)
    {
        var existingNumbers = await _dbContext.Contracts
            .AsNoTracking()
            .Select(c => c.ContractNumber)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var number in existingNumbers)
        {
            var match = TrailingDigitsRegex().Match(number ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var parsed) && parsed > maxSeq)
            {
                maxSeq = parsed;
            }
        }

        var nextSeq = maxSeq + 1;
        while (true)
        {
            var candidate = $"CTR-2026-{nextSeq:D3}";
            if (!existingNumbers.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            {
                return candidate;
            }
            nextSeq++;
        }
    }

    private static ContractListItemDto MapToItemDto(Contract c)
    {
        var (cleanTerms, acceptanceCondition) = SplitTermsAndAcceptanceCondition(c.TermsSummary);
        var oppStage = c.Opportunity?.Stage ?? string.Empty;
        var parsedSvc = c.Service is not null
            ? ServiceManagementService.ParseOperationalMetadata(c.Service)
            : null;
        var resolvedSvcResp = parsedSvc?.ResponsibleName
            ?? c.Opportunity?.ResponsibleName;

        return new ContractListItemDto
        {
            Id = c.Id,
            ContractNumber = c.ContractNumber,
            Title = c.Title,
            FeeType = c.FeeType,
            AgreedAmount = c.AgreedAmount,
            Currency = c.Currency,
            ClientId = c.ClientId,
            ClientCode = c.Client?.ClientCode ?? string.Empty,
            ClientName = c.Client?.Name ?? string.Empty,
            ClientIndustry = c.Client?.Industry ?? string.Empty,
            OpportunityId = c.OpportunityId,
            OpportunityCode = c.Opportunity?.OpportunityCode ?? string.Empty,
            OpportunityTitle = c.Opportunity?.Title ?? string.Empty,
            OpportunityStage = oppStage,
            OpportunityStageDisplayName = string.IsNullOrEmpty(oppStage)
                ? string.Empty
                : OpportunityManagementService.GetStageDisplayName(oppStage),
            OpportunityStatus = c.Opportunity?.Status ?? string.Empty,
            ServiceCatalogItemId = c.ServiceCatalogItemId,
            ServiceCode = c.ServiceCatalogItem?.Code ?? string.Empty,
            ServiceName = c.ServiceCatalogItem?.Name ?? string.Empty,
            OperationalServiceId = c.Service?.Id,
            OperationalServiceCode = c.Service?.ServiceCode,
            OperationalServiceStatus = c.Service?.Status,
            OperationalServiceStatusDisplayName = c.Service is not null
                ? ServiceManagementService.GetStatusDisplayName(c.Service.Status)
                : null,
            OperationalServiceDescription = parsedSvc?.CleanDescription,
            OperationalServiceResponsibleName = c.Service is not null ? resolvedSvcResp : null,
            OperationalServiceStartDateCostaRica = c.Service is not null
                ? CostaRicaTimeHelper.FormatCostaRicaIso(c.Service.StartDateUtc)
                : null,
            OperationalServiceEndDateCostaRica = c.Service?.EndDateUtc.HasValue == true
                ? CostaRicaTimeHelper.FormatCostaRicaIso(c.Service.EndDateUtc.Value)
                : null,
            StartDateUtc = c.StartDateUtc,
            StartDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(c.StartDateUtc),
            EndDateUtc = c.EndDateUtc,
            EndDateCostaRica = c.EndDateUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(c.EndDateUtc.Value)
                : null,
            Status = c.Status,
            IsAccepted = c.IsAccepted,
            AcceptedAtUtc = c.AcceptedAtUtc,
            AcceptedAtCostaRica = c.AcceptedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(c.AcceptedAtUtc.Value)
                : null,
            AcceptedByClientContact = c.AcceptedByClientContact,
            TermsSummary = c.TermsSummary,
            CleanTerms = cleanTerms,
            AcceptanceCondition = acceptanceCondition,
            IsSyntheticData = c.IsSyntheticData,
            CreatedAtUtc = c.CreatedAtUtc,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(c.CreatedAtUtc),
            UpdatedAtCostaRica = c.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(c.UpdatedAtUtc.Value)
                : null
        };
    }

    private static string NormalizeFeeType(string? rawFeeType)
    {
        var clean = CollapseSpaces(rawFeeType);
        var matched = SupportedFeeTypesList.FirstOrDefault(f =>
            string.Equals(f, clean, StringComparison.OrdinalIgnoreCase));

        if (matched is null)
        {
            throw new DomainValidationException(
                $"La modalidad de tarifa '{rawFeeType}' no es válida. Modalidades admitidas: {string.Join(", ", SupportedFeeTypesList)}.");
        }

        return matched;
    }

    private static string AppendAcceptanceMetadata(
        string? existingTerms,
        string modeLabel,
        string condition)
    {
        var (cleanBase, _) = SplitTermsAndAcceptanceCondition(existingTerms);
        var marker = $"{AcceptanceMarkerPrefix} ({modeLabel}): {condition}]";

        if (string.IsNullOrWhiteSpace(cleanBase))
        {
            return marker.Length <= 2000 ? marker : marker[..2000];
        }

        var combined = $"{cleanBase}\n{marker}";
        if (combined.Length <= 2000)
        {
            return combined;
        }

        var maxBase = Math.Max(100, 2000 - marker.Length - 2);
        return $"{cleanBase[..Math.Min(cleanBase.Length, maxBase)]}\n{marker}";
    }

    private static (string? CleanTerms, string? AcceptanceCondition) SplitTermsAndAcceptanceCondition(
        string? rawTerms)
    {
        if (string.IsNullOrWhiteSpace(rawTerms))
        {
            return (null, null);
        }

        var idx = rawTerms.IndexOf(AcceptanceMarkerPrefix, StringComparison.Ordinal);
        if (idx < 0)
        {
            return (rawTerms.Trim(), null);
        }

        var basePart = idx == 0 ? null : rawTerms[..idx].Trim();
        var markerPart = rawTerms[idx..].Trim();

        // Extraer texto posterior a "]: " o ": "
        var colonIdx = markerPart.IndexOf(": ", StringComparison.Ordinal);
        string? condition = null;
        if (colonIdx >= 0)
        {
            condition = markerPart[(colonIdx + 2)..].TrimEnd(']').Trim();
        }

        return (
            string.IsNullOrWhiteSpace(basePart) ? null : basePart,
            string.IsNullOrWhiteSpace(condition) ? markerPart : condition);
    }

    private static string CollapseSpaces(string? input) =>
        string.IsNullOrWhiteSpace(input)
            ? string.Empty
            : MultiSpaceRegex().Replace(input.Trim(), " ");

    private static string? NullIfWhiteSpace(string? input)
    {
        var collapsed = CollapseSpaces(input);
        return string.IsNullOrEmpty(collapsed) ? null : collapsed;
    }
}
