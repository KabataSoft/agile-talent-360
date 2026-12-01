using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Interviews;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed record ParsedInterviewFeedbackMetadata(
    string? CleanFeedback,
    int RescheduleCount,
    string? LastStatusReason,
    string? RecordedByCoordinator,
    string? ManualEvaluation,
    string? ReviewedCompetencies,
    string? SuggestedNextStep);

public interface IInterviewManagementService
{
    Task<InterviewFormCatalogsDto> GetCatalogsAsync(CancellationToken cancellationToken = default);

    Task<InterviewsListResponseDto> GetInterviewsAsync(
        string? search = null,
        long? candidateId = null,
        long? jobPositionId = null,
        long? clientId = null,
        long? jobApplicationId = null,
        string? interviewer = null,
        string? modality = null,
        string? status = null,
        DateTime? scheduledFrom = null,
        DateTime? scheduledTo = null,
        string? timeView = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<InterviewDetailDto> GetInterviewDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<InterviewDetailDto> ScheduleInterviewAsync(
        ScheduleInterviewRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InterviewDetailDto> UpdateInterviewAsync(
        long id,
        UpdateInterviewRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InterviewDetailDto> RescheduleInterviewAsync(
        long id,
        RescheduleInterviewRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InterviewDetailDto> CancelInterviewAsync(
        long id,
        CancelInterviewRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InterviewDetailDto> RecordInterviewResultAsync(
        long id,
        RecordInterviewResultRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class InterviewManagementService : IInterviewManagementService
{
    private const string AuditModule = "Reclutamiento - Entrevistas (BPM Operativo)";
    private const string MetaMarkerPrefix = "[CtrlEnt:";
    private const int ConflictWindowMinutes = 45;

    private static readonly IReadOnlyList<string> StandardInterviewTypes = new[]
    {
        "Entrevista Inicial de Filtro",
        "Entrevista Técnica y Competencias",
        "Entrevista con Cliente / Gerencia",
        "Entrevista de Referencias y Cierre"
    };

    private static readonly IReadOnlyList<InterviewCatalogCodeLabelDto> OrderedModalities = new[]
    {
        new InterviewCatalogCodeLabelDto { Code = InterviewModalities.Virtual, DisplayName = "Virtual (Videollamada)" },
        new InterviewCatalogCodeLabelDto { Code = InterviewModalities.Presencial, DisplayName = "Presencial" },
        new InterviewCatalogCodeLabelDto { Code = InterviewModalities.Hibrida, DisplayName = "Híbrida" }
    };

    private static readonly IReadOnlyList<InterviewCatalogCodeLabelDto> OrderedStatuses = new[]
    {
        new InterviewCatalogCodeLabelDto { Code = InterviewStatuses.Programada, DisplayName = "Programada" },
        new InterviewCatalogCodeLabelDto { Code = InterviewStatuses.Reprogramada, DisplayName = "Reprogramada" },
        new InterviewCatalogCodeLabelDto { Code = InterviewStatuses.Completada, DisplayName = "Realizada" },
        new InterviewCatalogCodeLabelDto { Code = InterviewStatuses.Cancelada, DisplayName = "Cancelada" },
        new InterviewCatalogCodeLabelDto { Code = InterviewStatuses.FilterNoAsistio, DisplayName = "No asistió" }
    };

    private static readonly IReadOnlyList<InterviewCatalogCodeLabelDto> OrderedOutcomes = new[]
    {
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.Favorable, DisplayName = "Favorable — Recomienda avanzar" },
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.FavorableConObservaciones, DisplayName = "Favorable con observaciones" },
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.NoFavorable, DisplayName = "No favorable para el perfil" },
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.AusenciaCandidato, DisplayName = "No asistió — Ausencia del candidato" }
    };

    private static readonly IReadOnlyList<InterviewCatalogCodeLabelDto> OrderedCancellationTypes = new[]
    {
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.CanceladaOperativamente, DisplayName = "Cancelada operativamente" },
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.CanceladaCandidato, DisplayName = "Cancelada por solicitud del candidato" },
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.CanceladaCliente, DisplayName = "Cancelada por empresa cliente" },
        new InterviewCatalogCodeLabelDto { Code = InterviewOutcomes.AusenciaCandidato, DisplayName = "No asistió (Inasistencia del candidato)" }
    };

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public InterviewManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<InterviewFormCatalogsDto> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var eligibleAppsRaw = await _dbContext.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosition!)
                .ThenInclude(j => j.Client)
            .Include(a => a.JobPosition!)
                .ThenInclude(j => j.ResponsibleTeamMember)
            .Include(a => a.Candidate)
            .Include(a => a.CurrentSelectionStage)
            .Include(a => a.Interviews)
            .Where(a =>
                a.Status != JobApplicationStatuses.Contratado &&
                a.Status != JobApplicationStatuses.Descartado &&
                a.JobPosition != null &&
                (a.JobPosition.Status == JobPositionStatuses.Activa || a.JobPosition.Status == JobPositionStatuses.EnEvaluacion) &&
                a.JobPosition.Client != null &&
                a.JobPosition.Client.IsActive)
            .OrderByDescending(a => a.ApplicationDateUtc)
            .ToListAsync(cancellationToken);

        var eligibleApps = eligibleAppsRaw
            .Select(a =>
            {
                var maxRound = a.Interviews.Select(i => i.RoundNumber).DefaultIfEmpty(0).Max();
                return new EligibleApplicationOptionDto
                {
                    ApplicationId = a.Id,
                    ApplicationStatus = a.Status,
                    ApplicationStageName = a.CurrentSelectionStage?.StageName ?? VacancyManagementService.GetApplicationStatusDisplayName(a.Status),
                    StageProgressPercentage = a.CurrentSelectionStage?.ProgressPercentage ?? 0,
                    JobPositionId = a.JobPositionId,
                    JobCode = a.JobPosition!.JobCode,
                    JobTitle = a.JobPosition.Title,
                    JobLocation = a.JobPosition.Location,
                    ClientId = a.JobPosition.ClientId,
                    ClientCode = a.JobPosition.Client!.ClientCode,
                    ClientName = a.JobPosition.Client.Name,
                    CandidateId = a.CandidateId,
                    CandidateCode = a.Candidate?.CandidateCode ?? $"CAN-{a.CandidateId}",
                    CandidateFullName = a.Candidate?.FullName ?? "Candidato registrado",
                    CandidateHeadline = a.Candidate?.Headline,
                    ExistingInterviewsCount = a.Interviews.Count,
                    SuggestedNextRoundNumber = maxRound + 1,
                    SuggestedInterviewerTeamMemberId = a.JobPosition.ResponsibleTeamMemberId,
                    SuggestedInterviewerName = a.JobPosition.ResponsibleTeamMember?.FullName ?? a.JobPosition.ResponsibleName
                };
            })
            .ToList();

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new InterviewFilterOptionDto
            {
                Id = c.Id,
                Code = c.ClientCode,
                Name = c.Name
            })
            .ToListAsync(cancellationToken);

        var vacancies = await _dbContext.JobPositions
            .AsNoTracking()
            .OrderByDescending(j => j.OpenedAtUtc)
            .Select(j => new InterviewFilterOptionDto
            {
                Id = j.Id,
                Code = j.JobCode,
                Name = j.Title
            })
            .ToListAsync(cancellationToken);

        var candidates = await _dbContext.Candidates
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new InterviewFilterOptionDto
            {
                Id = c.Id,
                Code = c.CandidateCode,
                Name = c.FullName
            })
            .ToListAsync(cancellationToken);

        var activeMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .ToListAsync(cancellationToken);

        var interviewerOptions = activeMembers
            .Select(m => new InterviewerOptionDto
            {
                TeamMemberId = m.Id,
                MemberCode = m.MemberCode,
                FullName = m.FullName,
                RoleTitle = m.RoleTitle,
                IsActiveTeamMember = true
            })
            .ToList();

        var distinctExistingInterviewers = await _dbContext.Interviews
            .AsNoTracking()
            .Select(i => i.InterviewerName)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var existingName in distinctExistingInterviewers)
        {
            if (!string.IsNullOrWhiteSpace(existingName) &&
                !interviewerOptions.Any(o => string.Equals(o.FullName, existingName.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                interviewerOptions.Add(new InterviewerOptionDto
                {
                    TeamMemberId = null,
                    MemberCode = null,
                    FullName = existingName.Trim(),
                    RoleTitle = "Registro histórico (Línea base)",
                    IsActiveTeamMember = false
                });
            }
        }

        return new InterviewFormCatalogsDto
        {
            EligibleApplications = eligibleApps,
            Clients = clients,
            Vacancies = vacancies,
            Candidates = candidates,
            Interviewers = interviewerOptions,
            InterviewTypes = StandardInterviewTypes,
            Modalities = OrderedModalities,
            Statuses = OrderedStatuses,
            CompletionOutcomes = OrderedOutcomes,
            CancellationTypes = OrderedCancellationTypes
        };
    }

    public async Task<InterviewsListResponseDto> GetInterviewsAsync(
        string? search = null,
        long? candidateId = null,
        long? jobPositionId = null,
        long? clientId = null,
        long? jobApplicationId = null,
        string? interviewer = null,
        string? modality = null,
        string? status = null,
        DateTime? scheduledFrom = null,
        DateTime? scheduledTo = null,
        string? timeView = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var allEntities = await BuildFullInterviewsQuery()
            .AsNoTracking()
            .OrderByDescending(i => i.ScheduledAtUtc)
            .ThenByDescending(i => i.Id)
            .ToListAsync(cancellationToken);

        var allMapped = allEntities
            .Select(i => MapToItemDto(i, teamLookup, nowUtc))
            .ToList();

        IEnumerable<InterviewListItemDto> filtered = allMapped;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(i =>
                i.CandidateFullName.ToLowerInvariant().Contains(term) ||
                i.CandidateCode.ToLowerInvariant().Contains(term) ||
                i.JobCode.ToLowerInvariant().Contains(term) ||
                i.JobTitle.ToLowerInvariant().Contains(term) ||
                i.ClientName.ToLowerInvariant().Contains(term) ||
                i.ClientCode.ToLowerInvariant().Contains(term) ||
                i.InterviewerName.ToLowerInvariant().Contains(term) ||
                i.InterviewType.ToLowerInvariant().Contains(term) ||
                (i.ModalityOrLocation != null && i.ModalityOrLocation.ToLowerInvariant().Contains(term)));
        }

        if (candidateId.HasValue && candidateId.Value > 0)
        {
            filtered = filtered.Where(i => i.CandidateId == candidateId.Value);
        }

        if (jobPositionId.HasValue && jobPositionId.Value > 0)
        {
            filtered = filtered.Where(i => i.JobPositionId == jobPositionId.Value);
        }

        if (clientId.HasValue && clientId.Value > 0)
        {
            filtered = filtered.Where(i => i.ClientId == clientId.Value);
        }

        if (jobApplicationId.HasValue && jobApplicationId.Value > 0)
        {
            filtered = filtered.Where(i => i.JobApplicationId == jobApplicationId.Value);
        }

        if (!string.IsNullOrWhiteSpace(interviewer))
        {
            var intTerm = interviewer.Trim();
            if (long.TryParse(intTerm, out var parsedMemberId) && parsedMemberId > 0)
            {
                filtered = filtered.Where(i => i.InterviewerTeamMemberId == parsedMemberId);
            }
            else
            {
                filtered = filtered.Where(i =>
                    i.InterviewerName.Contains(intTerm, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (!string.IsNullOrWhiteSpace(modality))
        {
            var modTerm = modality.Trim();
            filtered = filtered.Where(i =>
                string.Equals(i.Modality, modTerm, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            if (string.Equals(st, InterviewStatuses.FilterNoAsistio, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(st, InterviewOutcomes.AusenciaCandidato, StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(i => i.IsNoShow);
            }
            else if (string.Equals(st, InterviewStatuses.Cancelada, StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(i => i.Status == InterviewStatuses.Cancelada && !i.IsNoShow);
            }
            else
            {
                filtered = filtered.Where(i => string.Equals(i.Status, st, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (scheduledFrom.HasValue)
        {
            var fromDate = ExtractFilterCalendarDate(scheduledFrom.Value);
            filtered = filtered.Where(i =>
                CostaRicaTimeHelper.ToCostaRicaTime(i.ScheduledAtUtc).Date >= fromDate);
        }

        if (scheduledTo.HasValue)
        {
            var toDate = ExtractFilterCalendarDate(scheduledTo.Value);
            filtered = filtered.Where(i =>
                CostaRicaTimeHelper.ToCostaRicaTime(i.ScheduledAtUtc).Date <= toDate);
        }

        if (!string.IsNullOrWhiteSpace(timeView))
        {
            var mode = timeView.Trim().ToLowerInvariant();
            filtered = mode switch
            {
                "upcoming" => filtered.Where(i => i.IsUpcoming).OrderBy(i => i.ScheduledAtUtc),
                "pending" => filtered.Where(i => i.IsPendingExecution).OrderBy(i => i.ScheduledAtUtc),
                "overdue" => filtered.Where(i => i.IsOverduePending).OrderBy(i => i.ScheduledAtUtc),
                "completed" => filtered.Where(i => i.Status == InterviewStatuses.Completada).OrderByDescending(i => i.CompletedAtUtc ?? i.ScheduledAtUtc),
                "noshow" => filtered.Where(i => i.IsNoShow).OrderByDescending(i => i.ScheduledAtUtc),
                _ => filtered
            };
        }
        else
        {
            filtered = filtered
                .OrderByDescending(i => i.IsOverduePending)
                .ThenByDescending(i => i.IsUpcoming)
                .ThenBy(i => i.IsUpcoming ? i.ScheduledAtUtc : DateTime.MaxValue)
                .ThenByDescending(i => i.ScheduledAtUtc);
        }

        var filteredList = filtered.ToList();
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

        return new InterviewsListResponseDto
        {
            Items = pagedItems,
            Page = safePage,
            PageSize = safePageSize,
            TotalFilteredCount = totalFiltered,
            TotalPages = totalPages,
            TotalCount = allMapped.Count,
            UpcomingCount = allMapped.Count(i => i.IsUpcoming),
            OverduePendingCount = allMapped.Count(i => i.IsOverduePending),
            PendingTotalCount = allMapped.Count(i => i.IsPendingExecution),
            RescheduledCount = allMapped.Count(i => i.Status == InterviewStatuses.Reprogramada || i.RescheduleCount > 0),
            CompletedCount = allMapped.Count(i => i.Status == InterviewStatuses.Completada),
            BpmValidCompletedCount = allMapped.Count(i => i.Status == InterviewStatuses.Completada && !i.IsExcludedFromBpmMetrics),
            TemporalAnomalyCount = allMapped.Count(i => i.HasTemporalAnomaly),
            CancelledCount = allMapped.Count(i => i.Status == InterviewStatuses.Cancelada && !i.IsNoShow),
            NoShowCount = allMapped.Count(i => i.IsNoShow),
            FavorableCompletedCount = allMapped.Count(i =>
                i.Status == InterviewStatuses.Completada &&
                (i.ResultOutcome == InterviewOutcomes.Favorable || i.ResultOutcome == InterviewOutcomes.FavorableConObservaciones)),
            BpmScopeNote = "Los tiempos registrados corresponden exclusivamente a marcas temporales reales observadas en PostgreSQL con secuencia cronológica válida. Los registros sintéticos históricos con inconsistencia temporal detectada se conservan íntegros para trazabilidad y auditoría, pero quedan excluidos de cálculos BPM. Las estimaciones académicas del rediseño en Bizagi (960 a 240 min) se mantienen aisladas."
        };
    }

    public async Task<InterviewDetailDto> GetInterviewDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var teamLookup = await _dbContext.TeamMembers.AsNoTracking().ToListAsync(cancellationToken);

        var entity = await BuildFullInterviewsQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró ninguna entrevista registrada con el identificador #{id}.");

        var mapped = MapToItemDto(entity, teamLookup, nowUtc);

        var appRoundsEntities = await _dbContext.Interviews
            .AsNoTracking()
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Histories)
            .Where(i => i.JobApplicationId == entity.JobApplicationId)
            .OrderBy(i => i.RoundNumber)
            .ThenBy(i => i.ScheduledAtUtc)
            .ToListAsync(cancellationToken);

        var otherVacancyInterviewsEntities = entity.JobApplication != null
            ? await _dbContext.Interviews
                .AsNoTracking()
                .Include(i => i.JobApplication!)
                    .ThenInclude(a => a.JobPosition)
                .Include(i => i.JobApplication!)
                    .ThenInclude(a => a.Histories)
                .Where(i =>
                    i.JobApplication != null &&
                    i.JobApplication.CandidateId == entity.JobApplication.CandidateId &&
                    i.JobApplicationId != entity.JobApplicationId)
                .OrderByDescending(i => i.ScheduledAtUtc)
                .ToListAsync(cancellationToken)
            : new List<Interview>();

        var entityAuditId = FormatAuditEntityId(entity.Id);
        var auditTrail = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(l =>
                l.EntityName == nameof(Interview) &&
                l.EntityId == entityAuditId)
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(40)
            .Select(l => new InterviewAuditEntryDto
            {
                Id = l.Id,
                Action = l.Action,
                PerformedBy = l.PerformedBy,
                ActorType = l.ActorType,
                Details = l.Details,
                TimestampCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(l.Timestamp),
                IsSyntheticData = l.IsSyntheticData
            })
            .ToListAsync(cancellationToken);

        return new InterviewDetailDto
        {
            Interview = mapped,
            ApplicationRounds = MapInterviewsToBriefSummaries(appRoundsEntities, nowUtc),
            OtherVacancyInterviewsForCandidate = otherVacancyInterviewsEntities
                .Select(other =>
                {
                    var b = MapSingleBrief(other, nowUtc);
                    var jobCode = other.JobApplication?.JobPosition?.JobCode;
                    return string.IsNullOrEmpty(jobCode)
                        ? b
                        : new InterviewBriefSummaryDto
                        {
                            Id = b.Id,
                            JobApplicationId = b.JobApplicationId,
                            RoundNumber = b.RoundNumber,
                            InterviewType = $"{jobCode} · {b.InterviewType}",
                            ScheduledAtCostaRica = b.ScheduledAtCostaRica,
                            CompletedAtCostaRica = b.CompletedAtCostaRica,
                            InterviewerName = b.InterviewerName,
                            Modality = b.Modality,
                            ModalityDisplayName = b.ModalityDisplayName,
                            ModalityOrLocation = b.ModalityOrLocation,
                            Status = b.Status,
                            StatusDisplayName = b.StatusDisplayName,
                            ResultOutcome = b.ResultOutcome,
                            ResultOutcomeDisplayName = b.ResultOutcomeDisplayName,
                            FeedbackSummary = b.FeedbackSummary,
                            IsPendingExecution = b.IsPendingExecution,
                            IsOverduePending = b.IsOverduePending,
                            IsNoShow = b.IsNoShow,
                            HasTemporalAnomaly = b.HasTemporalAnomaly,
                            TemporalAnomalySummary = b.TemporalAnomalySummary
                        };
                })
                .ToList(),
            AuditTrail = auditTrail
        };
    }

    public async Task<InterviewDetailDto> ScheduleInterviewAsync(
        ScheduleInterviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var application = await _dbContext.JobApplications
            .Include(a => a.JobPosition!)
                .ThenInclude(j => j.Client)
            .Include(a => a.Candidate)
            .Include(a => a.Interviews)
            .FirstOrDefaultAsync(a => a.Id == request.JobApplicationId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ninguna postulación registrada con el identificador #{request.JobApplicationId}.");

        try
        {
            DomainWorkflowRules.ValidateApplicationEligibleForInterview(application);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        if (application.JobPosition?.Client == null || !application.JobPosition.Client.IsActive)
        {
            throw new DomainValidationException(
                "La empresa cliente asociada a esta postulación no se encuentra activa.");
        }

        var cleanType = CollapseSpaces(request.InterviewType);
        if (cleanType.Length < 4 || cleanType.Length > 80)
        {
            throw new DomainValidationException(
                "El tipo de entrevista es obligatorio y debe tener entre 4 y 80 caracteres.");
        }

        var cleanModality = CollapseSpaces(request.Modality);
        if (!InterviewModalities.IsValid(cleanModality))
        {
            throw new DomainValidationException(
                $"La modalidad '{request.Modality}' no es válida. Utilice Virtual, Presencial o Hibrida.");
        }

        var interviewer = await ResolveActiveInterviewerAsync(request.InterviewerTeamMemberId, cancellationToken);
        var scheduledUtc = ValidateAndConvertScheduledAtUtc(request.ScheduledAt, application.JobPosition);

        await EnsureNoInterviewerScheduleConflictAsync(
            interviewer.FullName,
            scheduledUtc,
            excludeInterviewId: null,
            cancellationToken);

        await EnsureNoCandidateScheduleConflictAsync(
            application.CandidateId,
            application.Candidate?.FullName ?? "el candidato",
            scheduledUtc,
            excludeInterviewId: null,
            cancellationToken);

        var maxExistingRound = application.Interviews.Select(i => i.RoundNumber).DefaultIfEmpty(0).Max();
        var roundNumber = request.RoundNumber ?? (maxExistingRound + 1);
        if (roundNumber < 1 || roundNumber > 20)
        {
            throw new DomainValidationException("El número de ronda debe ser mayor o igual a 1.");
        }

        var duplicatePendingRound = application.Interviews.Any(i =>
            i.RoundNumber == roundNumber &&
            InterviewStatuses.IsPendingExecution(i.Status));
        if (duplicatePendingRound)
        {
            throw new DomainConflictException(
                $"Ya existe una entrevista activa para la ronda #{roundNumber} en esta postulación. Utilice una ronda superior o reprograme la existente.");
        }

        var composedModality = ComposeModalityOrLocation(cleanModality, request.LocationOrLinkDetail);
        var initialFeedback = ComposeFeedbackWithMetadata(
            request.PreparationNotes,
            rescheduleCount: 0,
            lastReason: null,
            coordinatorName: interviewer.FullName,
            manualEvaluation: null,
            reviewedCompetencies: null,
            suggestedNextStep: null);

        var isSynthetic = request.IsSyntheticData || application.IsSyntheticData;

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var entity = new Interview
                {
                    JobApplicationId = application.Id,
                    RoundNumber = roundNumber,
                    InterviewType = cleanType,
                    ScheduledAtUtc = scheduledUtc,
                    InterviewerName = interviewer.FullName,
                    ModalityOrLocation = composedModality,
                    Status = InterviewStatuses.Programada,
                    ResultOutcome = null,
                    FeedbackNotes = initialFeedback,
                    CompletedAtUtc = null,
                    IsSyntheticData = isSynthetic,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.Interviews.Add(entity);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var auditId = FormatAuditEntityId(entity.Id);
                var crSlot = CostaRicaTimeHelper.ToCostaRicaTime(scheduledUtc).ToString("yyyy-MM-dd HH:mm");
                var details =
                    $"Programación de entrevista {auditId} (Ronda {roundNumber}, '{cleanType}', {cleanModality}) " +
                    $"para candidato {application.Candidate?.CandidateCode} en vacante {application.JobPosition!.JobCode}, " +
                    $"horario CR {crSlot}, entrevistador {interviewer.FullName}.";

                return (entity.Id, auditId, details);
            },
            module: AuditModule,
            entityName: nameof(Interview),
            action: "InterviewScheduled",
            isSyntheticData: isSynthetic,
            cancellationToken: cancellationToken);

        return await GetInterviewDetailAsync(createdId, cancellationToken);
    }

    public async Task<InterviewDetailDto> UpdateInterviewAsync(
        long id,
        UpdateInterviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var interview = await _dbContext.Interviews
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Candidate)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la entrevista #{id}.");

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new DomainConflictException(
                $"La entrevista #{id} ya se encuentra en estado '{GetStatusDisplayName(interview.Status, interview.ResultOutcome)}' y no admite edición directa.");
        }

        if (request.RoundNumber < 1 || request.RoundNumber > 20)
        {
            throw new DomainValidationException("El número de ronda debe ser mayor o igual a 1.");
        }

        var cleanType = CollapseSpaces(request.InterviewType);
        if (cleanType.Length < 4 || cleanType.Length > 80)
        {
            throw new DomainValidationException(
                "El tipo de entrevista es obligatorio y debe tener entre 4 y 80 caracteres.");
        }

        var cleanModality = CollapseSpaces(request.Modality);
        if (!InterviewModalities.IsValid(cleanModality))
        {
            throw new DomainValidationException(
                $"La modalidad '{request.Modality}' no es válida.");
        }

        var interviewer = await ResolveActiveInterviewerAsync(request.InterviewerTeamMemberId, cancellationToken);
        var scheduledUtc = ValidateAndConvertScheduledAtUtc(request.ScheduledAt, interview.JobApplication?.JobPosition);

        await EnsureNoInterviewerScheduleConflictAsync(
            interviewer.FullName,
            scheduledUtc,
            excludeInterviewId: interview.Id,
            cancellationToken);

        if (interview.JobApplication != null)
        {
            await EnsureNoCandidateScheduleConflictAsync(
                interview.JobApplication.CandidateId,
                interview.JobApplication.Candidate?.FullName ?? "el candidato",
                scheduledUtc,
                excludeInterviewId: interview.Id,
                cancellationToken);
        }

        var parsedMeta = ParseFeedbackMetadata(interview.FeedbackNotes);
        var updatedFeedback = ComposeFeedbackWithMetadata(
            request.PreparationNotes ?? parsedMeta.CleanFeedback,
            parsedMeta.RescheduleCount,
            parsedMeta.LastStatusReason,
            interviewer.FullName,
            parsedMeta.ManualEvaluation,
            parsedMeta.ReviewedCompetencies,
            parsedMeta.SuggestedNextStep);

        var composedModality = ComposeModalityOrLocation(cleanModality, request.LocationOrLinkDetail);
        var auditId = FormatAuditEntityId(interview.Id);

        await _auditService.ExecuteTransactionalAsync<bool>(
            () =>
            {
                interview.RoundNumber = request.RoundNumber;
                interview.InterviewType = cleanType;
                interview.ScheduledAtUtc = scheduledUtc;
                interview.InterviewerName = interviewer.FullName;
                interview.ModalityOrLocation = composedModality;
                interview.FeedbackNotes = updatedFeedback;
                interview.UpdatedAtUtc = DateTime.UtcNow;

                var crSlot = CostaRicaTimeHelper.ToCostaRicaTime(scheduledUtc).ToString("yyyy-MM-dd HH:mm");
                var details =
                    $"Edición controlada de entrevista {auditId}: Ronda {request.RoundNumber}, '{cleanType}', " +
                    $"entrevistador {interviewer.FullName}, horario CR {crSlot}.";

                return Task.FromResult((true, (string?)auditId, (string?)details));
            },
            module: AuditModule,
            entityName: nameof(Interview),
            action: "InterviewUpdated",
            isSyntheticData: interview.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetInterviewDetailAsync(id, cancellationToken);
    }

    public async Task<InterviewDetailDto> RescheduleInterviewAsync(
        long id,
        RescheduleInterviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var interview = await _dbContext.Interviews
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Candidate)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la entrevista #{id}.");

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new DomainConflictException(
                $"No se puede reprogramar una entrevista en estado '{GetStatusDisplayName(interview.Status, interview.ResultOutcome)}'.");
        }

        var cleanReason = CollapseSpaces(request.Reason);
        if (cleanReason.Length < 5)
        {
            throw new DomainValidationException(
                "Es obligatorio indicar el motivo de reprogramación (mínimo 5 caracteres).");
        }

        var targetInterviewerName = interview.InterviewerName;
        if (request.InterviewerTeamMemberId.HasValue && request.InterviewerTeamMemberId.Value > 0)
        {
            var member = await ResolveActiveInterviewerAsync(request.InterviewerTeamMemberId.Value, cancellationToken);
            targetInterviewerName = member.FullName;
        }

        var newScheduledUtc = ValidateAndConvertScheduledAtUtc(request.NewScheduledAt, interview.JobApplication?.JobPosition);

        await EnsureNoInterviewerScheduleConflictAsync(
            targetInterviewerName,
            newScheduledUtc,
            excludeInterviewId: interview.Id,
            cancellationToken);

        if (interview.JobApplication != null)
        {
            await EnsureNoCandidateScheduleConflictAsync(
                interview.JobApplication.CandidateId,
                interview.JobApplication.Candidate?.FullName ?? "el candidato",
                newScheduledUtc,
                excludeInterviewId: interview.Id,
                cancellationToken);
        }

        var previousScheduledCr = CostaRicaTimeHelper.ToCostaRicaTime(interview.ScheduledAtUtc).ToString("yyyy-MM-dd HH:mm");
        var newScheduledCr = CostaRicaTimeHelper.ToCostaRicaTime(newScheduledUtc).ToString("yyyy-MM-dd HH:mm");
        var parsedMeta = ParseFeedbackMetadata(interview.FeedbackNotes);
        var parsedMod = ParseModalityOrLocation(interview.ModalityOrLocation);

        var nextModality = !string.IsNullOrWhiteSpace(request.Modality) && InterviewModalities.IsValid(request.Modality.Trim())
            ? request.Modality.Trim()
            : parsedMod.Modality;
        var nextLocationDetail = request.LocationOrLinkDetail is not null
            ? request.LocationOrLinkDetail
            : parsedMod.Detail;

        var auditId = FormatAuditEntityId(interview.Id);

        try
        {
            await _auditService.ExecuteTransactionalAsync<bool>(
                () =>
                {
                    DomainWorkflowRules.RescheduleInterview(interview, newScheduledUtc, cleanReason);
                    interview.InterviewerName = targetInterviewerName;
                    interview.ModalityOrLocation = ComposeModalityOrLocation(nextModality, nextLocationDetail);
                    interview.FeedbackNotes = ComposeFeedbackWithMetadata(
                        parsedMeta.CleanFeedback,
                        rescheduleCount: parsedMeta.RescheduleCount + 1,
                        lastReason: cleanReason,
                        coordinatorName: targetInterviewerName,
                        manualEvaluation: parsedMeta.ManualEvaluation,
                        reviewedCompetencies: parsedMeta.ReviewedCompetencies,
                        suggestedNextStep: parsedMeta.SuggestedNextStep);

                    var details =
                        $"Reprogramación #{parsedMeta.RescheduleCount + 1} de entrevista {auditId}: " +
                        $"horario CR '{previousScheduledCr}' -> '{newScheduledCr}', entrevistador {targetInterviewerName}. Motivo: {cleanReason}";

                    return Task.FromResult((true, (string?)auditId, (string?)details));
                },
                module: AuditModule,
                entityName: nameof(Interview),
                action: "InterviewRescheduled",
                isSyntheticData: interview.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetInterviewDetailAsync(id, cancellationToken);
    }

    public async Task<InterviewDetailDto> CancelInterviewAsync(
        long id,
        CancelInterviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var interview = await _dbContext.Interviews
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Candidate)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la entrevista #{id}.");

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new DomainConflictException(
                $"No se puede cancelar una entrevista que ya se encuentra en estado '{GetStatusDisplayName(interview.Status, interview.ResultOutcome)}'.");
        }

        var cleanReason = CollapseSpaces(request.CancellationReason);
        var cleanType = CollapseSpaces(request.CancellationType);
        if (string.IsNullOrEmpty(cleanType))
        {
            cleanType = InterviewOutcomes.CanceladaOperativamente;
        }

        var isNoShow = string.Equals(cleanType, InterviewOutcomes.AusenciaCandidato, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(cleanType, InterviewStatuses.FilterNoAsistio, StringComparison.OrdinalIgnoreCase);
        if (isNoShow)
        {
            cleanType = InterviewOutcomes.AusenciaCandidato;
        }

        var parsedMeta = ParseFeedbackMetadata(interview.FeedbackNotes);
        var auditId = FormatAuditEntityId(interview.Id);
        var auditAction = isNoShow ? "InterviewNoShowRecorded" : "InterviewCancelled";

        try
        {
            await _auditService.ExecuteTransactionalAsync<bool>(
                () =>
                {
                    if (isNoShow)
                    {
                        DomainWorkflowRules.MarkInterviewNoShow(interview, cleanReason);
                    }
                    else
                    {
                        DomainWorkflowRules.CancelInterview(interview, cleanReason, cleanType);
                    }

                    interview.FeedbackNotes = ComposeFeedbackWithMetadata(
                        parsedMeta.CleanFeedback,
                        parsedMeta.RescheduleCount,
                        lastReason: cleanReason,
                        coordinatorName: parsedMeta.RecordedByCoordinator ?? interview.InterviewerName,
                        manualEvaluation: parsedMeta.ManualEvaluation,
                        reviewedCompetencies: parsedMeta.ReviewedCompetencies,
                        suggestedNextStep: parsedMeta.SuggestedNextStep);

                    var details = isNoShow
                        ? $"Registro de inasistencia (No asistió) en entrevista {auditId} ({interview.JobApplication?.JobPosition?.JobCode} / {interview.JobApplication?.Candidate?.CandidateCode}). Motivo: {cleanReason}"
                        : $"Cancelación de entrevista {auditId} ({interview.JobApplication?.JobPosition?.JobCode} / {interview.JobApplication?.Candidate?.CandidateCode}): tipo '{cleanType}'. Motivo: {cleanReason}";

                    return Task.FromResult((true, (string?)auditId, (string?)details));
                },
                module: AuditModule,
                entityName: nameof(Interview),
                action: auditAction,
                isSyntheticData: interview.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetInterviewDetailAsync(id, cancellationToken);
    }

    public async Task<InterviewDetailDto> RecordInterviewResultAsync(
        long id,
        RecordInterviewResultRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var interview = await _dbContext.Interviews
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Candidate)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Histories)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la entrevista #{id}.");

        if (!InterviewStatuses.IsPendingExecution(interview.Status))
        {
            throw new DomainConflictException(
                $"La entrevista #{id} ya se encuentra en estado '{GetStatusDisplayName(interview.Status, interview.ResultOutcome)}' y su resultado ya fue cerrado.");
        }

        string recordedByName = interview.InterviewerName;
        if (request.RecordedByTeamMemberId.HasValue && request.RecordedByTeamMemberId.Value > 0)
        {
            var member = await ResolveActiveInterviewerAsync(request.RecordedByTeamMemberId.Value, cancellationToken);
            recordedByName = member.FullName;
        }

        var isNoShowOutcome = string.Equals(
            request.ResultOutcome?.Trim(),
            InterviewOutcomes.AusenciaCandidato,
            StringComparison.Ordinal);

        var completedUtc = request.CompletedAt.HasValue
            ? CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(request.CompletedAt.Value)
            : DateTime.UtcNow;

        if (!isNoShowOutcome &&
            interview.JobApplication?.JobPosition != null &&
            CostaRicaTimeHelper.ToCostaRicaTime(completedUtc).Date < CostaRicaTimeHelper.ToCostaRicaTime(interview.JobApplication.JobPosition.OpenedAtUtc).Date)
        {
            throw new DomainValidationException(
                "La fecha efectiva de realización no puede ser anterior a la fecha de apertura de la vacante.");
        }

        var cleanFeedback = request.FeedbackNotes?.Trim() ?? string.Empty;
        var cleanManualEval = CollapseSpaces(request.ManualEvaluation);
        var cleanCompetencies = CollapseSpaces(request.ReviewedCompetencies);
        var cleanNextStep = CollapseSpaces(request.SuggestedNextStep);

        var parsedMeta = ParseFeedbackMetadata(interview.FeedbackNotes);
        var auditId = FormatAuditEntityId(interview.Id);
        var auditAction = isNoShowOutcome ? "InterviewNoShowRecorded" : "InterviewResultRecorded";

        try
        {
            await _auditService.ExecuteTransactionalAsync<bool>(
                () =>
                {
                    DomainWorkflowRules.CompleteInterviewWithManualResult(
                        interview,
                        request.ResultOutcome ?? string.Empty,
                        cleanFeedback,
                        completedUtc);

                    interview.InterviewerName = recordedByName;
                    interview.FeedbackNotes = ComposeFeedbackWithMetadata(
                        cleanFeedback,
                        parsedMeta.RescheduleCount,
                        lastReason: isNoShowOutcome ? cleanFeedback : parsedMeta.LastStatusReason,
                        coordinatorName: recordedByName,
                        manualEvaluation: string.IsNullOrEmpty(cleanManualEval) ? null : cleanManualEval,
                        reviewedCompetencies: string.IsNullOrEmpty(cleanCompetencies) ? null : cleanCompetencies,
                        suggestedNextStep: string.IsNullOrEmpty(cleanNextStep) ? null : cleanNextStep);

                    string details;
                    if (isNoShowOutcome)
                    {
                        details =
                            $"Registro de inasistencia (No asistió) en entrevista {auditId} (Ronda {interview.RoundNumber}): " +
                            $"evaluador {recordedByName}. Observación: {cleanFeedback}";
                    }
                    else
                    {
                        var effectiveUtc = interview.CompletedAtUtc ?? completedUtc;
                        var crCompleted = CostaRicaTimeHelper.ToCostaRicaTime(effectiveUtc).ToString("yyyy-MM-dd HH:mm");
                        var nextStepDetail = string.IsNullOrEmpty(cleanNextStep) ? string.Empty : $" Próximo paso sugerido: {cleanNextStep}.";
                        details =
                            $"Registro manual de realización y evaluación en entrevista {auditId} (Ronda {interview.RoundNumber}): " +
                            $"resultado '{GetOutcomeDisplayName(interview.ResultOutcome)}', realizada el {crCompleted} (CR), responsable {recordedByName}.{nextStepDetail}";
                    }

                    return Task.FromResult((true, (string?)auditId, (string?)details));
                },
                module: AuditModule,
                entityName: nameof(Interview),
                action: auditAction,
                isSyntheticData: interview.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetInterviewDetailAsync(id, cancellationToken);
    }

    public static IReadOnlyList<InterviewBriefSummaryDto> MapInterviewsToBriefSummaries(
        IEnumerable<Interview> interviews,
        DateTime? nowUtcOverride = null)
    {
        var nowUtc = nowUtcOverride ?? DateTime.UtcNow;
        return interviews
            .OrderBy(i => i.RoundNumber)
            .ThenBy(i => i.ScheduledAtUtc)
            .Select(i => MapSingleBrief(i, nowUtc))
            .ToList();
    }

    private static InterviewBriefSummaryDto MapSingleBrief(Interview i, DateTime nowUtc)
    {
        var isPending = InterviewStatuses.IsPendingExecution(i.Status);
        var isNoShow = IsNoShowRecord(i.Status, i.ResultOutcome);
        var isBaselineSeed = i.Id <= 2 && i.IsSyntheticData;
        var filterReachedUtc = i.JobApplication?.Histories?
            .Where(h => h.NewStatus == JobApplicationStatuses.FiltroCurricular)
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => (DateTime?)h.ChangedAtUtc)
            .FirstOrDefault();
        var coherence = DomainWorkflowRules.EvaluateInterviewTemporalCoherence(i, isBaselineSeed, filterReachedUtc);
        var parsedMod = ParseModalityOrLocation(i.ModalityOrLocation);
        var parsedMeta = ParseFeedbackMetadata(i.FeedbackNotes);

        return new InterviewBriefSummaryDto
        {
            Id = i.Id,
            JobApplicationId = i.JobApplicationId,
            RoundNumber = i.RoundNumber,
            InterviewType = i.InterviewType,
            ScheduledAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(i.ScheduledAtUtc),
            CompletedAtCostaRica = i.CompletedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(i.CompletedAtUtc.Value)
                : null,
            InterviewerName = i.InterviewerName,
            Modality = parsedMod.Modality,
            ModalityDisplayName = parsedMod.ModalityDisplayName,
            ModalityOrLocation = i.ModalityOrLocation,
            Status = i.Status,
            StatusDisplayName = GetStatusDisplayName(i.Status, i.ResultOutcome),
            ResultOutcome = i.ResultOutcome,
            ResultOutcomeDisplayName = GetOutcomeDisplayName(i.ResultOutcome),
            FeedbackSummary = parsedMeta.CleanFeedback,
            IsPendingExecution = isPending,
            IsOverduePending = isPending && i.ScheduledAtUtc < nowUtc,
            IsNoShow = isNoShow,
            HasTemporalAnomaly = coherence.HasTemporalAnomaly,
            TemporalAnomalySummary = coherence.AnomalySummary
        };
    }

    public static bool IsNoShowRecord(string? status, string? resultOutcome) =>
        status == InterviewStatuses.Cancelada &&
        string.Equals(resultOutcome, InterviewOutcomes.AusenciaCandidato, StringComparison.OrdinalIgnoreCase);

    public static string GetStatusDisplayName(string status, string? resultOutcome = null)
    {
        if (IsNoShowRecord(status, resultOutcome))
        {
            return "No asistió";
        }

        return status switch
        {
            InterviewStatuses.Programada => "Programada",
            InterviewStatuses.Reprogramada => "Reprogramada",
            InterviewStatuses.Completada => "Realizada",
            InterviewStatuses.Cancelada => "Cancelada",
            _ => status
        };
    }

    public static string? GetOutcomeDisplayName(string? outcome)
    {
        if (string.IsNullOrWhiteSpace(outcome)) return null;
        return outcome switch
        {
            InterviewOutcomes.Favorable => "Favorable — Recomienda avanzar",
            InterviewOutcomes.FavorableConObservaciones => "Favorable con observaciones",
            InterviewOutcomes.NoFavorable => "No favorable",
            InterviewOutcomes.AusenciaCandidato => "No asistió — Ausencia del candidato",
            InterviewOutcomes.CanceladaCliente => "Cancelada por cliente",
            InterviewOutcomes.CanceladaCandidato => "Cancelada por candidato",
            InterviewOutcomes.CanceladaOperativamente => "Cancelada operativamente",
            _ => outcome
        };
    }

    public static (string Modality, string ModalityDisplayName, string? Detail) ParseModalityOrLocation(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return (InterviewModalities.Virtual, "Virtual (Videollamada)", null);
        }

        var trimmed = raw.Trim();
        var sepIdx = trimmed.IndexOf('·');
        if (sepIdx > 0)
        {
            var left = trimmed[..sepIdx].Trim();
            var right = trimmed[(sepIdx + 1)..].Trim();
            if (InterviewModalities.IsValid(left))
            {
                return (left, GetModalityDisplayName(left), string.IsNullOrEmpty(right) ? null : right);
            }
        }

        if (InterviewModalities.IsValid(trimmed))
        {
            return (trimmed, GetModalityDisplayName(trimmed), null);
        }

        if (trimmed.Contains("híbrida", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("hibrida", StringComparison.OrdinalIgnoreCase))
        {
            return (InterviewModalities.Hibrida, "Híbrida", trimmed);
        }

        if (trimmed.Contains("presencial", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("planta", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("oficina", StringComparison.OrdinalIgnoreCase))
        {
            return (InterviewModalities.Presencial, "Presencial", trimmed);
        }

        return (InterviewModalities.Virtual, "Virtual (Videollamada)", trimmed);
    }

    public static ParsedInterviewFeedbackMetadata ParseFeedbackMetadata(string? rawFeedback)
    {
        if (string.IsNullOrWhiteSpace(rawFeedback))
        {
            return new ParsedInterviewFeedbackMetadata(null, 0, null, null, null, null, null);
        }

        var reprog = 0;
        string? lastReason = null;
        string? coord = null;
        string? manualEval = null;
        string? competencies = null;
        string? nextStep = null;
        var cleanLines = new List<string>();

        var lines = rawFeedback.Replace("\r\n", "\n").Split('\n');
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line.StartsWith(MetaMarkerPrefix, StringComparison.Ordinal) && line.EndsWith(']'))
            {
                var inner = line[MetaMarkerPrefix.Length..^1];
                var parts = inner.Split('|', StringSplitOptions.RemoveEmptyEntries);
                foreach (var p in parts)
                {
                    if (p.StartsWith("Reprog:", StringComparison.Ordinal) &&
                        int.TryParse(p[7..], out var parsedCount) && parsedCount >= 0)
                    {
                        reprog = parsedCount;
                    }
                    else if (p.StartsWith("Motivo:", StringComparison.Ordinal))
                    {
                        var v = p[7..].Trim();
                        if (!string.IsNullOrEmpty(v)) lastReason = v;
                    }
                    else if (p.StartsWith("Resp:", StringComparison.Ordinal))
                    {
                        var v = p[5..].Trim();
                        if (!string.IsNullOrEmpty(v)) coord = v;
                    }
                    else if (p.StartsWith("Eval:", StringComparison.Ordinal))
                    {
                        var v = p[5..].Trim();
                        if (!string.IsNullOrEmpty(v)) manualEval = v;
                    }
                    else if (p.StartsWith("Comp:", StringComparison.Ordinal))
                    {
                        var v = p[5..].Trim();
                        if (!string.IsNullOrEmpty(v)) competencies = v;
                    }
                    else if (p.StartsWith("Paso:", StringComparison.Ordinal))
                    {
                        var v = p[5..].Trim();
                        if (!string.IsNullOrEmpty(v)) nextStep = v;
                    }
                }
                continue;
            }

            cleanLines.Add(line);
        }

        var cleanText = string.Join("\n", cleanLines).Trim();
        return new ParsedInterviewFeedbackMetadata(
            string.IsNullOrEmpty(cleanText) ? null : cleanText,
            reprog,
            lastReason,
            coord,
            manualEval,
            competencies,
            nextStep);
    }

    private IQueryable<Interview> BuildFullInterviewsQuery()
    {
        return _dbContext.Interviews
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.CurrentSelectionStage)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Histories)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Candidate)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition!)
                    .ThenInclude(j => j.Client);
    }

    private static InterviewListItemDto MapToItemDto(
        Interview i,
        IReadOnlyList<TeamMember> teamLookup,
        DateTime nowUtc)
    {
        var app = i.JobApplication;
        var job = app?.JobPosition;
        var cand = app?.Candidate;
        var client = job?.Client;

        var parsedMod = ParseModalityOrLocation(i.ModalityOrLocation);
        var parsedMeta = ParseFeedbackMetadata(i.FeedbackNotes);
        var matchedMember = teamLookup.FirstOrDefault(t =>
            string.Equals(t.FullName, i.InterviewerName, StringComparison.OrdinalIgnoreCase));

        var isPending = InterviewStatuses.IsPendingExecution(i.Status);
        var isUpcoming = isPending && i.ScheduledAtUtc >= nowUtc;
        var isOverdue = isPending && i.ScheduledAtUtc < nowUtc;
        var isNoShow = IsNoShowRecord(i.Status, i.ResultOutcome);
        var isBaselineSeed = i.Id <= 2 && i.IsSyntheticData;

        var scheduledCr = CostaRicaTimeHelper.ToCostaRicaTime(i.ScheduledAtUtc);
        var earliestAllowedUtc = CostaRicaTimeHelper.EnsureUtc(i.ScheduledAtUtc)
            .AddMinutes(-DomainWorkflowRules.InterviewEarlyCompletionToleranceMinutes);

        // Cálculo estricto de marcas reales observadas para análisis BPM (excluyendo registros con anomalía temporal histórica)
        var filterHistory = app?.Histories
            .Where(h => h.NewStatus == JobApplicationStatuses.FiltroCurricular)
            .OrderBy(h => h.ChangedAtUtc)
            .FirstOrDefault();

        var coherence = DomainWorkflowRules.EvaluateInterviewTemporalCoherence(
            i,
            isBaselineSeed,
            filterHistory?.ChangedAtUtc);

        int? minutesFilterToReg = null;
        int? minutesFilterToExec = null;
        int? minutesRegToExec = null;
        int? minutesRegToSlot = null;
        int? minutesSchedToExec = null;

        if (!coherence.IsExcludedFromBpmMetrics)
        {
            if (filterHistory != null)
            {
                if (i.CreatedAtUtc >= filterHistory.ChangedAtUtc)
                {
                    minutesFilterToReg = (int)Math.Round((i.CreatedAtUtc - filterHistory.ChangedAtUtc).TotalMinutes);
                }
                if (i.CompletedAtUtc.HasValue && i.CompletedAtUtc.Value >= filterHistory.ChangedAtUtc)
                {
                    minutesFilterToExec = (int)Math.Round((i.CompletedAtUtc.Value - filterHistory.ChangedAtUtc).TotalMinutes);
                }
            }

            minutesRegToExec = i.CompletedAtUtc.HasValue && i.CompletedAtUtc.Value >= i.CreatedAtUtc
                ? (int)Math.Round((i.CompletedAtUtc.Value - i.CreatedAtUtc).TotalMinutes)
                : null;

            minutesRegToSlot = i.ScheduledAtUtc >= i.CreatedAtUtc
                ? (int)Math.Round((i.ScheduledAtUtc - i.CreatedAtUtc).TotalMinutes)
                : null;

            minutesSchedToExec = i.CompletedAtUtc.HasValue
                ? (int)Math.Round((i.CompletedAtUtc.Value - i.ScheduledAtUtc).TotalMinutes)
                : null;
        }

        var reschedules = parsedMeta.RescheduleCount > 0
            ? parsedMeta.RescheduleCount
            : (i.Status == InterviewStatuses.Reprogramada ? 1 : 0);

        return new InterviewListItemDto
        {
            Id = i.Id,
            JobApplicationId = i.JobApplicationId,
            RoundNumber = i.RoundNumber,
            InterviewType = i.InterviewType,
            Modality = parsedMod.Modality,
            ModalityDisplayName = parsedMod.ModalityDisplayName,
            LocationOrLinkDetail = parsedMod.Detail,
            ModalityOrLocation = i.ModalityOrLocation,
            InterviewerTeamMemberId = matchedMember?.Id,
            InterviewerName = i.InterviewerName,
            ScheduledAtUtc = i.ScheduledAtUtc,
            ScheduledAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(i.ScheduledAtUtc),
            ScheduledDateCostaRica = scheduledCr.Date.ToString("yyyy-MM-dd"),
            ScheduledInputLocalCr = scheduledCr.ToString("yyyy-MM-ddTHH:mm"),
            EarliestAllowedCompletionCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(earliestAllowedUtc),
            CompletedAtUtc = i.CompletedAtUtc,
            CompletedAtCostaRica = i.CompletedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(i.CompletedAtUtc.Value)
                : null,
            Status = i.Status,
            StatusDisplayName = GetStatusDisplayName(i.Status, i.ResultOutcome),
            IsPendingExecution = isPending,
            IsUpcoming = isUpcoming,
            IsOverduePending = isOverdue,
            IsNoShow = isNoShow,
            IsEditable = isPending,
            HasTemporalAnomaly = coherence.HasTemporalAnomaly,
            IsExcludedFromBpmMetrics = coherence.IsExcludedFromBpmMetrics,
            TemporalAnomalyDetail = coherence.AnomalySummary,
            ResultOutcome = i.ResultOutcome,
            ResultOutcomeDisplayName = GetOutcomeDisplayName(i.ResultOutcome),
            FeedbackNotes = parsedMeta.CleanFeedback,
            ManualEvaluation = parsedMeta.ManualEvaluation,
            ReviewedCompetencies = parsedMeta.ReviewedCompetencies,
            SuggestedNextStep = parsedMeta.SuggestedNextStep,
            RescheduleCount = reschedules,
            LastStatusReason = parsedMeta.LastStatusReason,
            RecordedByCoordinator = parsedMeta.RecordedByCoordinator,
            ApplicationStatus = app?.Status ?? string.Empty,
            ApplicationStageName = app?.CurrentSelectionStage?.StageName
                ?? (app != null ? VacancyManagementService.GetApplicationStatusDisplayName(app.Status) : string.Empty),
            ApplicationProgressPercentage = app?.CurrentSelectionStage?.ProgressPercentage ?? 0,
            CandidateId = app?.CandidateId ?? 0,
            CandidateCode = cand?.CandidateCode ?? string.Empty,
            CandidateFullName = cand?.FullName ?? string.Empty,
            CandidateEmail = cand?.Email ?? string.Empty,
            CandidateHeadline = cand?.Headline,
            JobPositionId = app?.JobPositionId ?? 0,
            JobCode = job?.JobCode ?? string.Empty,
            JobTitle = job?.Title ?? string.Empty,
            JobStatus = job?.Status ?? string.Empty,
            JobStatusDisplayName = job != null ? VacancyManagementService.GetStatusDisplayName(job.Status) : string.Empty,
            ClientId = job?.ClientId ?? 0,
            ClientCode = client?.ClientCode ?? string.Empty,
            ClientName = client?.Name ?? string.Empty,
            BpmObserved = new InterviewBpmObservedTimestampsDto
            {
                CurriculumFilterReachedAtCostaRica = filterHistory != null
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(filterHistory.ChangedAtUtc)
                    : null,
                InterviewRegisteredAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(i.CreatedAtUtc),
                ScheduledAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(i.ScheduledAtUtc),
                CompletedAtCostaRica = i.CompletedAtUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(i.CompletedAtUtc.Value)
                    : null,
                LastUpdatedAtCostaRica = i.UpdatedAtUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaIso(i.UpdatedAtUtc.Value)
                    : null,
                ObservedMinutesFilterToRegistration = minutesFilterToReg,
                ObservedMinutesRegistrationToExecution = minutesRegToExec,
                ObservedMinutesFilterToExecution = minutesFilterToExec,
                ObservedMinutesRegistrationToScheduledSlot = minutesRegToSlot,
                ObservedMinutesScheduledToExecution = minutesSchedToExec,
                RescheduleCount = reschedules,
                HasAttendanceIncidence = isNoShow || isOverdue,
                HasTemporalSequenceAnomaly = coherence.HasTemporalAnomaly,
                IsExcludedFromBpmSequenceMetrics = coherence.IsExcludedFromBpmMetrics,
                TemporalAnomalyCode = coherence.AnomalyCode,
                TemporalAnomalyDetail = coherence.AnomalySummary
            },
            IsBaselineSeed = isBaselineSeed,
            IsSyntheticData = i.IsSyntheticData,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(i.CreatedAtUtc),
            UpdatedAtCostaRica = i.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(i.UpdatedAtUtc.Value)
                : null
        };
    }

    private async Task<TeamMember> ResolveActiveInterviewerAsync(long teamMemberId, CancellationToken cancellationToken)
    {
        if (teamMemberId <= 0)
        {
            throw new DomainValidationException(
                "Es obligatorio asignar un responsable o entrevistador activo del equipo (team_members).");
        }

        var member = await _dbContext.TeamMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == teamMemberId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ningún integrante del equipo con el identificador #{teamMemberId}.");

        if (!member.IsActive)
        {
            throw new DomainValidationException(
                $"El integrante '{member.FullName}' no se encuentra activo para coordinar entrevistas.");
        }

        return member;
    }

    private static DateTime ValidateAndConvertScheduledAtUtc(DateTime rawScheduledAt, JobPosition? jobPosition)
    {
        if (rawScheduledAt == default || rawScheduledAt.Year < 2024 || rawScheduledAt.Year > 2035)
        {
            throw new DomainValidationException(
                "Debe indicar una fecha y hora de entrevista válida.");
        }

        var scheduledUtc = CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(rawScheduledAt);

        if (jobPosition != null &&
            CostaRicaTimeHelper.ToCostaRicaTime(scheduledUtc).Date < CostaRicaTimeHelper.ToCostaRicaTime(jobPosition.OpenedAtUtc).Date)
        {
            throw new DomainValidationException(
                "La fecha programada de la entrevista no puede ser anterior a la fecha de apertura de la vacante.");
        }

        if (scheduledUtc > DateTime.UtcNow.AddDays(365))
        {
            throw new DomainValidationException(
                "La fecha programada de la entrevista no puede exceder los 12 meses en el futuro.");
        }

        return scheduledUtc;
    }

    private async Task EnsureNoInterviewerScheduleConflictAsync(
        string interviewerName,
        DateTime targetScheduledUtc,
        long? excludeInterviewId,
        CancellationToken cancellationToken)
    {
        var minWindow = targetScheduledUtc.AddMinutes(-ConflictWindowMinutes + 1);
        var maxWindow = targetScheduledUtc.AddMinutes(ConflictWindowMinutes - 1);
        var normalizedName = interviewerName.Trim().ToLowerInvariant();

        var conflicting = await _dbContext.Interviews
            .AsNoTracking()
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.Candidate)
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition)
            .Where(i =>
                (!excludeInterviewId.HasValue || i.Id != excludeInterviewId.Value) &&
                (i.Status == InterviewStatuses.Programada || i.Status == InterviewStatuses.Reprogramada) &&
                i.InterviewerName.ToLower() == normalizedName &&
                i.ScheduledAtUtc >= minWindow &&
                i.ScheduledAtUtc <= maxWindow)
            .FirstOrDefaultAsync(cancellationToken);

        if (conflicting != null)
        {
            var conflictCr = CostaRicaTimeHelper.ToCostaRicaTime(conflicting.ScheduledAtUtc).ToString("yyyy-MM-dd HH:mm");
            var jobLabel = conflicting.JobApplication?.JobPosition?.JobCode ?? $"APP-{conflicting.JobApplicationId}";
            var candLabel = conflicting.JobApplication?.Candidate?.FullName ?? "otro candidato";
            throw new DomainConflictException(
                $"Conflicto de agenda detectado para {interviewerName}: ya tiene una entrevista activa programada a las {conflictCr} (CR) con {candLabel} ({jobLabel}). Deje al menos {ConflictWindowMinutes} minutos entre sesiones.");
        }
    }

    private async Task EnsureNoCandidateScheduleConflictAsync(
        long candidateId,
        string candidateName,
        DateTime targetScheduledUtc,
        long? excludeInterviewId,
        CancellationToken cancellationToken)
    {
        if (candidateId <= 0)
        {
            return;
        }

        var minWindow = targetScheduledUtc.AddMinutes(-ConflictWindowMinutes + 1);
        var maxWindow = targetScheduledUtc.AddMinutes(ConflictWindowMinutes - 1);

        var conflicting = await _dbContext.Interviews
            .AsNoTracking()
            .Include(i => i.JobApplication!)
                .ThenInclude(a => a.JobPosition)
            .Where(i =>
                (!excludeInterviewId.HasValue || i.Id != excludeInterviewId.Value) &&
                (i.Status == InterviewStatuses.Programada || i.Status == InterviewStatuses.Reprogramada) &&
                i.JobApplication != null &&
                i.JobApplication.CandidateId == candidateId &&
                i.ScheduledAtUtc >= minWindow &&
                i.ScheduledAtUtc <= maxWindow)
            .FirstOrDefaultAsync(cancellationToken);

        if (conflicting != null)
        {
            var conflictCr = CostaRicaTimeHelper.ToCostaRicaTime(conflicting.ScheduledAtUtc).ToString("yyyy-MM-dd HH:mm");
            var jobLabel = conflicting.JobApplication?.JobPosition?.JobCode ?? $"APP-{conflicting.JobApplicationId}";
            throw new DomainConflictException(
                $"Conflicto de horario para {candidateName}: ya tiene una entrevista activa programada a las {conflictCr} (CR) en la vacante {jobLabel}. Deje al menos {ConflictWindowMinutes} minutos entre sesiones.");
        }
    }

    private static string ComposeModalityOrLocation(string modality, string? detail)
    {
        var cleanDetail = CollapseSpaces(detail);
        var combined = string.IsNullOrEmpty(cleanDetail)
            ? modality
            : $"{modality} · {cleanDetail}";
        return combined.Length <= 300 ? combined : combined[..300].Trim();
    }

    private static string SanitizeMetaValue(string input, int maxLength)
    {
        var safe = CollapseSpaces(input).Replace("|", " ").Replace("]", ")");
        return safe.Length <= maxLength ? safe : safe[..maxLength].Trim();
    }

    private static string? ComposeFeedbackWithMetadata(
        string? cleanFeedback,
        int rescheduleCount,
        string? lastReason,
        string? coordinatorName,
        string? manualEvaluation,
        string? reviewedCompetencies,
        string? suggestedNextStep)
    {
        var baseText = string.IsNullOrWhiteSpace(cleanFeedback) ? null : cleanFeedback.Trim();
        var hasMeta =
            rescheduleCount > 0 ||
            !string.IsNullOrWhiteSpace(lastReason) ||
            !string.IsNullOrWhiteSpace(coordinatorName) ||
            !string.IsNullOrWhiteSpace(manualEvaluation) ||
            !string.IsNullOrWhiteSpace(reviewedCompetencies) ||
            !string.IsNullOrWhiteSpace(suggestedNextStep);

        if (baseText is null && !hasMeta)
        {
            return null;
        }

        if (!hasMeta)
        {
            return baseText!.Length <= 2000 ? baseText : baseText[..2000].Trim();
        }

        var parts = new List<string> { $"Reprog:{Math.Max(0, rescheduleCount)}" };
        if (!string.IsNullOrWhiteSpace(lastReason))
        {
            parts.Add($"Motivo:{SanitizeMetaValue(lastReason, 160)}");
        }
        if (!string.IsNullOrWhiteSpace(coordinatorName))
        {
            parts.Add($"Resp:{SanitizeMetaValue(coordinatorName, 120)}");
        }
        if (!string.IsNullOrWhiteSpace(manualEvaluation))
        {
            parts.Add($"Eval:{SanitizeMetaValue(manualEvaluation, 240)}");
        }
        if (!string.IsNullOrWhiteSpace(reviewedCompetencies))
        {
            parts.Add($"Comp:{SanitizeMetaValue(reviewedCompetencies, 220)}");
        }
        if (!string.IsNullOrWhiteSpace(suggestedNextStep))
        {
            parts.Add($"Paso:{SanitizeMetaValue(suggestedNextStep, 180)}");
        }

        var metaTag = $"{MetaMarkerPrefix}{string.Join("|", parts)}]";
        if (baseText is null)
        {
            return metaTag.Length <= 2000 ? metaTag : metaTag[..2000];
        }

        var maxBase = Math.Max(100, 2000 - metaTag.Length - 1);
        if (baseText.Length > maxBase)
        {
            baseText = baseText[..maxBase].Trim();
        }

        return $"{baseText}\n{metaTag}";
    }

    private static string GetModalityDisplayName(string code) => code switch
    {
        InterviewModalities.Presencial => "Presencial",
        InterviewModalities.Hibrida => "Híbrida",
        _ => "Virtual (Videollamada)"
    };

    private static DateTime ExtractFilterCalendarDate(DateTime value)
    {
        if (value.TimeOfDay == TimeSpan.Zero)
        {
            return new DateTime(value.Year, value.Month, value.Day);
        }
        return CostaRicaTimeHelper.ToCostaRicaTime(value).Date;
    }

    private static string FormatAuditEntityId(long interviewId) => $"INT-{interviewId:D4}";

    private static string CollapseSpaces(string? input) =>
        string.IsNullOrWhiteSpace(input)
            ? string.Empty
            : MultiSpaceRegex().Replace(input.Trim(), " ");
}
