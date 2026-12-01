using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Candidates;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed record ParsedSkillsEvaluationMetadata(
    string? CleanSkillsEvaluation,
    string AlignmentDecision,
    string? ReviewedByName,
    string? ReviewedAtDate);

public interface ICandidateAndApplicationService
{
    Task<CandidateFormCatalogsDto> GetCatalogsAsync(CancellationToken cancellationToken = default);

    Task<CandidatesListResponseDto> GetCandidatesAsync(
        string? search = null,
        bool? isAvailable = null,
        string? location = null,
        string? stageCode = null,
        string? currency = null,
        bool? onlyWithActiveProcesses = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<CandidateDetailDto> GetCandidateDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<CandidateDetailDto> CreateCandidateAsync(
        CreateCandidateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CandidateDetailDto> UpdateCandidateAsync(
        long id,
        UpdateCandidateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApplicationItemDto>> GetApplicationsAsync(
        long? jobPositionId = null,
        long? candidateId = null,
        string? stageCode = null,
        string? alignmentDecision = null,
        CancellationToken cancellationToken = default);

    Task<ApplicationItemDto> GetApplicationDetailAsync(
        long applicationId,
        CancellationToken cancellationToken = default);

    Task<ApplicationItemDto> CreateApplicationAsync(
        CreateApplicationRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApplicationItemDto> TransitionApplicationStageAsync(
        long applicationId,
        TransitionApplicationStageRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApplicationItemDto> EvaluateApplicationProfileAsync(
        long applicationId,
        EvaluateApplicationProfileRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class CandidateAndApplicationService : ICandidateAndApplicationService
{
    private const string AuditModuleCandidates = "Reclutamiento - Candidatos";
    private const string AuditModuleApplications = "Reclutamiento - Postulaciones y Evaluación";
    private const string EduMarkerPrefix = "[Formacion:";
    private const string EvalMarkerPrefix = "[Dictamen:";

    private static readonly IReadOnlyList<AlignmentDecisionOptionDto> OrderedAlignmentDecisions = new[]
    {
        new AlignmentDecisionOptionDto
        {
            Code = ProfileAlignmentDecisions.PendienteRevision,
            DisplayName = "Pendiente de revisión",
            Guidance = "Postulación recibida pendiente de contraste curricular detallado."
        },
        new AlignmentDecisionOptionDto
        {
            Code = ProfileAlignmentDecisions.CumpleRequisitos,
            DisplayName = "Cumple con los requisitos",
            Guidance = "Experiencia, competencias e idiomas verificados manualmente frente al perfil del puesto."
        },
        new AlignmentDecisionOptionDto
        {
            Code = ProfileAlignmentDecisions.CumpleParcialmente,
            DisplayName = "Cumple parcialmente (validar en entrevista)",
            Guidance = "Cumple requisitos base pero requiere profundizar brechas puntuales con el reclutador o cliente."
        },
        new AlignmentDecisionOptionDto
        {
            Code = ProfileAlignmentDecisions.NoCumplePerfil,
            DisplayName = "No cumple requisitos esenciales",
            Guidance = "Brecha sustancial frente a requisitos indispensables de la vacante; candidato sujeto a decisión humana de descarte."
        }
    };

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"(\d+)$", RegexOptions.Compiled)]
    private static partial Regex TrailingDigitsRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IActorContextResolver _actorResolver;

    public CandidateAndApplicationService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        IActorContextResolver actorResolver)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _actorResolver = actorResolver;
    }

    public async Task<CandidateFormCatalogsDto> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var stages = await _dbContext.SelectionStages
            .AsNoTracking()
            .OrderBy(s => s.StageCode == JobApplicationStatuses.Descartado ? 99 : s.SequenceOrder)
            .ThenBy(s => s.Id)
            .Select(s => new SelectionStageOptionDto
            {
                Id = s.Id,
                StageCode = s.StageCode,
                StageName = s.StageName,
                SequenceOrder = s.SequenceOrder,
                ProgressPercentage = s.ProgressPercentage,
                IsActiveFunnelStage = s.IsActiveFunnelStage,
                IsTerminalClosedStage = s.IsTerminalClosedStage
            })
            .ToListAsync(cancellationToken);

        var rawOpenVacancies = await _dbContext.JobPositions
            .AsNoTracking()
            .Include(j => j.Client)
            .Include(j => j.Service)
            .Include(j => j.ResponsibleTeamMember)
            .Where(j =>
                (j.Status == JobPositionStatuses.Activa || j.Status == JobPositionStatuses.EnEvaluacion) &&
                j.Client != null &&
                j.Client.IsActive)
            .OrderByDescending(j => j.OpenedAtUtc)
            .ThenByDescending(j => j.Id)
            .ToListAsync(cancellationToken);

        var openVacancies = rawOpenVacancies
            .Select(j =>
            {
                var parsedReq = VacancyManagementService.ParseRequirementsAndNotes(j.Requirements);
                return new OpenVacancyOptionDto
                {
                    Id = j.Id,
                    JobCode = j.JobCode,
                    Title = j.Title,
                    Status = j.Status,
                    StatusDisplayName = VacancyManagementService.GetStatusDisplayName(j.Status),
                    Priority = j.Priority,
                    PriorityDisplayName = VacancyManagementService.GetPriorityDisplayName(j.Priority),
                    Location = j.Location,
                    Requirements = parsedReq.CleanRequirements,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    Currency = j.Currency,
                    ClientId = j.ClientId,
                    ClientCode = j.Client?.ClientCode ?? string.Empty,
                    ClientName = j.Client?.Name ?? string.Empty,
                    ServiceCode = j.Service?.ServiceCode,
                    ResponsibleName = j.ResponsibleTeamMember?.FullName ?? j.ResponsibleName
                };
            })
            .ToList();

        var recruiters = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .Select(t => new CandidateRecruiterOptionDto
            {
                Id = t.Id,
                MemberCode = t.MemberCode,
                FullName = t.FullName,
                RoleTitle = t.RoleTitle
            })
            .ToListAsync(cancellationToken);

        var locations = await _dbContext.Candidates
            .AsNoTracking()
            .Select(c => c.Location)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct()
            .OrderBy(l => l)
            .ToListAsync(cancellationToken);

        return new CandidateFormCatalogsDto
        {
            SelectionStages = stages,
            AlignmentDecisions = OrderedAlignmentDecisions,
            OpenVacancies = openVacancies,
            Recruiters = recruiters,
            Locations = locations,
            Currencies = new[] { CurrencyCodes.CRC, CurrencyCodes.USD }
        };
    }

    public async Task<CandidatesListResponseDto> GetCandidatesAsync(
        string? search = null,
        bool? isAvailable = null,
        string? location = null,
        string? stageCode = null,
        string? currency = null,
        bool? onlyWithActiveProcesses = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        var allCandidates = await _dbContext.Candidates
            .AsNoTracking()
            .Include(c => c.Applications)
                .ThenInclude(a => a.JobPosition)
            .Include(c => c.Applications)
                .ThenInclude(a => a.CurrentSelectionStage)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

        var mappedAll = allCandidates
            .Select(MapCandidateToListItemDto)
            .ToList();

        // KPIs globales sobre la base real PostgreSQL
        var shortlistedCount = allCandidates.Count(c =>
            c.Applications.Any(a =>
                a.Status == JobApplicationStatuses.TernaFinal ||
                a.Status == JobApplicationStatuses.OfertaPresentada));

        var hiredCount = allCandidates.Count(c =>
            c.Applications.Any(a => a.Status == JobApplicationStatuses.Contratado));

        IEnumerable<Candidate> filteredEntities = allCandidates;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filteredEntities = filteredEntities.Where(c =>
                c.FullName.ToLowerInvariant().Contains(term) ||
                c.CandidateCode.ToLowerInvariant().Contains(term) ||
                c.Email.ToLowerInvariant().Contains(term) ||
                (c.Headline != null && c.Headline.ToLowerInvariant().Contains(term)) ||
                (c.Skills != null && c.Skills.ToLowerInvariant().Contains(term)) ||
                (c.ExperienceSummary != null && c.ExperienceSummary.ToLowerInvariant().Contains(term)) ||
                c.Location.ToLowerInvariant().Contains(term));
        }

        if (isAvailable.HasValue)
        {
            filteredEntities = filteredEntities.Where(c => c.IsAvailable == isAvailable.Value);
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var loc = location.Trim().ToLowerInvariant();
            filteredEntities = filteredEntities.Where(c => c.Location.ToLowerInvariant().Contains(loc));
        }

        if (!string.IsNullOrWhiteSpace(stageCode))
        {
            var st = stageCode.Trim();
            filteredEntities = filteredEntities.Where(c =>
                c.Applications.Any(a =>
                    string.Equals(a.Status, st, StringComparison.OrdinalIgnoreCase) ||
                    (a.CurrentSelectionStage != null &&
                     string.Equals(a.CurrentSelectionStage.StageCode, st, StringComparison.OrdinalIgnoreCase))));
        }

        if (!string.IsNullOrWhiteSpace(currency))
        {
            var curr = currency.Trim().ToUpperInvariant();
            filteredEntities = filteredEntities.Where(c =>
                string.Equals(c.ExpectedSalaryCurrency, curr, StringComparison.OrdinalIgnoreCase));
        }

        if (onlyWithActiveProcesses == true)
        {
            filteredEntities = filteredEntities.Where(c =>
                c.Applications.Any(a => !JobApplicationStatuses.IsTerminal(a.Status)));
        }

        var filteredMapped = filteredEntities
            .OrderByDescending(c => !c.CandidateCode.StartsWith("CAN-DEMO-", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(c => c.Applications.Count)
            .ThenBy(c => c.FullName)
            .Select(MapCandidateToListItemDto)
            .ToList();

        var totalFiltered = filteredMapped.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)safePageSize));
        if (safePage > totalPages)
        {
            safePage = totalPages;
        }

        var pagedItems = filteredMapped
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToList();

        return new CandidatesListResponseDto
        {
            Items = pagedItems,
            Page = safePage,
            PageSize = safePageSize,
            TotalFilteredCount = totalFiltered,
            TotalPages = totalPages,
            TotalCount = mappedAll.Count,
            AvailableCount = mappedAll.Count(c => c.IsAvailable),
            UnavailableCount = mappedAll.Count(c => !c.IsAvailable),
            WithActiveProcessesCount = mappedAll.Count(c => c.ActiveApplicationsCount > 0),
            ShortlistedCount = shortlistedCount,
            HiredCount = hiredCount,
            TotalApplicationsCount = mappedAll.Sum(c => c.TotalApplicationsCount),
            BaselineBti29Count = mappedAll.Count(c => c.IsBaselineBti29)
        };
    }

    public async Task<CandidateDetailDto> GetCandidateDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var candidate = await _dbContext.Candidates
            .AsNoTracking()
            .Include(c => c.Applications)
                .ThenInclude(a => a.JobPosition!)
                    .ThenInclude(j => j.Client)
            .Include(c => c.Applications)
                .ThenInclude(a => a.JobPosition!)
                    .ThenInclude(j => j.Service)
            .Include(c => c.Applications)
                .ThenInclude(a => a.JobPosition!)
                    .ThenInclude(j => j.ResponsibleTeamMember)
            .Include(c => c.Applications)
                .ThenInclude(a => a.CurrentSelectionStage)
            .Include(c => c.Applications)
                .ThenInclude(a => a.Histories)
                    .ThenInclude(h => h.SelectionStage)
            .Include(c => c.Applications)
                .ThenInclude(a => a.Interviews)
            .Include(c => c.Applications)
                .ThenInclude(a => a.ClientDecision)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró ningún candidato registrado con el identificador #{id}.");

        var mappedCandidate = MapCandidateToListItemDto(candidate);

        var mappedApplications = candidate.Applications
            .OrderByDescending(a => a.ApplicationDateUtc)
            .ThenByDescending(a => a.Id)
            .Select(MapApplicationToDto)
            .ToList();

        var candCode = candidate.CandidateCode;
        var auditLogs = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(l =>
                (l.EntityName == nameof(Candidate) && l.EntityId == candCode) ||
                (l.EntityName == nameof(JobApplication) && l.EntityId != null && l.EntityId.Contains(candCode)))
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(50)
            .Select(l => new CandidateAuditEntryDto
            {
                Id = l.Id,
                EntityName = l.EntityName,
                EntityId = l.EntityId,
                Action = l.Action,
                PerformedBy = l.PerformedBy,
                ActorType = l.ActorType,
                Details = l.Details,
                TimestampCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(l.Timestamp),
                IsSyntheticData = l.IsSyntheticData
            })
            .ToListAsync(cancellationToken);

        var auditNote = mappedCandidate.IsBaselineBti29 && auditLogs.Count == 0
            ? "Perfil perteneciente a la línea base simulada (BTI29 / Taller 4). Su trazabilidad de etapas se conserva en job_application_histories y los nuevos eventos interactivos se registran en audit_logs."
            : "Trazabilidad real consolidada desde job_application_histories (cambios de etapa por vacante) y audit_logs (registro, edición y evaluaciones manuales de perfil).";

        return new CandidateDetailDto
        {
            Candidate = mappedCandidate,
            Applications = mappedApplications,
            AuditTrail = auditLogs,
            AuditScopeNote = auditNote
        };
    }

    public async Task<CandidateDetailDto> CreateCandidateAsync(
        CreateCandidateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var cleanName = CollapseSpaces(request.FullName);
        if (cleanName.Length < 3 || cleanName.Length > 200)
        {
            throw new DomainValidationException(
                "El nombre completo del candidato es obligatorio y debe tener entre 3 y 200 caracteres.");
        }

        var cleanEmail = ValidateAndNormalizeEmail(request.Email);
        var emailExists = await _dbContext.Candidates
            .AnyAsync(c => c.Email.ToLower() == cleanEmail.ToLower(), cancellationToken);

        if (emailExists)
        {
            throw new DomainConflictException(
                $"Ya existe un candidato registrado con el correo electrónico '{cleanEmail}'.");
        }

        var cleanCurrency = ValidateExpectedSalary(request.ExpectedSalary, request.ExpectedSalaryCurrency);

        var cleanHeadline = TruncateOrNull(request.Headline, 200);
        var cleanSkills = TruncateOrNull(request.Skills, 1000);
        if (string.IsNullOrEmpty(cleanSkills))
        {
            throw new DomainValidationException(
                "Es obligatorio indicar las competencias o habilidades principales del candidato.");
        }

        var cleanPhone = TruncateOrNull(request.Phone, 50);
        var cleanLocation = CollapseSpaces(request.Location);
        if (string.IsNullOrEmpty(cleanLocation))
        {
            cleanLocation = "San José, Costa Rica";
        }
        else if (cleanLocation.Length > 150)
        {
            cleanLocation = cleanLocation[..150].Trim();
        }

        var composedExperience = ComposeExperienceAndEducation(request.ExperienceSummary, request.EducationSummary);

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                string candCode;
                if (!string.IsNullOrWhiteSpace(request.CandidateCode))
                {
                    candCode = CollapseSpaces(request.CandidateCode).ToUpperInvariant();
                    if (await _dbContext.Candidates.AnyAsync(c => c.CandidateCode.ToLower() == candCode.ToLower(), cancellationToken))
                    {
                        throw new DomainConflictException(
                            $"Ya existe un candidato registrado con el código '{candCode}'.");
                    }
                }
                else
                {
                    candCode = await GenerateNextCandidateCodeAsync(cancellationToken);
                }

                var entity = new Candidate
                {
                    CandidateCode = candCode,
                    FullName = cleanName,
                    Email = cleanEmail,
                    Phone = cleanPhone,
                    Location = cleanLocation,
                    Headline = cleanHeadline,
                    Skills = cleanSkills,
                    ExperienceSummary = composedExperience,
                    ExpectedSalary = request.ExpectedSalary,
                    ExpectedSalaryCurrency = cleanCurrency,
                    IsAvailable = request.IsAvailable,
                    IsSyntheticData = request.IsSyntheticData,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.Candidates.Add(entity);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var details =
                    $"Registro de candidato {candCode} ('{cleanName}', {cleanEmail}), titular '{cleanHeadline ?? "Sin titular"}', " +
                    $"disponibilidad {(request.IsAvailable ? "Disponible" : "No disponible")}.";

                return (entity.Id, candCode, details);
            },
            module: AuditModuleCandidates,
            entityName: nameof(Candidate),
            action: "CandidateCreated",
            isSyntheticData: request.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetCandidateDetailAsync(createdId, cancellationToken);
    }

    public async Task<CandidateDetailDto> UpdateCandidateAsync(
        long id,
        UpdateCandidateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var candidate = await _dbContext.Candidates
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el candidato #{id}.");

        var cleanName = CollapseSpaces(request.FullName);
        if (cleanName.Length < 3 || cleanName.Length > 200)
        {
            throw new DomainValidationException(
                "El nombre completo del candidato es obligatorio y debe tener entre 3 y 200 caracteres.");
        }

        var cleanEmail = ValidateAndNormalizeEmail(request.Email);
        var duplicateEmail = await _dbContext.Candidates
            .AnyAsync(c => c.Id != id && c.Email.ToLower() == cleanEmail.ToLower(), cancellationToken);

        if (duplicateEmail)
        {
            throw new DomainConflictException(
                $"El correo electrónico '{cleanEmail}' ya pertenece a otro candidato registrado.");
        }

        var cleanCurrency = ValidateExpectedSalary(request.ExpectedSalary, request.ExpectedSalaryCurrency);
        var cleanHeadline = TruncateOrNull(request.Headline, 200);
        var cleanSkills = TruncateOrNull(request.Skills, 1000);
        if (string.IsNullOrEmpty(cleanSkills))
        {
            throw new DomainValidationException(
                "Es obligatorio conservar las competencias o habilidades principales del candidato.");
        }

        var cleanPhone = TruncateOrNull(request.Phone, 50);
        var cleanLocation = CollapseSpaces(request.Location);
        if (string.IsNullOrEmpty(cleanLocation))
        {
            cleanLocation = candidate.Location;
        }
        else if (cleanLocation.Length > 150)
        {
            cleanLocation = cleanLocation[..150].Trim();
        }

        var composedExperience = ComposeExperienceAndEducation(request.ExperienceSummary, request.EducationSummary);

        await _auditService.ExecuteTransactionalAsync<bool>(
            () =>
            {
                candidate.FullName = cleanName;
                candidate.Email = cleanEmail;
                candidate.Phone = cleanPhone;
                candidate.Location = cleanLocation;
                candidate.Headline = cleanHeadline;
                candidate.Skills = cleanSkills;
                candidate.ExperienceSummary = composedExperience;
                candidate.ExpectedSalary = request.ExpectedSalary;
                candidate.ExpectedSalaryCurrency = cleanCurrency;
                candidate.IsAvailable = request.IsAvailable;
                candidate.UpdatedAtUtc = DateTime.UtcNow;

                var details =
                    $"Actualización de perfil de candidato {candidate.CandidateCode} ('{cleanName}'): " +
                    $"disponibilidad {(request.IsAvailable ? "Disponible" : "No disponible")}, ubicación {cleanLocation}.";

                return Task.FromResult((true, (string?)candidate.CandidateCode, (string?)details));
            },
            module: AuditModuleCandidates,
            entityName: nameof(Candidate),
            action: "CandidateUpdated",
            isSyntheticData: candidate.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetCandidateDetailAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ApplicationItemDto>> GetApplicationsAsync(
        long? jobPositionId = null,
        long? candidateId = null,
        string? stageCode = null,
        string? alignmentDecision = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildApplicationsQuery().AsNoTracking();

        if (jobPositionId.HasValue && jobPositionId.Value > 0)
        {
            query = query.Where(a => a.JobPositionId == jobPositionId.Value);
        }

        if (candidateId.HasValue && candidateId.Value > 0)
        {
            query = query.Where(a => a.CandidateId == candidateId.Value);
        }

        if (!string.IsNullOrWhiteSpace(stageCode))
        {
            var st = stageCode.Trim();
            query = query.Where(a => a.Status == st);
        }

        var list = await query
            .OrderByDescending(a => a.CurrentSelectionStage != null ? a.CurrentSelectionStage.ProgressPercentage : 0)
            .ThenByDescending(a => a.ApplicationDateUtc)
            .ToListAsync(cancellationToken);

        var mapped = list.Select(MapApplicationToDto).ToList();

        if (!string.IsNullOrWhiteSpace(alignmentDecision))
        {
            var dec = alignmentDecision.Trim();
            mapped = mapped
                .Where(m => string.Equals(m.AlignmentDecision, dec, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return mapped;
    }

    public async Task<ApplicationItemDto> GetApplicationDetailAsync(
        long applicationId,
        CancellationToken cancellationToken = default)
    {
        var entity = await BuildApplicationsQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la postulación #{applicationId}.");

        return MapApplicationToDto(entity);
    }

    public async Task<ApplicationItemDto> CreateApplicationAsync(
        CreateApplicationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vacancy = await _dbContext.JobPositions
            .Include(j => j.Client)
            .Include(j => j.Service)
            .FirstOrDefaultAsync(j => j.Id == request.JobPositionId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ninguna vacante registrada con el identificador #{request.JobPositionId}.");

        if (vacancy.Client == null || !vacancy.Client.IsActive)
        {
            throw new DomainValidationException(
                $"El cliente asociado a la vacante {vacancy.JobCode} no se encuentra activo.");
        }

        if (vacancy.Status != JobPositionStatuses.Activa &&
            vacancy.Status != JobPositionStatuses.EnEvaluacion)
        {
            throw new DomainValidationException(
                $"La vacante {vacancy.JobCode} se encuentra en estado '{VacancyManagementService.GetStatusDisplayName(vacancy.Status)}' y no admite nuevas postulaciones. Debe estar 'Activa' o 'En evaluación'.");
        }

        var candidate = await _dbContext.Candidates
            .FirstOrDefaultAsync(c => c.Id == request.CandidateId, cancellationToken)
            ?? throw new DomainNotFoundException(
                $"No existe ningún candidato registrado con el identificador #{request.CandidateId}.");

        if (!candidate.IsAvailable)
        {
            throw new DomainValidationException(
                $"El candidato {candidate.FullName} ({candidate.CandidateCode}) está marcado como 'No disponible' para nuevos procesos de selección.");
        }

        var duplicateExists = await _dbContext.JobApplications
            .AnyAsync(
                a => a.JobPositionId == vacancy.Id && a.CandidateId == candidate.Id,
                cancellationToken);

        if (duplicateExists)
        {
            throw new DomainConflictException(
                $"El candidato {candidate.FullName} ({candidate.CandidateCode}) ya posee una postulación registrada para la vacante {vacancy.JobCode} ('{vacancy.Title}'). No se permiten postulaciones duplicadas.");
        }

        var initialStage = await _dbContext.SelectionStages
            .FirstOrDefaultAsync(s => s.StageCode == JobApplicationStatuses.Postulado, cancellationToken)
            ?? throw new DomainValidationException(
                "No se encontró la etapa inicial 'Postulado' en el catálogo selection_stages.");

        string? reviewerName = null;
        if (request.ResponsibleTeamMemberId.HasValue && request.ResponsibleTeamMemberId.Value > 0)
        {
            var reviewer = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.ResponsibleTeamMemberId.Value && t.IsActive, cancellationToken)
                ?? throw new DomainValidationException(
                    "El responsable de reclutamiento indicado no existe o no está activo.");
            reviewerName = reviewer.FullName;
        }

        var alignment = string.IsNullOrWhiteSpace(request.AlignmentDecision)
            ? ProfileAlignmentDecisions.PendienteRevision
            : request.AlignmentDecision.Trim();

        if (!ProfileAlignmentDecisions.IsValid(alignment))
        {
            throw new DomainValidationException(
                $"El criterio de evaluación '{alignment}' no es válido.");
        }

        var actor = _actorResolver.ResolveCurrentActor();
        var historyActorLabel = BuildHonestHistoryActorLabel(actor, reviewerName);
        var todayCrStr = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).ToString("yyyy-MM-dd");

        var composedSkillsEval = ComposeSkillsEvaluation(
            request.SkillsEvaluation,
            alignment,
            reviewerName,
            alignment != ProfileAlignmentDecisions.PendienteRevision || !string.IsNullOrWhiteSpace(request.SkillsEvaluation)
                ? todayCrStr
                : null);

        var isSynthetic = request.IsSyntheticData || vacancy.IsSyntheticData || candidate.IsSyntheticData;
        var auditEntityKey = $"{vacancy.JobCode}:{candidate.CandidateCode}";

        var createdAppId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nowUtc = DateTime.UtcNow;
                var app = new JobApplication
                {
                    JobPositionId = vacancy.Id,
                    CandidateId = candidate.Id,
                    CurrentSelectionStageId = initialStage.Id,
                    Status = JobApplicationStatuses.Postulado,
                    ApplicationDateUtc = nowUtc,
                    ExperienceNotes = TruncateOrNull(request.ExperienceNotes, 1000),
                    SkillsEvaluation = composedSkillsEval,
                    Observations = TruncateOrNull(request.Observations, 2000),
                    IsSyntheticData = isSynthetic,
                    CreatedAtUtc = nowUtc
                };

                _dbContext.JobApplications.Add(app);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var initialHistory = new JobApplicationHistory
                {
                    JobApplicationId = app.Id,
                    SelectionStageId = initialStage.Id,
                    PreviousStatus = null,
                    NewStatus = JobApplicationStatuses.Postulado,
                    ChangedByActor = historyActorLabel,
                    Notes = NullIfWhiteSpace(request.Observations) ?? "Postulación inicial asociada a la vacante.",
                    IsSyntheticData = isSynthetic,
                    ChangedAtUtc = nowUtc
                };

                _dbContext.JobApplicationHistories.Add(initialHistory);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var details =
                    $"Asociación de candidato {candidate.CandidateCode} ('{candidate.FullName}') a vacante {vacancy.JobCode} " +
                    $"('{vacancy.Title}', cliente {vacancy.Client.Name}) en etapa inicial '{initialStage.StageName}'.";

                return (app.Id, auditEntityKey, details);
            },
            module: AuditModuleApplications,
            entityName: nameof(JobApplication),
            action: "ApplicationCreated",
            isSyntheticData: isSynthetic,
            cancellationToken: cancellationToken);

        return await GetApplicationDetailAsync(createdAppId, cancellationToken);
    }

    public async Task<ApplicationItemDto> TransitionApplicationStageAsync(
        long applicationId,
        TransitionApplicationStageRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var application = await _dbContext.JobApplications
            .Include(a => a.JobPosition)
            .Include(a => a.Candidate)
            .Include(a => a.Histories)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la postulación #{applicationId}.");

        if (application.JobPosition != null &&
            JobPositionStatuses.IsClosedOrCancelled(application.JobPosition.Status))
        {
            throw new DomainConflictException(
                $"La vacante {application.JobPosition.JobCode} se encuentra '{VacancyManagementService.GetStatusDisplayName(application.JobPosition.Status)}'. No se pueden avanzar etapas de postulación mientras la vacante esté cerrada o cancelada.");
        }

        var targetCode = CollapseSpaces(request.TargetStageCode);
        if (!JobApplicationStatuses.IsValid(targetCode))
        {
            throw new DomainValidationException(
                $"La etapa solicitada '{request.TargetStageCode}' no existe en el catálogo selection_stages.");
        }

        var targetStage = await _dbContext.SelectionStages
            .FirstOrDefaultAsync(s => s.StageCode == targetCode, cancellationToken)
            ?? throw new DomainValidationException(
                $"No se encontró configuración en selection_stages para la etapa '{targetCode}'.");

        string? coordinatorName = null;
        if (request.ResponsibleTeamMemberId.HasValue && request.ResponsibleTeamMemberId.Value > 0)
        {
            var member = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.ResponsibleTeamMemberId.Value && t.IsActive, cancellationToken)
                ?? throw new DomainValidationException(
                    "El responsable de seguimiento seleccionado no existe o no está activo.");
            coordinatorName = member.FullName;
        }

        var actor = _actorResolver.ResolveCurrentActor();
        var historyActorLabel = BuildHonestHistoryActorLabel(actor, coordinatorName);
        var previousStatus = application.Status;
        var cleanNotes = NullIfWhiteSpace(request.Notes);
        var cleanDiscardReason = NullIfWhiteSpace(request.DiscardReason);
        var auditKey = $"{application.JobPosition?.JobCode ?? $"JOB-{application.JobPositionId}"}:{application.Candidate?.CandidateCode ?? $"CAN-{application.CandidateId}"}";

        try
        {
            await _auditService.ExecuteTransactionalAsync<bool>(
                () =>
                {
                    DomainWorkflowRules.TransitionApplicationStatus(
                        application,
                        targetCode,
                        historyActorLabel,
                        notes: cleanNotes ?? (targetCode == JobApplicationStatuses.Descartado ? $"Descarte: {cleanDiscardReason}" : $"Avance a {targetStage.StageName}."),
                        discardReason: cleanDiscardReason,
                        isSynthetic: application.IsSyntheticData,
                        selectionStageId: targetStage.Id);

                    var details = targetCode == JobApplicationStatuses.Descartado
                        ? $"Cambio de etapa en postulación #{application.Id} ({auditKey}): '{previousStatus}' -> 'Descartado'. Motivo: {cleanDiscardReason}"
                        : $"Cambio de etapa en postulación #{application.Id} ({auditKey}): '{previousStatus}' -> '{targetCode}' ({targetStage.StageName}, {targetStage.ProgressPercentage}%).{(cleanNotes != null ? $" Nota: {cleanNotes}" : string.Empty)}";

                    return Task.FromResult((true, (string?)auditKey, (string?)details));
                },
                module: AuditModuleApplications,
                entityName: nameof(JobApplication),
                action: "ApplicationStageTransitioned",
                isSyntheticData: application.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetApplicationDetailAsync(applicationId, cancellationToken);
    }

    public async Task<ApplicationItemDto> EvaluateApplicationProfileAsync(
        long applicationId,
        EvaluateApplicationProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var application = await _dbContext.JobApplications
            .Include(a => a.JobPosition)
            .Include(a => a.Candidate)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la postulación #{applicationId}.");

        var decision = CollapseSpaces(request.AlignmentDecision);
        if (!ProfileAlignmentDecisions.IsValid(decision))
        {
            throw new DomainValidationException(
                $"El criterio de evaluación '{request.AlignmentDecision}' no es válido. Utilice PendienteRevision, CumpleRequisitos, CumpleParcialmente o NoCumplePerfil.");
        }

        var cleanExp = TruncateOrNull(request.ExperienceNotes, 1000);
        var cleanSkills = TruncateOrNull(request.SkillsEvaluation, 820);
        var cleanObs = TruncateOrNull(request.Observations, 2000);

        if (decision != ProfileAlignmentDecisions.PendienteRevision &&
            string.IsNullOrEmpty(cleanExp) &&
            string.IsNullOrEmpty(cleanSkills) &&
            string.IsNullOrEmpty(cleanObs))
        {
            throw new DomainValidationException(
                "Para registrar un dictamen de evaluación humana es obligatorio documentar criterios explícitos en experiencia, competencias u observaciones.");
        }

        string? reviewerName = null;
        if (request.ReviewedByTeamMemberId.HasValue && request.ReviewedByTeamMemberId.Value > 0)
        {
            var reviewer = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.ReviewedByTeamMemberId.Value && t.IsActive, cancellationToken)
                ?? throw new DomainValidationException(
                    "El responsable evaluador seleccionado no existe o no está activo.");
            reviewerName = reviewer.FullName;
        }

        var evalDateCr = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var composedSkillsEval = ComposeSkillsEvaluation(cleanSkills, decision, reviewerName, evalDateCr);
        var auditKey = $"{application.JobPosition?.JobCode ?? $"JOB-{application.JobPositionId}"}:{application.Candidate?.CandidateCode ?? $"CAN-{application.CandidateId}"}";

        await _auditService.ExecuteTransactionalAsync<bool>(
            () =>
            {
                application.ExperienceNotes = cleanExp;
                application.SkillsEvaluation = composedSkillsEval;
                application.Observations = cleanObs;
                application.UpdatedAtUtc = DateTime.UtcNow;

                var details =
                    $"Evaluación manual de perfil sobre postulación #{application.Id} ({auditKey}): " +
                    $"criterio '{GetAlignmentDecisionDisplayName(decision)}'" +
                    (reviewerName != null ? $", revisor operativo {reviewerName}." : ".");

                return Task.FromResult((true, (string?)auditKey, (string?)details));
            },
            module: AuditModuleApplications,
            entityName: nameof(JobApplication),
            action: "ApplicationProfileEvaluated",
            isSyntheticData: application.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetApplicationDetailAsync(applicationId, cancellationToken);
    }

    public static string GetAlignmentDecisionDisplayName(string code) => code switch
    {
        ProfileAlignmentDecisions.PendienteRevision => "Pendiente de revisión",
        ProfileAlignmentDecisions.CumpleRequisitos => "Cumple con los requisitos",
        ProfileAlignmentDecisions.CumpleParcialmente => "Cumple parcialmente",
        ProfileAlignmentDecisions.NoCumplePerfil => "No cumple requisitos esenciales",
        _ => "Pendiente de revisión"
    };

    public static (string? CleanExperience, string? EducationSummary) ParseExperienceAndEducation(string? rawExperience)
    {
        if (string.IsNullOrWhiteSpace(rawExperience))
        {
            return (null, null);
        }

        string? education = null;
        var cleanLines = new List<string>();
        var lines = rawExperience.Replace("\r\n", "\n").Split('\n');

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line.StartsWith(EduMarkerPrefix, StringComparison.Ordinal) && line.EndsWith(']'))
            {
                var inner = line[EduMarkerPrefix.Length..^1].Trim();
                if (!string.IsNullOrEmpty(inner))
                {
                    education = inner;
                }
                continue;
            }

            cleanLines.Add(line);
        }

        var cleanExp = string.Join("\n", cleanLines).Trim();
        return (string.IsNullOrEmpty(cleanExp) ? null : cleanExp, education);
    }

    public static ParsedSkillsEvaluationMetadata ParseSkillsEvaluationMetadata(string? rawSkillsEval)
    {
        if (string.IsNullOrWhiteSpace(rawSkillsEval))
        {
            return new ParsedSkillsEvaluationMetadata(
                null,
                ProfileAlignmentDecisions.PendienteRevision,
                null,
                null);
        }

        var decision = ProfileAlignmentDecisions.PendienteRevision;
        string? reviewer = null;
        string? dateStr = null;
        var cleanLines = new List<string>();

        var lines = rawSkillsEval.Replace("\r\n", "\n").Split('\n');
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line.StartsWith(EvalMarkerPrefix, StringComparison.Ordinal) && line.EndsWith(']'))
            {
                var inner = line[EvalMarkerPrefix.Length..^1];
                var parts = inner.Split('|', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 0 && ProfileAlignmentDecisions.IsValid(parts[0].Trim()))
                {
                    decision = parts[0].Trim();
                }
                foreach (var part in parts.Skip(1))
                {
                    if (part.StartsWith("Por:", StringComparison.Ordinal))
                    {
                        var val = part[4..].Trim();
                        if (!string.IsNullOrEmpty(val)) reviewer = val;
                    }
                    else if (part.StartsWith("Fecha:", StringComparison.Ordinal))
                    {
                        var val = part[6..].Trim();
                        if (!string.IsNullOrEmpty(val)) dateStr = val;
                    }
                }
                continue;
            }

            cleanLines.Add(line);
        }

        var cleanText = string.Join("\n", cleanLines).Trim();
        return new ParsedSkillsEvaluationMetadata(
            string.IsNullOrEmpty(cleanText) ? null : cleanText,
            decision,
            reviewer,
            dateStr);
    }

    public static IReadOnlyList<ApplicationStageHistoryItemDto> MapStageHistories(IEnumerable<JobApplicationHistory> histories)
    {
        return histories
            .OrderByDescending(h => h.ChangedAtUtc)
            .ThenByDescending(h => h.Id)
            .Select(h => new ApplicationStageHistoryItemDto
            {
                Id = h.Id,
                SelectionStageId = h.SelectionStageId,
                StageName = h.SelectionStage?.StageName ?? VacancyManagementService.GetApplicationStatusDisplayName(h.NewStatus),
                PreviousStatus = h.PreviousStatus,
                PreviousStatusDisplayName = string.IsNullOrEmpty(h.PreviousStatus)
                    ? null
                    : VacancyManagementService.GetApplicationStatusDisplayName(h.PreviousStatus),
                NewStatus = h.NewStatus,
                NewStatusDisplayName = VacancyManagementService.GetApplicationStatusDisplayName(h.NewStatus),
                ChangedByActor = h.ChangedByActor,
                Notes = h.Notes,
                ChangedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(h.ChangedAtUtc),
                IsSyntheticData = h.IsSyntheticData
            })
            .ToList();
    }

    private IQueryable<JobApplication> BuildApplicationsQuery()
    {
        return _dbContext.JobApplications
            .Include(a => a.JobPosition!)
                .ThenInclude(j => j.Client)
            .Include(a => a.JobPosition!)
                .ThenInclude(j => j.Service)
            .Include(a => a.JobPosition!)
                .ThenInclude(j => j.ResponsibleTeamMember)
            .Include(a => a.Candidate)
            .Include(a => a.CurrentSelectionStage)
            .Include(a => a.Histories)
                .ThenInclude(h => h.SelectionStage)
            .Include(a => a.Interviews)
            .Include(a => a.ClientDecision);
    }

    private static CandidateListItemDto MapCandidateToListItemDto(Candidate c)
    {
        var parsedExp = ParseExperienceAndEducation(c.ExperienceSummary);
        var skillsList = string.IsNullOrWhiteSpace(c.Skills)
            ? Array.Empty<string>()
            : c.Skills
                .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToArray();

        var activeApps = c.Applications.Count(a => !JobApplicationStatuses.IsTerminal(a.Status));
        var highestPct = c.Applications
            .Where(a => a.Status != JobApplicationStatuses.Descartado)
            .Select(a => a.Status == JobApplicationStatuses.Contratado
                ? 100
                : (a.CurrentSelectionStage?.ProgressPercentage ?? 0))
            .DefaultIfEmpty(0)
            .Max();

        var latestApp = c.Applications
            .OrderByDescending(a => a.UpdatedAtUtc ?? a.ApplicationDateUtc)
            .ThenByDescending(a => a.Id)
            .FirstOrDefault();

        var appliedCodes = c.Applications
            .Where(a => a.JobPosition != null)
            .Select(a => a.JobPosition!.JobCode)
            .Distinct()
            .ToArray();

        return new CandidateListItemDto
        {
            Id = c.Id,
            CandidateCode = c.CandidateCode,
            FullName = c.FullName,
            Email = c.Email,
            Phone = c.Phone,
            Location = c.Location,
            Headline = c.Headline,
            Skills = c.Skills,
            SkillsList = skillsList,
            ExperienceSummary = parsedExp.CleanExperience,
            EducationSummary = parsedExp.EducationSummary,
            ExpectedSalary = c.ExpectedSalary,
            ExpectedSalaryCurrency = c.ExpectedSalaryCurrency,
            IsAvailable = c.IsAvailable,
            AvailabilityDisplayName = c.IsAvailable ? "Disponible" : "No disponible",
            TotalApplicationsCount = c.Applications.Count,
            ActiveApplicationsCount = activeApps,
            HighestProgressPercentage = highestPct,
            LatestStageDisplayName = latestApp != null
                ? (latestApp.CurrentSelectionStage?.StageName ?? VacancyManagementService.GetApplicationStatusDisplayName(latestApp.Status))
                : null,
            AppliedJobCodes = appliedCodes,
            IsBaselineBti29 = c.CandidateCode.StartsWith("CAN-DEMO-", StringComparison.OrdinalIgnoreCase),
            IsSyntheticData = c.IsSyntheticData,
            CreatedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(c.CreatedAtUtc),
            UpdatedAtCostaRica = c.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(c.UpdatedAtUtc.Value)
                : null
        };
    }

    private static ApplicationItemDto MapApplicationToDto(JobApplication a)
    {
        var job = a.JobPosition;
        var cand = a.Candidate;
        var parsedJobReq = VacancyManagementService.ParseRequirementsAndNotes(job?.Requirements);
        var evalMeta = ParseSkillsEvaluationMetadata(a.SkillsEvaluation);

        var jobClosedOrCancelled = job != null && JobPositionStatuses.IsClosedOrCancelled(job.Status);
        var allowedNext = jobClosedOrCancelled
            ? Array.Empty<string>()
            : DomainWorkflowRules.GetAllowedNextApplicationStages(a.Status);

        var isBaseline =
            (job?.JobCode.StartsWith("VAC-DEMO-", StringComparison.OrdinalIgnoreCase) ?? false) &&
            (cand?.CandidateCode.StartsWith("CAN-DEMO-", StringComparison.OrdinalIgnoreCase) ?? false) &&
            a.Id <= 15;

        return new ApplicationItemDto
        {
            Id = a.Id,
            JobPositionId = a.JobPositionId,
            JobCode = job?.JobCode ?? string.Empty,
            JobTitle = job?.Title ?? string.Empty,
            JobStatus = job?.Status ?? string.Empty,
            JobStatusDisplayName = job != null ? VacancyManagementService.GetStatusDisplayName(job.Status) : string.Empty,
            JobPriority = job?.Priority ?? string.Empty,
            JobPriorityDisplayName = job != null ? VacancyManagementService.GetPriorityDisplayName(job.Priority) : string.Empty,
            JobLocation = job?.Location ?? string.Empty,
            JobRequirements = parsedJobReq.CleanRequirements,
            JobSalaryMin = job?.SalaryMin,
            JobSalaryMax = job?.SalaryMax,
            JobCurrency = job?.Currency ?? CurrencyCodes.CRC,
            JobResponsibleName = job?.ResponsibleTeamMember?.FullName ?? job?.ResponsibleName ?? string.Empty,
            ClientId = job?.ClientId ?? 0,
            ClientCode = job?.Client?.ClientCode ?? string.Empty,
            ClientName = job?.Client?.Name ?? string.Empty,
            ServiceId = job?.ServiceId,
            ServiceCode = job?.Service?.ServiceCode,
            CandidateId = a.CandidateId,
            CandidateCode = cand?.CandidateCode ?? $"CAN-{a.CandidateId}",
            CandidateFullName = cand?.FullName ?? string.Empty,
            CandidateEmail = cand?.Email ?? string.Empty,
            CandidatePhone = cand?.Phone,
            CandidateLocation = cand?.Location ?? string.Empty,
            CandidateHeadline = cand?.Headline,
            CandidateSkills = cand?.Skills,
            CandidateExpectedSalary = cand?.ExpectedSalary,
            CandidateExpectedSalaryCurrency = cand?.ExpectedSalaryCurrency ?? CurrencyCodes.CRC,
            CandidateIsAvailable = cand?.IsAvailable ?? true,
            CurrentSelectionStageId = a.CurrentSelectionStageId,
            Status = a.Status,
            StatusDisplayName = VacancyManagementService.GetApplicationStatusDisplayName(a.Status),
            StageCode = a.CurrentSelectionStage?.StageCode ?? a.Status,
            StageName = a.CurrentSelectionStage?.StageName ?? VacancyManagementService.GetApplicationStatusDisplayName(a.Status),
            StageSequenceOrder = a.CurrentSelectionStage?.SequenceOrder ?? 0,
            StageProgressPercentage = a.CurrentSelectionStage?.ProgressPercentage ?? 0,
            IsTerminalStage = JobApplicationStatuses.IsTerminal(a.Status),
            AllowedNextStageCodes = allowedNext,
            ApplicationDateUtc = a.ApplicationDateUtc,
            ApplicationDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(a.ApplicationDateUtc),
            AlignmentDecision = evalMeta.AlignmentDecision,
            AlignmentDecisionDisplayName = GetAlignmentDecisionDisplayName(evalMeta.AlignmentDecision),
            ReviewedByName = evalMeta.ReviewedByName,
            ReviewedAtDate = evalMeta.ReviewedAtDate,
            ExperienceNotes = a.ExperienceNotes,
            SkillsEvaluation = evalMeta.CleanSkillsEvaluation,
            Observations = a.Observations,
            DiscardReason = a.DiscardReason,
            InterviewsCount = a.Interviews.Count,
            Interviews = InterviewManagementService.MapInterviewsToBriefSummaries(a.Interviews),
            ClientDecision = ClientDecisionManagementService.MapDecisionToBriefSummary(a.ClientDecision, DateTime.UtcNow),
            IsBaselineBti29 = isBaseline,
            IsSyntheticData = a.IsSyntheticData,
            UpdatedAtCostaRica = a.UpdatedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaIso(a.UpdatedAtUtc.Value)
                : null,
            StageHistories = MapStageHistories(a.Histories)
        };
    }

    private static string? ComposeExperienceAndEducation(string? experienceSummary, string? educationSummary)
    {
        var cleanExp = NullIfWhiteSpace(experienceSummary);
        var cleanEdu = NullIfWhiteSpace(educationSummary);

        if (cleanExp is null && cleanEdu is null)
        {
            return null;
        }

        if (cleanEdu is null)
        {
            return cleanExp!.Length <= 2000 ? cleanExp : cleanExp[..2000].Trim();
        }

        var safeEdu = cleanEdu.Replace("[", "(").Replace("]", ")");
        if (safeEdu.Length > 350)
        {
            safeEdu = safeEdu[..350].Trim();
        }

        var eduTag = $"{EduMarkerPrefix}{safeEdu}]";
        if (cleanExp is null)
        {
            return eduTag;
        }

        var maxExpLen = Math.Max(50, 2000 - eduTag.Length - 1);
        if (cleanExp.Length > maxExpLen)
        {
            cleanExp = cleanExp[..maxExpLen].Trim();
        }

        return $"{cleanExp}\n{eduTag}";
    }

    private static string? ComposeSkillsEvaluation(
        string? cleanSkillsEval,
        string alignmentDecision,
        string? reviewerName,
        string? reviewedDateCr)
    {
        var baseText = NullIfWhiteSpace(cleanSkillsEval);
        var hasMeta =
            alignmentDecision != ProfileAlignmentDecisions.PendienteRevision ||
            !string.IsNullOrWhiteSpace(reviewerName) ||
            !string.IsNullOrWhiteSpace(reviewedDateCr);

        if (baseText is null && !hasMeta)
        {
            return null;
        }

        if (!hasMeta)
        {
            return baseText!.Length <= 1000 ? baseText : baseText[..1000].Trim();
        }

        var tagParts = new List<string> { alignmentDecision };
        if (!string.IsNullOrWhiteSpace(reviewerName))
        {
            var safeReviewer = CollapseSpaces(reviewerName).Replace("|", " ").Replace("]", ")");
            tagParts.Add($"Por:{safeReviewer}");
        }
        if (!string.IsNullOrWhiteSpace(reviewedDateCr))
        {
            tagParts.Add($"Fecha:{reviewedDateCr}");
        }

        var metaTag = $"{EvalMarkerPrefix}{string.Join("|", tagParts)}]";
        if (baseText is null)
        {
            return metaTag;
        }

        var maxBaseLen = Math.Max(40, 1000 - metaTag.Length - 1);
        if (baseText.Length > maxBaseLen)
        {
            baseText = baseText[..maxBaseLen].Trim();
        }

        return $"{baseText}\n{metaTag}";
    }

    private static string BuildHonestHistoryActorLabel(ActorDescriptor actor, string? coordinatorName)
    {
        var baseActor = string.IsNullOrWhiteSpace(actor.ActorIdentifier)
            ? "Operador Local (Sesión Sin Autenticar)"
            : actor.ActorIdentifier.Trim();

        if (string.IsNullOrWhiteSpace(coordinatorName))
        {
            return baseActor.Length <= 200 ? baseActor : baseActor[..200];
        }

        var combined = $"{baseActor} · Coord: {coordinatorName.Trim()}";
        return combined.Length <= 200 ? combined : combined[..200];
    }

    private static string ValidateAndNormalizeEmail(string? rawEmail)
    {
        var clean = CollapseSpaces(rawEmail).ToLowerInvariant();
        if (string.IsNullOrEmpty(clean) || clean.Length > 150 || !new EmailAddressAttribute().IsValid(clean))
        {
            throw new DomainValidationException(
                "Debe ingresar un correo electrónico válido para el candidato (máximo 150 caracteres).");
        }
        return clean;
    }

    private static string ValidateExpectedSalary(decimal? salary, string? currency)
    {
        var cleanCurrency = string.IsNullOrWhiteSpace(currency)
            ? CurrencyCodes.CRC
            : currency.Trim().ToUpperInvariant();

        if (!CurrencyCodes.IsValid(cleanCurrency))
        {
            throw new DomainValidationException(
                $"La moneda '{currency}' no está soportada. Utilice CRC o USD.");
        }

        if (salary.HasValue && salary.Value < 0m)
        {
            throw new DomainValidationException(
                "La expectativa salarial no puede ser un monto negativo.");
        }

        return cleanCurrency;
    }

    private async Task<string> GenerateNextCandidateCodeAsync(CancellationToken cancellationToken)
    {
        var existingCodes = await _dbContext.Candidates
            .AsNoTracking()
            .Select(c => c.CandidateCode)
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
            var candidate = $"CAN-2026-{nextSeq:D3}";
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

    private static string? TruncateOrNull(string? input, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }
        var trimmed = input.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength].Trim();
    }
}
