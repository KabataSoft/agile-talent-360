using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed class DomainContractFormalizationRequiredException : Exception
{
    public DomainContractFormalizationRequiredException(string message) : base(message) { }
}

public interface IOpportunityManagementService
{
    Task<OpportunityFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default);

    Task<OpportunitiesBoardResponseDto> GetOpportunitiesAsync(
        string? search = null,
        long? clientId = null,
        string? stage = null,
        string? status = null,
        string? currency = null,
        string? responsible = null,
        bool onlyOverdueActivities = false,
        CancellationToken cancellationToken = default);

    Task<OpportunityDetailDto> GetOpportunityDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<OpportunityDetailDto> CreateOpportunityAsync(
        CreateOpportunityRequestDto request,
        CancellationToken cancellationToken = default);

    Task<OpportunityDetailDto> UpdateOpportunityAsync(
        long id,
        UpdateOpportunityRequestDto request,
        CancellationToken cancellationToken = default);

    Task<OpportunityDetailDto> TransitionStageAsync(
        long id,
        TransitionOpportunityStageRequestDto request,
        CancellationToken cancellationToken = default);

    Task<OpportunityDetailDto> CloseOpportunityLostAsync(
        long id,
        CloseOpportunityLostRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommercialActivityDto>> GetActivitiesAsync(
        long opportunityId,
        CancellationToken cancellationToken = default);

    Task<CommercialActivityDto> CreateActivityAsync(
        long opportunityId,
        CreateCommercialActivityRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CommercialActivityDto> UpdateActivityAsync(
        long opportunityId,
        long activityId,
        UpdateCommercialActivityRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class OpportunityManagementService : IOpportunityManagementService
{
    private const string AuditModule = "CRM - Oportunidades";
    private const string OutcomeDelimiter = " | Resultado: ";

    private static readonly IReadOnlySet<string> ValidActivityTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "Llamada",
        "Reunión",
        "Correo",
        "Tarea",
        "Seguimiento"
    };

    private static readonly IReadOnlyList<OpportunityStageDefinitionDto> OrderedStages = new[]
    {
        new OpportunityStageDefinitionDto
        {
            Code = OpportunityStages.Contacto,
            DisplayName = "Contacto",
            SequenceOrder = 1,
            ReferenceProbability = 10,
            RequiresAcceptedContract = false
        },
        new OpportunityStageDefinitionDto
        {
            Code = OpportunityStages.ReunionNecesidades,
            DisplayName = "Reunión de Necesidades",
            SequenceOrder = 2,
            ReferenceProbability = 30,
            RequiresAcceptedContract = false
        },
        new OpportunityStageDefinitionDto
        {
            Code = OpportunityStages.PropuestaEnviada,
            DisplayName = "Propuesta Enviada",
            SequenceOrder = 3,
            ReferenceProbability = 60,
            RequiresAcceptedContract = false
        },
        new OpportunityStageDefinitionDto
        {
            Code = OpportunityStages.Negociacion,
            DisplayName = "Negociación",
            SequenceOrder = 4,
            ReferenceProbability = 80,
            RequiresAcceptedContract = false
        },
        new OpportunityStageDefinitionDto
        {
            Code = OpportunityStages.ContratoFirmado,
            DisplayName = "Contrato Firmado",
            SequenceOrder = 5,
            ReferenceProbability = 100,
            RequiresAcceptedContract = true
        }
    };

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"(\d+)$", RegexOptions.Compiled)]
    private static partial Regex TrailingDigitsRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IActorContextResolver _actorResolver;

    public OpportunityManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        IActorContextResolver actorResolver)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _actorResolver = actorResolver;
    }

    public async Task<OpportunityFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var clients = await _dbContext.Clients
            .AsNoTracking()
            .Include(c => c.Contacts)
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var services = await _dbContext.ServiceCatalogItems
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.IsOperationalInCurrentPhase)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var teamMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .ToListAsync(cancellationToken);

        return new OpportunityFormCatalogsDto
        {
            ActiveClients = clients
                .Select(c =>
                {
                    var primary = c.Contacts
                        .Where(ct => ct.IsActive)
                        .OrderByDescending(ct => ct.IsPrimary)
                        .ThenBy(ct => ct.Id)
                        .FirstOrDefault();

                    return new OpportunityClientOptionDto
                    {
                        Id = c.Id,
                        ClientCode = c.ClientCode,
                        Name = c.Name,
                        Industry = c.Industry,
                        IsActive = c.IsActive,
                        PrimaryContactName = primary?.FullName,
                        PrimaryContactEmail = primary?.Email
                    };
                })
                .ToList(),
            ServiceCatalogItems = services
                .Select(s => new OpportunityServiceOptionDto
                {
                    Id = s.Id,
                    Code = s.Code,
                    Name = s.Name,
                    Description = s.Description,
                    IsOperationalInCurrentPhase = s.IsOperationalInCurrentPhase
                })
                .ToList(),
            TeamMembers = teamMembers
                .Select(t => new OpportunityTeamMemberOptionDto
                {
                    Id = t.Id,
                    MemberCode = t.MemberCode,
                    FullName = t.FullName,
                    RoleTitle = t.RoleTitle
                })
                .ToList(),
            StageDefinitions = OrderedStages,
            ProbabilityReferenceNote =
                "Las probabilidades del embudo (10 %, 30 %, 60 %, 80 % y 100 %) corresponden a ponderaciones académicas normativas por etapa comercial y no deben interpretarse como probabilidades predictivas estadísticas."
        };
    }

    public async Task<OpportunitiesBoardResponseDto> GetOpportunitiesAsync(
        string? search = null,
        long? clientId = null,
        string? stage = null,
        string? status = null,
        string? currency = null,
        string? responsible = null,
        bool onlyOverdueActivities = false,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var allOpportunities = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Include(o => o.Client!)
                .ThenInclude(c => c.Contacts)
            .Include(o => o.ServiceCatalogItem)
            .Include(o => o.Contract)
            .Include(o => o.Service)
            .Include(o => o.Activities)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenByDescending(o => o.Id)
            .ToListAsync(cancellationToken);

        // KPIs globales sobre la base real antes de filtros visuales (separando CRC y USD sin mezclarlos)
        var openOpps = allOpportunities.Where(o => o.Status == OpportunityStatuses.Abierta).ToList();
        var wonOpps = allOpportunities.Where(o => o.Status == OpportunityStatuses.Ganada).ToList();
        var lostOpps = allOpportunities.Where(o => o.Status == OpportunityStatuses.Perdida).ToList();

        var openCrc = openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.EstimatedAmount);
        var weightedCrc = openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.GetWeightedForecast().Amount);
        var wonCrc = wonOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.EstimatedAmount);

        var openUsd = openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.EstimatedAmount);
        var weightedUsd = openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.GetWeightedForecast().Amount);
        var wonUsd = wonOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.EstimatedAmount);

        var formalizedContractsCount = allOpportunities.Count(o =>
            o.Contract is not null && o.Contract.IsAccepted && o.Contract.Status == ContractStatuses.Aceptado);

        var totalOverdueActivities = allOpportunities
            .SelectMany(o => o.Activities)
            .Count(a => !a.IsCompleted && a.ScheduledAtUtc < nowUtc);

        var availableResponsibles = allOpportunities
            .Select(o => o.ResponsibleName)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r)
            .ToList();

        // Aplicación de filtros de búsqueda
        IEnumerable<CommercialOpportunity> filtered = allOpportunities;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(o =>
                o.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.OpportunityCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (o.Client?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (o.Client?.ClientCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (o.ServiceCatalogItem?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                o.ResponsibleName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (clientId.HasValue && clientId.Value > 0)
        {
            filtered = filtered.Where(o => o.ClientId == clientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(stage))
        {
            filtered = filtered.Where(o => string.Equals(o.Stage, stage.Trim(), StringComparison.Ordinal));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = filtered.Where(o => string.Equals(o.Status, status.Trim(), StringComparison.Ordinal));
        }

        if (!string.IsNullOrWhiteSpace(currency))
        {
            filtered = filtered.Where(o => string.Equals(o.Currency, currency.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(responsible))
        {
            filtered = filtered.Where(o => string.Equals(o.ResponsibleName, responsible.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (onlyOverdueActivities)
        {
            filtered = filtered.Where(o => o.Activities.Any(a => !a.IsCompleted && a.ScheduledAtUtc < nowUtc));
        }

        var cards = filtered
            .Select(o => MapToCardDto(o, nowUtc))
            .ToList();

        return new OpportunitiesBoardResponseDto
        {
            Items = cards,
            TotalCount = allOpportunities.Count,
            OpenCount = openOpps.Count,
            WonCount = wonOpps.Count,
            LostCount = lostOpps.Count,
            FormalizedContractsCount = formalizedContractsCount,
            OverdueActivitiesCount = totalOverdueActivities,
            OpenPipelineCrc = Math.Round(openCrc, 2, MidpointRounding.AwayFromZero),
            OpenWeightedForecastCrc = Math.Round(weightedCrc, 2, MidpointRounding.AwayFromZero),
            WonAmountCrc = Math.Round(wonCrc, 2, MidpointRounding.AwayFromZero),
            OpenPipelineUsd = Math.Round(openUsd, 2, MidpointRounding.AwayFromZero),
            OpenWeightedForecastUsd = Math.Round(weightedUsd, 2, MidpointRounding.AwayFromZero),
            WonAmountUsd = Math.Round(wonUsd, 2, MidpointRounding.AwayFromZero),
            AvailableResponsibles = availableResponsibles
        };
    }

    public async Task<OpportunityDetailDto> GetOpportunityDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var opportunity = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Include(o => o.Client!)
                .ThenInclude(c => c.Contacts)
            .Include(o => o.ServiceCatalogItem)
            .Include(o => o.Contract)
            .Include(o => o.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(o => o.Activities)
            .Include(o => o.StageHistories)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{id}.");

        var card = MapToCardDto(opportunity, nowUtc);

        var clientContacts = (opportunity.Client?.Contacts ?? Array.Empty<ClientContact>())
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.IsPrimary)
            .ThenBy(c => c.FullName)
            .Select(c => new OpportunityClientContactSummaryDto
            {
                Id = c.Id,
                FullName = c.FullName,
                JobTitle = c.JobTitle,
                Email = c.Email,
                Phone = c.Phone,
                IsPrimary = c.IsPrimary
            })
            .ToList();

        OpportunityContractSummaryDto? contractSummary = null;
        if (opportunity.Contract is not null)
        {
            contractSummary = new OpportunityContractSummaryDto
            {
                Id = opportunity.Contract.Id,
                ContractNumber = opportunity.Contract.ContractNumber,
                Title = opportunity.Contract.Title,
                AgreedAmount = opportunity.Contract.AgreedAmount,
                Currency = opportunity.Contract.Currency,
                Status = opportunity.Contract.Status,
                IsAccepted = opportunity.Contract.IsAccepted,
                AcceptedByClientContact = opportunity.Contract.AcceptedByClientContact,
                AcceptedAtCostaRica = opportunity.Contract.AcceptedAtUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(opportunity.Contract.AcceptedAtUtc.Value)
                    : null
            };
        }

        OpportunityOperationalServiceSummaryDto? serviceSummary = null;
        if (opportunity.Service is not null)
        {
            var parsedSvc = ServiceManagementService.ParseOperationalMetadata(opportunity.Service);
            serviceSummary = new OpportunityOperationalServiceSummaryDto
            {
                Id = opportunity.Service.Id,
                ServiceCode = opportunity.Service.ServiceCode,
                CatalogName = opportunity.Service.ServiceCatalogItem?.Name
                    ?? opportunity.ServiceCatalogItem?.Name
                    ?? "Reclutamiento y Selección",
                Description = parsedSvc.CleanDescription,
                Status = opportunity.Service.Status,
                StatusDisplayName = ServiceManagementService.GetStatusDisplayName(opportunity.Service.Status),
                ResponsibleName = parsedSvc.ResponsibleName ?? opportunity.ResponsibleName,
                StartDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(opportunity.Service.StartDateUtc),
                EndDateCostaRica = opportunity.Service.EndDateUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(opportunity.Service.EndDateUtc.Value)
                    : null
            };
        }

        // Ordenar actividades: primero pendientes/vencidas por fecha más próxima, luego completadas más recientes
        var activities = opportunity.Activities
            .OrderBy(a => a.IsCompleted ? 1 : 0)
            .ThenBy(a => a.IsCompleted ? DateTime.MaxValue : a.ScheduledAtUtc)
            .ThenByDescending(a => a.ScheduledAtUtc)
            .ThenByDescending(a => a.Id)
            .Select(a => MapToActivityDto(a, nowUtc))
            .ToList();

        var histories = opportunity.StageHistories
            .OrderByDescending(h => h.ChangedAtUtc)
            .ThenByDescending(h => h.Id)
            .Select(h => new OpportunityStageHistoryDto
            {
                Id = h.Id,
                PreviousStage = h.PreviousStage,
                PreviousStageDisplayName = h.PreviousStage is null ? null : GetStageDisplayName(h.PreviousStage),
                NewStage = h.NewStage,
                NewStageDisplayName = GetStageDisplayName(h.NewStage),
                NewProbability = h.NewProbability,
                ChangedByActor = h.ChangedByActor,
                Notes = h.Notes,
                ChangedAtUtc = h.ChangedAtUtc,
                ChangedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(h.ChangedAtUtc)
            })
            .ToList();

        return new OpportunityDetailDto
        {
            Opportunity = card,
            ClientContacts = clientContacts,
            ContractSummary = contractSummary,
            ServiceSummary = serviceSummary,
            Activities = activities,
            StageHistories = histories
        };
    }

    public async Task<OpportunityDetailDto> CreateOpportunityAsync(
        CreateOpportunityRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanTitle = CollapseSpaces(request.Title);
        if (cleanTitle.Length < 3)
        {
            throw new DomainValidationException("El título de la oportunidad comercial debe tener al menos 3 caracteres.");
        }

        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? CurrencyCodes.Default
            : request.Currency.Trim().ToUpperInvariant();

        if (!CurrencyCodes.IsValid(currency))
        {
            throw new DomainValidationException($"La moneda '{request.Currency}' no está soportada. Utilice CRC o USD.");
        }

        if (request.EstimatedAmount < 0)
        {
            throw new DomainValidationException("El monto estimado no puede ser negativo.");
        }

        var cleanStage = CollapseSpaces(request.Stage);
        if (cleanStage == OpportunityStages.ContratoFirmado)
        {
            throw new DomainContractFormalizationRequiredException(
                "No se puede crear una oportunidad directamente en la etapa «Contrato Firmado» (100 %) sin un contrato previamente registrado y formalmente aceptado por el cliente.");
        }

        if (!OpportunityStages.TryGetProbability(cleanStage, out var stageProbability))
        {
            throw new DomainValidationException(
                $"La etapa '{request.Stage}' no es válida. Etapas permitidas de apertura: Contacto, ReunionNecesidades, PropuestaEnviada o Negociacion.");
        }

        var client = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe la empresa cliente con identificador #{request.ClientId}.");

        if (!client.IsActive)
        {
            throw new DomainValidationException(
                $"La empresa cliente «{client.Name}» se encuentra inactiva. Reactívela primero antes de registrar nuevas oportunidades comerciales.");
        }

        var serviceItem = await _dbContext.ServiceCatalogItems
            .FirstOrDefaultAsync(s => s.Id == request.ServiceCatalogItemId && s.IsActive, cancellationToken)
            ?? throw new DomainNotFoundException("El servicio propuesto seleccionado no existe o no está activo en el catálogo.");

        var (teamMemberId, resolvedResponsibleName) = await ResolveResponsibleAsync(
            request.ResponsibleTeamMemberId,
            request.ResponsibleName,
            cancellationToken);

        await EnsureNoDuplicateOpenOpportunityAsync(client.Id, cleanTitle, excludeOpportunityId: null, cancellationToken);

        var monetary = new MonetaryAmount(request.EstimatedAmount, currency);
        var expectedCloseUtc = CostaRicaTimeHelper.EnsureUtc(request.ExpectedCloseDate);
        var cleanNotes = NullIfWhiteSpace(request.Notes);
        var actor = _actorResolver.ResolveCurrentActor();

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextOpportunityCodeAsync(cancellationToken);
                var nowUtc = DateTime.UtcNow;

                var opportunity = new CommercialOpportunity
                {
                    OpportunityCode = nextCode,
                    ClientId = client.Id,
                    ServiceCatalogItemId = serviceItem.Id,
                    ResponsibleTeamMemberId = teamMemberId,
                    ResponsibleName = resolvedResponsibleName,
                    Title = cleanTitle,
                    Stage = cleanStage,
                    Probability = stageProbability,
                    EstimatedAmount = monetary.Amount,
                    Currency = monetary.Currency,
                    ExpectedCloseDateUtc = expectedCloseUtc,
                    Status = OpportunityStatuses.Abierta,
                    Notes = cleanNotes,
                    IsSyntheticData = request.IsSyntheticData,
                    CreatedAtUtc = nowUtc
                };

                _dbContext.CommercialOpportunities.Add(opportunity);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var initialHistory = new OpportunityStageHistory
                {
                    OpportunityId = opportunity.Id,
                    PreviousStage = null,
                    NewStage = cleanStage,
                    NewProbability = stageProbability,
                    ChangedByActor = actor.ActorIdentifier,
                    Notes = "Apertura inicial de oportunidad en el embudo comercial.",
                    ChangedAtUtc = nowUtc,
                    IsSyntheticData = request.IsSyntheticData
                };

                _dbContext.OpportunityStageHistories.Add(initialHistory);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: opportunity.Id,
                    EntityId: opportunity.OpportunityCode,
                    Details: $"Oportunidad creada: {opportunity.Title} ({opportunity.OpportunityCode}) para {client.Name} por {monetary.Amount:N2} {monetary.Currency} en etapa {GetStageDisplayName(cleanStage)} ({stageProbability}%).");
            },
            module: AuditModule,
            entityName: "CommercialOpportunity",
            action: "Creación de Oportunidad Comercial",
            isSyntheticData: request.IsSyntheticData,
            explicitActor: actor,
            cancellationToken: cancellationToken);

        return await GetOpportunityDetailAsync(createdId, cancellationToken);
    }

    public async Task<OpportunityDetailDto> UpdateOpportunityAsync(
        long id,
        UpdateOpportunityRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanTitle = CollapseSpaces(request.Title);
        if (cleanTitle.Length < 3)
        {
            throw new DomainValidationException("El título de la oportunidad comercial debe tener al menos 3 caracteres.");
        }

        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? CurrencyCodes.Default
            : request.Currency.Trim().ToUpperInvariant();

        if (!CurrencyCodes.IsValid(currency))
        {
            throw new DomainValidationException($"La moneda '{request.Currency}' no está soportada. Utilice CRC o USD.");
        }

        if (request.EstimatedAmount < 0)
        {
            throw new DomainValidationException("El monto estimado no puede ser negativo.");
        }

        var existing = await _dbContext.CommercialOpportunities
            .Include(o => o.Contract)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{id}.");

        if (existing.Status == OpportunityStatuses.Perdida)
        {
            throw new DomainValidationException(
                "No se pueden modificar las condiciones de una oportunidad cerrada como Perdida.");
        }

        var monetary = new MonetaryAmount(request.EstimatedAmount, currency);

        // Si ya cuenta con un contrato aceptado/formalizado, proteger cliente, servicio, monto y moneda para mantener consistencia
        if (existing.Contract is not null && existing.Contract.IsAccepted)
        {
            if (existing.ClientId != request.ClientId ||
                existing.ServiceCatalogItemId != request.ServiceCatalogItemId ||
                existing.Currency != monetary.Currency ||
                existing.EstimatedAmount != monetary.Amount)
            {
                throw new DomainValidationException(
                    "Esta oportunidad ya posee un contrato aceptado y formalizado; no es permitido alterar su cliente, servicio, moneda ni importe acordado.");
            }
        }

        var client = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe la empresa cliente con identificador #{request.ClientId}.");

        if (!client.IsActive && existing.ClientId != client.Id)
        {
            throw new DomainValidationException(
                $"No se puede reasignar la oportunidad a la empresa inactiva «{client.Name}».");
        }

        var serviceItem = await _dbContext.ServiceCatalogItems
            .FirstOrDefaultAsync(s => s.Id == request.ServiceCatalogItemId && s.IsActive, cancellationToken)
            ?? throw new DomainNotFoundException("El servicio propuesto seleccionado no existe o no está activo.");

        var (teamMemberId, resolvedResponsibleName) = await ResolveResponsibleAsync(
            request.ResponsibleTeamMemberId,
            request.ResponsibleName,
            cancellationToken);

        if (existing.Status == OpportunityStatuses.Abierta)
        {
            await EnsureNoDuplicateOpenOpportunityAsync(client.Id, cleanTitle, excludeOpportunityId: id, cancellationToken);
        }

        var expectedCloseUtc = CostaRicaTimeHelper.EnsureUtc(request.ExpectedCloseDate);
        var cleanNotes = NullIfWhiteSpace(request.Notes);

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                existing.ClientId = client.Id;
                existing.ServiceCatalogItemId = serviceItem.Id;
                existing.ResponsibleTeamMemberId = teamMemberId;
                existing.ResponsibleName = resolvedResponsibleName;
                existing.Title = cleanTitle;
                existing.EstimatedAmount = monetary.Amount;
                existing.Currency = monetary.Currency;
                existing.ExpectedCloseDateUtc = expectedCloseUtc;
                existing.Notes = cleanNotes;
                existing.UpdatedAtUtc = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: existing.Id,
                    EntityId: existing.OpportunityCode,
                    Details: $"Oportunidad actualizada: {existing.Title} ({existing.OpportunityCode}) · Monto: {existing.EstimatedAmount:N2} {existing.Currency}.");
            },
            module: AuditModule,
            entityName: "CommercialOpportunity",
            action: "Edición de Oportunidad Comercial",
            isSyntheticData: existing.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetOpportunityDetailAsync(id, cancellationToken);
    }

    public async Task<OpportunityDetailDto> TransitionStageAsync(
        long id,
        TransitionOpportunityStageRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var targetStage = CollapseSpaces(request.TargetStage);
        if (!OpportunityStages.TryGetProbability(targetStage, out _))
        {
            throw new DomainValidationException(
                $"La etapa '{request.TargetStage}' no pertenece a las 5 etapas válidas del tablero Kanban.");
        }

        var opportunity = await _dbContext.CommercialOpportunities
            .Include(o => o.Contract)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{id}.");

        if (opportunity.Status == OpportunityStatuses.Perdida)
        {
            throw new DomainValidationException(
                "No se puede cambiar la etapa de una oportunidad cerrada como Perdida.");
        }

        if (string.Equals(opportunity.Stage, targetStage, StringComparison.Ordinal))
        {
            return await GetOpportunityDetailAsync(id, cancellationToken);
        }

        if (opportunity.Status == OpportunityStatuses.Ganada ||
            opportunity.Stage == OpportunityStages.ContratoFirmado)
        {
            throw new DomainValidationException(
                "Esta oportunidad ya fue cerrada como Ganada con contrato formalizado y no puede retroceder a etapas previas.");
        }

        // Regla crítica Bloque 1 y Bloque 2B: «Contrato Firmado» exige contrato registrado y aceptado por el cliente
        if (targetStage == OpportunityStages.ContratoFirmado)
        {
            var contract = opportunity.Contract;
            if (contract is null ||
                !contract.IsAccepted ||
                contract.Status != ContractStatuses.Aceptado ||
                !contract.AcceptedAtUtc.HasValue)
            {
                throw new DomainContractFormalizationRequiredException(
                    "No se puede mover la oportunidad a «Contrato Firmado» (100 %) porque requiere un contrato previamente registrado y formalmente aceptado por el cliente. El movimiento visual en el tablero Kanban no firma ni genera contratos automáticamente.");
            }
        }

        var actor = _actorResolver.ResolveCurrentActor();
        var cleanNotes = NullIfWhiteSpace(request.Notes);
        var previousStage = opportunity.Stage;

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var history = DomainWorkflowRules.TransitionOpportunityStage(
                    opportunity,
                    targetStage,
                    actor.ActorIdentifier,
                    opportunity.Contract,
                    cleanNotes,
                    opportunity.IsSyntheticData);

                _dbContext.OpportunityStageHistories.Add(history);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: opportunity.Id,
                    EntityId: opportunity.OpportunityCode,
                    Details: $"Transición de etapa en {opportunity.OpportunityCode}: {GetStageDisplayName(previousStage)} -> {GetStageDisplayName(targetStage)} ({opportunity.Probability}%).");
            },
            module: AuditModule,
            entityName: "CommercialOpportunity",
            action: "Cambio de Etapa Comercial",
            isSyntheticData: opportunity.IsSyntheticData,
            explicitActor: actor,
            cancellationToken: cancellationToken);

        return await GetOpportunityDetailAsync(id, cancellationToken);
    }

    public async Task<OpportunityDetailDto> CloseOpportunityLostAsync(
        long id,
        CloseOpportunityLostRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanReason = CollapseSpaces(request.LossReason);
        if (cleanReason.Length < 5)
        {
            throw new DomainValidationException(
                "Debe detallar el motivo de pérdida (al menos 5 caracteres) para cerrar la oportunidad como Perdida.");
        }

        var opportunity = await _dbContext.CommercialOpportunities
            .Include(o => o.Contract)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{id}.");

        if (opportunity.Status == OpportunityStatuses.Ganada ||
            opportunity.Stage == OpportunityStages.ContratoFirmado)
        {
            throw new DomainValidationException(
                "No se puede cerrar como Perdida una oportunidad que ya fue formalizada como Ganada con contrato aceptado.");
        }

        if (opportunity.Status == OpportunityStatuses.Perdida)
        {
            throw new DomainValidationException("Esta oportunidad ya se encuentra cerrada como Perdida.");
        }

        var actor = _actorResolver.ResolveCurrentActor();
        var extraNotes = NullIfWhiteSpace(request.Notes);

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                DomainWorkflowRules.MarkOpportunityAsLost(opportunity, cleanReason);

                if (extraNotes is not null)
                {
                    opportunity.Notes = string.IsNullOrWhiteSpace(opportunity.Notes)
                        ? extraNotes
                        : $"{opportunity.Notes}\n[Cierre Perdida]: {extraNotes}";
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: opportunity.Id,
                    EntityId: opportunity.OpportunityCode,
                    Details: $"Oportunidad {opportunity.OpportunityCode} cerrada como Perdida en etapa {GetStageDisplayName(opportunity.Stage)}. Motivo: {cleanReason}.");
            },
            module: AuditModule,
            entityName: "CommercialOpportunity",
            action: "Cierre de Oportunidad como Perdida",
            isSyntheticData: opportunity.IsSyntheticData,
            explicitActor: actor,
            cancellationToken: cancellationToken);

        return await GetOpportunityDetailAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<CommercialActivityDto>> GetActivitiesAsync(
        long opportunityId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.CommercialOpportunities
            .AnyAsync(o => o.Id == opportunityId, cancellationToken);

        if (!exists)
        {
            throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{opportunityId}.");
        }

        var nowUtc = DateTime.UtcNow;
        var activities = await _dbContext.CommercialActivities
            .AsNoTracking()
            .Where(a => a.OpportunityId == opportunityId)
            .OrderBy(a => a.IsCompleted ? 1 : 0)
            .ThenBy(a => a.IsCompleted ? DateTime.MaxValue : a.ScheduledAtUtc)
            .ThenByDescending(a => a.ScheduledAtUtc)
            .ThenByDescending(a => a.Id)
            .ToListAsync(cancellationToken);

        return activities.Select(a => MapToActivityDto(a, nowUtc)).ToList();
    }

    public async Task<CommercialActivityDto> CreateActivityAsync(
        long opportunityId,
        CreateCommercialActivityRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _dbContext.CommercialOpportunities
            .FirstOrDefaultAsync(o => o.Id == opportunityId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{opportunityId}.");

        var cleanType = NormalizeActivityType(request.ActivityType);
        var cleanDescription = CollapseSpaces(request.Description);
        var cleanOutcome = NullIfWhiteSpace(request.Outcome);
        var cleanResponsible = CollapseSpaces(request.ResponsibleName);

        if (cleanDescription.Length < 3)
        {
            throw new DomainValidationException("La descripción de la actividad debe contener al menos 3 caracteres.");
        }

        if (cleanResponsible.Length < 2)
        {
            throw new DomainValidationException("Debe indicar el nombre del responsable de la actividad.");
        }

        var composedSummary = ComposeActivitySummary(cleanDescription, cleanOutcome);
        var scheduledUtc = CostaRicaTimeHelper.EnsureUtc(request.ScheduledAt);
        var nowUtc = DateTime.UtcNow;

        var createdActivity = await _auditService.ExecuteTransactionalAsync<CommercialActivity>(
            async () =>
            {
                var activity = new CommercialActivity
                {
                    OpportunityId = opportunity.Id,
                    ActivityType = cleanType,
                    Summary = composedSummary,
                    ScheduledAtUtc = scheduledUtc,
                    ResponsibleName = cleanResponsible,
                    IsCompleted = request.IsCompleted,
                    CompletedAtUtc = request.IsCompleted ? nowUtc : null,
                    IsSyntheticData = request.IsSyntheticData || opportunity.IsSyntheticData,
                    CreatedAtUtc = nowUtc
                };

                opportunity.UpdatedAtUtc = nowUtc;
                _dbContext.CommercialActivities.Add(activity);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: activity,
                    EntityId: $"{opportunity.OpportunityCode}:ACT-{activity.Id}",
                    Details: $"Actividad comercial registrada ({cleanType}) en {opportunity.OpportunityCode}: {cleanDescription}.");
            },
            module: AuditModule,
            entityName: "CommercialActivity",
            action: "Registro de Actividad Comercial",
            isSyntheticData: request.IsSyntheticData || opportunity.IsSyntheticData,
            cancellationToken: cancellationToken);

        return MapToActivityDto(createdActivity, DateTime.UtcNow);
    }

    public async Task<CommercialActivityDto> UpdateActivityAsync(
        long opportunityId,
        long activityId,
        UpdateCommercialActivityRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _dbContext.CommercialOpportunities
            .FirstOrDefaultAsync(o => o.Id == opportunityId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la oportunidad comercial con identificador #{opportunityId}.");

        var activity = await _dbContext.CommercialActivities
            .FirstOrDefaultAsync(a => a.Id == activityId && a.OpportunityId == opportunityId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la actividad comercial #{activityId} asociada a la oportunidad #{opportunityId}.");

        var cleanType = NormalizeActivityType(request.ActivityType);
        var cleanDescription = CollapseSpaces(request.Description);
        var cleanOutcome = NullIfWhiteSpace(request.Outcome);
        var cleanResponsible = CollapseSpaces(request.ResponsibleName);

        if (cleanDescription.Length < 3)
        {
            throw new DomainValidationException("La descripción de la actividad debe contener al menos 3 caracteres.");
        }

        if (cleanResponsible.Length < 2)
        {
            throw new DomainValidationException("Debe indicar el nombre del responsable de la actividad.");
        }

        var composedSummary = ComposeActivitySummary(cleanDescription, cleanOutcome);
        var scheduledUtc = CostaRicaTimeHelper.EnsureUtc(request.ScheduledAt);
        var nowUtc = DateTime.UtcNow;

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var wasCompleted = activity.IsCompleted;

                activity.ActivityType = cleanType;
                activity.Summary = composedSummary;
                activity.ScheduledAtUtc = scheduledUtc;
                activity.ResponsibleName = cleanResponsible;
                activity.IsCompleted = request.IsCompleted;

                if (request.IsCompleted && !wasCompleted)
                {
                    activity.CompletedAtUtc = nowUtc;
                }
                else if (!request.IsCompleted)
                {
                    activity.CompletedAtUtc = null;
                }

                opportunity.UpdatedAtUtc = nowUtc;
                await _dbContext.SaveChangesAsync(cancellationToken);

                var stateLabel = activity.IsCompleted ? "Completada" : "Pendiente";
                return (
                    Result: activity.Id,
                    EntityId: $"{opportunity.OpportunityCode}:ACT-{activity.Id}",
                    Details: $"Actividad comercial actualizada ({cleanType} · {stateLabel}) en {opportunity.OpportunityCode}.");
            },
            module: AuditModule,
            entityName: "CommercialActivity",
            action: "Actualización de Actividad Comercial",
            isSyntheticData: activity.IsSyntheticData,
            cancellationToken: cancellationToken);

        return MapToActivityDto(activity, DateTime.UtcNow);
    }

    private async Task<(long? TeamMemberId, string ResponsibleName)> ResolveResponsibleAsync(
        long? responsibleTeamMemberId,
        string? explicitResponsibleName,
        CancellationToken cancellationToken)
    {
        if (responsibleTeamMemberId.HasValue && responsibleTeamMemberId.Value > 0)
        {
            var member = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == responsibleTeamMemberId.Value && t.IsActive, cancellationToken)
                ?? throw new DomainNotFoundException("El integrante del equipo seleccionado como responsable no existe o no está activo.");

            return (member.Id, member.FullName);
        }

        var cleanName = CollapseSpaces(explicitResponsibleName);
        if (cleanName.Length < 2)
        {
            throw new DomainValidationException("Debe seleccionar un responsable del equipo o ingresar el nombre del ejecutivo responsable.");
        }

        return (null, cleanName);
    }

    private async Task EnsureNoDuplicateOpenOpportunityAsync(
        long clientId,
        string cleanTitle,
        long? excludeOpportunityId,
        CancellationToken cancellationToken)
    {
        var openClientTitles = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Where(o =>
                o.ClientId == clientId &&
                o.Status == OpportunityStatuses.Abierta &&
                (!excludeOpportunityId.HasValue || o.Id != excludeOpportunityId.Value))
            .Select(o => new { o.OpportunityCode, o.Title })
            .ToListAsync(cancellationToken);

        var duplicate = openClientTitles.FirstOrDefault(o =>
            string.Equals(CollapseSpaces(o.Title), cleanTitle, StringComparison.OrdinalIgnoreCase));

        if (duplicate is not null)
        {
            throw new DomainConflictException(
                $"Ya existe una oportunidad comercial abierta con el título «{duplicate.Title}» ({duplicate.OpportunityCode}) para este mismo cliente.");
        }
    }

    private async Task<string> GenerateNextOpportunityCodeAsync(CancellationToken cancellationToken)
    {
        var existingCodes = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Select(o => o.OpportunityCode)
            .ToListAsync(cancellationToken);

        var maxNumber = 0;
        foreach (var code in existingCodes)
        {
            var match = TrailingDigitsRegex().Match(code ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var parsed) && parsed > maxNumber)
            {
                maxNumber = parsed;
            }
        }

        var nextSeq = maxNumber + 1;
        while (true)
        {
            var candidate = $"OPP-2026-{nextSeq:D3}";
            var collision = existingCodes.Contains(candidate, StringComparer.OrdinalIgnoreCase);
            if (!collision)
            {
                return candidate;
            }
            nextSeq++;
        }
    }

    private static OpportunityCardDto MapToCardDto(CommercialOpportunity o, DateTime nowUtc)
    {
        var primaryContact = o.Client?.Contacts
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.IsPrimary)
            .ThenBy(c => c.Id)
            .FirstOrDefault();

        var uncompletedActivities = o.Activities
            .Where(a => !a.IsCompleted)
            .OrderBy(a => a.ScheduledAtUtc)
            .ThenBy(a => a.Id)
            .ToList();

        var overdueCount = uncompletedActivities.Count(a => a.ScheduledAtUtc < nowUtc);
        var nextEntity = uncompletedActivities.FirstOrDefault();

        NextCommercialActivitySummaryDto? nextDto = null;
        if (nextEntity is not null)
        {
            var (desc, _) = SplitActivitySummary(nextEntity.Summary);
            nextDto = new NextCommercialActivitySummaryDto
            {
                Id = nextEntity.Id,
                ActivityType = nextEntity.ActivityType,
                Description = desc,
                ScheduledAtUtc = nextEntity.ScheduledAtUtc,
                ScheduledAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(nextEntity.ScheduledAtUtc),
                ResponsibleName = nextEntity.ResponsibleName,
                IsOverdue = nextEntity.ScheduledAtUtc < nowUtc
            };
        }

        var isContractAccepted = o.Contract is not null &&
                                 o.Contract.IsAccepted &&
                                 o.Contract.Status == ContractStatuses.Aceptado &&
                                 o.Contract.AcceptedAtUtc.HasValue;

        return new OpportunityCardDto
        {
            Id = o.Id,
            OpportunityCode = o.OpportunityCode,
            Title = o.Title,
            ClientId = o.ClientId,
            ClientCode = o.Client?.ClientCode ?? string.Empty,
            ClientName = o.Client?.Name ?? string.Empty,
            ClientIndustry = o.Client?.Industry ?? string.Empty,
            PrimaryContactName = primaryContact?.FullName,
            PrimaryContactEmail = primaryContact?.Email,
            ServiceCatalogItemId = o.ServiceCatalogItemId,
            ServiceCode = o.ServiceCatalogItem?.Code ?? string.Empty,
            ServiceName = o.ServiceCatalogItem?.Name ?? string.Empty,
            ResponsibleTeamMemberId = o.ResponsibleTeamMemberId,
            ResponsibleName = o.ResponsibleName,
            Stage = o.Stage,
            StageDisplayName = GetStageDisplayName(o.Stage),
            Probability = o.Probability,
            EstimatedAmount = o.EstimatedAmount,
            WeightedForecastAmount = o.GetWeightedForecast().Amount,
            Currency = o.Currency,
            Status = o.Status,
            LossReason = o.LossReason,
            ExpectedCloseDateUtc = o.ExpectedCloseDateUtc,
            ExpectedCloseDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(o.ExpectedCloseDateUtc),
            IsExpectedCloseOverdue = o.Status == OpportunityStatuses.Abierta && o.ExpectedCloseDateUtc < nowUtc,
            HasContract = o.Contract is not null,
            IsContractAccepted = isContractAccepted,
            ContractNumber = o.Contract?.ContractNumber,
            OperationalServiceId = o.Service?.Id,
            OperationalServiceCode = o.Service?.ServiceCode,
            OperationalServiceStatus = o.Service?.Status,
            TotalActivitiesCount = o.Activities.Count,
            PendingActivitiesCount = uncompletedActivities.Count,
            OverdueActivitiesCount = overdueCount,
            NextActivity = nextDto,
            Notes = o.Notes,
            IsSyntheticData = o.IsSyntheticData,
            CreatedAtUtc = o.CreatedAtUtc,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(o.CreatedAtUtc),
            UpdatedAtCostaRica = o.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(o.UpdatedAtUtc.Value)
                : null
        };
    }

    private static CommercialActivityDto MapToActivityDto(CommercialActivity a, DateTime nowUtc)
    {
        var (description, outcome) = SplitActivitySummary(a.Summary);
        var isOverdue = !a.IsCompleted && a.ScheduledAtUtc < nowUtc;
        var statusLabel = a.IsCompleted
            ? "Completada"
            : isOverdue
                ? "Vencida"
                : "Pendiente";

        return new CommercialActivityDto
        {
            Id = a.Id,
            OpportunityId = a.OpportunityId,
            ActivityType = a.ActivityType,
            Summary = a.Summary,
            Description = description,
            Outcome = outcome,
            ScheduledAtUtc = a.ScheduledAtUtc,
            ScheduledAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(a.ScheduledAtUtc),
            CompletedAtUtc = a.CompletedAtUtc,
            CompletedAtCostaRica = a.CompletedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(a.CompletedAtUtc.Value)
                : null,
            ResponsibleName = a.ResponsibleName,
            IsCompleted = a.IsCompleted,
            IsOverdue = isOverdue,
            Status = statusLabel,
            IsSyntheticData = a.IsSyntheticData,
            CreatedAtUtc = a.CreatedAtUtc,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(a.CreatedAtUtc)
        };
    }

    public static string GetStageDisplayName(string stageCode) => stageCode switch
    {
        OpportunityStages.Contacto => "Contacto",
        OpportunityStages.ReunionNecesidades => "Reunión de Necesidades",
        OpportunityStages.PropuestaEnviada => "Propuesta Enviada",
        OpportunityStages.Negociacion => "Negociación",
        OpportunityStages.ContratoFirmado => "Contrato Firmado",
        _ => stageCode
    };

    private static string NormalizeActivityType(string? rawType)
    {
        var clean = CollapseSpaces(rawType);
        if (string.Equals(clean, "Reunion", StringComparison.OrdinalIgnoreCase))
        {
            clean = "Reunión";
        }

        var matched = ValidActivityTypes.FirstOrDefault(v =>
            string.Equals(v, clean, StringComparison.OrdinalIgnoreCase));

        if (matched is null)
        {
            throw new DomainValidationException(
                $"El tipo de actividad '{rawType}' no es válido. Use Llamada, Reunión, Correo, Tarea o Seguimiento.");
        }

        return matched;
    }

    private static string ComposeActivitySummary(string description, string? outcome)
    {
        var cleanDesc = CollapseSpaces(description);
        var cleanOutcome = NullIfWhiteSpace(outcome);

        if (cleanOutcome is null)
        {
            return cleanDesc.Length <= 500 ? cleanDesc : cleanDesc[..500];
        }

        var combined = $"{cleanDesc}{OutcomeDelimiter}{cleanOutcome}";
        if (combined.Length <= 500)
        {
            return combined;
        }

        var maxDescLen = Math.Max(50, 500 - OutcomeDelimiter.Length - cleanOutcome.Length);
        var truncatedDesc = cleanDesc.Length > maxDescLen ? cleanDesc[..maxDescLen] : cleanDesc;
        var safeCombined = $"{truncatedDesc}{OutcomeDelimiter}{cleanOutcome}";
        return safeCombined.Length <= 500 ? safeCombined : safeCombined[..500];
    }

    private static (string Description, string? Outcome) SplitActivitySummary(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return (string.Empty, null);
        }

        var idx = summary.IndexOf(OutcomeDelimiter, StringComparison.Ordinal);
        if (idx < 0)
        {
            return (summary.Trim(), null);
        }

        var desc = summary[..idx].Trim();
        var outcome = summary[(idx + OutcomeDelimiter.Length)..].Trim();
        return (desc, string.IsNullOrWhiteSpace(outcome) ? null : outcome);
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
