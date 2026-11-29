using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Services;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed record ParsedServiceOperationalMetadata(
    string CleanDescription,
    long? ResponsibleTeamMemberId,
    string? ResponsibleName,
    string? OperationalNotes);

public interface IServiceManagementService
{
    Task<ServiceFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default);

    Task<ServicesListResponseDto> GetServicesAsync(
        string? search = null,
        string? status = null,
        string? responsible = null,
        long? contractId = null,
        long? clientId = null,
        CancellationToken cancellationToken = default);

    Task<ServiceDetailDto> GetServiceDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<ServiceDetailDto> RegisterOrActivateServiceAsync(
        ActivateOrRegisterServiceRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceDetailDto> UpdateServiceOperationalInfoAsync(
        long id,
        UpdateServiceOperationalInfoRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceDetailDto> TransitionServiceStatusAsync(
        long id,
        TransitionServiceStatusRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class ServiceManagementService : IServiceManagementService
{
    private const string AuditModule = "Operación - Servicios Contratados";
    private const string RespMarkerPrefix = "[Resp:";
    private const string SegMarkerPrefix = "[Seg:";

    private static readonly IReadOnlyList<ServiceStatusDefinitionDto> OrderedStatuses = new[]
    {
        new ServiceStatusDefinitionDto
        {
            Code = ServiceStatuses.PendienteActivacion,
            DisplayName = "En Preparación (Pendiente Activación)",
            OperationalPhase = "Preparación",
            SequenceOrder = 1,
            RequiresNotesOnEnter = false,
            IsTerminal = false
        },
        new ServiceStatusDefinitionDto
        {
            Code = ServiceStatuses.Activo,
            DisplayName = "Activo (Orden Operativa)",
            OperationalPhase = "Activación",
            SequenceOrder = 2,
            RequiresNotesOnEnter = false,
            IsTerminal = false
        },
        new ServiceStatusDefinitionDto
        {
            Code = ServiceStatuses.EnEjecucion,
            DisplayName = "En Ejecución y Seguimiento",
            OperationalPhase = "Seguimiento",
            SequenceOrder = 3,
            RequiresNotesOnEnter = false,
            IsTerminal = false
        },
        new ServiceStatusDefinitionDto
        {
            Code = ServiceStatuses.Suspendido,
            DisplayName = "Suspendido Temporalmente",
            OperationalPhase = "Pausa Operativa",
            SequenceOrder = 4,
            RequiresNotesOnEnter = true,
            IsTerminal = false
        },
        new ServiceStatusDefinitionDto
        {
            Code = ServiceStatuses.Finalizado,
            DisplayName = "Finalizado (Cierre Operativo)",
            OperationalPhase = "Finalización",
            SequenceOrder = 5,
            RequiresNotesOnEnter = true,
            IsTerminal = true
        }
    };

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"(\d+)$", RegexOptions.Compiled)]
    private static partial Regex TrailingDigitsRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IActorContextResolver _actorResolver;

    public ServiceManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        IActorContextResolver actorResolver)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _actorResolver = actorResolver;
    }

    public async Task<ServiceFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var allContracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Opportunity!)
                .ThenInclude(o => o.ResponsibleTeamMember)
            .Include(c => c.ServiceCatalogItem)
            .Include(c => c.Service)
            .OrderByDescending(c => c.IsAccepted)
            .ThenByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        // Contratos aceptados sin orden operativa o con orden en PendienteActivacion (reutilizable sin duplicar)
        var eligibleContracts = allContracts
            .Where(c =>
                c.IsAccepted &&
                c.Status == ContractStatuses.Aceptado &&
                c.AcceptedAtUtc.HasValue &&
                c.Client != null &&
                c.Client.IsActive &&
                (c.Service == null || c.Service.Status == ServiceStatuses.PendienteActivacion))
            .Select(c => new ServiceEligibleContractOptionDto
            {
                ContractId = c.Id,
                ContractNumber = c.ContractNumber,
                ContractTitle = c.Title,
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
                SuggestedResponsibleTeamMemberId = c.Opportunity?.ResponsibleTeamMemberId,
                SuggestedResponsibleName = c.Opportunity?.ResponsibleTeamMember?.FullName ?? c.Opportunity?.ResponsibleName,
                ServiceCatalogItemId = c.ServiceCatalogItemId,
                CatalogCode = c.ServiceCatalogItem?.Code ?? string.Empty,
                CatalogName = c.ServiceCatalogItem?.Name ?? string.Empty,
                StartDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(c.StartDateUtc),
                EndDateCostaRica = c.EndDateUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(c.EndDateUtc.Value)
                    : null,
                AcceptedByClientContact = c.AcceptedByClientContact,
                AcceptedAtCostaRica = c.AcceptedAtUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(c.AcceptedAtUtc.Value)
                    : null,
                ExistingPendingServiceId = c.Service?.Id,
                ExistingPendingServiceCode = c.Service?.ServiceCode,
                IsSyntheticData = c.IsSyntheticData
            })
            .ToList();

        var contractOptions = allContracts
            .Select(c => new ServiceContractFilterOptionDto
            {
                Id = c.Id,
                ContractNumber = c.ContractNumber,
                Title = c.Title,
                ClientName = c.Client?.Name ?? string.Empty,
                Status = c.Status,
                IsAccepted = c.IsAccepted,
                HasService = c.Service != null,
                OperationalServiceCode = c.Service?.ServiceCode
            })
            .ToList();

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new ServiceClientFilterOptionDto
            {
                Id = c.Id,
                ClientCode = c.ClientCode,
                Name = c.Name,
                IsActive = c.IsActive
            })
            .ToListAsync(cancellationToken);

        var teamMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .Select(t => new ServiceTeamMemberOptionDto
            {
                Id = t.Id,
                MemberCode = t.MemberCode,
                FullName = t.FullName,
                RoleTitle = t.RoleTitle,
                Department = t.Department
            })
            .ToListAsync(cancellationToken);

        var catalogItems = await _dbContext.ServiceCatalogItems
            .AsNoTracking()
            .Include(s => s.Services)
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.IsOperationalInCurrentPhase)
            .ThenBy(s => s.Id)
            .Select(s => new ServiceCatalogOverviewItemDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name,
                Description = s.Description,
                IsOperationalInCurrentPhase = s.IsOperationalInCurrentPhase,
                IsActive = s.IsActive,
                RegisteredOrdersCount = s.Services.Count
            })
            .ToListAsync(cancellationToken);

        return new ServiceFormCatalogsDto
        {
            EligibleContracts = eligibleContracts,
            Contracts = contractOptions,
            Clients = clients,
            TeamMembers = teamMembers,
            ServiceCatalogItems = catalogItems,
            StatusDefinitions = OrderedStatuses
        };
    }

    public async Task<ServicesListResponseDto> GetServicesAsync(
        string? search = null,
        string? status = null,
        string? responsible = null,
        long? contractId = null,
        long? clientId = null,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var allServices = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Opportunity!)
                .ThenInclude(o => o.ResponsibleTeamMember)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ThenByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var readyContractsCount = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Service)
            .CountAsync(
                c => c.IsAccepted &&
                     c.Status == ContractStatuses.Aceptado &&
                     (c.Service == null || c.Service.Status == ServiceStatuses.PendienteActivacion),
                cancellationToken);

        var mappedAll = allServices
            .Select(s => MapToItemDto(s, teamLookup, nowUtc))
            .ToList();

        // KPIs globales antes de filtros visuales (separando CRC vs USD)
        var operationalActive = mappedAll
            .Where(s => s.Status == ServiceStatuses.Activo || s.Status == ServiceStatuses.EnEjecucion)
            .ToList();

        var activeCrc = operationalActive
            .Where(s => s.ContractCurrency == CurrencyCodes.CRC)
            .Sum(s => s.ContractAgreedAmount);

        var activeUsd = operationalActive
            .Where(s => s.ContractCurrency == CurrencyCodes.USD)
            .Sum(s => s.ContractAgreedAmount);

        var availableResponsibles = mappedAll
            .Select(s => s.ResponsibleName)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r)
            .ToList();

        IEnumerable<ServiceListItemDto> filtered = mappedAll;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(s =>
                s.ServiceCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.CatalogName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.CatalogCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.ClientName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.ClientCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.ContractNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.OpportunityCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.ResponsibleName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = filtered.Where(s =>
                string.Equals(s.Status, status.Trim(), StringComparison.Ordinal));
        }

        if (!string.IsNullOrWhiteSpace(responsible))
        {
            var respTrim = responsible.Trim();
            if (long.TryParse(respTrim, out var respMemberId))
            {
                filtered = filtered.Where(s => s.ResponsibleTeamMemberId == respMemberId);
            }
            else
            {
                filtered = filtered.Where(s =>
                    string.Equals(s.ResponsibleName, respTrim, StringComparison.OrdinalIgnoreCase) ||
                    s.ResponsibleName.Contains(respTrim, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (contractId.HasValue && contractId.Value > 0)
        {
            filtered = filtered.Where(s => s.ContractId == contractId.Value);
        }

        if (clientId.HasValue && clientId.Value > 0)
        {
            filtered = filtered.Where(s => s.ClientId == clientId.Value);
        }

        return new ServicesListResponseDto
        {
            Items = filtered.ToList(),
            TotalCount = mappedAll.Count,
            PendingActivationCount = mappedAll.Count(s => s.Status == ServiceStatuses.PendienteActivacion),
            ActiveCount = mappedAll.Count(s => s.Status == ServiceStatuses.Activo),
            InExecutionCount = mappedAll.Count(s => s.Status == ServiceStatuses.EnEjecucion),
            SuspendedCount = mappedAll.Count(s => s.Status == ServiceStatuses.Suspendido),
            FinishedCount = mappedAll.Count(s => s.Status == ServiceStatuses.Finalizado),
            ReadyContractsCount = readyContractsCount,
            TotalLinkedVacanciesCount = mappedAll.Sum(s => s.LinkedVacanciesCount),
            ActiveAmountCrc = Math.Round(activeCrc, 2, MidpointRounding.AwayFromZero),
            ActiveAmountUsd = Math.Round(activeUsd, 2, MidpointRounding.AwayFromZero),
            AvailableResponsibles = availableResponsibles
        };
    }

    public async Task<ServiceDetailDto> GetServiceDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var service = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client!)
                .ThenInclude(c => c.Contacts)
            .Include(s => s.Opportunity!)
                .ThenInclude(o => o.ResponsibleTeamMember)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el servicio contratado con identificador #{id}.");

        var contacts = (service.Client?.Contacts ?? Array.Empty<ClientContact>())
            .Where(ct => ct.IsActive)
            .OrderByDescending(ct => ct.IsPrimary)
            .ThenBy(ct => ct.FullName)
            .Select(ct => new ServiceClientContactDto
            {
                Id = ct.Id,
                FullName = ct.FullName,
                JobTitle = ct.JobTitle,
                Email = ct.Email,
                Phone = ct.Phone,
                IsPrimary = ct.IsPrimary
            })
            .ToList();

        var vacancies = service.JobPositions
            .OrderByDescending(j => j.OpenedAtUtc)
            .Select(j => new ServiceLinkedVacancySummaryDto
            {
                Id = j.Id,
                JobCode = j.JobCode,
                Title = j.Title,
                Priority = j.Priority,
                Status = j.Status,
                PlazasCount = j.PlazasCount,
                ResponsibleName = j.ResponsibleName,
                OpenedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(j.OpenedAtUtc),
                TargetFillDateCostaRica = j.TargetFillDateUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(j.TargetFillDateUtc.Value)
                    : null
            })
            .ToList();

        var auditTrail = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityName == "Service" && a.EntityId == service.ServiceCode)
            .OrderByDescending(a => a.Timestamp)
            .ThenByDescending(a => a.Id)
            .Take(25)
            .Select(a => new ServiceAuditEntryDto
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

        return new ServiceDetailDto
        {
            Service = MapToItemDto(service, teamLookup, nowUtc),
            ClientContacts = contacts,
            LinkedVacancies = vacancies,
            AuditTrail = auditTrail
        };
    }

    public async Task<ServiceDetailDto> RegisterOrActivateServiceAsync(
        ActivateOrRegisterServiceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanDescription = CollapseSpaces(request.Description);
        if (cleanDescription.Length < 5)
        {
            throw new DomainValidationException(
                "La descripción o alcance operativo del servicio contratado debe contener al menos 5 caracteres.");
        }

        var initialStatus = CollapseSpaces(request.InitialStatus);
        if (initialStatus != ServiceStatuses.PendienteActivacion &&
            initialStatus != ServiceStatuses.Activo)
        {
            throw new DomainValidationException(
                $"El estado inicial '{request.InitialStatus}' no es válido. Utilice 'PendienteActivacion' o 'Activo'.");
        }

        var contract = await _dbContext.Contracts
            .Include(c => c.Client)
            .Include(c => c.Opportunity)
            .Include(c => c.ServiceCatalogItem)
            .Include(c => c.Service)
            .FirstOrDefaultAsync(c => c.Id == request.ContractId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe el contrato comercial con identificador #{request.ContractId}.");

        if (!contract.IsAccepted || contract.Status != ContractStatuses.Aceptado || !contract.AcceptedAtUtc.HasValue)
        {
            throw new DomainValidationException(
                $"No es posible registrar ni activar un servicio para el contrato {contract.ContractNumber} porque aún no ha sido aceptado y formalizado por el cliente (estado actual: {contract.Status}).");
        }

        if (contract.Client is null || !contract.Client.IsActive)
        {
            throw new DomainValidationException(
                "La empresa cliente asociada al contrato no se encuentra activa para iniciar operaciones.");
        }

        if (contract.ServiceCatalogItem is null || !contract.ServiceCatalogItem.IsActive)
        {
            throw new DomainValidationException(
                "El ítem del catálogo comercial asociado al contrato no está activo.");
        }

        var (resolvedMemberId, resolvedMemberName) = await ResolveOperationalResponsibleAsync(
            request.ResponsibleTeamMemberId,
            request.ResponsibleName,
            cancellationToken);

        var startUtc = CostaRicaTimeHelper.EnsureUtc(request.StartDate);
        var endUtc = CostaRicaTimeHelper.EnsureUtc(request.EndDate);
        if (endUtc.HasValue && endUtc.Value < startUtc)
        {
            throw new DomainValidationException(
                "La fecha prevista de finalización no puede ser anterior a la fecha de inicio operativo del servicio.");
        }

        var cleanNotes = NullIfWhiteSpace(request.OperationalNotes);
        var encodedDescription = ComposeOperationalDescription(
            cleanDescription,
            resolvedMemberId,
            resolvedMemberName,
            cleanNotes);

        var isSynthetic = request.IsSyntheticData || contract.IsSyntheticData;
        var actor = _actorResolver.ResolveCurrentActor();

        // Regla crítica de unicidad y reutilización:
        // Si ya existe un servicio en estado PendienteActivacion para este contrato y ahora se solicita Activo,
        // reutilizamos el mismo registro sin duplicar la orden operativa.
        if (contract.Service is not null)
        {
            var existingService = contract.Service;
            if (existingService.Status == ServiceStatuses.PendienteActivacion &&
                initialStatus == ServiceStatuses.Activo)
            {
                var reusedId = await _auditService.ExecuteTransactionalAsync<long>(
                    async () =>
                    {
                        DomainWorkflowRules.TransitionServiceStatus(
                            existingService,
                            ServiceStatuses.Activo,
                            cleanNotes);

                        existingService.Description = encodedDescription;
                        existingService.StartDateUtc = startUtc;
                        existingService.EndDateUtc = endUtc;
                        existingService.UpdatedAtUtc = DateTime.UtcNow;

                        _auditService.StageEvent(
                            module: "CRM - Contratos",
                            entityName: "Contract",
                            entityId: contract.ContractNumber,
                            action: "Activación Operativa de Servicio Asociado",
                            details: $"Orden de servicio {existingService.ServiceCode} activada sobre registro existente para {contract.ContractNumber} (Responsable: {resolvedMemberName}).",
                            result: "Success",
                            isSyntheticData: existingService.IsSyntheticData,
                            explicitActor: actor);

                        await _dbContext.SaveChangesAsync(cancellationToken);

                        return (
                            Result: existingService.Id,
                            EntityId: existingService.ServiceCode,
                            Details: $"Servicio {existingService.ServiceCode} reutilizado y activado desde estado PendienteActivacion para contrato {contract.ContractNumber} ({contract.Client.Name}). Responsable: {resolvedMemberName}.");
                    },
                    module: AuditModule,
                    entityName: "Service",
                    action: "Activación Operativa de Servicio Contratado",
                    isSyntheticData: existingService.IsSyntheticData,
                    explicitActor: actor,
                    cancellationToken: cancellationToken);

                return await GetServiceDetailAsync(reusedId, cancellationToken);
            }

            throw new DomainConflictException(
                $"El contrato {contract.ContractNumber} ya cuenta con la orden de servicio {existingService.ServiceCode} (estado: {existingService.Status}). No se permite duplicar prestaciones operativas para el mismo contrato.");
        }

        // También verificar que la oportunidad vinculada no tenga servicio previo
        var existingByOpportunity = await _dbContext.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.OpportunityId == contract.OpportunityId, cancellationToken);

        if (existingByOpportunity is not null)
        {
            throw new DomainConflictException(
                $"La oportunidad comercial vinculada ya tiene asociada la orden operativa {existingByOpportunity.ServiceCode}. No se permiten órdenes duplicadas.");
        }

        var actionName = initialStatus == ServiceStatuses.Activo
            ? "Activación Operativa de Servicio Contratado"
            : "Registro de Servicio Contratado en Preparación";

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextServiceCodeAsync(cancellationToken);
                var service = DomainWorkflowRules.RegisterOrActivateServiceFromAcceptedContract(
                    contract,
                    nextCode,
                    encodedDescription,
                    initialStatus,
                    startUtc,
                    endUtc,
                    isSynthetic);

                _dbContext.Services.Add(service);

                _auditService.StageEvent(
                    module: "CRM - Contratos",
                    entityName: "Contract",
                    entityId: contract.ContractNumber,
                    action: initialStatus == ServiceStatuses.Activo
                        ? "Activación Operativa de Servicio Asociado"
                        : "Vinculación de Orden de Servicio en Preparación",
                    details: $"Orden de servicio {service.ServiceCode} ({initialStatus}) vinculada al contrato aceptado {contract.ContractNumber} ({contract.ServiceCatalogItem.Name}). Responsable operativo: {resolvedMemberName}.",
                    result: "Success",
                    isSyntheticData: isSynthetic,
                    explicitActor: actor);

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: service.Id,
                    EntityId: service.ServiceCode,
                    Details: $"Orden {service.ServiceCode} creada en estado {initialStatus} desde contrato aceptado {contract.ContractNumber} para cliente {contract.Client.Name} ({contract.ServiceCatalogItem.Name}). Responsable operativo: {resolvedMemberName}. Sin generación automática de vacantes.");
            },
            module: AuditModule,
            entityName: "Service",
            action: actionName,
            isSyntheticData: isSynthetic,
            explicitActor: actor,
            cancellationToken: cancellationToken);

        return await GetServiceDetailAsync(createdId, cancellationToken);
    }

    public async Task<ServiceDetailDto> UpdateServiceOperationalInfoAsync(
        long id,
        UpdateServiceOperationalInfoRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanDescription = CollapseSpaces(request.Description);
        if (cleanDescription.Length < 5)
        {
            throw new DomainValidationException(
                "La descripción o alcance operativo del servicio contratado debe contener al menos 5 caracteres.");
        }

        var service = await _dbContext.Services
            .Include(s => s.Client)
            .Include(s => s.Contract)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el servicio contratado con identificador #{id}.");

        if (service.Status == ServiceStatuses.Finalizado)
        {
            throw new DomainConflictException(
                $"El servicio {service.ServiceCode} se encuentra Finalizado y sus condiciones operativas ya fueron cerradas.");
        }

        var (resolvedMemberId, resolvedMemberName) = await ResolveOperationalResponsibleAsync(
            request.ResponsibleTeamMemberId,
            request.ResponsibleName,
            cancellationToken);

        var startUtc = CostaRicaTimeHelper.EnsureUtc(request.StartDate);
        var endUtc = CostaRicaTimeHelper.EnsureUtc(request.EndDate);
        if (endUtc.HasValue && endUtc.Value < startUtc)
        {
            throw new DomainValidationException(
                "La fecha prevista de finalización no puede ser anterior a la fecha de inicio operativo del servicio.");
        }

        var cleanNotes = NullIfWhiteSpace(request.OperationalNotes);
        var encodedDescription = ComposeOperationalDescription(
            cleanDescription,
            resolvedMemberId,
            resolvedMemberName,
            cleanNotes);

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                service.Description = encodedDescription;
                service.StartDateUtc = startUtc;
                service.EndDateUtc = endUtc;
                service.UpdatedAtUtc = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: service.Id,
                    EntityId: service.ServiceCode,
                    Details: $"Seguimiento y asignación operativa actualizados en {service.ServiceCode} (Responsable: {resolvedMemberName}, Estado: {service.Status}).{(cleanNotes is not null ? $" Nota: {cleanNotes}" : string.Empty)}");
            },
            module: AuditModule,
            entityName: "Service",
            action: "Actualización de Seguimiento Operativo de Servicio",
            isSyntheticData: service.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetServiceDetailAsync(id, cancellationToken);
    }

    public async Task<ServiceDetailDto> TransitionServiceStatusAsync(
        long id,
        TransitionServiceStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var targetStatus = CollapseSpaces(request.TargetStatus);
        var cleanNotes = NullIfWhiteSpace(request.Notes);

        var service = await _dbContext.Services
            .Include(s => s.Client)
            .Include(s => s.Opportunity!)
                .ThenInclude(o => o.ResponsibleTeamMember)
            .Include(s => s.Contract)
            .Include(s => s.JobPositions)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el servicio contratado con identificador #{id}.");

        if (service.Contract is null || !service.Contract.IsAccepted || service.Contract.Status != ContractStatuses.Aceptado)
        {
            throw new DomainValidationException(
                "No se puede operar un servicio cuyo contrato vinculado no se encuentre formalmente aceptado.");
        }

        var previousStatus = service.Status;
        var parsedMeta = ParseOperationalMetadata(service);

        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var effectiveRespId = parsedMeta.ResponsibleTeamMemberId
            ?? service.Opportunity?.ResponsibleTeamMemberId
            ?? service.JobPositions.FirstOrDefault()?.ResponsibleTeamMemberId;

        var effectiveRespName = parsedMeta.ResponsibleName
            ?? (effectiveRespId.HasValue && teamLookup.TryGetValue(effectiveRespId.Value, out var tm) ? tm.FullName : null)
            ?? service.Opportunity?.ResponsibleName
            ?? service.JobPositions.FirstOrDefault()?.ResponsibleName
            ?? "Equipo de Reclutamiento y Selección";

        try
        {
            await _auditService.ExecuteTransactionalAsync<long>(
                async () =>
                {
                    DomainWorkflowRules.TransitionServiceStatus(service, targetStatus, cleanNotes);

                    if (!string.IsNullOrWhiteSpace(cleanNotes))
                    {
                        service.Description = ComposeOperationalDescription(
                            parsedMeta.CleanDescription,
                            effectiveRespId,
                            effectiveRespName,
                            cleanNotes);
                    }

                    await _dbContext.SaveChangesAsync(cancellationToken);

                    return (
                        Result: service.Id,
                        EntityId: service.ServiceCode,
                        Details: $"Estado operativo de {service.ServiceCode} actualizado de '{previousStatus}' a '{targetStatus}' (Contrato {service.Contract.ContractNumber}).{(cleanNotes is not null ? $" Observación: {cleanNotes}" : string.Empty)}");
                },
                module: AuditModule,
                entityName: "Service",
                action: $"Cambio de Estado de Servicio ({previousStatus} → {targetStatus})",
                isSyntheticData: service.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetServiceDetailAsync(id, cancellationToken);
    }

    public static string GetStatusDisplayName(string status) => status switch
    {
        ServiceStatuses.PendienteActivacion => "En Preparación (Pendiente Activación)",
        ServiceStatuses.Activo => "Activo · Orden Operativa",
        ServiceStatuses.EnEjecucion => "En Ejecución · Seguimiento",
        ServiceStatuses.Suspendido => "Suspendido Temporalmente",
        ServiceStatuses.Finalizado => "Finalizado · Cierre Operativo",
        _ => status
    };

    public static ParsedServiceOperationalMetadata ParseOperationalMetadata(Service service) =>
        ParseRawDescription(service.Description);

    public static ParsedServiceOperationalMetadata ParseRawDescription(string? rawDescription)
    {
        if (string.IsNullOrWhiteSpace(rawDescription))
        {
            return new ParsedServiceOperationalMetadata(string.Empty, null, null, null);
        }

        long? memberId = null;
        string? memberName = null;
        string? notes = null;
        var cleanLines = new List<string>();

        var lines = rawDescription.Replace("\r\n", "\n").Split('\n');
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line.StartsWith(RespMarkerPrefix, StringComparison.Ordinal) && line.EndsWith(']'))
            {
                var inner = line[RespMarkerPrefix.Length..^1].Trim();
                if (inner.StartsWith('#'))
                {
                    var colonIdx = inner.IndexOf(':');
                    if (colonIdx > 1)
                    {
                        var idPart = inner[1..colonIdx];
                        if (long.TryParse(idPart, out var parsedId) && parsedId > 0)
                        {
                            memberId = parsedId;
                        }
                        var namePart = inner[(colonIdx + 1)..].Trim();
                        if (!string.IsNullOrEmpty(namePart))
                        {
                            memberName = namePart;
                        }
                        continue;
                    }
                }

                if (!string.IsNullOrEmpty(inner))
                {
                    memberName = inner;
                }
                continue;
            }

            if (line.StartsWith(SegMarkerPrefix, StringComparison.Ordinal) && line.EndsWith(']'))
            {
                var inner = line[SegMarkerPrefix.Length..^1].Trim();
                if (!string.IsNullOrEmpty(inner))
                {
                    notes = inner;
                }
                continue;
            }

            cleanLines.Add(line);
        }

        var cleanDesc = string.Join(" ", cleanLines).Trim();
        if (string.IsNullOrEmpty(cleanDesc))
        {
            cleanDesc = rawDescription.Trim();
        }

        return new ParsedServiceOperationalMetadata(cleanDesc, memberId, memberName, notes);
    }

    private async Task<(long? MemberId, string MemberName)> ResolveOperationalResponsibleAsync(
        long? responsibleTeamMemberId,
        string? responsibleName,
        CancellationToken cancellationToken)
    {
        if (responsibleTeamMemberId.HasValue && responsibleTeamMemberId.Value > 0)
        {
            var member = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == responsibleTeamMemberId.Value && t.IsActive, cancellationToken)
                ?? throw new DomainValidationException(
                    "El responsable operativo seleccionado no existe o no se encuentra activo en el equipo.");

            return (member.Id, member.FullName);
        }

        var cleanName = CollapseSpaces(responsibleName);
        if (cleanName.Length >= 3)
        {
            var matchedMember = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    t => t.IsActive && t.FullName.ToLower() == cleanName.ToLower(),
                    cancellationToken);

            return (matchedMember?.Id, matchedMember?.FullName ?? cleanName);
        }

        throw new DomainValidationException(
            "Es obligatorio asignar un responsable operativo activo para el servicio contratado.");
    }

    private static string ComposeOperationalDescription(
        string cleanDescription,
        long? memberId,
        string memberName,
        string? operationalNotes)
    {
        var cleanBase = CollapseSpaces(cleanDescription).Replace("[", "(").Replace("]", ")");
        var cleanRespName = CollapseSpaces(memberName).Replace("]", ")");
        var respTag = memberId.HasValue && memberId.Value > 0
            ? $"{RespMarkerPrefix}#{memberId.Value}:{cleanRespName}]"
            : $"{RespMarkerPrefix}{cleanRespName}]";

        string? segTag = null;
        if (!string.IsNullOrWhiteSpace(operationalNotes))
        {
            var cleanNotes = CollapseSpaces(operationalNotes).Replace("[", "(").Replace("]", ")");
            if (cleanNotes.Length > 180)
            {
                cleanNotes = cleanNotes[..180].Trim();
            }
            segTag = $"{SegMarkerPrefix}{cleanNotes}]";
        }

        var suffix = segTag is null ? $"\n{respTag}" : $"\n{respTag}\n{segTag}";
        var maxBaseLen = Math.Max(40, 500 - suffix.Length);
        if (cleanBase.Length > maxBaseLen)
        {
            cleanBase = cleanBase[..maxBaseLen].Trim();
        }

        var combined = $"{cleanBase}{suffix}";
        return combined.Length <= 500 ? combined : combined[..500];
    }

    private async Task<string> GenerateNextServiceCodeAsync(CancellationToken cancellationToken)
    {
        var existingCodes = await _dbContext.Services
            .AsNoTracking()
            .Select(s => s.ServiceCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in existingCodes)
        {
            var match = TrailingDigitsRegex().Match(code ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var parsed) && parsed > maxSeq)
            {
                maxSeq = parsed;
            }
        }

        var nextSeq = maxSeq + 1;
        while (true)
        {
            var candidate = $"SRV-2026-{nextSeq:D3}";
            if (!existingCodes.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            {
                return candidate;
            }
            nextSeq++;
        }
    }

    private static ServiceListItemDto MapToItemDto(
        Service s,
        IReadOnlyDictionary<long, TeamMember> teamLookup,
        DateTime nowUtc)
    {
        var meta = ParseOperationalMetadata(s);

        var resolvedMemberId = meta.ResponsibleTeamMemberId
            ?? s.Opportunity?.ResponsibleTeamMemberId
            ?? s.JobPositions.FirstOrDefault()?.ResponsibleTeamMemberId;

        TeamMember? teamMember = null;
        if (resolvedMemberId.HasValue)
        {
            teamLookup.TryGetValue(resolvedMemberId.Value, out teamMember);
        }

        var resolvedResponsibleName = meta.ResponsibleName
            ?? teamMember?.FullName
            ?? s.Opportunity?.ResponsibleName
            ?? s.JobPositions.FirstOrDefault()?.ResponsibleName
            ?? "Sin asignar";

        var oppStage = s.Opportunity?.Stage ?? string.Empty;
        var activeVacancies = s.JobPositions.Count(j =>
            j.Status == JobPositionStatuses.Activa ||
            j.Status == JobPositionStatuses.EnEvaluacion);

        var isOverdue =
            s.EndDateUtc.HasValue &&
            s.EndDateUtc.Value < nowUtc &&
            s.Status != ServiceStatuses.Finalizado;

        return new ServiceListItemDto
        {
            Id = s.Id,
            ServiceCode = s.ServiceCode,
            Description = meta.CleanDescription,
            OperationalNotes = meta.OperationalNotes,
            Status = s.Status,
            StatusDisplayName = GetStatusDisplayName(s.Status),
            AllowedNextStatuses = DomainWorkflowRules.GetAllowedNextServiceStatuses(s.Status),
            ResponsibleTeamMemberId = resolvedMemberId,
            ResponsibleMemberCode = teamMember?.MemberCode,
            ResponsibleName = resolvedResponsibleName,
            ResponsibleRoleTitle = teamMember?.RoleTitle,
            ClientId = s.ClientId,
            ClientCode = s.Client?.ClientCode ?? string.Empty,
            ClientName = s.Client?.Name ?? string.Empty,
            ClientIndustry = s.Client?.Industry ?? string.Empty,
            OpportunityId = s.OpportunityId,
            OpportunityCode = s.Opportunity?.OpportunityCode ?? string.Empty,
            OpportunityTitle = s.Opportunity?.Title ?? string.Empty,
            OpportunityStage = oppStage,
            OpportunityStageDisplayName = string.IsNullOrEmpty(oppStage)
                ? string.Empty
                : OpportunityManagementService.GetStageDisplayName(oppStage),
            OpportunityStatus = s.Opportunity?.Status ?? string.Empty,
            ContractId = s.ContractId,
            ContractNumber = s.Contract?.ContractNumber ?? string.Empty,
            ContractTitle = s.Contract?.Title ?? string.Empty,
            ContractFeeType = s.Contract?.FeeType ?? string.Empty,
            ContractAgreedAmount = s.Contract?.AgreedAmount ?? 0m,
            ContractCurrency = s.Contract?.Currency ?? CurrencyCodes.CRC,
            ContractAcceptedBy = s.Contract?.AcceptedByClientContact,
            ContractAcceptedAtCostaRica = s.Contract?.AcceptedAtUtc.HasValue == true
                ? CostaRicaTimeHelper.FormatCostaRicaIso(s.Contract.AcceptedAtUtc.Value)
                : null,
            ServiceCatalogItemId = s.ServiceCatalogItemId,
            CatalogCode = s.ServiceCatalogItem?.Code ?? string.Empty,
            CatalogName = s.ServiceCatalogItem?.Name ?? string.Empty,
            IsOperationalInCurrentPhase = s.ServiceCatalogItem?.IsOperationalInCurrentPhase ?? false,
            StartDateUtc = s.StartDateUtc,
            StartDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(s.StartDateUtc),
            EndDateUtc = s.EndDateUtc,
            EndDateCostaRica = s.EndDateUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(s.EndDateUtc.Value)
                : null,
            IsEndDateOverdue = isOverdue,
            LinkedVacanciesCount = s.JobPositions.Count,
            ActiveVacanciesCount = activeVacancies,
            IsSyntheticData = s.IsSyntheticData,
            CreatedAtUtc = s.CreatedAtUtc,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(s.CreatedAtUtc),
            UpdatedAtCostaRica = s.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(s.UpdatedAtUtc.Value)
                : null
        };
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
