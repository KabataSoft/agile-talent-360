using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Vacancies;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public interface IVacancyManagementService
{
    Task<VacancyFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default);

    Task<VacanciesListResponseDto> GetVacanciesAsync(
        string? search = null,
        long? clientId = null,
        long? serviceId = null,
        string? status = null,
        string? priority = null,
        long? responsibleTeamMemberId = null,
        DateTime? openedFrom = null,
        DateTime? openedTo = null,
        DateTime? targetFrom = null,
        DateTime? targetTo = null,
        string? scheduleAlert = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<VacancyDetailDto> GetVacancyDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<VacancyDetailDto> CreateVacancyAsync(
        CreateVacancyRequestDto request,
        CancellationToken cancellationToken = default);

    Task<VacancyDetailDto> UpdateVacancyAsync(
        long id,
        UpdateVacancyRequestDto request,
        CancellationToken cancellationToken = default);

    Task<VacancyDetailDto> TransitionVacancyStatusAsync(
        long id,
        TransitionVacancyStatusRequestDto request,
        CancellationToken cancellationToken = default);

    Task<VacancyDetailDto> ReopenVacancyAsync(
        long id,
        ReopenVacancyRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class VacancyManagementService : IVacancyManagementService
{
    private const string AuditModule = "Reclutamiento - Vacantes";
    private const string ObsMarkerPrefix = "[Obs:";

    private static readonly IReadOnlyList<VacancyStatusDefinitionDto> OrderedStatuses = new[]
    {
        new VacancyStatusDefinitionDto
        {
            Code = JobPositionStatuses.Borrador,
            DisplayName = "Borrador",
            SequenceOrder = 1,
            RequiresNotesOnEnter = false,
            IsTerminalWithoutReopen = false
        },
        new VacancyStatusDefinitionDto
        {
            Code = JobPositionStatuses.Activa,
            DisplayName = "Activa",
            SequenceOrder = 2,
            RequiresNotesOnEnter = false,
            IsTerminalWithoutReopen = false
        },
        new VacancyStatusDefinitionDto
        {
            Code = JobPositionStatuses.EnEvaluacion,
            DisplayName = "En evaluación",
            SequenceOrder = 3,
            RequiresNotesOnEnter = false,
            IsTerminalWithoutReopen = false
        },
        new VacancyStatusDefinitionDto
        {
            Code = JobPositionStatuses.Cerrada,
            DisplayName = "Cerrada",
            SequenceOrder = 4,
            RequiresNotesOnEnter = true,
            IsTerminalWithoutReopen = true
        },
        new VacancyStatusDefinitionDto
        {
            Code = JobPositionStatuses.Cancelada,
            DisplayName = "Cancelada",
            SequenceOrder = 5,
            RequiresNotesOnEnter = true,
            IsTerminalWithoutReopen = true
        }
    };

    private static readonly IReadOnlyList<VacancyPriorityDefinitionDto> OrderedPriorities = new[]
    {
        new VacancyPriorityDefinitionDto { Code = JobPositionPriorities.Baja, DisplayName = "Baja", SeverityOrder = 1 },
        new VacancyPriorityDefinitionDto { Code = JobPositionPriorities.Media, DisplayName = "Media", SeverityOrder = 2 },
        new VacancyPriorityDefinitionDto { Code = JobPositionPriorities.Alta, DisplayName = "Alta", SeverityOrder = 3 },
        new VacancyPriorityDefinitionDto { Code = JobPositionPriorities.Critica, DisplayName = "Crítica", SeverityOrder = 4 }
    };

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"(\d+)$", RegexOptions.Compiled)]
    private static partial Regex TrailingDigitsRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public VacancyManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<VacancyFormCatalogsDto> GetFormCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new VacancyClientOptionDto
            {
                Id = c.Id,
                ClientCode = c.ClientCode,
                Name = c.Name,
                Industry = c.Industry,
                IsActive = c.IsActive
            })
            .ToListAsync(cancellationToken);

        var rawServices = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.Opportunity!)
                .ThenInclude(o => o.ResponsibleTeamMember)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var services = rawServices
            .Select(s =>
            {
                var meta = ServiceManagementService.ParseOperationalMetadata(s);
                return new VacancyServiceOptionDto
                {
                    Id = s.Id,
                    ServiceCode = s.ServiceCode,
                    Description = meta.CleanDescription,
                    Status = s.Status,
                    StatusDisplayName = ServiceManagementService.GetStatusDisplayName(s.Status),
                    EligibleForNewVacancies =
                        ServiceStatuses.CanReceiveVacancies(s.Status) &&
                        s.Client != null &&
                        s.Client.IsActive,
                    ClientId = s.ClientId,
                    ClientCode = s.Client?.ClientCode ?? string.Empty,
                    ClientName = s.Client?.Name ?? string.Empty,
                    ContractId = s.ContractId,
                    ContractNumber = s.Contract?.ContractNumber ?? string.Empty,
                    CatalogName = s.ServiceCatalogItem?.Name ?? string.Empty,
                    SuggestedResponsibleTeamMemberId = meta.ResponsibleTeamMemberId ?? s.Opportunity?.ResponsibleTeamMemberId,
                    SuggestedResponsibleName = meta.ResponsibleName ?? s.Opportunity?.ResponsibleTeamMember?.FullName ?? s.Opportunity?.ResponsibleName
                };
            })
            .ToList();

        var activeMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .ToListAsync(cancellationToken);

        var allVacancies = await LoadAllVacanciesWithRelationsAsync(cancellationToken);
        var mappedAll = allVacancies
            .Select(v => MapToItemDto(v, nowUtc))
            .ToList();

        var recruiterWorkloads = BuildRecruiterWorkloads(activeMembers, mappedAll);

        return new VacancyFormCatalogsDto
        {
            Clients = clients,
            Services = services,
            Recruiters = recruiterWorkloads,
            Statuses = OrderedStatuses,
            Priorities = OrderedPriorities,
            Currencies = new[] { CurrencyCodes.CRC, CurrencyCodes.USD }
        };
    }

    public async Task<VacanciesListResponseDto> GetVacanciesAsync(
        string? search = null,
        long? clientId = null,
        long? serviceId = null,
        string? status = null,
        string? priority = null,
        long? responsibleTeamMemberId = null,
        DateTime? openedFrom = null,
        DateTime? openedTo = null,
        DateTime? targetFrom = null,
        DateTime? targetTo = null,
        string? scheduleAlert = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        var activeMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .ToListAsync(cancellationToken);

        var allEntities = await LoadAllVacanciesWithRelationsAsync(cancellationToken);
        var allMapped = allEntities
            .Select(v => MapToItemDto(v, nowUtc))
            .ToList();

        var recruiterWorkloads = BuildRecruiterWorkloads(activeMembers, allMapped);

        IEnumerable<VacancyListItemDto> filtered = allMapped;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(v =>
                v.JobCode.ToLowerInvariant().Contains(term) ||
                v.Title.ToLowerInvariant().Contains(term) ||
                v.ClientName.ToLowerInvariant().Contains(term) ||
                v.ClientCode.ToLowerInvariant().Contains(term) ||
                (v.ServiceCode != null && v.ServiceCode.ToLowerInvariant().Contains(term)) ||
                (v.ContractNumber != null && v.ContractNumber.ToLowerInvariant().Contains(term)) ||
                v.ResponsibleName.ToLowerInvariant().Contains(term) ||
                v.Location.ToLowerInvariant().Contains(term));
        }

        if (clientId.HasValue && clientId.Value > 0)
        {
            filtered = filtered.Where(v => v.ClientId == clientId.Value);
        }

        if (serviceId.HasValue && serviceId.Value > 0)
        {
            filtered = filtered.Where(v => v.ServiceId == serviceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            filtered = filtered.Where(v => string.Equals(v.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            var normalizedPriority = priority.Trim();
            filtered = filtered.Where(v => string.Equals(v.Priority, normalizedPriority, StringComparison.OrdinalIgnoreCase));
        }

        if (responsibleTeamMemberId.HasValue && responsibleTeamMemberId.Value > 0)
        {
            filtered = filtered.Where(v => v.ResponsibleTeamMemberId == responsibleTeamMemberId.Value);
        }

        if (openedFrom.HasValue)
        {
            var fromDate = ExtractFilterCalendarDate(openedFrom.Value);
            filtered = filtered.Where(v =>
                CostaRicaTimeHelper.ToCostaRicaTime(v.OpenedAtUtc).Date >= fromDate);
        }

        if (openedTo.HasValue)
        {
            var toDate = ExtractFilterCalendarDate(openedTo.Value);
            filtered = filtered.Where(v =>
                CostaRicaTimeHelper.ToCostaRicaTime(v.OpenedAtUtc).Date <= toDate);
        }

        if (targetFrom.HasValue)
        {
            var fromTarget = ExtractFilterCalendarDate(targetFrom.Value);
            filtered = filtered.Where(v =>
                v.TargetFillDateUtc.HasValue &&
                CostaRicaTimeHelper.ToCostaRicaTime(v.TargetFillDateUtc.Value).Date >= fromTarget);
        }

        if (targetTo.HasValue)
        {
            var toTarget = ExtractFilterCalendarDate(targetTo.Value);
            filtered = filtered.Where(v =>
                v.TargetFillDateUtc.HasValue &&
                CostaRicaTimeHelper.ToCostaRicaTime(v.TargetFillDateUtc.Value).Date <= toTarget);
        }

        if (!string.IsNullOrWhiteSpace(scheduleAlert))
        {
            var mode = scheduleAlert.Trim().ToLowerInvariant();
            filtered = mode switch
            {
                "overdue" => filtered.Where(v => v.IsOverdue),
                "duesoon" => filtered.Where(v => v.IsDueSoon),
                "urgent" => filtered.Where(v => v.IsOverdue || v.IsDueSoon),
                _ => filtered
            };
        }

        var filteredList = filtered
            .OrderByDescending(v => v.IsOverdue)
            .ThenByDescending(v => v.OpenedAtUtc)
            .ThenByDescending(v => v.Id)
            .ToList();

        var totalFiltered = filteredList.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)safePageSize));
        if (safePage > totalPages)
        {
            safePage = totalPages;
        }

        var pagedItems = filteredList
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToList();

        return new VacanciesListResponseDto
        {
            Items = pagedItems,
            Page = safePage,
            PageSize = safePageSize,
            TotalFilteredCount = totalFiltered,
            TotalPages = totalPages,
            TotalCount = allMapped.Count,
            DraftCount = allMapped.Count(v => v.Status == JobPositionStatuses.Borrador),
            ActiveCount = allMapped.Count(v => v.Status == JobPositionStatuses.Activa),
            InEvaluationCount = allMapped.Count(v => v.Status == JobPositionStatuses.EnEvaluacion),
            ClosedCount = allMapped.Count(v => v.Status == JobPositionStatuses.Cerrada),
            CancelledCount = allMapped.Count(v => v.Status == JobPositionStatuses.Cancelada),
            OverdueCount = allMapped.Count(v => v.IsOverdue),
            DueSoonCount = allMapped.Count(v => v.IsDueSoon),
            TotalApplicationsCount = allMapped.Sum(v => v.ApplicationsCount),
            BaselineBti29Count = allMapped.Count(v => v.IsBaselineBti29),
            RecruiterWorkloads = recruiterWorkloads
        };
    }

    public async Task<VacancyDetailDto> GetVacancyDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var entity = await _dbContext.JobPositions
            .AsNoTracking()
            .Include(j => j.Client)
            .Include(j => j.Service!)
                .ThenInclude(s => s.Contract)
            .Include(j => j.ResponsibleTeamMember)
            .Include(j => j.Applications)
                .ThenInclude(a => a.Candidate)
            .Include(j => j.Applications)
                .ThenInclude(a => a.CurrentSelectionStage)
            .Include(j => j.Applications)
                .ThenInclude(a => a.Histories)
                    .ThenInclude(h => h.SelectionStage)
            .Include(j => j.Applications)
                .ThenInclude(a => a.Interviews)
            .Include(j => j.Applications)
                .ThenInclude(a => a.ClientDecision)
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró ninguna vacante registrada con el identificador #{id}.");

        var mappedVacancy = MapToItemDto(entity, nowUtc);
        var jobClosedOrCancelled = JobPositionStatuses.IsClosedOrCancelled(entity.Status);

        var applications = entity.Applications
            .OrderByDescending(a => a.CurrentSelectionStage?.ProgressPercentage ?? 0)
            .ThenByDescending(a => a.ApplicationDateUtc)
            .Select(a =>
            {
                var evalMeta = CandidateAndApplicationService.ParseSkillsEvaluationMetadata(a.SkillsEvaluation);
                var candCode = a.Candidate?.CandidateCode ?? $"CAND-{a.CandidateId}";
                var isBaselineApp =
                    entity.JobCode.StartsWith("VAC-DEMO-", StringComparison.OrdinalIgnoreCase) &&
                    candCode.StartsWith("CAN-DEMO-", StringComparison.OrdinalIgnoreCase) &&
                    a.Id <= 15;

                return new VacancyApplicationSummaryDto
                {
                    Id = a.Id,
                    CandidateId = a.CandidateId,
                    CandidateCode = candCode,
                    CandidateFullName = a.Candidate?.FullName ?? "Candidato registrado",
                    CandidateEmail = a.Candidate?.Email ?? string.Empty,
                    CandidatePhone = a.Candidate?.Phone,
                    CandidateLocation = a.Candidate?.Location ?? string.Empty,
                    CandidateHeadline = a.Candidate?.Headline,
                    CandidateSkills = a.Candidate?.Skills,
                    CandidateExpectedSalary = a.Candidate?.ExpectedSalary,
                    CandidateExpectedSalaryCurrency = a.Candidate?.ExpectedSalaryCurrency ?? CurrencyCodes.CRC,
                    CandidateIsAvailable = a.Candidate?.IsAvailable ?? true,
                    Status = a.Status,
                    StatusDisplayName = GetApplicationStatusDisplayName(a.Status),
                    StageCode = a.CurrentSelectionStage?.StageCode ?? a.Status,
                    StageName = a.CurrentSelectionStage?.StageName ?? GetApplicationStatusDisplayName(a.Status),
                    StageProgressPercentage = a.CurrentSelectionStage?.ProgressPercentage ?? 0,
                    IsTerminalStage = JobApplicationStatuses.IsTerminal(a.Status),
                    AllowedNextStageCodes = jobClosedOrCancelled
                        ? Array.Empty<string>()
                        : DomainWorkflowRules.GetAllowedNextApplicationStages(a.Status),
                    ApplicationDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(a.ApplicationDateUtc),
                    InterviewsCount = a.Interviews.Count,
                    AlignmentDecision = evalMeta.AlignmentDecision,
                    AlignmentDecisionDisplayName = CandidateAndApplicationService.GetAlignmentDecisionDisplayName(evalMeta.AlignmentDecision),
                    ReviewedByName = evalMeta.ReviewedByName,
                    ReviewedAtDate = evalMeta.ReviewedAtDate,
                    ExperienceNotes = a.ExperienceNotes,
                    SkillsEvaluation = evalMeta.CleanSkillsEvaluation,
                    DiscardReason = a.DiscardReason,
                    Observations = a.Observations,
                    IsBaselineBti29 = isBaselineApp,
                    IsSyntheticData = a.IsSyntheticData,
                    StageHistories = CandidateAndApplicationService.MapStageHistories(a.Histories),
                    Interviews = InterviewManagementService.MapInterviewsToBriefSummaries(a.Interviews),
                    ClientDecision = ClientDecisionManagementService.MapDecisionToBriefSummary(a.ClientDecision, nowUtc)
                };
            })
            .ToList();

        var appAuditPrefix = $"{entity.JobCode}:";
        var auditEntries = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(l =>
                (l.EntityName == nameof(JobPosition) && l.EntityId == entity.JobCode) ||
                (l.EntityName == nameof(JobApplication) && l.EntityId != null && l.EntityId.StartsWith(appAuditPrefix)))
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(40)
            .Select(l => new VacancyAuditEntryDto
            {
                Id = l.Id,
                Action = l.Action,
                PerformedBy = l.PerformedBy,
                ActorType = l.ActorType,
                Result = l.Result,
                Details = l.Details,
                TimestampCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(l.Timestamp),
                IsSyntheticData = l.IsSyntheticData
            })
            .ToListAsync(cancellationToken);

        var auditScopeNote = auditEntries.Count > 0
            ? "Trazabilidad verificada desde la tabla transaccional audit_logs (EntityName = JobPosition). El modelo actual no posee una tabla dedicada de historial por vacante; se registran únicamente eventos reales auditados."
            : mappedVacancy.IsBaselineBti29
                ? "Esta posición pertenece a la línea base simulada del Taller 4 (BTI29) cargada durante la inicialización controlada. No existen eventos individuales previos en audit_logs; no se fabrican registros históricos."
                : "Aún no existen eventos adicionales en audit_logs para esta vacante. El esquema actual reutiliza la auditoría transaccional sin fabricar eventos históricos.";

        return new VacancyDetailDto
        {
            Vacancy = mappedVacancy,
            Applications = applications,
            AuditTrail = auditEntries,
            AuditScopeNote = auditScopeNote
        };
    }

    public async Task<VacancyDetailDto> CreateVacancyAsync(
        CreateVacancyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var cleanTitle = CollapseSpaces(request.Title);
        if (cleanTitle.Length < 4 || cleanTitle.Length > 200)
        {
            throw new DomainValidationException(
                "El nombre del puesto es obligatorio y debe tener entre 4 y 200 caracteres.");
        }

        var cleanDescription = CollapseSpaces(request.Description);
        if (cleanDescription.Length < 10 || cleanDescription.Length > 2000)
        {
            throw new DomainValidationException(
                "La descripción del puesto es obligatoria y debe tener al menos 10 caracteres.");
        }

        var cleanRequirements = CollapseSpaces(request.Requirements);
        if (cleanRequirements.Length < 10 || cleanRequirements.Length > 1750)
        {
            throw new DomainValidationException(
                "Los requisitos del perfil son obligatorios y deben tener entre 10 y 1.750 caracteres.");
        }

        if (request.PlazasCount < 1 || request.PlazasCount > 100)
        {
            throw new DomainValidationException(
                "La cantidad de plazas solicitadas debe ser mayor o igual a 1.");
        }

        var normalizedPriority = CollapseSpaces(request.Priority);
        if (!JobPositionPriorities.IsValid(normalizedPriority))
        {
            throw new DomainValidationException(
                $"La prioridad '{request.Priority}' no es válida. Valores permitidos: Baja, Media, Alta, Critica.");
        }

        var initialStatus = string.IsNullOrWhiteSpace(request.InitialStatus)
            ? JobPositionStatuses.Activa
            : request.InitialStatus.Trim();

        if (!JobPositionStatuses.IsValid(initialStatus) || JobPositionStatuses.IsClosedOrCancelled(initialStatus))
        {
            throw new DomainValidationException(
                $"El estado inicial '{initialStatus}' no es válido para abrir una vacante. Utilice Borrador, Activa o EnEvaluacion.");
        }

        ValidateSalaryBand(request.SalaryMin, request.SalaryMax, request.Currency);

        var client = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ninguna empresa cliente registrada con el identificador #{request.ClientId}.");

        if (!client.IsActive)
        {
            throw new DomainValidationException(
                $"La empresa cliente '{client.Name}' ({client.ClientCode}) se encuentra inactiva y no puede abrir nuevas vacantes.");
        }

        if (request.ServiceId <= 0)
        {
            throw new DomainValidationException(
                "Las nuevas vacantes operativas deben vincularse a un servicio contratado válido (ServiceId obligatorio).");
        }

        var service = await _dbContext.Services
            .Include(s => s.Contract)
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ningún servicio contratado con el identificador #{request.ServiceId}.");

        try
        {
            DomainWorkflowRules.ValidateServiceForVacancy(service, client.Id);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var recruiter = await ResolveActiveRecruiterAsync(request.ResponsibleTeamMemberId, cancellationToken);

        var openedUtc = request.OpenedAt.HasValue
            ? NormalizeInputDateToUtc(request.OpenedAt.Value)
            : DateTime.UtcNow;

        var targetUtc = NormalizeAndValidateTargetDateUtc(openedUtc, request.TargetFillDate);

        var location = CollapseSpaces(request.Location);
        if (string.IsNullOrEmpty(location))
        {
            location = "San José, Costa Rica";
        }
        else if (location.Length > 150)
        {
            location = location[..150].Trim();
        }

        var composedRequirements = ComposeRequirementsWithNotes(cleanRequirements, request.OperationalNotes);
        var isSynthetic = request.IsSyntheticData || client.IsSyntheticData || service.IsSyntheticData;

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                string jobCode;
                if (!string.IsNullOrWhiteSpace(request.JobCode))
                {
                    jobCode = CollapseSpaces(request.JobCode).ToUpperInvariant();
                    var duplicate = await _dbContext.JobPositions
                        .AnyAsync(j => j.JobCode.ToLower() == jobCode.ToLower(), cancellationToken);
                    if (duplicate)
                    {
                        throw new DomainConflictException(
                            $"Ya existe una vacante registrada con el código '{jobCode}'.");
                    }
                }
                else
                {
                    jobCode = await GenerateNextJobCodeAsync(cancellationToken);
                }

                var entity = new JobPosition
                {
                    JobCode = jobCode,
                    ClientId = client.Id,
                    ServiceId = service.Id,
                    ResponsibleTeamMemberId = recruiter.Id,
                    ResponsibleName = recruiter.FullName,
                    Title = cleanTitle,
                    Description = cleanDescription,
                    Requirements = composedRequirements,
                    Location = location,
                    PlazasCount = request.PlazasCount,
                    SalaryMin = request.SalaryMin,
                    SalaryMax = request.SalaryMax,
                    Currency = request.Currency.Trim().ToUpperInvariant(),
                    Priority = normalizedPriority,
                    Status = initialStatus,
                    OpenedAtUtc = openedUtc,
                    TargetFillDateUtc = targetUtc,
                    ClosedAtUtc = null,
                    IsSyntheticData = isSynthetic,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.JobPositions.Add(entity);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var auditDetails =
                    $"Apertura de vacante {jobCode} ('{cleanTitle}') para cliente {client.ClientCode} ({client.Name}), " +
                    $"vinculada al servicio {service.ServiceCode} (Contrato {service.Contract?.ContractNumber ?? "N/D"}), " +
                    $"responsable {recruiter.FullName} ({recruiter.MemberCode}), prioridad {normalizedPriority}, estado {initialStatus}, plazas {request.PlazasCount}.";

                return (entity.Id, jobCode, auditDetails);
            },
            module: AuditModule,
            entityName: nameof(JobPosition),
            action: "VacancyCreated",
            isSyntheticData: isSynthetic,
            cancellationToken: cancellationToken);

        return await GetVacancyDetailAsync(createdId, cancellationToken);
    }

    public async Task<VacancyDetailDto> UpdateVacancyAsync(
        long id,
        UpdateVacancyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vacancy = await _dbContext.JobPositions
            .Include(j => j.Client)
            .Include(j => j.Service)
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la vacante #{id}.");

        if (JobPositionStatuses.IsClosedOrCancelled(vacancy.Status))
        {
            throw new DomainConflictException(
                $"La vacante {vacancy.JobCode} se encuentra '{GetStatusDisplayName(vacancy.Status)}' y no admite modificaciones directas. Ejecute primero una reapertura formal si requiere reactivarla.");
        }

        var cleanTitle = CollapseSpaces(request.Title);
        if (cleanTitle.Length < 4 || cleanTitle.Length > 200)
        {
            throw new DomainValidationException(
                "El nombre del puesto es obligatorio y debe tener entre 4 y 200 caracteres.");
        }

        var cleanDescription = CollapseSpaces(request.Description);
        if (cleanDescription.Length < 10 || cleanDescription.Length > 2000)
        {
            throw new DomainValidationException(
                "La descripción del puesto es obligatoria y debe tener al menos 10 caracteres.");
        }

        var cleanRequirements = CollapseSpaces(request.Requirements);
        if (cleanRequirements.Length < 10 || cleanRequirements.Length > 1750)
        {
            throw new DomainValidationException(
                "Los requisitos del perfil son obligatorios y deben tener entre 10 y 1.750 caracteres.");
        }

        if (request.PlazasCount < 1 || request.PlazasCount > 100)
        {
            throw new DomainValidationException(
                "La cantidad de plazas solicitadas debe ser mayor o igual a 1.");
        }

        var normalizedPriority = CollapseSpaces(request.Priority);
        if (!JobPositionPriorities.IsValid(normalizedPriority))
        {
            throw new DomainValidationException(
                $"La prioridad '{request.Priority}' no es válida. Valores permitidos: Baja, Media, Alta, Critica.");
        }

        ValidateSalaryBand(request.SalaryMin, request.SalaryMax, request.Currency);

        // Conservar ServiceId histórico nulo en vacantes simuladas de BTI29 si no se asigna uno nuevo;
        // si ya tenía ServiceId o se envía uno nuevo, validarlo estrictamente.
        long? resolvedServiceId = vacancy.ServiceId;
        string serviceAuditLabel = vacancy.Service?.ServiceCode ?? "Histórico sin orden asociada";

        if (request.ServiceId.HasValue && request.ServiceId.Value > 0)
        {
            if (vacancy.ServiceId != request.ServiceId.Value)
            {
                var targetService = await _dbContext.Services
                    .FirstOrDefaultAsync(s => s.Id == request.ServiceId.Value, cancellationToken)
                    ?? throw new DomainNotFoundException(
                        $"No existe ningún servicio contratado con el identificador #{request.ServiceId.Value}.");

                try
                {
                    DomainWorkflowRules.ValidateServiceForVacancy(targetService, vacancy.ClientId);
                }
                catch (InvalidOperationException ex)
                {
                    throw new DomainValidationException(ex.Message);
                }

                resolvedServiceId = targetService.Id;
                serviceAuditLabel = targetService.ServiceCode;
            }
        }
        else if (vacancy.ServiceId.HasValue && !vacancy.JobCode.StartsWith("VAC-DEMO-", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException(
                "No se puede desvincular el servicio contratado de una vacante operativa.");
        }

        var recruiter = await ResolveActiveRecruiterAsync(request.ResponsibleTeamMemberId, cancellationToken);

        var openedUtc = NormalizeInputDateToUtc(request.OpenedAt);
        var targetUtc = NormalizeAndValidateTargetDateUtc(openedUtc, request.TargetFillDate);

        var location = CollapseSpaces(request.Location);
        if (string.IsNullOrEmpty(location))
        {
            location = vacancy.Location;
        }
        else if (location.Length > 150)
        {
            location = location[..150].Trim();
        }

        var composedRequirements = ComposeRequirementsWithNotes(cleanRequirements, request.OperationalNotes);

        await _auditService.ExecuteTransactionalAsync<bool>(
            () =>
            {
                vacancy.ServiceId = resolvedServiceId;
                vacancy.ResponsibleTeamMemberId = recruiter.Id;
                vacancy.ResponsibleName = recruiter.FullName;
                vacancy.Title = cleanTitle;
                vacancy.Description = cleanDescription;
                vacancy.Requirements = composedRequirements;
                vacancy.Location = location;
                vacancy.PlazasCount = request.PlazasCount;
                vacancy.SalaryMin = request.SalaryMin;
                vacancy.SalaryMax = request.SalaryMax;
                vacancy.Currency = request.Currency.Trim().ToUpperInvariant();
                vacancy.Priority = normalizedPriority;
                vacancy.OpenedAtUtc = openedUtc;
                vacancy.TargetFillDateUtc = targetUtc;
                vacancy.UpdatedAtUtc = DateTime.UtcNow;

                var details =
                    $"Actualización operativa de vacante {vacancy.JobCode} ('{cleanTitle}'): " +
                    $"responsable {recruiter.FullName}, prioridad {normalizedPriority}, plazas {request.PlazasCount}, servicio {serviceAuditLabel}.";

                return Task.FromResult((true, (string?)vacancy.JobCode, (string?)details));
            },
            module: AuditModule,
            entityName: nameof(JobPosition),
            action: "VacancyUpdated",
            isSyntheticData: vacancy.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetVacancyDetailAsync(id, cancellationToken);
    }

    public async Task<VacancyDetailDto> TransitionVacancyStatusAsync(
        long id,
        TransitionVacancyStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vacancy = await _dbContext.JobPositions
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la vacante #{id}.");

        var previousStatus = vacancy.Status;
        var targetStatus = CollapseSpaces(request.TargetStatus);
        var cleanNotes = NullIfWhiteSpace(request.Notes);

        if (JobPositionStatuses.IsClosedOrCancelled(previousStatus))
        {
            throw new DomainConflictException(
                $"La vacante {vacancy.JobCode} se encuentra '{GetStatusDisplayName(previousStatus)}' y requiere una acción formal de reapertura antes de cambiar de estado.");
        }

        try
        {
            await _auditService.ExecuteTransactionalAsync<bool>(
                () =>
                {
                    DomainWorkflowRules.TransitionJobPositionStatus(vacancy, targetStatus, cleanNotes);

                    if (!string.IsNullOrEmpty(cleanNotes))
                    {
                        var parsed = ParseRequirementsAndNotes(vacancy.Requirements);
                        vacancy.Requirements = ComposeRequirementsWithNotes(parsed.CleanRequirements, cleanNotes);
                    }

                    var details = string.IsNullOrEmpty(cleanNotes)
                        ? $"Cambio de estado de vacante {vacancy.JobCode}: '{previousStatus}' -> '{targetStatus}'."
                        : $"Cambio de estado de vacante {vacancy.JobCode}: '{previousStatus}' -> '{targetStatus}'. Nota operativa: {cleanNotes}";

                    return Task.FromResult((true, (string?)vacancy.JobCode, (string?)details));
                },
                module: AuditModule,
                entityName: nameof(JobPosition),
                action: "VacancyStatusTransitioned",
                isSyntheticData: vacancy.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetVacancyDetailAsync(id, cancellationToken);
    }

    public async Task<VacancyDetailDto> ReopenVacancyAsync(
        long id,
        ReopenVacancyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vacancy = await _dbContext.JobPositions
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la vacante #{id}.");

        var previousStatus = vacancy.Status;
        var cleanReason = NullIfWhiteSpace(request.ReopeningReason);

        try
        {
            await _auditService.ExecuteTransactionalAsync<bool>(
                () =>
                {
                    DomainWorkflowRules.ReopenJobPosition(vacancy, cleanReason ?? string.Empty);

                    var parsed = ParseRequirementsAndNotes(vacancy.Requirements);
                    vacancy.Requirements = ComposeRequirementsWithNotes(
                        parsed.CleanRequirements,
                        $"Reapertura formal ({CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow):yyyy-MM-dd}): {cleanReason}");

                    var details =
                        $"Reapertura formal de vacante {vacancy.JobCode}: '{previousStatus}' -> '{vacancy.Status}'. Motivo: {cleanReason}";

                    return Task.FromResult((true, (string?)vacancy.JobCode, (string?)details));
                },
                module: AuditModule,
                entityName: nameof(JobPosition),
                action: "VacancyReopened",
                isSyntheticData: vacancy.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetVacancyDetailAsync(id, cancellationToken);
    }

    public static string GetStatusDisplayName(string status) => status switch
    {
        JobPositionStatuses.Borrador => "Borrador",
        JobPositionStatuses.Activa => "Activa",
        JobPositionStatuses.EnEvaluacion => "En evaluación",
        JobPositionStatuses.Cerrada => "Cerrada",
        JobPositionStatuses.Cancelada => "Cancelada",
        _ => status
    };

    public static string GetPriorityDisplayName(string priority) => priority switch
    {
        JobPositionPriorities.Baja => "Baja",
        JobPositionPriorities.Media => "Media",
        JobPositionPriorities.Alta => "Alta",
        JobPositionPriorities.Critica => "Crítica",
        _ => priority
    };

    public static string GetApplicationStatusDisplayName(string status) => status switch
    {
        JobApplicationStatuses.Postulado => "Postulado",
        JobApplicationStatuses.FiltroCurricular => "Filtro curricular",
        JobApplicationStatuses.EnEntrevistas => "En entrevistas",
        JobApplicationStatuses.Referencias => "Verificación de referencias",
        JobApplicationStatuses.TernaFinal => "Terna final",
        JobApplicationStatuses.OfertaPresentada => "Oferta presentada",
        JobApplicationStatuses.Contratado => "Contratado",
        JobApplicationStatuses.Descartado => "Descartado",
        _ => status
    };

    public static (string CleanRequirements, string? OperationalNotes) ParseRequirementsAndNotes(string? rawRequirements)
    {
        if (string.IsNullOrWhiteSpace(rawRequirements))
        {
            return (string.Empty, null);
        }

        string? notes = null;
        var cleanLines = new List<string>();
        var lines = rawRequirements.Replace("\r\n", "\n").Split('\n');

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line.StartsWith(ObsMarkerPrefix, StringComparison.Ordinal) && line.EndsWith(']'))
            {
                var inner = line[ObsMarkerPrefix.Length..^1].Trim();
                if (!string.IsNullOrEmpty(inner))
                {
                    notes = inner;
                }
                continue;
            }

            cleanLines.Add(line);
        }

        var cleanReq = string.Join("\n", cleanLines).Trim();
        if (string.IsNullOrEmpty(cleanReq))
        {
            cleanReq = rawRequirements.Trim();
        }

        return (cleanReq, notes);
    }

    private static string ComposeRequirementsWithNotes(string cleanRequirements, string? operationalNotes)
    {
        var sanitizedReq = cleanRequirements.Trim();
        var cleanObs = NullIfWhiteSpace(operationalNotes);

        if (string.IsNullOrEmpty(cleanObs))
        {
            return sanitizedReq.Length <= 2000 ? sanitizedReq : sanitizedReq[..2000].Trim();
        }

        var safeObs = cleanObs.Replace("[", "(").Replace("]", ")");
        if (safeObs.Length > 230)
        {
            safeObs = safeObs[..230].Trim();
        }

        var suffix = $"\n{ObsMarkerPrefix}{safeObs}]";
        var maxReqLen = Math.Max(50, 2000 - suffix.Length);
        if (sanitizedReq.Length > maxReqLen)
        {
            sanitizedReq = sanitizedReq[..maxReqLen].Trim();
        }

        return $"{sanitizedReq}{suffix}";
    }

    private async Task<List<JobPosition>> LoadAllVacanciesWithRelationsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.JobPositions
            .AsNoTracking()
            .Include(j => j.Client)
            .Include(j => j.Service!)
                .ThenInclude(s => s.Contract)
            .Include(j => j.ResponsibleTeamMember)
            .Include(j => j.Applications)
                .ThenInclude(a => a.CurrentSelectionStage)
            .Include(j => j.Applications)
                .ThenInclude(a => a.ClientDecision)
            .OrderByDescending(j => j.OpenedAtUtc)
            .ThenByDescending(j => j.Id)
            .ToListAsync(cancellationToken);
    }

    private static IReadOnlyList<RecruiterWorkloadItemDto> BuildRecruiterWorkloads(
        IReadOnlyList<TeamMember> activeMembers,
        IReadOnlyList<VacancyListItemDto> allVacancies)
    {
        return activeMembers
            .Select(m =>
            {
                var mine = allVacancies
                    .Where(v =>
                        v.ResponsibleTeamMemberId == m.Id ||
                        (!v.ResponsibleTeamMemberId.HasValue &&
                         string.Equals(v.ResponsibleName, m.FullName, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                var draft = mine.Count(v => v.Status == JobPositionStatuses.Borrador);
                var active = mine.Count(v => v.Status == JobPositionStatuses.Activa);
                var inEval = mine.Count(v => v.Status == JobPositionStatuses.EnEvaluacion);
                var closed = mine.Count(v => v.Status == JobPositionStatuses.Cerrada);
                var cancelled = mine.Count(v => v.Status == JobPositionStatuses.Cancelada);
                var overdue = mine.Count(v => v.IsOverdue);

                return new RecruiterWorkloadItemDto
                {
                    TeamMemberId = m.Id,
                    MemberCode = m.MemberCode,
                    FullName = m.FullName,
                    Email = m.Email,
                    RoleTitle = m.RoleTitle,
                    Department = m.Department,
                    DraftCount = draft,
                    ActiveCount = active,
                    InEvaluationCount = inEval,
                    OpenLoadCount = draft + active + inEval,
                    OverdueCount = overdue,
                    ClosedCount = closed,
                    CancelledCount = cancelled,
                    TotalAssignedCount = mine.Count
                };
            })
            .ToList();
    }

    private static VacancyListItemDto MapToItemDto(JobPosition j, DateTime nowUtc)
    {
        var parsedReq = ParseRequirementsAndNotes(j.Requirements);
        var todayCr = CostaRicaTimeHelper.ToCostaRicaTime(nowUtc).Date;
        var openedCr = CostaRicaTimeHelper.ToCostaRicaTime(j.OpenedAtUtc);
        var openedCrDate = openedCr.Date;

        DateTimeOffset? targetCr = j.TargetFillDateUtc.HasValue
            ? CostaRicaTimeHelper.ToCostaRicaTime(j.TargetFillDateUtc.Value)
            : null;
        DateTimeOffset? closedCr = j.ClosedAtUtc.HasValue
            ? CostaRicaTimeHelper.ToCostaRicaTime(j.ClosedAtUtc.Value)
            : null;

        var referenceEndDate = closedCr?.Date ?? todayCr;
        var elapsedDays = Math.Max(0, (referenceEndDate - openedCrDate).Days);

        var isOpenForTracking =
            j.Status == JobPositionStatuses.Activa ||
            j.Status == JobPositionStatuses.EnEvaluacion;

        int? remainingDays = null;
        var overdueDays = 0;
        var isOverdue = false;
        var isDueSoon = false;

        if ((isOpenForTracking || j.Status == JobPositionStatuses.Borrador) && targetCr.HasValue)
        {
            var rawRemaining = (targetCr.Value.Date - todayCr).Days;
            remainingDays = rawRemaining;
            if (rawRemaining < 0)
            {
                overdueDays = Math.Abs(rawRemaining);
            }

            if (isOpenForTracking)
            {
                isOverdue = rawRemaining < 0;
                isDueSoon = rawRemaining >= 0 && rawRemaining <= 7;
            }
        }

        int progressPct;
        if (j.Status == JobPositionStatuses.Cerrada)
        {
            progressPct = 100;
        }
        else if (j.Status == JobPositionStatuses.Cancelada)
        {
            progressPct = 0;
        }
        else
        {
            progressPct = j.Applications
                .Where(a => a.CurrentSelectionStage != null && a.CurrentSelectionStage.StageCode != JobApplicationStatuses.Descartado)
                .Select(a => a.CurrentSelectionStage!.ProgressPercentage)
                .DefaultIfEmpty(0)
                .Max();
        }

        var activeApps = j.Applications.Count(a => a.Status != JobApplicationStatuses.Descartado);
        var resolvedResponsibleName = j.ResponsibleTeamMember?.FullName ?? j.ResponsibleName;
        var isClosedOrCancelled = JobPositionStatuses.IsClosedOrCancelled(j.Status);

        return new VacancyListItemDto
        {
            Id = j.Id,
            JobCode = j.JobCode,
            Title = j.Title,
            Description = j.Description,
            Requirements = parsedReq.CleanRequirements,
            OperationalNotes = parsedReq.OperationalNotes,
            Location = j.Location,
            PlazasCount = j.PlazasCount,
            SalaryMin = j.SalaryMin,
            SalaryMax = j.SalaryMax,
            Currency = j.Currency,
            Priority = j.Priority,
            PriorityDisplayName = GetPriorityDisplayName(j.Priority),
            Status = j.Status,
            StatusDisplayName = GetStatusDisplayName(j.Status),
            AllowedNextStatuses = DomainWorkflowRules.GetAllowedNextJobPositionStatuses(j.Status),
            IsEditable = !isClosedOrCancelled,
            CanReopen = isClosedOrCancelled,
            ClientId = j.ClientId,
            ClientCode = j.Client?.ClientCode ?? string.Empty,
            ClientName = j.Client?.Name ?? string.Empty,
            ClientIndustry = j.Client?.Industry ?? string.Empty,
            ClientIsActive = j.Client?.IsActive ?? true,
            ServiceId = j.ServiceId,
            ServiceCode = j.Service?.ServiceCode,
            ServiceStatus = j.Service?.Status,
            ServiceStatusDisplayName = j.Service != null
                ? ServiceManagementService.GetStatusDisplayName(j.Service.Status)
                : null,
            ContractId = j.Service?.ContractId,
            ContractNumber = j.Service?.Contract?.ContractNumber,
            ResponsibleTeamMemberId = j.ResponsibleTeamMemberId,
            ResponsibleMemberCode = j.ResponsibleTeamMember?.MemberCode,
            ResponsibleName = resolvedResponsibleName,
            ResponsibleRoleTitle = j.ResponsibleTeamMember?.RoleTitle,
            OpenedAtUtc = j.OpenedAtUtc,
            OpenedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(j.OpenedAtUtc),
            OpenedDateCostaRica = openedCrDate.ToString("yyyy-MM-dd"),
            TargetFillDateUtc = j.TargetFillDateUtc,
            TargetFillDateCostaRica = j.TargetFillDateUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(j.TargetFillDateUtc.Value)
                : null,
            TargetDateCostaRica = targetCr?.Date.ToString("yyyy-MM-dd"),
            ClosedAtUtc = j.ClosedAtUtc,
            ClosedAtCostaRica = j.ClosedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(j.ClosedAtUtc.Value)
                : null,
            ElapsedDays = elapsedDays,
            RemainingDays = remainingDays,
            OverdueDays = overdueDays,
            IsOverdue = isOverdue,
            IsDueSoon = isDueSoon,
            ApplicationsCount = j.Applications.Count,
            ActiveApplicationsCount = activeApps,
            PresentedFinalistsCount = j.Applications.Count(a => a.ClientDecision != null),
            PendingClientDecisionsCount = j.Applications.Count(a =>
                a.ClientDecision != null &&
                a.ClientDecision.DecisionStatus is ClientDecisionStatuses.Pendiente or ClientDecisionStatuses.EnEspera &&
                ClientDecisionManagementService.ParseObservationsMetadata(a.ClientDecision.Observations).SubOutcomeCode != ClientDecisionOutcomeCodes.CanceladoRetirado),
            ApprovedClientDecisionsCount = j.Applications.Count(a =>
                a.ClientDecision != null &&
                a.ClientDecision.DecisionStatus == ClientDecisionStatuses.Aceptado),
            ProgressPercentage = progressPct,
            IsBaselineBti29 = j.JobCode.StartsWith("VAC-DEMO-", StringComparison.OrdinalIgnoreCase),
            IsSyntheticData = j.IsSyntheticData,
            CreatedAtUtc = j.CreatedAtUtc,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(j.CreatedAtUtc),
            UpdatedAtCostaRica = j.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(j.UpdatedAtUtc.Value)
                : null
        };
    }

    private async Task<TeamMember> ResolveActiveRecruiterAsync(long teamMemberId, CancellationToken cancellationToken)
    {
        if (teamMemberId <= 0)
        {
            throw new DomainValidationException(
                "Es obligatorio asignar un responsable de reclutamiento activo del equipo (team_members).");
        }

        var member = await _dbContext.TeamMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == teamMemberId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ningún integrante del equipo con el identificador #{teamMemberId}.");

        if (!member.IsActive)
        {
            throw new DomainValidationException(
                $"El integrante '{member.FullName}' ({member.MemberCode}) no se encuentra activo para asumir nuevas vacantes.");
        }

        return member;
    }

    private static void ValidateSalaryBand(decimal? salaryMin, decimal? salaryMax, string? currency)
    {
        var cleanCurrency = currency?.Trim().ToUpperInvariant();
        if (!CurrencyCodes.IsValid(cleanCurrency))
        {
            throw new DomainValidationException(
                $"La moneda '{currency}' no está soportada. Utilice CRC o USD.");
        }

        if (salaryMin.HasValue && salaryMin.Value < 0m)
        {
            throw new DomainValidationException("El salario mínimo referencial no puede ser negativo.");
        }

        if (salaryMax.HasValue && salaryMax.Value < 0m)
        {
            throw new DomainValidationException("El salario máximo referencial no puede ser negativo.");
        }

        if (salaryMin.HasValue && salaryMax.HasValue && salaryMax.Value < salaryMin.Value)
        {
            throw new DomainValidationException(
                "El salario máximo referencial no puede ser inferior al salario mínimo.");
        }
    }

    private static DateTime NormalizeInputDateToUtc(DateTime input)
    {
        // Si proviene de un selector de fecha sin hora (00:00:00), fijar las 12:00:00 de Costa Rica (18:00:00 UTC)
        // para preservar exactamente la fecha calendario en PostgreSQL y Metabase ('America/Costa_Rica').
        if (input.TimeOfDay == TimeSpan.Zero)
        {
            return new DateTime(input.Year, input.Month, input.Day, 18, 0, 0, DateTimeKind.Utc);
        }

        return CostaRicaTimeHelper.EnsureUtc(input);
    }

    private static DateTime? NormalizeAndValidateTargetDateUtc(DateTime openedUtc, DateTime? rawTargetDate)
    {
        if (!rawTargetDate.HasValue)
        {
            return null;
        }

        var targetUtc = NormalizeInputDateToUtc(rawTargetDate.Value);
        var openedCrDate = CostaRicaTimeHelper.ToCostaRicaTime(openedUtc).Date;
        var targetCrDate = CostaRicaTimeHelper.ToCostaRicaTime(targetUtc).Date;

        if (targetCrDate < openedCrDate)
        {
            throw new DomainValidationException(
                "La fecha objetivo de cobertura no puede ser anterior a la fecha de apertura de la vacante.");
        }

        if (targetUtc < openedUtc)
        {
            targetUtc = openedUtc;
        }

        return targetUtc;
    }

    private static DateTime ExtractFilterCalendarDate(DateTime value)
    {
        if (value.TimeOfDay == TimeSpan.Zero)
        {
            return new DateTime(value.Year, value.Month, value.Day);
        }

        return CostaRicaTimeHelper.ToCostaRicaTime(value).Date;
    }

    private async Task<string> GenerateNextJobCodeAsync(CancellationToken cancellationToken)
    {
        var existingCodes = await _dbContext.JobPositions
            .AsNoTracking()
            .Select(j => j.JobCode)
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
            var candidate = $"VAC-2026-{nextSeq:D3}";
            if (!existingCodes.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            {
                return candidate;
            }
            nextSeq++;
        }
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
