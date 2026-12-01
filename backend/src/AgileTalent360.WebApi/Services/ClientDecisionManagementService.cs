using System.Globalization;
using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.ClientDecisions;
using AgileTalent360.WebApi.DTOs.Interviews;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed record ParsedClientDecisionMetadata(
    string? CleanObservations,
    DateTime? PresentedAtUtc,
    long? CoordinatorTeamMemberId,
    string? CoordinatorName,
    string? PresentationChannel,
    string? PresentationSummary,
    string? SubOutcomeCode,
    string? ResponseChannel,
    string? ResponseRecordedByName,
    string? NextAction);

public sealed record ParsedFollowUpLogMetadata(
    string CleanNotes,
    string ActionTypeCode,
    DateTime? OccurredAtUtc,
    string? ResponsibleName,
    string? ChannelCode,
    string? ClientContactName,
    string? PreviousDeadlineIso,
    string? NewDeadlineIso);

public interface IClientDecisionManagementService
{
    Task<ClientDecisionFormCatalogsDto> GetCatalogsAsync(CancellationToken cancellationToken = default);

    Task<ClientDecisionsListResponseDto> GetClientDecisionsAsync(
        string? search = null,
        long? clientId = null,
        long? jobPositionId = null,
        long? candidateId = null,
        long? jobApplicationId = null,
        string? responsible = null,
        string? status = null,
        string? quickView = null,
        DateTime? presentedFrom = null,
        DateTime? presentedTo = null,
        string? sortBy = null,
        int? dueSoonHours = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<ClientDecisionDetailDto> GetClientDecisionDetailAsync(
        long id,
        int? dueSoonHours = null,
        CancellationToken cancellationToken = default);

    Task<ClientDecisionDetailDto> PresentFinalistAsync(
        PresentFinalistRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ClientDecisionDetailDto> RecordClientDecisionAsync(
        long id,
        RecordClientDecisionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ClientDecisionDetailDto> UpdateDecisionDeadlineAsync(
        long id,
        UpdateClientDecisionDeadlineRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ClientDecisionDetailDto> RecordFollowUpActionAsync(
        long id,
        RecordClientFollowUpRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed class ClientDecisionManagementService : IClientDecisionManagementService
{
    private const string AuditModuleName = "Reclutamiento - Decisiones Cliente y BPM";
    private const string AuditEntityName = "ClientDecision";

    private static readonly Regex DecisionMetaRegex = new(
        @"\s*\[CtrlDec:(?<payload>[^\]]*)\]\s*$",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex FollowUpMetaRegex = new(
        @"\s*\[SegMeta:(?<payload>[^\]]*)\]\s*$",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _configuration;

    public ClientDecisionManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _configuration = configuration;
    }

    public static string FormatDecisionCode(long id) => $"DEC-{id:D4}";

    public static bool IsBaselineBti29Decision(ClientDecision decision) =>
        decision.Id == 1 && decision.IsSyntheticData;

    public static string GetOutcomeDisplayName(string outcomeCode) => outcomeCode switch
    {
        ClientDecisionOutcomeCodes.Pendiente => "Pendiente de respuesta",
        ClientDecisionOutcomeCodes.Aceptado => "Aprobado / seleccionado por cliente",
        ClientDecisionOutcomeCodes.Rechazado => "Rechazado por cliente",
        ClientDecisionOutcomeCodes.SolicitaInformacion => "En espera — Solicita información adicional",
        ClientDecisionOutcomeCodes.SolicitaEvaluacion => "En espera — Solicita otra evaluación",
        ClientDecisionOutcomeCodes.EnEspera => "En espera de definición del cliente",
        ClientDecisionOutcomeCodes.CanceladoRetirado => "Cancelado o retirado del proceso",
        _ => outcomeCode
    };

    public static string GetChannelDisplayName(string? channelCode) => channelCode switch
    {
        ClientCommunicationChannels.InformeEjecutivoCorreo => "Informe ejecutivo por correo",
        ClientCommunicationChannels.ReunionVirtual => "Reunión virtual con cliente",
        ClientCommunicationChannels.ReunionPresencial => "Reunión presencial ejecutiva",
        ClientCommunicationChannels.PortalCorporativoCliente => "Portal corporativo del cliente",
        ClientCommunicationChannels.LlamadaEjecutiva => "Llamada ejecutiva / telefónica",
        ClientCommunicationChannels.OficioFormal => "Comunicado u oficio formal",
        null or "" => "Informe ejecutivo por correo",
        _ => channelCode
    };

    public static string GetFollowUpTypeDisplayName(string actionTypeCode) => actionTypeCode switch
    {
        ClientFollowUpActionTypes.ContactoCliente => "Contacto con el cliente",
        ClientFollowUpActionTypes.RecordatorioRealizado => "Recordatorio de plazo realizado",
        ClientFollowUpActionTypes.SolicitudInformacion => "Atención a solicitud de información",
        ClientFollowUpActionTypes.NuevaFechaCompromiso => "Actualización de fecha compromiso",
        ClientFollowUpActionTypes.ObservacionSeguimiento => "Observación interna de seguimiento",
        ClientFollowUpActionTypes.RespuestaRecibida => "Respuesta comunicada por el cliente",
        "PresentacionFinalista" => "Presentación formal del finalista al cliente",
        "RectificacionAuditada" => "Rectificación formal auditada de decisión",
        _ => actionTypeCode
    };

    public static string GetSlaAlertDisplayName(string alertCode) => alertCode switch
    {
        ClientDecisionSlaAlertStates.EnPlazo => "En plazo",
        ClientDecisionSlaAlertStates.ProximoAVencer => "Próximo a vencer",
        ClientDecisionSlaAlertStates.Vencido => "Vencido",
        ClientDecisionSlaAlertStates.RespondidoEnPlazo => "Respondido dentro del plazo",
        ClientDecisionSlaAlertStates.RespondidoFueraDePlazo => "Respondido fuera del plazo",
        ClientDecisionSlaAlertStates.CerradoSinRespuesta => "Cerrado sin fallo del cliente",
        _ => alertCode
    };

    public static string GetAuditActionDisplayName(string action) => action switch
    {
        "FinalistPresentedToClient" => "Presentación de finalista al cliente",
        "ClientDecisionRecorded" => "Decisión formal del cliente registrada",
        "ClientDecisionCorrected" => "Rectificación auditada de decisión del cliente",
        "ClientDecisionDeadlineUpdated" => "Actualización de fecha compromiso",
        "ClientFollowUpRecorded" => "Acción de seguimiento con el cliente",
        _ => action
    };

    public static ParsedClientDecisionMetadata ParseObservationsMetadata(string? rawObservations)
    {
        if (string.IsNullOrWhiteSpace(rawObservations))
        {
            return new ParsedClientDecisionMetadata(
                null, null, null, null, null, null, null, null, null, null);
        }

        var match = DecisionMetaRegex.Match(rawObservations);
        if (!match.Success)
        {
            return new ParsedClientDecisionMetadata(
                rawObservations.Trim(),
                null, null, null, null, null, null, null, null, null);
        }

        var cleanText = rawObservations[..match.Index].Trim();
        var payload = match.Groups["payload"].Value;
        var map = ParsePipeKeyValues(payload);

        DateTime? presentedUtc = null;
        if (map.TryGetValue("PresUtc", out var presRaw) &&
            DateTime.TryParse(presRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsedPres))
        {
            presentedUtc = CostaRicaTimeHelper.EnsureUtc(parsedPres);
        }

        long? coordId = null;
        if (map.TryGetValue("CoordId", out var coordIdRaw) && long.TryParse(coordIdRaw, out var parsedCoordId))
        {
            coordId = parsedCoordId;
        }

        return new ParsedClientDecisionMetadata(
            CleanObservations: string.IsNullOrWhiteSpace(cleanText) ? null : cleanText,
            PresentedAtUtc: presentedUtc,
            CoordinatorTeamMemberId: coordId,
            CoordinatorName: GetMapValue(map, "Coord"),
            PresentationChannel: GetMapValue(map, "MedioPres"),
            PresentationSummary: GetMapValue(map, "Resumen"),
            SubOutcomeCode: GetMapValue(map, "SubEstado"),
            ResponseChannel: GetMapValue(map, "MedioResp"),
            ResponseRecordedByName: GetMapValue(map, "RegResp"),
            NextAction: GetMapValue(map, "ProxPaso"));
    }

    public static string ComposeObservationsMetadata(
        string? cleanObservations,
        DateTime presentedAtUtc,
        long? coordinatorTeamMemberId,
        string? coordinatorName,
        string? presentationChannel,
        string? presentationSummary,
        string? subOutcomeCode,
        string? responseChannel,
        string? responseRecordedByName,
        string? nextAction)
    {
        var pairs = new List<string>
        {
            $"PresUtc={CostaRicaTimeHelper.EnsureUtc(presentedAtUtc):O}"
        };

        if (coordinatorTeamMemberId.HasValue)
        {
            pairs.Add($"CoordId={coordinatorTeamMemberId.Value}");
        }

        AppendPair(pairs, "Coord", coordinatorName, 110);
        AppendPair(pairs, "MedioPres", presentationChannel, 45);
        AppendPair(pairs, "Resumen", presentationSummary, 340);
        AppendPair(pairs, "SubEstado", subOutcomeCode, 40);
        AppendPair(pairs, "MedioResp", responseChannel, 45);
        AppendPair(pairs, "RegResp", responseRecordedByName, 110);
        AppendPair(pairs, "ProxPaso", nextAction, 200);

        var metaSuffix = $"[CtrlDec:{string.Join("|", pairs)}]";
        var clean = string.IsNullOrWhiteSpace(cleanObservations) ? string.Empty : cleanObservations.Trim();

        const int maxColumnLength = 1990;
        if (string.IsNullOrEmpty(clean))
        {
            return metaSuffix.Length <= maxColumnLength ? metaSuffix : metaSuffix[..maxColumnLength];
        }

        var maxCleanLength = Math.Max(40, maxColumnLength - metaSuffix.Length - 2);
        if (clean.Length > maxCleanLength)
        {
            clean = clean[..(maxCleanLength - 3)].TrimEnd() + "...";
        }

        return $"{clean}\n{metaSuffix}";
    }

    public static ClientDecisionBriefSummaryDto? MapDecisionToBriefSummary(
        ClientDecision? decision,
        DateTime? nowUtcOverride = null,
        int dueSoonThresholdHours = AcademicBpmBenchmarks.DefaultDueSoonThresholdHours)
    {
        if (decision is null)
        {
            return null;
        }

        var nowUtc = CostaRicaTimeHelper.EnsureUtc(nowUtcOverride ?? DateTime.UtcNow);
        var parsed = ParseObservationsMetadata(decision.Observations);
        var presentedUtc = parsed.PresentedAtUtc ?? CostaRicaTimeHelper.EnsureUtc(decision.CreatedAtUtc);
        var outcomeCode = ResolveOutcomeCode(decision.DecisionStatus, parsed.SubOutcomeCode);
        var isDefinitive = ClientDecisionOutcomeCodes.IsDefinitive(outcomeCode);
        var isClosed = ClientDecisionOutcomeCodes.IsAdministrativelyClosed(outcomeCode);
        var isPending = !isDefinitive && !isClosed;

        var sla = ComputeSlaState(
            decision,
            outcomeCode,
            nowUtc,
            dueSoonThresholdHours);

        var coherence = DomainWorkflowRules.EvaluateClientDecisionTemporalCoherence(
            decision,
            presentedUtc,
            decision.JobApplication?.ApplicationDateUtc,
            IsBaselineBti29Decision(decision));

        int? observedMinutes = null;
        if (!coherence.IsExcludedFromBpmMetrics)
        {
            if (decision.DecisionDateUtc.HasValue && (isDefinitive || !isPending))
            {
                observedMinutes = Math.Max(0, (int)Math.Round((CostaRicaTimeHelper.EnsureUtc(decision.DecisionDateUtc.Value) - presentedUtc).TotalMinutes));
            }
            else if (isPending && nowUtc >= presentedUtc)
            {
                observedMinutes = (int)Math.Round((nowUtc - presentedUtc).TotalMinutes);
            }
        }

        var coordinator = !string.IsNullOrWhiteSpace(parsed.CoordinatorName)
            ? parsed.CoordinatorName
            : decision.JobApplication?.JobPosition?.ResponsibleTeamMember?.FullName
              ?? decision.JobApplication?.JobPosition?.ResponsibleName
              ?? "Coordinación de Reclutamiento";

        var nextAction = !string.IsNullOrWhiteSpace(parsed.NextAction)
            ? parsed.NextAction
            : BuildDefaultNextAction(outcomeCode, sla.SlaAlertCode);

        return new ClientDecisionBriefSummaryDto
        {
            Id = decision.Id,
            DecisionCode = FormatDecisionCode(decision.Id),
            JobApplicationId = decision.JobApplicationId,
            DatabaseStatus = decision.DecisionStatus,
            OutcomeCode = outcomeCode,
            OutcomeDisplayName = GetOutcomeDisplayName(outcomeCode),
            IsDefinitive = isDefinitive,
            IsPendingResponse = isPending,
            IsOverdue = sla.IsOverdue,
            SlaAlertCode = sla.SlaAlertCode,
            SlaAlertDisplayName = GetSlaAlertDisplayName(sla.SlaAlertCode),
            PresentedAtUtc = presentedUtc,
            PresentedAtSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(presentedUtc),
            DecisionDeadlineUtc = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDeadlineUtc),
            DecisionDeadlineSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(decision.DecisionDeadlineUtc),
            DecisionDateUtc = decision.DecisionDateUtc.HasValue ? CostaRicaTimeHelper.EnsureUtc(decision.DecisionDateUtc.Value) : null,
            DecisionDateSpanish = decision.DecisionDateUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(decision.DecisionDateUtc.Value) : null,
            DecidedByContact = decision.DecidedByContact,
            CoordinatorName = coordinator,
            ObservedWaitMinutes = observedMinutes,
            NextActionSummary = nextAction
        };
    }

    public async Task<ClientDecisionFormCatalogsDto> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var defaultDueSoonHours = ResolveDueSoonThresholdHours(null);

        var teamMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .Select(t => new ClientDecisionTeamMemberOptionDto
            {
                Id = t.Id,
                MemberCode = t.MemberCode,
                FullName = t.FullName,
                RoleTitle = t.RoleTitle,
                Department = t.Department
            })
            .ToListAsync(cancellationToken);

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .Include(c => c.Contacts)
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new ClientDecisionClientOptionDto
            {
                Id = c.Id,
                ClientCode = c.ClientCode,
                Name = c.Name,
                Industry = c.Industry,
                Contacts = c.Contacts
                    .Where(ct => ct.IsActive)
                    .OrderByDescending(ct => ct.IsPrimary)
                    .ThenBy(ct => ct.FullName)
                    .Select(ct => new ClientContactOptionDto
                    {
                        Id = ct.Id,
                        FullName = ct.FullName,
                        JobTitle = ct.JobTitle,
                        Email = ct.Email,
                        IsPrimary = ct.IsPrimary
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var vacancies = await _dbContext.JobPositions
            .AsNoTracking()
            .Include(j => j.Client)
            .Include(j => j.ResponsibleTeamMember)
            .OrderByDescending(j => j.OpenedAtUtc)
            .Select(j => new ClientDecisionVacancyOptionDto
            {
                Id = j.Id,
                PositionCode = j.JobCode,
                Title = j.Title,
                Status = j.Status,
                StatusDisplayName = VacancyManagementService.GetStatusDisplayName(j.Status),
                ClientId = j.ClientId,
                ClientCode = j.Client != null ? j.Client.ClientCode : string.Empty,
                ClientName = j.Client != null ? j.Client.Name : string.Empty,
                ResponsibleName = j.ResponsibleTeamMember != null
                    ? j.ResponsibleTeamMember.FullName
                    : (j.ResponsibleName ?? "Sin asignar")
            })
            .ToListAsync(cancellationToken);

        var candidates = await _dbContext.Candidates
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new ClientDecisionCandidateOptionDto
            {
                Id = c.Id,
                CandidateCode = c.CandidateCode,
                FullName = c.FullName,
                Headline = c.Headline
            })
            .ToListAsync(cancellationToken);

        var applications = await _dbContext.JobApplications
            .AsNoTracking()
            .Include(a => a.Candidate)
            .Include(a => a.CurrentSelectionStage)
            .Include(a => a.ClientDecision)
            .Include(a => a.Interviews)
            .Include(a => a.Histories)
            .Include(a => a.JobPosition)
                .ThenInclude(j => j!.Client)
            .Where(a => a.Candidate != null && a.JobPosition != null)
            .OrderByDescending(a => a.Id)
            .ToListAsync(cancellationToken);

        var presentableOptions = applications.Select(app =>
        {
            var parsedAppEval = CandidateAndApplicationService.ParseSkillsEvaluationMetadata(app.SkillsEvaluation);
            var completedInterviews = app.Interviews
                .Where(iv => iv.Status == InterviewStatuses.Completada && iv.ResultOutcome != InterviewOutcomes.AusenciaCandidato)
                .ToList();

            var filterAtUtc = app.Histories
                .Where(h => h.NewStatus == JobApplicationStatuses.FiltroCurricular)
                .OrderBy(h => h.ChangedAtUtc)
                .Select(h => (DateTime?)h.ChangedAtUtc)
                .FirstOrDefault();

            var validCompletedInterviews = completedInterviews
                .Where(iv => !DomainWorkflowRules.EvaluateInterviewTemporalCoherence(
                    iv,
                    iv.Id > 0 && iv.Id <= 2 && iv.IsSyntheticData,
                    filterAtUtc).IsExcludedFromBpmMetrics)
                .OrderByDescending(iv => iv.CompletedAtUtc)
                .ToList();

            var hasExcludedAnomaly = completedInterviews.Count > validCompletedInterviews.Count;
            var latestValid = validCompletedInterviews.FirstOrDefault();

            var isVacancyOpen = app.JobPosition!.Status is JobPositionStatuses.Activa or JobPositionStatuses.EnEvaluacion;
            var isDirectlyEligible = isVacancyOpen &&
                                     app.ClientDecision == null &&
                                     DomainWorkflowRules.IsDirectlyEligibleForFinalistPresentation(app.Status);

            var canPromote = isVacancyOpen &&
                             app.ClientDecision == null &&
                             DomainWorkflowRules.CanExplicitlyPromoteToFinalistStage(app.Status);

            var isBaselineApp =
                app.JobPosition.JobCode.StartsWith("VAC-DEMO-", StringComparison.OrdinalIgnoreCase) &&
                app.Candidate!.CandidateCode.StartsWith("CAN-DEMO-", StringComparison.OrdinalIgnoreCase) &&
                app.Id <= 15;

            return new PresentableApplicationOptionDto
            {
                JobApplicationId = app.Id,
                CandidateId = app.CandidateId,
                CandidateCode = app.Candidate!.CandidateCode,
                CandidateName = app.Candidate.FullName,
                CandidateHeadline = app.Candidate.Headline,
                JobPositionId = app.JobPositionId,
                PositionCode = app.JobPosition.JobCode,
                PositionTitle = app.JobPosition.Title,
                PositionStatus = app.JobPosition.Status,
                ClientId = app.JobPosition.ClientId,
                ClientCode = app.JobPosition.Client?.ClientCode ?? string.Empty,
                ClientName = app.JobPosition.Client?.Name ?? string.Empty,
                ApplicationStatus = app.Status,
                StageDisplayName = app.CurrentSelectionStage?.StageName ?? VacancyManagementService.GetApplicationStatusDisplayName(app.Status),
                StageProgressPercentage = app.CurrentSelectionStage?.ProgressPercentage ?? 0,
                AlignmentDecision = parsedAppEval.AlignmentDecision,
                AlignmentDecisionDisplayName = CandidateAndApplicationService.GetAlignmentDecisionDisplayName(parsedAppEval.AlignmentDecision),
                IsDirectlyEligibleForPresentation = isDirectlyEligible,
                CanExplicitlyPromoteToFinalistStage = canPromote,
                AlreadyHasClientDecision = app.ClientDecision != null,
                ExistingClientDecisionId = app.ClientDecision?.Id,
                ExistingClientDecisionCode = app.ClientDecision != null ? FormatDecisionCode(app.ClientDecision.Id) : null,
                CompletedInterviewsCount = completedInterviews.Count,
                FavorableInterviewsCount = validCompletedInterviews.Count(iv =>
                    iv.ResultOutcome is InterviewOutcomes.Favorable or InterviewOutcomes.FavorableConObservaciones),
                LatestValidInterviewRecommendation = latestValid != null
                    ? $"INT-{latestValid.Id:D4}: {InterviewManagementService.GetStatusDisplayName(latestValid.Status, latestValid.ResultOutcome)}"
                    : null,
                LatestValidInterviewCompletedSpanish = latestValid?.CompletedAtUtc != null
                    ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(latestValid.CompletedAtUtc.Value)
                    : null,
                HasExcludedAnomalousInterview = hasExcludedAnomaly,
                IsBaselineBti29 = isBaselineApp,
                IsSyntheticData = app.IsSyntheticData
            };
        }).ToList();

        return new ClientDecisionFormCatalogsDto
        {
            ResponseOutcomes = new[]
            {
                new ClientDecisionCatalogOptionDto
                {
                    Code = ClientDecisionOutcomeCodes.Aceptado,
                    DatabaseStatus = ClientDecisionStatuses.Aceptado,
                    Label = "Aprobado / seleccionado por cliente",
                    Description = "El cliente aprueba formalmente al candidato finalista. No equivale automáticamente a contratación ni cierra la vacante.",
                    IsDefinitive = true
                },
                new ClientDecisionCatalogOptionDto
                {
                    Code = ClientDecisionOutcomeCodes.Rechazado,
                    DatabaseStatus = ClientDecisionStatuses.Rechazado,
                    Label = "Rechazado por cliente",
                    Description = "El cliente declina continuar con este candidato finalista para la vacante.",
                    IsDefinitive = true
                },
                new ClientDecisionCatalogOptionDto
                {
                    Code = ClientDecisionOutcomeCodes.SolicitaInformacion,
                    DatabaseStatus = ClientDecisionStatuses.EnEspera,
                    Label = "Solicita información adicional",
                    Description = "El cliente mantiene la decisión en espera mientras se remiten referencias, portafolio o aclaraciones.",
                    IsDefinitive = false
                },
                new ClientDecisionCatalogOptionDto
                {
                    Code = ClientDecisionOutcomeCodes.SolicitaEvaluacion,
                    DatabaseStatus = ClientDecisionStatuses.EnEspera,
                    Label = "Solicita otra evaluación / segunda entrevista",
                    Description = "El cliente solicita una prueba adicional o entrevista complementaria antes de emitir fallo.",
                    IsDefinitive = false
                },
                new ClientDecisionCatalogOptionDto
                {
                    Code = ClientDecisionOutcomeCodes.EnEspera,
                    DatabaseStatus = ClientDecisionStatuses.EnEspera,
                    Label = "En espera de comité o presupuesto del cliente",
                    Description = "El cliente acusa recibo y pospone la resolución por revisión interna.",
                    IsDefinitive = false
                },
                new ClientDecisionCatalogOptionDto
                {
                    Code = ClientDecisionOutcomeCodes.CanceladoRetirado,
                    DatabaseStatus = ClientDecisionStatuses.EnEspera,
                    Label = "Cancelado o retirado del proceso",
                    Description = "Cierre administrativo de la presentación por retiro del candidato o suspensión del requerimiento.",
                    IsDefinitive = false
                }
            },
            DatabaseStatuses = new[]
            {
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionStatuses.Pendiente, Label = "Pendiente" },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionStatuses.Aceptado, Label = "Aceptado", IsDefinitive = true },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionStatuses.Rechazado, Label = "Rechazado", IsDefinitive = true },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionStatuses.EnEspera, Label = "En espera / gestión" }
            },
            CommunicationChannels = new[]
            {
                new ClientDecisionCatalogOptionDto { Code = ClientCommunicationChannels.InformeEjecutivoCorreo, Label = GetChannelDisplayName(ClientCommunicationChannels.InformeEjecutivoCorreo) },
                new ClientDecisionCatalogOptionDto { Code = ClientCommunicationChannels.ReunionVirtual, Label = GetChannelDisplayName(ClientCommunicationChannels.ReunionVirtual) },
                new ClientDecisionCatalogOptionDto { Code = ClientCommunicationChannels.ReunionPresencial, Label = GetChannelDisplayName(ClientCommunicationChannels.ReunionPresencial) },
                new ClientDecisionCatalogOptionDto { Code = ClientCommunicationChannels.PortalCorporativoCliente, Label = GetChannelDisplayName(ClientCommunicationChannels.PortalCorporativoCliente) },
                new ClientDecisionCatalogOptionDto { Code = ClientCommunicationChannels.LlamadaEjecutiva, Label = GetChannelDisplayName(ClientCommunicationChannels.LlamadaEjecutiva) },
                new ClientDecisionCatalogOptionDto { Code = ClientCommunicationChannels.OficioFormal, Label = GetChannelDisplayName(ClientCommunicationChannels.OficioFormal) }
            },
            FollowUpActionTypes = new[]
            {
                new ClientDecisionCatalogOptionDto { Code = ClientFollowUpActionTypes.ContactoCliente, Label = GetFollowUpTypeDisplayName(ClientFollowUpActionTypes.ContactoCliente) },
                new ClientDecisionCatalogOptionDto { Code = ClientFollowUpActionTypes.RecordatorioRealizado, Label = GetFollowUpTypeDisplayName(ClientFollowUpActionTypes.RecordatorioRealizado) },
                new ClientDecisionCatalogOptionDto { Code = ClientFollowUpActionTypes.SolicitudInformacion, Label = GetFollowUpTypeDisplayName(ClientFollowUpActionTypes.SolicitudInformacion) },
                new ClientDecisionCatalogOptionDto { Code = ClientFollowUpActionTypes.NuevaFechaCompromiso, Label = GetFollowUpTypeDisplayName(ClientFollowUpActionTypes.NuevaFechaCompromiso) },
                new ClientDecisionCatalogOptionDto { Code = ClientFollowUpActionTypes.ObservacionSeguimiento, Label = GetFollowUpTypeDisplayName(ClientFollowUpActionTypes.ObservacionSeguimiento) },
                new ClientDecisionCatalogOptionDto { Code = ClientFollowUpActionTypes.RespuestaRecibida, Label = GetFollowUpTypeDisplayName(ClientFollowUpActionTypes.RespuestaRecibida) }
            },
            SlaAlertStates = new[]
            {
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionSlaAlertStates.EnPlazo, Label = GetSlaAlertDisplayName(ClientDecisionSlaAlertStates.EnPlazo) },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionSlaAlertStates.ProximoAVencer, Label = GetSlaAlertDisplayName(ClientDecisionSlaAlertStates.ProximoAVencer) },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionSlaAlertStates.Vencido, Label = GetSlaAlertDisplayName(ClientDecisionSlaAlertStates.Vencido) },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionSlaAlertStates.RespondidoEnPlazo, Label = GetSlaAlertDisplayName(ClientDecisionSlaAlertStates.RespondidoEnPlazo) },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionSlaAlertStates.RespondidoFueraDePlazo, Label = GetSlaAlertDisplayName(ClientDecisionSlaAlertStates.RespondidoFueraDePlazo) },
                new ClientDecisionCatalogOptionDto { Code = ClientDecisionSlaAlertStates.CerradoSinRespuesta, Label = GetSlaAlertDisplayName(ClientDecisionSlaAlertStates.CerradoSinRespuesta) }
            },
            DefaultDueSoonThresholdHours = defaultDueSoonHours,
            DueSoonThresholdPolicyNote =
                $"La alerta preventiva «Próximo a vencer» utiliza un umbral técnico configurable (actual: {defaultDueSoonHours} h previas a la fecha límite) para priorizar el seguimiento operativo; no constituye una norma corporativa rígida.",
            TeamMembers = teamMembers,
            Clients = clients,
            Vacancies = vacancies,
            Candidates = candidates,
            PresentableApplications = presentableOptions
        };
    }

    public async Task<ClientDecisionsListResponseDto> GetClientDecisionsAsync(
        string? search = null,
        long? clientId = null,
        long? jobPositionId = null,
        long? candidateId = null,
        long? jobApplicationId = null,
        string? responsible = null,
        string? status = null,
        string? quickView = null,
        DateTime? presentedFrom = null,
        DateTime? presentedTo = null,
        string? sortBy = null,
        int? dueSoonHours = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var effectiveDueSoonHours = ResolveDueSoonThresholdHours(dueSoonHours);
        var nowUtc = DateTime.UtcNow;

        var allDecisions = await LoadFullClientDecisionsQuery()
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var decisionCodes = allDecisions.Select(d => FormatDecisionCode(d.Id)).ToList();
        var auditLogsByEntityId = await LoadDecisionAuditLogsByEntityAsync(decisionCodes, cancellationToken);

        var allMapped = allDecisions
            .Select(d =>
            {
                var entityCode = FormatDecisionCode(d.Id);
                auditLogsByEntityId.TryGetValue(entityCode, out var logs);
                return MapDecisionListItem(d, logs ?? Array.Empty<AuditLog>(), nowUtc, effectiveDueSoonHours);
            })
            .ToList();

        var summary = BuildSummaryMetrics(allMapped, effectiveDueSoonHours);
        var bpmComparison = await BuildAcademicVsOperationalComparisonAsync(
            allMapped,
            auditLogsByEntityId,
            cancellationToken);

        IEnumerable<ClientDecisionListItemDto> filtered = allMapped;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(item =>
                item.DecisionCode.ToLowerInvariant().Contains(term) ||
                item.ClientName.ToLowerInvariant().Contains(term) ||
                item.ClientCode.ToLowerInvariant().Contains(term) ||
                item.PositionCode.ToLowerInvariant().Contains(term) ||
                item.PositionTitle.ToLowerInvariant().Contains(term) ||
                item.CandidateCode.ToLowerInvariant().Contains(term) ||
                item.CandidateFullName.ToLowerInvariant().Contains(term) ||
                item.CoordinatorName.ToLowerInvariant().Contains(term) ||
                (item.DecidedByContact != null && item.DecidedByContact.ToLowerInvariant().Contains(term)) ||
                (item.PresentationSummary != null && item.PresentationSummary.ToLowerInvariant().Contains(term)) ||
                (item.CleanObservations != null && item.CleanObservations.ToLowerInvariant().Contains(term)));
        }

        if (clientId.HasValue)
        {
            filtered = filtered.Where(item => item.ClientId == clientId.Value);
        }

        if (jobPositionId.HasValue)
        {
            filtered = filtered.Where(item => item.JobPositionId == jobPositionId.Value);
        }

        if (candidateId.HasValue)
        {
            filtered = filtered.Where(item => item.CandidateId == candidateId.Value);
        }

        if (jobApplicationId.HasValue)
        {
            filtered = filtered.Where(item => item.JobApplicationId == jobApplicationId.Value);
        }

        if (!string.IsNullOrWhiteSpace(responsible))
        {
            var respTerm = responsible.Trim().ToLowerInvariant();
            filtered = filtered.Where(item =>
                item.CoordinatorName.ToLowerInvariant().Contains(respTerm) ||
                (item.ResponseRecordedByName != null && item.ResponseRecordedByName.ToLowerInvariant().Contains(respTerm)));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var statusTrim = status.Trim();
            filtered = filtered.Where(item =>
                string.Equals(item.OutcomeCode, statusTrim, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item.DatabaseStatus, statusTrim, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item.SlaAlertCode, statusTrim, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(quickView))
        {
            filtered = quickView.Trim().ToLowerInvariant() switch
            {
                "pending" or "pendientes" => filtered.Where(i => i.IsPendingClientAction),
                "overdue" or "vencidas" => filtered.Where(i => i.IsOverdue),
                "duesoon" or "proximas" => filtered.Where(i => i.IsDueSoon),
                "responded" or "respondidas" => filtered.Where(i => i.IsDefinitive || i.DecisionDateUtc.HasValue),
                "followup" or "requierenseguimiento" => filtered.Where(i => i.RequiresFollowUp),
                _ => filtered
            };
        }

        if (presentedFrom.HasValue)
        {
            var fromDateCr = CostaRicaTimeHelper.ToCostaRicaTime(CostaRicaTimeHelper.EnsureUtc(presentedFrom.Value)).Date;
            filtered = filtered.Where(i => CostaRicaTimeHelper.ToCostaRicaTime(i.PresentedAtUtc).Date >= fromDateCr);
        }

        if (presentedTo.HasValue)
        {
            var toDateCr = CostaRicaTimeHelper.ToCostaRicaTime(CostaRicaTimeHelper.EnsureUtc(presentedTo.Value)).Date;
            filtered = filtered.Where(i => CostaRicaTimeHelper.ToCostaRicaTime(i.PresentedAtUtc).Date <= toDateCr);
        }

        filtered = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "deadlineasc" => filtered.OrderBy(i => i.IsPendingClientAction ? 0 : 1).ThenBy(i => i.DecisionDeadlineUtc),
            "deadlinedesc" => filtered.OrderByDescending(i => i.DecisionDeadlineUtc),
            "presentedasc" => filtered.OrderBy(i => i.PresentedAtUtc),
            "presenteddesc" => filtered.OrderByDescending(i => i.PresentedAtUtc),
            "waitingdesc" => filtered.OrderByDescending(i => i.ObservedPresentationToResponseMinutes ?? i.ObservedPendingElapsedMinutes ?? -1),
            "clientasc" => filtered.OrderBy(i => i.ClientName).ThenBy(i => i.DecisionDeadlineUtc),
            _ => filtered
                .OrderBy(i => i.IsOverdue ? 0 : i.IsDueSoon ? 1 : i.IsPendingClientAction ? 2 : 3)
                .ThenBy(i => i.DecisionDeadlineUtc)
                .ThenByDescending(i => i.Id)
        };

        var filteredList = filtered.ToList();
        var totalFiltered = filteredList.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)pageSize));
        var clampedPage = Math.Min(page, totalPages);

        var pagedItems = filteredList
            .Skip((clampedPage - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new ClientDecisionsListResponseDto
        {
            Summary = summary,
            BpmComparison = bpmComparison,
            Items = pagedItems,
            TotalFilteredCount = totalFiltered,
            Page = clampedPage,
            PageSize = pageSize,
            TotalPages = totalPages
        };
    }

    public async Task<ClientDecisionDetailDto> GetClientDecisionDetailAsync(
        long id,
        int? dueSoonHours = null,
        CancellationToken cancellationToken = default)
    {
        var decision = await LoadFullClientDecisionsQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (decision is null)
        {
            throw new DomainNotFoundException($"No existe el expediente de decisión del cliente con identificador #{id}.");
        }

        var effectiveDueSoonHours = ResolveDueSoonThresholdHours(dueSoonHours);
        var nowUtc = DateTime.UtcNow;
        var decisionCode = FormatDecisionCode(decision.Id);

        var logsDict = await LoadDecisionAuditLogsByEntityAsync(new[] { decisionCode }, cancellationToken);
        logsDict.TryGetValue(decisionCode, out var entityLogs);
        var logs = entityLogs ?? Array.Empty<AuditLog>();

        var mappedItem = MapDecisionListItem(decision, logs, nowUtc, effectiveDueSoonHours);
        var timeline = BuildFollowUpTimeline(decision, mappedItem, logs);
        var caseBpm = BuildCaseBpmBreakdown(decision, mappedItem, timeline);

        var relatedInterviews = InterviewManagementService.MapInterviewsToBriefSummaries(
            decision.JobApplication?.Interviews ?? Enumerable.Empty<Interview>());

        var stageHistories = (decision.JobApplication?.Histories ?? Enumerable.Empty<JobApplicationHistory>())
            .OrderByDescending(h => h.ChangedAtUtc)
            .ThenByDescending(h => h.Id)
            .Select(h => new AgileTalent360.WebApi.DTOs.Candidates.ApplicationStageHistoryItemDto
            {
                Id = h.Id,
                SelectionStageId = h.SelectionStageId,
                StageName = VacancyManagementService.GetApplicationStatusDisplayName(h.NewStatus),
                PreviousStatus = h.PreviousStatus,
                PreviousStatusDisplayName = string.IsNullOrWhiteSpace(h.PreviousStatus)
                    ? null
                    : VacancyManagementService.GetApplicationStatusDisplayName(h.PreviousStatus),
                NewStatus = h.NewStatus,
                NewStatusDisplayName = VacancyManagementService.GetApplicationStatusDisplayName(h.NewStatus),
                ChangedByActor = h.ChangedByActor,
                Notes = h.Notes,
                ChangedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(h.ChangedAtUtc),
                IsSyntheticData = h.IsSyntheticData
            })
            .ToList();

        var clientContacts = decision.JobApplication?.JobPosition?.Client?.Contacts
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.IsPrimary)
            .ThenBy(c => c.FullName)
            .Select(c => new ClientContactOptionDto
            {
                Id = c.Id,
                FullName = c.FullName,
                JobTitle = c.JobTitle,
                Email = c.Email,
                IsPrimary = c.IsPrimary
            })
            .ToList() ?? new List<ClientContactOptionDto>();

        var auditTrail = logs
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Select(l => new ClientDecisionAuditEntryDto
            {
                Id = l.Id,
                Action = l.Action,
                ActionDisplayName = GetAuditActionDisplayName(l.Action),
                PerformedBy = l.PerformedBy,
                ActorType = l.ActorType,
                Details = StripFollowUpMetaFromAuditDetails(l.Details),
                TimestampUtc = CostaRicaTimeHelper.EnsureUtc(l.Timestamp),
                TimestampCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(l.Timestamp),
                TimestampSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(l.Timestamp),
                IsSyntheticData = l.IsSyntheticData
            })
            .ToList();

        return new ClientDecisionDetailDto
        {
            Decision = mappedItem,
            CaseBpm = caseBpm,
            RelatedInterviews = relatedInterviews,
            ApplicationStageHistories = stageHistories,
            ClientContacts = clientContacts,
            FollowUpTimeline = timeline,
            AuditTrail = auditTrail
        };
    }

    public async Task<ClientDecisionDetailDto> PresentFinalistAsync(
        PresentFinalistRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var application = await _dbContext.JobApplications
            .Include(a => a.Candidate)
            .Include(a => a.CurrentSelectionStage)
            .Include(a => a.ClientDecision)
            .Include(a => a.Histories)
            .Include(a => a.Interviews)
            .Include(a => a.JobPosition)
                .ThenInclude(j => j!.Client)
            .Include(a => a.JobPosition)
                .ThenInclude(j => j!.ResponsibleTeamMember)
            .FirstOrDefaultAsync(a => a.Id == request.JobApplicationId, cancellationToken);

        if (application is null)
        {
            throw new DomainNotFoundException(
                $"No existe la postulación con identificador #{request.JobApplicationId}.");
        }

        if (application.ClientDecision is not null)
        {
            throw new DomainConflictException(
                $"La postulación #{application.Id} ({application.Candidate?.FullName} en '{application.JobPosition?.JobCode}') ya posee un expediente de decisión activo o registrado ({FormatDecisionCode(application.ClientDecision.Id)}). No se permiten decisiones duplicadas para la misma postulación.");
        }

        if (!ClientCommunicationChannels.IsValid(request.PresentationChannel))
        {
            throw new DomainValidationException(
                $"El medio de presentación '{request.PresentationChannel}' no es válido.");
        }

        string? coordinatorResolvedName = null;
        long? coordinatorResolvedId = null;

        if (request.CoordinatorTeamMemberId.HasValue)
        {
            var coordinator = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.CoordinatorTeamMemberId.Value && t.IsActive, cancellationToken);

            if (coordinator is null)
            {
                throw new DomainValidationException(
                    $"El responsable interno seleccionado (#{request.CoordinatorTeamMemberId.Value}) no existe o está inactivo.");
            }

            coordinatorResolvedId = coordinator.Id;
            coordinatorResolvedName = coordinator.FullName;
        }
        else if (!string.IsNullOrWhiteSpace(request.CoordinatorName))
        {
            coordinatorResolvedName = request.CoordinatorName.Trim();
        }
        else
        {
            coordinatorResolvedId = application.JobPosition?.ResponsibleTeamMemberId;
            coordinatorResolvedName = application.JobPosition?.ResponsibleTeamMember?.FullName
                                      ?? application.JobPosition?.ResponsibleName
                                      ?? "Coordinación de Reclutamiento";
        }

        var nowUtc = DateTime.UtcNow;
        var rawPresented = request.PresentedAt.HasValue
            ? ParseClientInputDateTimeAsUtc(request.PresentedAt.Value)
            : nowUtc;
        var rawDeadline = ParseClientInputDateTimeAsUtc(request.DecisionDeadline);

        long createdDecisionId = 0;

        try
        {
            createdDecisionId = await _auditService.ExecuteTransactionalAsync<long>(
                async () =>
                {
                    if (request.ExplicitPromoteToTernaFinal &&
                        DomainWorkflowRules.CanExplicitlyPromoteToFinalistStage(application.Status))
                    {
                        if (request.JobPositionId.HasValue && request.JobPositionId.Value != application.JobPositionId)
                        {
                            throw new InvalidOperationException(
                                $"Relación inconsistente: la postulación #{application.Id} pertenece a la vacante #{application.JobPositionId} y no a #{request.JobPositionId.Value}.");
                        }

                        if (request.CandidateId.HasValue && request.CandidateId.Value != application.CandidateId)
                        {
                            throw new InvalidOperationException(
                                $"Relación inconsistente: la postulación #{application.Id} pertenece al candidato #{application.CandidateId} y no a #{request.CandidateId.Value}.");
                        }

                        if (request.ClientId.HasValue && application.JobPosition != null && request.ClientId.Value != application.JobPosition.ClientId)
                        {
                            throw new InvalidOperationException(
                                $"Relación inconsistente: la vacante '{application.JobPosition.JobCode}' pertenece al cliente #{application.JobPosition.ClientId} y no a #{request.ClientId.Value}.");
                        }

                        var ternaStage = await _dbContext.SelectionStages
                            .FirstOrDefaultAsync(s => s.StageCode == JobApplicationStatuses.TernaFinal, cancellationToken);

                        var promoNotes = string.IsNullOrWhiteSpace(request.StagePromotionNotes)
                            ? $"Transición explícita autorizada a Terna Finalista al presentar candidato ante {application.JobPosition?.Client?.Name}."
                            : request.StagePromotionNotes.Trim();

                        var history = DomainWorkflowRules.TransitionApplicationStatus(
                            application: application,
                            newStatus: JobApplicationStatuses.TernaFinal,
                            actorIdentifier: coordinatorResolvedName ?? "Coordinación de Reclutamiento",
                            notes: promoNotes,
                            discardReason: null,
                            isSynthetic: application.IsSyntheticData,
                            selectionStageId: ternaStage?.Id);

                        _dbContext.JobApplicationHistories.Add(history);

                        _auditService.StageEvent(
                            module: "Reclutamiento - Postulaciones",
                            entityName: nameof(JobApplication),
                            entityId: $"{application.JobPosition?.JobCode}:{application.Candidate?.CandidateCode}",
                            action: "ApplicationStageTransitioned",
                            details: $"Transición explícita a '{JobApplicationStatuses.TernaFinal}' autorizada por {coordinatorResolvedName}: {promoNotes}",
                            isSyntheticData: application.IsSyntheticData);
                    }

                    DomainWorkflowRules.ValidateApplicationEligibleForClientPresentation(
                        application,
                        request.JobPositionId,
                        request.ClientId,
                        request.CandidateId);

                    var (normalizedPresentedUtc, normalizedDeadlineUtc) =
                        DomainWorkflowRules.ValidateAndNormalizeClientPresentationTimestamps(
                            rawPresented,
                            rawDeadline,
                            application,
                            nowUtc);

                    var nextAction = string.IsNullOrWhiteSpace(request.NextAction)
                        ? $"Confirmar recepción de expediente y monitorear respuesta de {application.JobPosition?.Client?.Name} antes del {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDeadlineUtc)} (CR)."
                        : request.NextAction.Trim();

                    var observationsWithMeta = ComposeObservationsMetadata(
                        cleanObservations: request.InternalObservations,
                        presentedAtUtc: normalizedPresentedUtc,
                        coordinatorTeamMemberId: coordinatorResolvedId,
                        coordinatorName: coordinatorResolvedName,
                        presentationChannel: request.PresentationChannel.Trim(),
                        presentationSummary: request.PresentationSummary.Trim(),
                        subOutcomeCode: ClientDecisionOutcomeCodes.Pendiente,
                        responseChannel: null,
                        responseRecordedByName: null,
                        nextAction: nextAction);

                    var decision = new ClientDecision
                    {
                        JobApplicationId = application.Id,
                        DecisionDeadlineUtc = normalizedDeadlineUtc,
                        DecisionStatus = ClientDecisionStatuses.Pendiente,
                        DecisionDateUtc = null,
                        DecidedByContact = null,
                        Observations = observationsWithMeta,
                        IsSyntheticData = application.IsSyntheticData,
                        CreatedAtUtc = normalizedPresentedUtc,
                        UpdatedAtUtc = null
                    };

                    _dbContext.ClientDecisions.Add(decision);
                    await _dbContext.SaveChangesAsync(cancellationToken);

                    var decisionCode = FormatDecisionCode(decision.Id);
                    var auditDetails = ComposeFollowUpAuditDetails(
                        humanReadableText:
                            $"Finalista '{application.Candidate?.FullName}' ({application.Candidate?.CandidateCode}) presentado formalmente a '{application.JobPosition?.Client?.Name}' para la vacante '{application.JobPosition?.JobCode} - {application.JobPosition?.Title}'. " +
                            $"Medio: {GetChannelDisplayName(request.PresentationChannel)}. Fecha presentación: {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedPresentedUtc)} CR. " +
                            $"Fecha límite respuesta: {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDeadlineUtc)} CR. Coordinador: {coordinatorResolvedName}. Resumen: {request.PresentationSummary.Trim()}",
                        actionTypeCode: "PresentacionFinalista",
                        occurredAtUtc: normalizedPresentedUtc,
                        responsibleName: coordinatorResolvedName,
                        channelCode: request.PresentationChannel.Trim(),
                        clientContactName: null,
                        previousDeadlineUtc: null,
                        newDeadlineUtc: normalizedDeadlineUtc);

                    return (decision.Id, (string?)decisionCode, (string?)auditDetails);
                },
                module: AuditModuleName,
                entityName: AuditEntityName,
                action: "FinalistPresentedToClient",
                isSyntheticData: application.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetClientDecisionDetailAsync(createdDecisionId, null, cancellationToken);
    }

    public async Task<ClientDecisionDetailDto> RecordClientDecisionAsync(
        long id,
        RecordClientDecisionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var decision = await LoadFullClientDecisionsQuery()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (decision is null)
        {
            throw new DomainNotFoundException($"No existe el expediente de decisión del cliente con identificador #{id}.");
        }

        if (!ClientCommunicationChannels.IsValid(request.CommunicationChannel))
        {
            throw new DomainValidationException(
                $"El medio de comunicación '{request.CommunicationChannel}' no es válido.");
        }

        var existingMeta = ParseObservationsMetadata(decision.Observations);
        var presentedUtc = existingMeta.PresentedAtUtc ?? CostaRicaTimeHelper.EnsureUtc(decision.CreatedAtUtc);
        var previousOutcome = ResolveOutcomeCode(decision.DecisionStatus, existingMeta.SubOutcomeCode);
        var isCurrentlyDefinitive = ClientDecisionOutcomeCodes.IsDefinitive(previousOutcome) ||
                                    ClientDecisionStatuses.IsDefinitive(decision.DecisionStatus);

        if (isCurrentlyDefinitive && !request.IsFormalCorrection)
        {
            throw new DomainConflictException(
                $"El expediente {FormatDecisionCode(decision.Id)} ya posee una decisión definitiva registrada ('{GetOutcomeDisplayName(previousOutcome)}'). No se permite sobrescribir silenciosamente decisiones definitivas; utilice una rectificación formal auditada indicando el motivo.");
        }

        var recordedByName = await ResolveInternalActorNameAsync(
            request.RecordedByTeamMemberId,
            request.RecordedByName,
            existingMeta.CoordinatorName ?? decision.JobApplication?.JobPosition?.ResponsibleName,
            cancellationToken);

        var rawDecisionDateUtc = ParseClientInputDateTimeAsUtc(request.DecisionDate);
        var nowUtc = DateTime.UtcNow;

        var actionCode = request.IsFormalCorrection ? "ClientDecisionCorrected" : "ClientDecisionRecorded";

        try
        {
            await _auditService.ExecuteTransactionalAsync<long>(
                async () =>
                {
                    var previousContact = decision.DecidedByContact;
                    var previousDecisionDate = decision.DecisionDateUtc;

                    var normalizedDecisionDateUtc = DomainWorkflowRules.ValidateAndApplyClientDecisionResponse(
                        decision: decision,
                        presentedAtUtc: presentedUtc,
                        outcomeCode: request.OutcomeCode,
                        decisionDateUtc: rawDecisionDateUtc,
                        decidedByContact: request.DecidedByContact,
                        reasonOrNotes: request.ReasonOrObservations,
                        isCurrentlyDefinitive: isCurrentlyDefinitive,
                        isFormalCorrection: request.IsFormalCorrection,
                        correctionReason: request.CorrectionReason,
                        referenceNowUtc: nowUtc);

                    var trimmedOutcome = request.OutcomeCode.Trim();
                    var combinedCleanObservations = BuildCombinedCleanObservations(
                        existingMeta.CleanObservations,
                        request.ReasonOrObservations.Trim(),
                        request.IsFormalCorrection ? request.CorrectionReason?.Trim() : null);

                    decision.Observations = ComposeObservationsMetadata(
                        cleanObservations: combinedCleanObservations,
                        presentedAtUtc: presentedUtc,
                        coordinatorTeamMemberId: existingMeta.CoordinatorTeamMemberId,
                        coordinatorName: existingMeta.CoordinatorName,
                        presentationChannel: existingMeta.PresentationChannel,
                        presentationSummary: existingMeta.PresentationSummary,
                        subOutcomeCode: trimmedOutcome,
                        responseChannel: request.CommunicationChannel.Trim(),
                        responseRecordedByName: recordedByName,
                        nextAction: request.NextStep.Trim());

                    await _dbContext.SaveChangesAsync(cancellationToken);

                    var decisionCode = FormatDecisionCode(decision.Id);
                    var followUpCode = request.IsFormalCorrection ? "RectificacionAuditada" : ClientFollowUpActionTypes.RespuestaRecibida;

                    var humanDetail = request.IsFormalCorrection
                        ? $"Rectificación formal auditada en {decisionCode}: resultado anterior '{GetOutcomeDisplayName(previousOutcome)}' " +
                          $"({(previousDecisionDate.HasValue ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(previousDecisionDate.Value) + " CR" : "sin fecha")}, contacto '{previousContact ?? "N/D"}') " +
                          $"rectificado a '{GetOutcomeDisplayName(trimmedOutcome)}' con fecha efectiva {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDecisionDateUtc)} CR. " +
                          $"Motivo de rectificación: {request.CorrectionReason!.Trim()}. Observaciones: {request.ReasonOrObservations.Trim()}. Próximo paso: {request.NextStep.Trim()}."
                        : $"Decisión del cliente registrada en {decisionCode}: '{GetOutcomeDisplayName(trimmedOutcome)}' (estado BD: '{decision.DecisionStatus}'). " +
                          $"Fecha efectiva: {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedDecisionDateUtc)} CR. " +
                          $"Comunicada por: {decision.DecidedByContact ?? "Representante del cliente (no especificado)"} vía {GetChannelDisplayName(request.CommunicationChannel)}. " +
                          $"Registrada por: {recordedByName}. Detalle: {request.ReasonOrObservations.Trim()}. Próximo paso: {request.NextStep.Trim()}. " +
                          "Nota de gobernanza: no cierra automáticamente la vacante ni ejecuta contratación automática.";

                    var auditDetails = ComposeFollowUpAuditDetails(
                        humanReadableText: humanDetail,
                        actionTypeCode: followUpCode,
                        occurredAtUtc: normalizedDecisionDateUtc,
                        responsibleName: recordedByName,
                        channelCode: request.CommunicationChannel.Trim(),
                        clientContactName: decision.DecidedByContact,
                        previousDeadlineUtc: null,
                        newDeadlineUtc: null);

                    return (decision.Id, (string?)decisionCode, (string?)auditDetails);
                },
                module: AuditModuleName,
                entityName: AuditEntityName,
                action: actionCode,
                isSyntheticData: decision.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetClientDecisionDetailAsync(id, null, cancellationToken);
    }

    public async Task<ClientDecisionDetailDto> UpdateDecisionDeadlineAsync(
        long id,
        UpdateClientDecisionDeadlineRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var decision = await LoadFullClientDecisionsQuery()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (decision is null)
        {
            throw new DomainNotFoundException($"No existe el expediente de decisión del cliente con identificador #{id}.");
        }

        var existingMeta = ParseObservationsMetadata(decision.Observations);
        var presentedUtc = existingMeta.PresentedAtUtc ?? CostaRicaTimeHelper.EnsureUtc(decision.CreatedAtUtc);
        var currentOutcome = ResolveOutcomeCode(decision.DecisionStatus, existingMeta.SubOutcomeCode);
        var isDefinitiveOrClosed = ClientDecisionOutcomeCodes.IsDefinitive(currentOutcome) ||
                                   ClientDecisionOutcomeCodes.IsAdministrativelyClosed(currentOutcome);

        if (isDefinitiveOrClosed)
        {
            throw new DomainConflictException(
                $"El expediente {FormatDecisionCode(decision.Id)} ya se encuentra cerrado o con decisión definitiva ('{GetOutcomeDisplayName(currentOutcome)}') y no admite reprogramación de plazo.");
        }

        var responsibleName = await ResolveInternalActorNameAsync(
            request.ResponsibleTeamMemberId,
            request.ResponsibleName,
            existingMeta.CoordinatorName ?? decision.JobApplication?.JobPosition?.ResponsibleName,
            cancellationToken);

        var rawNewDeadlineUtc = ParseClientInputDateTimeAsUtc(request.NewDecisionDeadline);
        var nowUtc = DateTime.UtcNow;

        try
        {
            await _auditService.ExecuteTransactionalAsync<long>(
                async () =>
                {
                    var previousDeadlineUtc = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDeadlineUtc);

                    var normalizedNewDeadlineUtc = DomainWorkflowRules.ValidateAndUpdateClientDecisionDeadline(
                        decision: decision,
                        presentedAtUtc: presentedUtc,
                        newDeadlineUtc: rawNewDeadlineUtc,
                        reason: request.Reason,
                        isCurrentlyDefinitiveOrClosed: isDefinitiveOrClosed,
                        referenceNowUtc: nowUtc);

                    var updatedNextAction = !string.IsNullOrWhiteSpace(request.NextAction)
                        ? request.NextAction.Trim()
                        : $"Verificar respuesta comprometida del cliente antes del {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedNewDeadlineUtc)} (CR).";

                    decision.Observations = ComposeObservationsMetadata(
                        cleanObservations: existingMeta.CleanObservations,
                        presentedAtUtc: presentedUtc,
                        coordinatorTeamMemberId: existingMeta.CoordinatorTeamMemberId,
                        coordinatorName: existingMeta.CoordinatorName,
                        presentationChannel: existingMeta.PresentationChannel,
                        presentationSummary: existingMeta.PresentationSummary,
                        subOutcomeCode: currentOutcome,
                        responseChannel: existingMeta.ResponseChannel,
                        responseRecordedByName: existingMeta.ResponseRecordedByName,
                        nextAction: updatedNextAction);

                    await _dbContext.SaveChangesAsync(cancellationToken);

                    var decisionCode = FormatDecisionCode(decision.Id);
                    var humanText =
                        $"Fecha compromiso actualizada en {decisionCode}: de {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(previousDeadlineUtc)} CR " +
                        $"a {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(normalizedNewDeadlineUtc)} CR. " +
                        $"Responsable: {responsibleName}. Referente cliente: {request.AgreedWithClientContact ?? "No especificado"}. Motivo: {request.Reason.Trim()}.";

                    var auditDetails = ComposeFollowUpAuditDetails(
                        humanReadableText: humanText,
                        actionTypeCode: ClientFollowUpActionTypes.NuevaFechaCompromiso,
                        occurredAtUtc: nowUtc,
                        responsibleName: responsibleName,
                        channelCode: ClientCommunicationChannels.InformeEjecutivoCorreo,
                        clientContactName: request.AgreedWithClientContact,
                        previousDeadlineUtc: previousDeadlineUtc,
                        newDeadlineUtc: normalizedNewDeadlineUtc);

                    return (decision.Id, (string?)decisionCode, (string?)auditDetails);
                },
                module: AuditModuleName,
                entityName: AuditEntityName,
                action: "ClientDecisionDeadlineUpdated",
                isSyntheticData: decision.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetClientDecisionDetailAsync(id, null, cancellationToken);
    }

    public async Task<ClientDecisionDetailDto> RecordFollowUpActionAsync(
        long id,
        RecordClientFollowUpRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var decision = await LoadFullClientDecisionsQuery()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (decision is null)
        {
            throw new DomainNotFoundException($"No existe el expediente de decisión del cliente con identificador #{id}.");
        }

        if (!ClientFollowUpActionTypes.IsValid(request.ActionType))
        {
            throw new DomainValidationException(
                $"El tipo de acción de seguimiento '{request.ActionType}' no es válido.");
        }

        if (!string.IsNullOrWhiteSpace(request.CommunicationChannel) &&
            !ClientCommunicationChannels.IsValid(request.CommunicationChannel))
        {
            throw new DomainValidationException(
                $"El medio de comunicación '{request.CommunicationChannel}' no es válido.");
        }

        var existingMeta = ParseObservationsMetadata(decision.Observations);
        var presentedUtc = existingMeta.PresentedAtUtc ?? CostaRicaTimeHelper.EnsureUtc(decision.CreatedAtUtc);
        var currentOutcome = ResolveOutcomeCode(decision.DecisionStatus, existingMeta.SubOutcomeCode);
        var isDefinitiveOrClosed = ClientDecisionOutcomeCodes.IsDefinitive(currentOutcome) ||
                                   ClientDecisionOutcomeCodes.IsAdministrativelyClosed(currentOutcome);

        var nowUtc = DateTime.UtcNow;
        var rawOccurredUtc = request.OccurredAt.HasValue
            ? ParseClientInputDateTimeAsUtc(request.OccurredAt.Value)
            : nowUtc;

        if (rawOccurredUtc > nowUtc.AddMinutes(DomainWorkflowRules.ClockSkewToleranceMinutes))
        {
            throw new DomainValidationException(
                $"La fecha de la acción de seguimiento ({CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(rawOccurredUtc)} CR) no puede ubicarse en el futuro.");
        }

        var presentedFloorUtc = CostaRicaTimeHelper.FloorToMinuteUtc(presentedUtc);
        if (rawOccurredUtc < presentedFloorUtc)
        {
            throw new DomainValidationException(
                $"Inconsistencia temporal BPM: la acción de seguimiento ({CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(rawOccurredUtc)} CR) no puede anteceder a la presentación del finalista ({CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(presentedUtc)} CR).");
        }

        if (rawOccurredUtc < presentedUtc && presentedUtc <= nowUtc.AddMinutes(DomainWorkflowRules.ClockSkewToleranceMinutes))
        {
            rawOccurredUtc = presentedUtc;
        }

        if (request.ActionType == ClientFollowUpActionTypes.NuevaFechaCompromiso && !request.NewCommitmentDeadline.HasValue)
        {
            throw new DomainValidationException(
                "Cuando la acción es 'NuevaFechaCompromiso' debe especificar la nueva fecha límite comprometida.");
        }

        var responsibleName = await ResolveInternalActorNameAsync(
            request.ResponsibleTeamMemberId,
            request.ResponsibleName,
            existingMeta.CoordinatorName ?? decision.JobApplication?.JobPosition?.ResponsibleName,
            cancellationToken);

        try
        {
            await _auditService.ExecuteTransactionalAsync<long>(
                async () =>
                {
                    DateTime? previousDeadlineUtc = null;
                    DateTime? newDeadlineUtc = null;

                    if (request.NewCommitmentDeadline.HasValue)
                    {
                        previousDeadlineUtc = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDeadlineUtc);
                        var rawNewDeadline = ParseClientInputDateTimeAsUtc(request.NewCommitmentDeadline.Value);
                        newDeadlineUtc = DomainWorkflowRules.ValidateAndUpdateClientDecisionDeadline(
                            decision: decision,
                            presentedAtUtc: presentedUtc,
                            newDeadlineUtc: rawNewDeadline,
                            reason: request.Notes,
                            isCurrentlyDefinitiveOrClosed: isDefinitiveOrClosed,
                            referenceNowUtc: nowUtc);
                    }
                    else
                    {
                        decision.UpdatedAtUtc = nowUtc;
                    }

                    var updatedNextAction = !string.IsNullOrWhiteSpace(request.NextAction)
                        ? request.NextAction.Trim()
                        : existingMeta.NextAction;

                    decision.Observations = ComposeObservationsMetadata(
                        cleanObservations: existingMeta.CleanObservations,
                        presentedAtUtc: presentedUtc,
                        coordinatorTeamMemberId: existingMeta.CoordinatorTeamMemberId,
                        coordinatorName: existingMeta.CoordinatorName,
                        presentationChannel: existingMeta.PresentationChannel,
                        presentationSummary: existingMeta.PresentationSummary,
                        subOutcomeCode: currentOutcome,
                        responseChannel: existingMeta.ResponseChannel,
                        responseRecordedByName: existingMeta.ResponseRecordedByName,
                        nextAction: updatedNextAction);

                    await _dbContext.SaveChangesAsync(cancellationToken);

                    var channelCode = string.IsNullOrWhiteSpace(request.CommunicationChannel)
                        ? ClientCommunicationChannels.InformeEjecutivoCorreo
                        : request.CommunicationChannel.Trim();

                    var decisionCode = FormatDecisionCode(decision.Id);
                    var humanText =
                        $"Seguimiento registrado en {decisionCode} [{GetFollowUpTypeDisplayName(request.ActionType.Trim())}]: {request.Notes.Trim()} " +
                        $"(Fecha acción: {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(rawOccurredUtc)} CR · Responsable: {responsibleName} · Medio: {GetChannelDisplayName(channelCode)}" +
                        $"{(!string.IsNullOrWhiteSpace(request.ClientContactName) ? $" · Contacto cliente: {request.ClientContactName.Trim()}" : string.Empty)}" +
                        $"{(newDeadlineUtc.HasValue ? $" · Nuevo plazo: {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(newDeadlineUtc.Value)} CR" : string.Empty)}).";

                    var auditDetails = ComposeFollowUpAuditDetails(
                        humanReadableText: humanText,
                        actionTypeCode: request.ActionType.Trim(),
                        occurredAtUtc: rawOccurredUtc,
                        responsibleName: responsibleName,
                        channelCode: channelCode,
                        clientContactName: request.ClientContactName,
                        previousDeadlineUtc: previousDeadlineUtc,
                        newDeadlineUtc: newDeadlineUtc);

                    return (decision.Id, (string?)decisionCode, (string?)auditDetails);
                },
                module: AuditModuleName,
                entityName: AuditEntityName,
                action: "ClientFollowUpRecorded",
                isSyntheticData: decision.IsSyntheticData,
                cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        return await GetClientDecisionDetailAsync(id, null, cancellationToken);
    }

    private IQueryable<ClientDecision> LoadFullClientDecisionsQuery()
    {
        return _dbContext.ClientDecisions
            .Include(d => d.JobApplication)
                .ThenInclude(a => a!.Candidate)
            .Include(d => d.JobApplication)
                .ThenInclude(a => a!.CurrentSelectionStage)
            .Include(d => d.JobApplication)
                .ThenInclude(a => a!.Histories)
            .Include(d => d.JobApplication)
                .ThenInclude(a => a!.Interviews)
            .Include(d => d.JobApplication)
                .ThenInclude(a => a!.JobPosition)
                    .ThenInclude(j => j!.Client)
                        .ThenInclude(c => c!.Contacts)
            .Include(d => d.JobApplication)
                .ThenInclude(a => a!.JobPosition)
                    .ThenInclude(j => j!.ResponsibleTeamMember);
    }

    private async Task<Dictionary<string, IReadOnlyList<AuditLog>>> LoadDecisionAuditLogsByEntityAsync(
        IReadOnlyCollection<string> decisionCodes,
        CancellationToken cancellationToken)
    {
        if (decisionCodes.Count == 0)
        {
            return new Dictionary<string, IReadOnlyList<AuditLog>>(StringComparer.Ordinal);
        }

        var logs = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(l => l.EntityName == AuditEntityName && l.EntityId != null && decisionCodes.Contains(l.EntityId))
            .OrderBy(l => l.Timestamp)
            .ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);

        return logs
            .GroupBy(l => l.EntityId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<AuditLog>)g.ToList(), StringComparer.Ordinal);
    }

    private ClientDecisionListItemDto MapDecisionListItem(
        ClientDecision decision,
        IReadOnlyList<AuditLog> entityLogs,
        DateTime nowUtc,
        int dueSoonThresholdHours)
    {
        var app = decision.JobApplication!;
        var job = app.JobPosition!;
        var client = job.Client!;
        var candidate = app.Candidate!;

        var parsed = ParseObservationsMetadata(decision.Observations);
        var parsedAppNotes = CandidateAndApplicationService.ParseSkillsEvaluationMetadata(app.SkillsEvaluation);

        var presentedUtc = parsed.PresentedAtUtc ?? CostaRicaTimeHelper.EnsureUtc(decision.CreatedAtUtc);
        var deadlineUtc = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDeadlineUtc);
        var decisionDateUtc = decision.DecisionDateUtc.HasValue
            ? CostaRicaTimeHelper.EnsureUtc(decision.DecisionDateUtc.Value)
            : (DateTime?)null;

        var outcomeCode = ResolveOutcomeCode(decision.DecisionStatus, parsed.SubOutcomeCode);
        var isDefinitive = ClientDecisionOutcomeCodes.IsDefinitive(outcomeCode);
        var isClosed = ClientDecisionOutcomeCodes.IsAdministrativelyClosed(outcomeCode);
        var isPendingClientAction = !isDefinitive && !isClosed;

        var sla = ComputeSlaState(decision, outcomeCode, nowUtc, dueSoonThresholdHours);
        var isBaselineSeed = IsBaselineBti29Decision(decision);

        var coherence = DomainWorkflowRules.EvaluateClientDecisionTemporalCoherence(
            decision,
            presentedUtc,
            app.ApplicationDateUtc,
            isBaselineSeed);

        int? observedResponseMinutes = null;
        int? observedPendingMinutes = null;

        if (!coherence.IsExcludedFromBpmMetrics)
        {
            if (decisionDateUtc.HasValue && !isPendingClientAction)
            {
                observedResponseMinutes = Math.Max(0, (int)Math.Round((decisionDateUtc.Value - presentedUtc).TotalMinutes));
            }
            else if (isPendingClientAction && nowUtc >= presentedUtc)
            {
                observedPendingMinutes = (int)Math.Round((nowUtc - presentedUtc).TotalMinutes);
            }
        }

        var (interviewToPresentationMinutes, latestValidInterview, hasAnomalousInterview) =
            ComputeInterviewToPresentationMetrics(app, presentedUtc, coherence.IsExcludedFromBpmMetrics);

        var coordinatorName = !string.IsNullOrWhiteSpace(parsed.CoordinatorName)
            ? parsed.CoordinatorName
            : job.ResponsibleTeamMember?.FullName
              ?? job.ResponsibleName
              ?? "Coordinación de Reclutamiento";

        var presentationChannel = parsed.PresentationChannel ?? ClientCommunicationChannels.InformeEjecutivoCorreo;

        var followUpLogs = entityLogs
            .Where(l => l.Action is "ClientFollowUpRecorded" or "ClientDecisionDeadlineUpdated")
            .ToList();

        var lastFollowUpLog = followUpLogs.LastOrDefault();
        DateTime? lastFollowUpUtc = null;
        if (lastFollowUpLog != null)
        {
            var segParsed = ParseFollowUpLogMetadata(lastFollowUpLog.Details);
            lastFollowUpUtc = segParsed.OccurredAtUtc ?? CostaRicaTimeHelper.EnsureUtc(lastFollowUpLog.Timestamp);
        }

        var requiresFollowUp = isPendingClientAction &&
                               (sla.IsOverdue ||
                                sla.IsDueSoon ||
                                outcomeCode is ClientDecisionOutcomeCodes.SolicitaInformacion or ClientDecisionOutcomeCodes.SolicitaEvaluacion);

        var nextAction = !string.IsNullOrWhiteSpace(parsed.NextAction)
            ? parsed.NextAction
            : BuildDefaultNextAction(outcomeCode, sla.SlaAlertCode);

        string waitLabel;
        if (coherence.IsExcludedFromBpmMetrics)
        {
            waitLabel = "Excluido BPM (anomalía temporal)";
        }
        else if (observedResponseMinutes.HasValue)
        {
            waitLabel = $"{FormatDurationSpanish(observedResponseMinutes.Value)} (cerrado)";
        }
        else if (observedPendingMinutes.HasValue)
        {
            waitLabel = $"{FormatDurationSpanish(observedPendingMinutes.Value)} en espera";
        }
        else
        {
            waitLabel = "Sin datos suficientes";
        }

        return new ClientDecisionListItemDto
        {
            Id = decision.Id,
            DecisionCode = FormatDecisionCode(decision.Id),
            JobApplicationId = app.Id,
            ApplicationStatus = app.Status,
            ApplicationStageName = app.CurrentSelectionStage?.StageName ?? VacancyManagementService.GetApplicationStatusDisplayName(app.Status),
            ApplicationStageProgressPercentage = app.CurrentSelectionStage?.ProgressPercentage ?? 0,
            RecruiterAlignmentDecision = parsedAppNotes.AlignmentDecision,
            RecruiterAlignmentDisplayName = CandidateAndApplicationService.GetAlignmentDecisionDisplayName(parsedAppNotes.AlignmentDecision),
            CandidateId = candidate.Id,
            CandidateCode = candidate.CandidateCode,
            CandidateFullName = candidate.FullName,
            CandidateHeadline = candidate.Headline,
            CandidateEmail = candidate.Email,
            JobPositionId = job.Id,
            PositionCode = job.JobCode,
            PositionTitle = job.Title,
            PositionStatus = job.Status,
            PositionStatusDisplayName = VacancyManagementService.GetStatusDisplayName(job.Status),
            ClientId = client.Id,
            ClientCode = client.ClientCode,
            ClientName = client.Name,
            CoordinatorTeamMemberId = parsed.CoordinatorTeamMemberId ?? job.ResponsibleTeamMemberId,
            CoordinatorName = coordinatorName,
            PresentationChannel = presentationChannel,
            PresentationChannelDisplayName = GetChannelDisplayName(presentationChannel),
            PresentationSummary = parsed.PresentationSummary ?? (isBaselineSeed ? parsed.CleanObservations : null),
            PresentedAtUtc = presentedUtc,
            PresentedAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(presentedUtc),
            PresentedAtSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(presentedUtc),
            DecisionDeadlineUtc = deadlineUtc,
            DecisionDeadlineCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(deadlineUtc),
            DecisionDeadlineSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(deadlineUtc),
            DatabaseStatus = decision.DecisionStatus,
            OutcomeCode = outcomeCode,
            OutcomeDisplayName = GetOutcomeDisplayName(outcomeCode),
            IsDefinitive = isDefinitive,
            IsAdministrativelyClosed = isClosed,
            IsPendingClientAction = isPendingClientAction,
            DecisionDateUtc = decisionDateUtc,
            DecisionDateCostaRica = decisionDateUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaIso(decisionDateUtc.Value) : null,
            DecisionDateSpanish = decisionDateUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(decisionDateUtc.Value) : null,
            DecidedByContact = decision.DecidedByContact,
            ResponseChannel = parsed.ResponseChannel,
            ResponseChannelDisplayName = parsed.ResponseChannel != null ? GetChannelDisplayName(parsed.ResponseChannel) : null,
            ResponseRecordedByName = parsed.ResponseRecordedByName,
            CleanObservations = parsed.CleanObservations,
            NextAction = nextAction,
            SlaAlertCode = sla.SlaAlertCode,
            SlaAlertDisplayName = GetSlaAlertDisplayName(sla.SlaAlertCode),
            IsOverdue = sla.IsOverdue,
            IsDueSoon = sla.IsDueSoon,
            RequiresFollowUp = requiresFollowUp,
            OverdueMinutes = sla.OverdueMinutes,
            RemainingMinutesUntilDeadline = sla.RemainingMinutesUntilDeadline,
            ObservedPresentationToResponseMinutes = observedResponseMinutes,
            ObservedPendingElapsedMinutes = observedPendingMinutes,
            ObservedInterviewToPresentationMinutes = interviewToPresentationMinutes,
            ObservedWaitDisplayLabel = waitLabel,
            LatestValidInterviewCode = latestValidInterview != null ? $"INT-{latestValidInterview.Id:D4}" : null,
            LatestValidInterviewOutcomeDisplayName = latestValidInterview != null ? InterviewManagementService.GetStatusDisplayName(latestValidInterview.Status, latestValidInterview.ResultOutcome) : null,
            HasExcludedAnomalousInterview = hasAnomalousInterview,
            HasTemporalAnomaly = coherence.HasTemporalAnomaly,
            IsExcludedFromBpmMetrics = coherence.IsExcludedFromBpmMetrics,
            TemporalAnomalyCode = coherence.AnomalyCode,
            TemporalAnomalySummary = coherence.AnomalySummary,
            FollowUpActionsCount = followUpLogs.Count,
            LastFollowUpAtSpanish = lastFollowUpUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(lastFollowUpUtc.Value) : null,
            IsBaselineBti29 = isBaselineSeed,
            IsSyntheticData = decision.IsSyntheticData,
            CreatedAtUtc = CostaRicaTimeHelper.EnsureUtc(decision.CreatedAtUtc),
            CreatedAtSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(decision.CreatedAtUtc),
            UpdatedAtSpanish = decision.UpdatedAtUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(decision.UpdatedAtUtc.Value) : null
        };
    }

    private static (int? Minutes, Interview? LatestValidInterview, bool HasExcludedAnomaly) ComputeInterviewToPresentationMetrics(
        JobApplication app,
        DateTime presentedUtc,
        bool isDecisionItselfExcluded)
    {
        var completedInterviews = app.Interviews
            .Where(iv => iv.Status == InterviewStatuses.Completada &&
                         iv.CompletedAtUtc.HasValue &&
                         iv.ResultOutcome != InterviewOutcomes.AusenciaCandidato)
            .ToList();

        if (completedInterviews.Count == 0)
        {
            return (null, null, false);
        }

        var filterAtUtc = app.Histories
            .Where(h => h.NewStatus == JobApplicationStatuses.FiltroCurricular)
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => (DateTime?)h.ChangedAtUtc)
            .FirstOrDefault();

        var validInterviews = new List<Interview>();
        var hasExcludedAnomaly = false;

        foreach (var iv in completedInterviews)
        {
            var ivCoherence = DomainWorkflowRules.EvaluateInterviewTemporalCoherence(
                iv,
                iv.Id > 0 && iv.Id <= 2 && iv.IsSyntheticData,
                filterAtUtc);

            if (ivCoherence.IsExcludedFromBpmMetrics)
            {
                hasExcludedAnomaly = true;
                continue;
            }

            var completedUtc = CostaRicaTimeHelper.EnsureUtc(iv.CompletedAtUtc!.Value);
            if (completedUtc <= presentedUtc)
            {
                validInterviews.Add(iv);
            }
        }

        var latestValid = validInterviews
            .OrderByDescending(iv => iv.CompletedAtUtc)
            .FirstOrDefault();

        if (latestValid is null || isDecisionItselfExcluded)
        {
            return (null, latestValid, hasExcludedAnomaly);
        }

        var deltaMinutes = (int)Math.Round((presentedUtc - CostaRicaTimeHelper.EnsureUtc(latestValid.CompletedAtUtc!.Value)).TotalMinutes);
        return (Math.Max(0, deltaMinutes), latestValid, hasExcludedAnomaly);
    }

    private static List<ClientFollowUpHistoryItemDto> BuildFollowUpTimeline(
        ClientDecision decision,
        ClientDecisionListItemDto mappedItem,
        IReadOnlyList<AuditLog> entityLogs)
    {
        var rawEvents = new List<(long AuditId, string ActionType, string Responsible, string Actor, string? Channel, string? Contact, string Notes, DateTime OccurredUtc, string? PrevDeadSp, string? NewDeadSp, bool IsSynthetic)>();

        var hasPresentationAudit = entityLogs.Any(l => l.Action == "FinalistPresentedToClient");
        if (!hasPresentationAudit)
        {
            rawEvents.Add((
                AuditId: 0,
                ActionType: "PresentacionFinalista",
                Responsible: mappedItem.CoordinatorName,
                Actor: decision.IsSyntheticData ? "Semilla Base BTI29" : mappedItem.CoordinatorName,
                Channel: mappedItem.PresentationChannel,
                Contact: null,
                Notes: mappedItem.PresentationSummary ?? mappedItem.CleanObservations ?? "Presentación de finalista registrada en el expediente.",
                OccurredUtc: mappedItem.PresentedAtUtc,
                PrevDeadSp: null,
                NewDeadSp: mappedItem.DecisionDeadlineSpanish,
                IsSynthetic: decision.IsSyntheticData));
        }

        foreach (var log in entityLogs)
        {
            var parsed = ParseFollowUpLogMetadata(log.Details);
            var occurredUtc = parsed.OccurredAtUtc ?? CostaRicaTimeHelper.EnsureUtc(log.Timestamp);

            string? prevSp = null;
            if (!string.IsNullOrWhiteSpace(parsed.PreviousDeadlineIso) &&
                DateTime.TryParse(parsed.PreviousDeadlineIso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var prevDt))
            {
                prevSp = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(prevDt);
            }

            string? newSp = null;
            if (!string.IsNullOrWhiteSpace(parsed.NewDeadlineIso) &&
                DateTime.TryParse(parsed.NewDeadlineIso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var newDt))
            {
                newSp = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(newDt);
            }

            var resolvedActionType = !string.IsNullOrWhiteSpace(parsed.ActionTypeCode)
                ? parsed.ActionTypeCode
                : log.Action switch
                {
                    "FinalistPresentedToClient" => "PresentacionFinalista",
                    "ClientDecisionDeadlineUpdated" => ClientFollowUpActionTypes.NuevaFechaCompromiso,
                    "ClientDecisionRecorded" => ClientFollowUpActionTypes.RespuestaRecibida,
                    "ClientDecisionCorrected" => "RectificacionAuditada",
                    _ => ClientFollowUpActionTypes.ObservacionSeguimiento
                };

            rawEvents.Add((
                AuditId: log.Id,
                ActionType: resolvedActionType,
                Responsible: parsed.ResponsibleName ?? log.PerformedBy,
                Actor: log.PerformedBy,
                Channel: parsed.ChannelCode,
                Contact: parsed.ClientContactName,
                Notes: parsed.CleanNotes,
                OccurredUtc: occurredUtc,
                PrevDeadSp: prevSp,
                NewDeadSp: newSp,
                IsSynthetic: log.IsSyntheticData));
        }

        var ordered = rawEvents
            .OrderBy(e => e.OccurredUtc)
            .ThenBy(e => e.AuditId)
            .ToList();

        var timeline = new List<ClientFollowUpHistoryItemDto>(ordered.Count);
        DateTime? previousEventUtc = null;

        foreach (var ev in ordered)
        {
            int? deltaMinutes = null;
            if (previousEventUtc.HasValue && ev.OccurredUtc >= previousEventUtc.Value)
            {
                deltaMinutes = (int)Math.Round((ev.OccurredUtc - previousEventUtc.Value).TotalMinutes);
            }

            previousEventUtc = ev.OccurredUtc;

            timeline.Add(new ClientFollowUpHistoryItemDto
            {
                AuditLogId = ev.AuditId,
                ActionTypeCode = ev.ActionType,
                ActionTypeDisplayName = GetFollowUpTypeDisplayName(ev.ActionType),
                ResponsibleName = ev.Responsible,
                PerformedByActor = ev.Actor,
                ChannelCode = ev.Channel,
                ChannelDisplayName = ev.Channel != null ? GetChannelDisplayName(ev.Channel) : null,
                ClientContactName = ev.Contact,
                SummaryNotes = ev.Notes,
                OccurredAtUtc = ev.OccurredUtc,
                OccurredAtCostaRica = CostaRicaTimeHelper.FormatCostaRicaIso(ev.OccurredUtc),
                OccurredAtSpanish = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(ev.OccurredUtc),
                PreviousDeadlineSpanish = ev.PrevDeadSp,
                NewDeadlineSpanish = ev.NewDeadSp,
                ObservedMinutesSincePreviousEvent = deltaMinutes,
                IsSyntheticData = ev.IsSynthetic
            });
        }

        return timeline;
    }

    private static ClientDecisionCaseBpmBreakdownDto BuildCaseBpmBreakdown(
        ClientDecision decision,
        ClientDecisionListItemDto mappedItem,
        IReadOnlyList<ClientFollowUpHistoryItemDto> timeline)
    {
        var app = decision.JobApplication!;
        int? appToPresentationMinutes = null;
        if (!mappedItem.IsExcludedFromBpmMetrics && app.ApplicationDateUtc != default && mappedItem.PresentedAtUtc >= app.ApplicationDateUtc)
        {
            appToPresentationMinutes = (int)Math.Round((mappedItem.PresentedAtUtc - CostaRicaTimeHelper.EnsureUtc(app.ApplicationDateUtc)).TotalMinutes);
        }

        int? deadlineVarianceMinutes = null;
        if (mappedItem.DecisionDateUtc.HasValue && !mappedItem.IsExcludedFromBpmMetrics)
        {
            deadlineVarianceMinutes = (int)Math.Round((mappedItem.DecisionDateUtc.Value - mappedItem.DecisionDeadlineUtc).TotalMinutes);
        }
        else if (mappedItem.IsPendingClientAction && !mappedItem.IsExcludedFromBpmMetrics)
        {
            deadlineVarianceMinutes = (int)Math.Round((DateTime.UtcNow - mappedItem.DecisionDeadlineUtc).TotalMinutes);
        }

        var followUpIntervals = timeline
            .Where(t => t.ObservedMinutesSincePreviousEvent.HasValue)
            .Select(t => t.ObservedMinutesSincePreviousEvent!.Value)
            .ToList();

        var avgFollowUpInterval = followUpIntervals.Count > 0
            ? Math.Round(followUpIntervals.Average(), 1)
            : (double?)null;

        string? excludedInterviewNote = null;
        if (mappedItem.HasExcludedAnomalousInterview)
        {
            excludedInterviewNote =
                "Una o más entrevistas asociadas presentan anomalía temporal histórica (p. ej. INT-0003) y han sido excluidas del cálculo de duración entrevista → presentación.";
        }

        var statusNote = mappedItem.IsExcludedFromBpmMetrics
            ? mappedItem.TemporalAnomalySummary ?? "Caso excluido de promedios BPM por anomalía temporal."
            : mappedItem.ObservedPresentationToResponseMinutes.HasValue
                ? "Secuencia temporal verificada: presentación y respuesta del cliente incluidas en métricas observadas."
                : "Caso en espera activa: el tiempo transcurrido se monitorea en vivo y se consolidará al registrar la respuesta formal.";

        return new ClientDecisionCaseBpmBreakdownDto
        {
            MinutesApplicationToPresentation = appToPresentationMinutes,
            MinutesLastValidInterviewToPresentation = mappedItem.ObservedInterviewToPresentationMinutes,
            LastValidInterviewReference = mappedItem.LatestValidInterviewCode != null
                ? $"{mappedItem.LatestValidInterviewCode} ({mappedItem.LatestValidInterviewOutcomeDisplayName})"
                : null,
            HasAnomalousInterviewExcluded = mappedItem.HasExcludedAnomalousInterview,
            ExcludedInterviewNote = excludedInterviewNote,
            MinutesPresentationToResponse = mappedItem.ObservedPresentationToResponseMinutes,
            MinutesCurrentPendingWait = mappedItem.ObservedPendingElapsedMinutes,
            MinutesDeadlineVariance = deadlineVarianceMinutes,
            FollowUpEventsCount = timeline.Count,
            AverageMinutesBetweenFollowUpEvents = avgFollowUpInterval,
            IsCaseValidForBpmAverages = !mappedItem.IsExcludedFromBpmMetrics,
            BpmCaseStatusNote = statusNote
        };
    }

    private static ClientDecisionSummaryMetricsDto BuildSummaryMetrics(
        IReadOnlyList<ClientDecisionListItemDto> items,
        int dueSoonThresholdHours)
    {
        var validResponseSamples = items
            .Where(i => !i.IsExcludedFromBpmMetrics &&
                        i.ObservedPresentationToResponseMinutes.HasValue &&
                        (i.IsDefinitive || i.DecisionDateUtc.HasValue) &&
                        !i.IsAdministrativelyClosed)
            .Select(i => i.ObservedPresentationToResponseMinutes!.Value)
            .ToList();

        var validInterviewToPresSamples = items
            .Where(i => !i.IsExcludedFromBpmMetrics && i.ObservedInterviewToPresentationMinutes.HasValue)
            .Select(i => i.ObservedInterviewToPresentationMinutes!.Value)
            .ToList();

        var anomaliesCount = items.Count(i => i.IsExcludedFromBpmMetrics || i.HasExcludedAnomalousInterview);

        return new ClientDecisionSummaryMetricsDto
        {
            TotalPresentedFinalistsCount = items.Count,
            PendingDecisionsCount = items.Count(i => i.IsPendingClientAction),
            ResponsesReceivedCount = items.Count(i => i.IsDefinitive || (i.DecisionDateUtc.HasValue && !i.IsAdministrativelyClosed)),
            DefinitiveResponsesCount = items.Count(i => i.IsDefinitive),
            ApprovedCount = items.Count(i => i.OutcomeCode == ClientDecisionOutcomeCodes.Aceptado),
            RejectedCount = items.Count(i => i.OutcomeCode == ClientDecisionOutcomeCodes.Rechazado),
            OnHoldClientActionCount = items.Count(i =>
                i.OutcomeCode is ClientDecisionOutcomeCodes.SolicitaInformacion
                    or ClientDecisionOutcomeCodes.SolicitaEvaluacion
                    or ClientDecisionOutcomeCodes.EnEspera),
            AdministrativelyClosedCount = items.Count(i => i.IsAdministrativelyClosed),
            OverdueDecisionsCount = items.Count(i => i.IsOverdue),
            DueSoonDecisionsCount = items.Count(i => i.IsDueSoon),
            OnTrackDecisionsCount = items.Count(i => i.SlaAlertCode == ClientDecisionSlaAlertStates.EnPlazo),
            RespondedOnTimeCount = items.Count(i => i.SlaAlertCode == ClientDecisionSlaAlertStates.RespondidoEnPlazo),
            RespondedLateCount = items.Count(i => i.SlaAlertCode == ClientDecisionSlaAlertStates.RespondidoFueraDePlazo),
            CasesRequiringFollowUpCount = items.Count(i => i.RequiresFollowUp),
            AverageValidResponseMinutes = validResponseSamples.Count > 0
                ? Math.Round(validResponseSamples.Average(), 1)
                : null,
            AverageValidInterviewToPresentationMinutes = validInterviewToPresSamples.Count > 0
                ? Math.Round(validInterviewToPresSamples.Average(), 1)
                : null,
            TemporalAnomaliesExcludedCount = anomaliesCount,
            SyntheticCasesCount = items.Count(i => i.IsSyntheticData),
            OperationalRealCasesCount = items.Count(i => !i.IsSyntheticData),
            AppliedDueSoonThresholdHours = dueSoonThresholdHours,
            DueSoonThresholdLabel = $"Umbral preventivo configurable: {dueSoonThresholdHours} h antes de la fecha límite",
            BpmMethodologyNote =
                "Métricas observadas calculadas exclusivamente con marcas UTC reales de PostgreSQL y secuencia temporal coherente. Separadas estrictamente de las estimaciones académicas de Bizagi."
        };
    }

    private async Task<AcademicVsOperationalComparisonDto> BuildAcademicVsOperationalComparisonAsync(
        IReadOnlyList<ClientDecisionListItemDto> items,
        IReadOnlyDictionary<string, IReadOnlyList<AuditLog>> logsByEntityId,
        CancellationToken cancellationToken)
    {
        var benchmarkEntity = await _dbContext.BpmBenchmarkReferences
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.BenchmarkCode == AcademicBpmBenchmarks.ReclutamientoBenchmarkCode, cancellationToken);

        var academic = new AcademicBizagiReferenceDto
        {
            BenchmarkCode = benchmarkEntity?.BenchmarkCode ?? AcademicBpmBenchmarks.ReclutamientoBenchmarkCode,
            ProcessName = benchmarkEntity?.ProcessName ?? "Reclutamiento y Selección de Personal (Modelo Académico Bizagi)",
            TotalCycleAsIsMinutes = benchmarkEntity?.AsIsMinutes ?? AcademicBpmBenchmarks.AsIsMinutes,
            TotalCycleToBeEstimatedMinutes = benchmarkEntity?.ToBeEstimatedMinutes ?? AcademicBpmBenchmarks.ToBeEstimatedMinutes,
            ExpectedCycleReductionPercentage = benchmarkEntity?.ExpectedReductionPercentage ?? AcademicBpmBenchmarks.ExpectedReductionPercentage,
            InterviewCoordinationAsIsMinutes = AcademicBpmBenchmarks.InterviewCoordinationAsIsMinutes,
            InterviewCoordinationToBeMinutes = AcademicBpmBenchmarks.InterviewCoordinationToBeMinutes,
            ClientDecisionWaitAsIsMinutes = AcademicBpmBenchmarks.ClientDecisionWaitAsIsMinutes,
            ClientDecisionWaitToBeMinutes = AcademicBpmBenchmarks.ClientDecisionWaitToBeMinutes,
            IsAcademicReferenceOnly = true,
            MethodologyDisclaimer =
                "Cifras teóricas estimadas en la simulación académica de Bizagi (curso Aplicaciones Administrativas). No representan tiempos reales obtenidos en producción.",
            KeySubprocesses = new[]
            {
                new AcademicBizagiSubprocessBenchmarkDto
                {
                    StageName = "Espera para coordinación de entrevistas",
                    AsIsMinutes = AcademicBpmBenchmarks.InterviewCoordinationAsIsMinutes,
                    ToBeEstimatedMinutes = AcademicBpmBenchmarks.InterviewCoordinationToBeMinutes,
                    EstimatedReductionPercentage = 75.00m
                },
                new AcademicBizagiSubprocessBenchmarkDto
                {
                    StageName = "Espera de decisión del cliente",
                    AsIsMinutes = AcademicBpmBenchmarks.ClientDecisionWaitAsIsMinutes,
                    ToBeEstimatedMinutes = AcademicBpmBenchmarks.ClientDecisionWaitToBeMinutes,
                    EstimatedReductionPercentage = 66.67m
                },
                new AcademicBizagiSubprocessBenchmarkDto
                {
                    StageName = "Tiempo de ciclo total estimado",
                    AsIsMinutes = benchmarkEntity?.AsIsMinutes ?? AcademicBpmBenchmarks.AsIsMinutes,
                    ToBeEstimatedMinutes = benchmarkEntity?.ToBeEstimatedMinutes ?? AcademicBpmBenchmarks.ToBeEstimatedMinutes,
                    EstimatedReductionPercentage = benchmarkEntity?.ExpectedReductionPercentage ?? AcademicBpmBenchmarks.ExpectedReductionPercentage
                }
            }
        };

        var validResponseSamples = items
            .Where(i => !i.IsExcludedFromBpmMetrics &&
                        i.ObservedPresentationToResponseMinutes.HasValue &&
                        (i.IsDefinitive || i.DecisionDateUtc.HasValue) &&
                        !i.IsAdministrativelyClosed)
            .Select(i => i.ObservedPresentationToResponseMinutes!.Value)
            .ToList();

        var validPendingSamples = items
            .Where(i => !i.IsExcludedFromBpmMetrics && i.IsPendingClientAction && i.ObservedPendingElapsedMinutes.HasValue)
            .Select(i => i.ObservedPendingElapsedMinutes!.Value)
            .ToList();

        var validInterviewSamples = items
            .Where(i => !i.IsExcludedFromBpmMetrics && i.ObservedInterviewToPresentationMinutes.HasValue)
            .Select(i => i.ObservedInterviewToPresentationMinutes!.Value)
            .ToList();

        var allFollowUpIntervals = new List<int>();
        foreach (var item in items.Where(i => !i.IsExcludedFromBpmMetrics))
        {
            logsByEntityId.TryGetValue(item.DecisionCode, out var entityLogs);
            if (entityLogs is null || entityLogs.Count == 0)
            {
                continue;
            }

            var timestamps = new List<DateTime> { item.PresentedAtUtc };
            foreach (var l in entityLogs)
            {
                var p = ParseFollowUpLogMetadata(l.Details);
                timestamps.Add(p.OccurredAtUtc ?? CostaRicaTimeHelper.EnsureUtc(l.Timestamp));
            }

            var orderedTs = timestamps.Distinct().OrderBy(t => t).ToList();
            for (var idx = 1; idx < orderedTs.Count; idx++)
            {
                var diff = (int)Math.Round((orderedTs[idx] - orderedTs[idx - 1]).TotalMinutes);
                if (diff >= 0)
                {
                    allFollowUpIntervals.Add(diff);
                }
            }
        }

        var syntheticCount = items.Count(i => i.IsSyntheticData);
        var realCount = items.Count(i => !i.IsSyntheticData);

        var observed = new ObservedClientDecisionBpmMetricsDto
        {
            ValidRespondedCasesCount = validResponseSamples.Count,
            AveragePresentationToResponseMinutes = validResponseSamples.Count > 0
                ? Math.Round(validResponseSamples.Average(), 1)
                : null,
            ValidActivePendingCasesCount = validPendingSamples.Count,
            AverageCurrentPendingElapsedMinutes = validPendingSamples.Count > 0
                ? Math.Round(validPendingSamples.Average(), 1)
                : null,
            ValidInterviewToPresentationCasesCount = validInterviewSamples.Count,
            AverageInterviewToPresentationMinutes = validInterviewSamples.Count > 0
                ? Math.Round(validInterviewSamples.Average(), 1)
                : null,
            ValidFollowUpIntervalsCount = allFollowUpIntervals.Count,
            AverageMinutesBetweenFollowUps = allFollowUpIntervals.Count > 0
                ? Math.Round(allFollowUpIntervals.Average(), 1)
                : null,
            ExcludedTemporalAnomalyRecordsCount = items.Count(i => i.IsExcludedFromBpmMetrics),
            ExcludedLinkedInterviewAnomaliesCount = items.Count(i => i.HasExcludedAnomalousInterview),
            SyntheticRecordsInSampleCount = syntheticCount,
            OperationalNonSyntheticRecordsCount = realCount,
            SampleCompositionNote = items.Count == 0
                ? "Sin presentaciones registradas aún."
                : $"Muestra observada: {items.Count} expediente(s) en PostgreSQL ({syntheticCount} dato(s) sintético(s) de demostración y {realCount} registro(s) operativo(s) no sintético(s))."
        };

        return new AcademicVsOperationalComparisonDto
        {
            AcademicBizagiDesign = academic,
            ObservedAgileTalent360 = observed,
            SeparationRuleNote =
                "Las metas académicas del rediseño en Bizagi se muestran únicamente con fines comparativos universitarios y nunca se combinan ni promedian con los registros operativos reales o sintéticos de PostgreSQL."
        };
    }

    private static (string SlaAlertCode, bool IsOverdue, bool IsDueSoon, int? OverdueMinutes, int? RemainingMinutesUntilDeadline) ComputeSlaState(
        ClientDecision decision,
        string outcomeCode,
        DateTime nowUtc,
        int dueSoonThresholdHours)
    {
        var deadlineUtc = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDeadlineUtc);

        if (ClientDecisionOutcomeCodes.IsAdministrativelyClosed(outcomeCode))
        {
            return (ClientDecisionSlaAlertStates.CerradoSinRespuesta, false, false, null, null);
        }

        if (ClientDecisionOutcomeCodes.IsDefinitive(outcomeCode) && decision.DecisionDateUtc.HasValue)
        {
            var responseUtc = CostaRicaTimeHelper.EnsureUtc(decision.DecisionDateUtc.Value);
            if (responseUtc <= deadlineUtc)
            {
                return (ClientDecisionSlaAlertStates.RespondidoEnPlazo, false, false, null, null);
            }

            var lateMinutes = Math.Max(1, (int)Math.Round((responseUtc - deadlineUtc).TotalMinutes));
            return (ClientDecisionSlaAlertStates.RespondidoFueraDePlazo, false, false, lateMinutes, null);
        }

        var remainingMinutes = (int)Math.Round((deadlineUtc - nowUtc).TotalMinutes);
        if (nowUtc > deadlineUtc)
        {
            var overdueMinutes = Math.Max(1, (int)Math.Round((nowUtc - deadlineUtc).TotalMinutes));
            return (ClientDecisionSlaAlertStates.Vencido, true, false, overdueMinutes, 0);
        }

        var thresholdMinutes = dueSoonThresholdHours * 60;
        if (remainingMinutes <= thresholdMinutes)
        {
            return (ClientDecisionSlaAlertStates.ProximoAVencer, false, true, null, Math.Max(0, remainingMinutes));
        }

        return (ClientDecisionSlaAlertStates.EnPlazo, false, false, null, Math.Max(0, remainingMinutes));
    }

    private static string ResolveOutcomeCode(string databaseStatus, string? subOutcomeCode)
    {
        if (databaseStatus == ClientDecisionStatuses.Aceptado)
        {
            return ClientDecisionOutcomeCodes.Aceptado;
        }

        if (databaseStatus == ClientDecisionStatuses.Rechazado)
        {
            return ClientDecisionOutcomeCodes.Rechazado;
        }

        if (databaseStatus == ClientDecisionStatuses.Pendiente)
        {
            return ClientDecisionOutcomeCodes.Pendiente;
        }

        if (databaseStatus == ClientDecisionStatuses.EnEspera)
        {
            if (subOutcomeCode is ClientDecisionOutcomeCodes.SolicitaInformacion
                or ClientDecisionOutcomeCodes.SolicitaEvaluacion
                or ClientDecisionOutcomeCodes.CanceladoRetirado
                or ClientDecisionOutcomeCodes.EnEspera)
            {
                return subOutcomeCode;
            }

            return ClientDecisionOutcomeCodes.EnEspera;
        }

        return databaseStatus;
    }

    private static string BuildDefaultNextAction(string outcomeCode, string slaAlertCode)
    {
        if (outcomeCode == ClientDecisionOutcomeCodes.Aceptado)
        {
            return "Coordinar formalización separada de oferta económica, aceptación y contratación (no ejecutada automáticamente).";
        }

        if (outcomeCode == ClientDecisionOutcomeCodes.Rechazado)
        {
            return "Registrar retroalimentación en el expediente y evaluar presentación de otro candidato elegible en la vacante.";
        }

        if (outcomeCode == ClientDecisionOutcomeCodes.SolicitaInformacion)
        {
            return "Remitir referencias, portafolio o información solicitada por el cliente y acordar nueva fecha compromiso.";
        }

        if (outcomeCode == ClientDecisionOutcomeCodes.SolicitaEvaluacion)
        {
            return "Coordinar evaluación técnica o entrevista adicional solicitada por el cliente.";
        }

        if (outcomeCode == ClientDecisionOutcomeCodes.CanceladoRetirado)
        {
            return "Caso cerrado administrativamente sin decisión de selección.";
        }

        return slaAlertCode switch
        {
            ClientDecisionSlaAlertStates.Vencido => "Plazo vencido: contactar de inmediato al referente del cliente o actualizar fecha compromiso.",
            ClientDecisionSlaAlertStates.ProximoAVencer => "Enviar recordatorio ejecutivo preventivo al cliente antes del vencimiento.",
            _ => "Dar seguimiento oportuno con el contacto del cliente dentro del plazo acordado."
        };
    }

    private int ResolveDueSoonThresholdHours(int? requestedHours)
    {
        if (requestedHours.HasValue)
        {
            return Math.Clamp(
                requestedHours.Value,
                AcademicBpmBenchmarks.MinDueSoonThresholdHours,
                AcademicBpmBenchmarks.MaxDueSoonThresholdHours);
        }

        if (int.TryParse(_configuration["ClientDecisions:DueSoonThresholdHours"], out var configured))
        {
            return Math.Clamp(
                configured,
                AcademicBpmBenchmarks.MinDueSoonThresholdHours,
                AcademicBpmBenchmarks.MaxDueSoonThresholdHours);
        }

        return AcademicBpmBenchmarks.DefaultDueSoonThresholdHours;
    }

    private async Task<string> ResolveInternalActorNameAsync(
        long? teamMemberId,
        string? explicitName,
        string? fallbackName,
        CancellationToken cancellationToken)
    {
        if (teamMemberId.HasValue)
        {
            var member = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == teamMemberId.Value && t.IsActive, cancellationToken);

            if (member is null)
            {
                throw new DomainValidationException(
                    $"El integrante interno seleccionado (#{teamMemberId.Value}) no existe o está inactivo.");
            }

            return member.FullName;
        }

        if (!string.IsNullOrWhiteSpace(explicitName))
        {
            return explicitName.Trim();
        }

        return !string.IsNullOrWhiteSpace(fallbackName)
            ? fallbackName.Trim()
            : "Coordinación de Reclutamiento";
    }

    private static DateTime ParseClientInputDateTimeAsUtc(DateTime input)
    {
        if (input.Kind == DateTimeKind.Utc)
        {
            return input;
        }

        if (input.Kind == DateTimeKind.Local)
        {
            return input.ToUniversalTime();
        }

        // Cuando un formulario envía fecha/hora sin zona (DateTimeKind.Unspecified),
        // se interpreta en hora oficial de Costa Rica (UTC-6, sin horario de verano).
        var crOffset = new DateTimeOffset(input, TimeSpan.FromHours(-6));
        return crOffset.UtcDateTime;
    }

    private static string ComposeFollowUpAuditDetails(
        string humanReadableText,
        string actionTypeCode,
        DateTime occurredAtUtc,
        string? responsibleName,
        string? channelCode,
        string? clientContactName,
        DateTime? previousDeadlineUtc,
        DateTime? newDeadlineUtc)
    {
        var pairs = new List<string>
        {
            $"Tipo={SanitizeToken(actionTypeCode, 40)}",
            $"FechaUtc={CostaRicaTimeHelper.EnsureUtc(occurredAtUtc):O}"
        };

        AppendPair(pairs, "Resp", responsibleName, 110);
        AppendPair(pairs, "Canal", channelCode, 45);
        AppendPair(pairs, "Contacto", clientContactName, 110);

        if (previousDeadlineUtc.HasValue)
        {
            pairs.Add($"PrevLim={CostaRicaTimeHelper.EnsureUtc(previousDeadlineUtc.Value):O}");
        }

        if (newDeadlineUtc.HasValue)
        {
            pairs.Add($"NuevoLim={CostaRicaTimeHelper.EnsureUtc(newDeadlineUtc.Value):O}");
        }

        var suffix = $"[SegMeta:{string.Join("|", pairs)}]";
        var clean = humanReadableText.Trim();
        const int maxLen = 1990;
        var maxClean = Math.Max(60, maxLen - suffix.Length - 2);
        if (clean.Length > maxClean)
        {
            clean = clean[..(maxClean - 3)].TrimEnd() + "...";
        }

        return $"{clean} {suffix}";
    }

    private static ParsedFollowUpLogMetadata ParseFollowUpLogMetadata(string? rawDetails)
    {
        if (string.IsNullOrWhiteSpace(rawDetails))
        {
            return new ParsedFollowUpLogMetadata("Acción registrada.", string.Empty, null, null, null, null, null, null);
        }

        var match = FollowUpMetaRegex.Match(rawDetails);
        if (!match.Success)
        {
            return new ParsedFollowUpLogMetadata(rawDetails.Trim(), string.Empty, null, null, null, null, null, null);
        }

        var clean = rawDetails[..match.Index].Trim();
        var map = ParsePipeKeyValues(match.Groups["payload"].Value);

        DateTime? occurredUtc = null;
        if (map.TryGetValue("FechaUtc", out var dtRaw) &&
            DateTime.TryParse(dtRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsedDt))
        {
            occurredUtc = CostaRicaTimeHelper.EnsureUtc(parsedDt);
        }

        return new ParsedFollowUpLogMetadata(
            CleanNotes: string.IsNullOrWhiteSpace(clean) ? "Acción registrada." : clean,
            ActionTypeCode: GetMapValue(map, "Tipo") ?? string.Empty,
            OccurredAtUtc: occurredUtc,
            ResponsibleName: GetMapValue(map, "Resp"),
            ChannelCode: GetMapValue(map, "Canal"),
            ClientContactName: GetMapValue(map, "Contacto"),
            PreviousDeadlineIso: GetMapValue(map, "PrevLim"),
            NewDeadlineIso: GetMapValue(map, "NuevoLim"));
    }

    private static string? StripFollowUpMetaFromAuditDetails(string? rawDetails)
    {
        if (string.IsNullOrWhiteSpace(rawDetails))
        {
            return rawDetails;
        }

        var match = FollowUpMetaRegex.Match(rawDetails);
        return match.Success ? rawDetails[..match.Index].Trim() : rawDetails.Trim();
    }

    private static string BuildCombinedCleanObservations(
        string? previousCleanObservations,
        string newReasonOrObservations,
        string? correctionReason)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(previousCleanObservations))
        {
            parts.Add(previousCleanObservations.Trim());
        }

        if (!string.IsNullOrWhiteSpace(correctionReason))
        {
            parts.Add($"[Rectificación auditada: {correctionReason.Trim()}] {newReasonOrObservations}");
        }
        else
        {
            parts.Add($"Respuesta del cliente: {newReasonOrObservations}");
        }

        return string.Join(" — ", parts);
    }

    private static string FormatDurationSpanish(int totalMinutes)
    {
        if (totalMinutes < 60)
        {
            return $"{totalMinutes} min";
        }

        var days = totalMinutes / 1440;
        var remMinutes = totalMinutes % 1440;
        var hours = remMinutes / 60;
        var mins = remMinutes % 60;

        if (days > 0)
        {
            return hours > 0 ? $"{days} d {hours} h" : $"{days} d";
        }

        return mins > 0 ? $"{hours} h {mins} min" : $"{hours} h";
    }

    private static Dictionary<string, string> ParsePipeKeyValues(string payload)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var token in payload.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = token.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }

            var key = token[..idx].Trim();
            var val = token[(idx + 1)..].Trim();
            dict[key] = val;
        }

        return dict;
    }

    private static string? GetMapValue(Dictionary<string, string> map, string key) =>
        map.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val : null;

    private static void AppendPair(List<string> pairs, string key, string? value, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        pairs.Add($"{key}={SanitizeToken(value, maxLen)}");
    }

    private static string SanitizeToken(string raw, int maxLen)
    {
        var cleaned = raw
            .Replace('[', '(')
            .Replace(']', ')')
            .Replace('|', '/')
            .Replace('=', ':')
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();

        return cleaned.Length <= maxLen ? cleaned : cleaned[..maxLen].TrimEnd();
    }
}
