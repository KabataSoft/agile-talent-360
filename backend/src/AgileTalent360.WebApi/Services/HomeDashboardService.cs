using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.ClientDecisions;
using AgileTalent360.WebApi.DTOs.Dashboard;
using AgileTalent360.WebApi.DTOs.Erp;
using AgileTalent360.WebApi.DTOs.Interviews;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public interface IHomeDashboardService
{
    Task<HomeDashboardResponseDto> GetHomeDashboardAsync(
        int? dueSoonHours = null,
        CancellationToken cancellationToken = default);
}

public sealed class HomeDashboardService : IHomeDashboardService
{
    private static readonly (string Code, string Label, int Order, bool IsTerminal, string Module)[] OrderedFunnelStages =
    {
        (JobApplicationStatuses.Postulado, "Postulado", 1, false, "talento-candidatos"),
        (JobApplicationStatuses.FiltroCurricular, "Filtro curricular", 2, false, "talento-candidatos"),
        (JobApplicationStatuses.EnEntrevistas, "En entrevistas", 3, false, "talento-entrevistas"),
        (JobApplicationStatuses.Referencias, "Referencias", 4, false, "talento-candidatos"),
        (JobApplicationStatuses.TernaFinal, "Terna finalista", 5, false, "talento-seguimiento"),
        (JobApplicationStatuses.OfertaPresentada, "Oferta presentada", 6, false, "talento-seguimiento"),
        (JobApplicationStatuses.Contratado, "Contratado", 7, true, "talento-candidatos"),
        (JobApplicationStatuses.Descartado, "Descartado", 8, true, "talento-candidatos")
    };

    private readonly ApplicationDbContext _dbContext;
    private readonly IErpManagementService _erpService;
    private readonly IInterviewManagementService _interviewService;
    private readonly IClientDecisionManagementService _clientDecisionService;

    public HomeDashboardService(
        ApplicationDbContext dbContext,
        IErpManagementService erpService,
        IInterviewManagementService interviewService,
        IClientDecisionManagementService clientDecisionService)
    {
        _dbContext = dbContext;
        _erpService = erpService;
        _interviewService = interviewService;
        _clientDecisionService = clientDecisionService;
    }

    public async Task<HomeDashboardResponseDto> GetHomeDashboardAsync(
        int? dueSoonHours = null,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var effectiveDueSoonHours = dueSoonHours.HasValue && dueSoonHours.Value is >= 1 and <= 168
            ? dueSoonHours.Value
            : AcademicBpmBenchmarks.DefaultDueSoonThresholdHours;

        // 1. Consultas por lotes sin N+1 sobre PostgreSQL
        var clients = await _dbContext.Clients
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var opportunities = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var contracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Service)
            .ToListAsync(cancellationToken);

        var services = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var vacancies = await _dbContext.JobPositions
            .AsNoTracking()
            .Include(j => j.Client)
            .Include(j => j.Service)
            .OrderByDescending(j => j.OpenedAtUtc)
            .ThenByDescending(j => j.Id)
            .ToListAsync(cancellationToken);

        var candidatesFlags = await _dbContext.Candidates
            .AsNoTracking()
            .Select(c => new { c.Id, c.IsSyntheticData })
            .ToListAsync(cancellationToken);

        var applications = await _dbContext.JobApplications
            .AsNoTracking()
            .Include(a => a.Interviews)
            .Include(a => a.ClientDecision)
            .ToListAsync(cancellationToken);

        var revenueFlags = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Select(r => new { r.Id, r.IsSyntheticData, r.EconomicStatus })
            .ToListAsync(cancellationToken);

        var costFlags = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Select(c => new { c.Id, c.IsSyntheticData })
            .ToListAsync(cancellationToken);

        // 2. Reutilización directa de servicios de dominio ya validados (ERP, Entrevistas y Decisiones BPM)
        var erpOverview = await _erpService.GetOverviewAsync(cancellationToken: cancellationToken);

        var interviewsOverview = await _interviewService.GetInterviewsAsync(
            page: 1,
            pageSize: 100,
            cancellationToken: cancellationToken);

        var decisionsOverview = await _clientDecisionService.GetClientDecisionsAsync(
            dueSoonHours: effectiveDueSoonHours,
            page: 1,
            pageSize: 100,
            cancellationToken: cancellationToken);

        // 3. Clasificación de composición de datos (Sintéticos de demostración vs. Operativos reales)
        var dataComposition = BuildDataComposition(
            clients,
            opportunities,
            contracts,
            services,
            vacancies,
            candidatesFlags.Select(c => c.IsSyntheticData).ToList(),
            applications,
            interviewsOverview.Items,
            decisionsOverview.Items,
            revenueFlags.Select(r => r.IsSyntheticData).ToList(),
            costFlags.Select(c => c.IsSyntheticData).ToList());

        // 4. Sección B: Comercial y Servicios
        var commercialSection = BuildCommercialAndServicesSection(
            clients,
            opportunities,
            contracts,
            services,
            erpOverview);

        // 5. Sección C: Talento, Entrevistas y BPM
        var talentAndBpmSection = BuildTalentAndBpmSection(
            vacancies,
            candidatesFlags.Count,
            applications,
            interviewsOverview,
            decisionsOverview,
            nowUtc);

        // 6. Sección D: Economía ERP
        var economicsSection = BuildEconomicsSection(
            erpOverview,
            revenueFlags.Count,
            revenueFlags.Count(r => r.IsSyntheticData),
            costFlags.Count,
            costFlags.Count(c => c.IsSyntheticData));

        // 7. Sección E: Atención requerida (priorización determinística sobre casos reales persistidos)
        var priorityActions = BuildPriorityActions(
            contracts,
            services,
            vacancies,
            applications,
            interviewsOverview.Items,
            decisionsOverview.Items,
            erpOverview.Services,
            nowUtc,
            effectiveDueSoonHours);

        var criticalCount = priorityActions.Count(a => a.SeverityCode == "Critica");
        var overdueTotal =
            talentAndBpmSection.OverdueClientDecisionsCount +
            talentAndBpmSection.OverduePendingInterviewsCount +
            talentAndBpmSection.OverdueTargetFillVacanciesCount;

        // 8. Sección A: Resumen ejecutivo superior
        var executiveSummary = new HomeExecutiveSummaryDto
        {
            ActiveOrInExecutionServicesCount = commercialSection.ActiveOrInExecutionServicesCount,
            PendingActivationTotalCount = commercialSection.PendingActivationTotalCount,
            OpenProcessVacanciesCount = talentAndBpmSection.OpenProcessVacanciesCount,
            OpenProcessPlazasCount = talentAndBpmSection.OpenProcessPlazasCount,
            ActiveApplicationsCount = talentAndBpmSection.ActiveApplicationsCount,
            RegisteredCandidatesCount = talentAndBpmSection.RegisteredCandidatesCount,
            PriorityAttentionCount = priorityActions.Count,
            CriticalAttentionCount = criticalCount,
            OverdueItemsTotalCount = overdueTotal,
            ContractedValueCrc = economicsSection.Crc.ContractedValue,
            ContractedValueUsd = economicsSection.Usd.ContractedValue,
            RealizedResultCrc = economicsSection.Crc.RealizedResult,
            RealizedResultUsd = economicsSection.Usd.RealizedResult,
            RealizedMarginPercentCrc = economicsSection.Crc.RealizedMarginPercent,
            RealizedMarginPercentUsd = economicsSection.Usd.RealizedMarginPercent
        };

        return new HomeDashboardResponseDto
        {
            GeneratedAtUtcIso = nowUtc.ToString("o"),
            GeneratedAtCostaRicaIso = CostaRicaTimeHelper.FormatCostaRicaIso(nowUtc),
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(nowUtc),
            AppliedDueSoonThresholdHours = effectiveDueSoonHours,
            DataComposition = dataComposition,
            ExecutiveSummary = executiveSummary,
            CommercialAndServices = commercialSection,
            TalentAndBpm = talentAndBpmSection,
            Economics = economicsSection,
            PriorityActions = priorityActions,
            CountingRules = BuildCountingRules()
        };
    }

    private static HomeDataCompositionDto BuildDataComposition(
        IReadOnlyList<Client> clients,
        IReadOnlyList<CommercialOpportunity> opportunities,
        IReadOnlyList<Contract> contracts,
        IReadOnlyList<Service> services,
        IReadOnlyList<JobPosition> vacancies,
        IReadOnlyList<bool> candidateSyntheticFlags,
        IReadOnlyList<JobApplication> applications,
        IReadOnlyList<InterviewListItemDto> interviews,
        IReadOnlyList<ClientDecisionListItemDto> decisions,
        IReadOnlyList<bool> revenueSyntheticFlags,
        IReadOnlyList<bool> costSyntheticFlags)
    {
        var allFlags = new List<bool>(
            clients.Count + opportunities.Count + contracts.Count + services.Count +
            vacancies.Count + candidateSyntheticFlags.Count + applications.Count +
            interviews.Count + decisions.Count + revenueSyntheticFlags.Count + costSyntheticFlags.Count);

        allFlags.AddRange(clients.Select(x => x.IsSyntheticData));
        allFlags.AddRange(opportunities.Select(x => x.IsSyntheticData));
        allFlags.AddRange(contracts.Select(x => x.IsSyntheticData));
        allFlags.AddRange(services.Select(x => x.IsSyntheticData));
        allFlags.AddRange(vacancies.Select(x => x.IsSyntheticData));
        allFlags.AddRange(candidateSyntheticFlags);
        allFlags.AddRange(applications.Select(x => x.IsSyntheticData));
        allFlags.AddRange(interviews.Select(x => x.IsSyntheticData));
        allFlags.AddRange(decisions.Select(x => x.IsSyntheticData));
        allFlags.AddRange(revenueSyntheticFlags);
        allFlags.AddRange(costSyntheticFlags);

        var total = allFlags.Count;
        var syntheticCount = allFlags.Count(f => f);
        var realCount = total - syntheticCount;
        var hasSynthetic = syntheticCount > 0;
        var hasReal = realCount > 0;

        string badge;
        string notice;

        if (total == 0)
        {
            badge = "Base sin registros operativos";
            notice = "No existen registros comerciales, operativos ni financieros persistidos actualmente en PostgreSQL.";
        }
        else if (hasSynthetic && !hasReal)
        {
            badge = "Datos sintéticos persistidos en PostgreSQL (Demo académica)";
            notice =
                $"La totalidad de los {total} registros evaluados proviene de PostgreSQL y está marcada como dato sintético de demostración universitaria (IsSyntheticData = true). " +
                "Los cálculos son 100 % reales sobre la base de datos y se distinguen estrictamente de la simulación teórica de Bizagi (-33,5 %).";
        }
        else if (hasSynthetic && hasReal)
        {
            badge = "Composición mixta: Operación real + Demo sintética";
            notice =
                $"Indicadores calculados en vivo desde PostgreSQL sobre {total} registros ({realCount} operativos no sintéticos y {syntheticCount} sintéticos de demostración). " +
                "Las metas académicas de Bizagi se mantienen aisladas.";
        }
        else
        {
            badge = "Operación real no sintética";
            notice =
                $"Indicadores calculados en vivo desde PostgreSQL sobre {realCount} registros operativos no sintéticos.";
        }

        return new HomeDataCompositionDto
        {
            HasAnyPersistedRecords = total > 0,
            TotalCoreRecordsEvaluated = total,
            SyntheticDemoRecordsCount = syntheticCount,
            OperationalNonSyntheticRecordsCount = realCount,
            ContainsSyntheticDemoData = hasSynthetic,
            ContainsOperationalRealData = hasReal,
            ClassificationBadgeLabel = badge,
            TransparencyNotice = notice
        };
    }

    private static HomeCommercialAndServicesDto BuildCommercialAndServicesSection(
        IReadOnlyList<Client> clients,
        IReadOnlyList<CommercialOpportunity> opportunities,
        IReadOnlyList<Contract> contracts,
        IReadOnlyList<Service> services,
        ErpOverviewResponseDto erpOverview)
    {
        var activeClients = clients.Count(c => c.IsActive);
        var inactiveClients = clients.Count - activeClients;

        var openOpps = opportunities.Where(o => o.Status == OpportunityStatuses.Abierta).ToList();
        var negotiationOpps = openOpps.Count(o => o.Stage == OpportunityStages.Negociacion);
        var proposalOpps = openOpps.Count(o => o.Stage == OpportunityStages.PropuestaEnviada);
        var earlyOpps = openOpps.Count(o =>
            o.Stage == OpportunityStages.Contacto || o.Stage == OpportunityStages.ReunionNecesidades);

        var wonOpps = opportunities.Count(o => o.Status == OpportunityStatuses.Ganada);
        var lostOpps = opportunities.Count(o => o.Status == OpportunityStatuses.Perdida);

        var openPipeCrc = decimal.Round(
            openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.EstimatedAmount),
            2, MidpointRounding.AwayFromZero);
        var weightedPipeCrc = decimal.Round(
            openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.GetWeightedForecast().Amount),
            2, MidpointRounding.AwayFromZero);

        var openPipeUsd = decimal.Round(
            openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.EstimatedAmount),
            2, MidpointRounding.AwayFromZero);
        var weightedPipeUsd = decimal.Round(
            openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.GetWeightedForecast().Amount),
            2, MidpointRounding.AwayFromZero);

        var acceptedContracts = contracts.Where(c => c.IsAccepted && c.Status == ContractStatuses.Aceptado).ToList();
        var pendingOrDraftContracts = contracts.Count(c =>
            c.Status == ContractStatuses.Borrador || c.Status == ContractStatuses.PendienteAceptacion);
        var cancelledContracts = contracts.Count(c => c.Status == ContractStatuses.Cancelado);

        var contractedCrc = decimal.Round(
            acceptedContracts.Where(c => c.Currency == CurrencyCodes.CRC).Sum(c => c.AgreedAmount),
            2, MidpointRounding.AwayFromZero);
        var contractedUsd = decimal.Round(
            acceptedContracts.Where(c => c.Currency == CurrencyCodes.USD).Sum(c => c.AgreedAmount),
            2, MidpointRounding.AwayFromZero);

        var activeOnlyServices = services.Count(s => s.Status == ServiceStatuses.Activo);
        var inExecOnlyServices = services.Count(s => s.Status == ServiceStatuses.EnEjecucion);
        var pendingActivationOrders = services.Count(s => s.Status == ServiceStatuses.PendienteActivacion);
        var acceptedWithoutOrder = acceptedContracts.Count(c =>
            c.Service == null && (c.Client == null || c.Client.IsActive));
        var suspendedServices = services.Count(s => s.Status == ServiceStatuses.Suspendido);
        var completedServices = services.Count(s => s.Status == ServiceStatuses.Finalizado);

        var erpRowLookup = erpOverview.Services.ToDictionary(s => s.ServiceId);
        var servicesSnapshot = services
            .OrderBy(s => s.Status is ServiceStatuses.Activo or ServiceStatuses.EnEjecucion ? 0 : 1)
            .ThenByDescending(s => s.Id)
            .Take(6)
            .Select(s =>
            {
                erpRowLookup.TryGetValue(s.Id, out var erpRow);
                return new HomeServiceSnapshotItemDto
                {
                    ServiceId = s.Id,
                    ServiceCode = s.ServiceCode,
                    CatalogName = s.ServiceCatalogItem?.Name ?? "Servicio contratado",
                    Status = s.Status,
                    StatusDisplayName = GetServiceStatusDisplayName(s.Status),
                    ClientId = s.ClientId,
                    ClientCode = s.Client?.ClientCode ?? string.Empty,
                    ClientName = s.Client?.Name ?? string.Empty,
                    ContractId = s.ContractId,
                    ContractNumber = s.Contract?.ContractNumber ?? string.Empty,
                    ContractAgreedAmount = decimal.Round(s.Contract?.AgreedAmount ?? 0m, 2, MidpointRounding.AwayFromZero),
                    ContractCurrency = s.Contract?.Currency ?? CurrencyCodes.CRC,
                    ResponsibleName = erpRow?.ResponsibleName ?? "Equipo Operativo",
                    LinkedVacanciesCount = s.JobPositions.Count,
                    ProfitabilityStatusCode = erpRow?.ProfitabilityStatusCode ?? "SinMovimientos",
                    ProfitabilityStatusLabel = erpRow?.ProfitabilityStatusLabel ?? "Sin movimientos económicos",
                    IsSyntheticData = s.IsSyntheticData
                };
            })
            .ToList();

        return new HomeCommercialAndServicesDto
        {
            ActiveClientsCount = activeClients,
            InactiveClientsCount = inactiveClients,
            TotalClientsCount = clients.Count,
            OpenOpportunitiesCount = openOpps.Count,
            InNegotiationOpportunitiesCount = negotiationOpps,
            ProposalSentOpportunitiesCount = proposalOpps,
            EarlyStageOpportunitiesCount = earlyOpps,
            WonOpportunitiesCount = wonOpps,
            LostOpportunitiesCount = lostOpps,
            TotalOpportunitiesCount = opportunities.Count,
            OpenPipelineAmountCrc = openPipeCrc,
            WeightedPipelineAmountCrc = weightedPipeCrc,
            OpenPipelineAmountUsd = openPipeUsd,
            WeightedPipelineAmountUsd = weightedPipeUsd,
            AcceptedContractsCount = acceptedContracts.Count,
            PendingOrDraftContractsCount = pendingOrDraftContracts,
            CancelledContractsCount = cancelledContracts,
            ContractedValueCrc = contractedCrc,
            ContractedValueUsd = contractedUsd,
            ActiveOrInExecutionServicesCount = activeOnlyServices + inExecOnlyServices,
            ActiveOnlyServicesCount = activeOnlyServices,
            InExecutionOnlyServicesCount = inExecOnlyServices,
            PendingActivationServiceOrdersCount = pendingActivationOrders,
            AcceptedContractsAwaitingServiceOrderCount = acceptedWithoutOrder,
            PendingActivationTotalCount = pendingActivationOrders + acceptedWithoutOrder,
            SuspendedServicesCount = suspendedServices,
            CompletedServicesCount = completedServices,
            TotalServiceOrdersCount = services.Count,
            CommercialGovernanceNote =
                "Regla comercial: una oportunidad ganada no equivale a dinero cobrado y un contrato aceptado representa valor contratado (no ingreso reconocido ni cobro recibido). CRC y USD se mantienen estrictamente separados.",
            ServicesSnapshot = servicesSnapshot
        };
    }

    private static HomeTalentAndBpmDto BuildTalentAndBpmSection(
        IReadOnlyList<JobPosition> vacancies,
        int registeredCandidatesCount,
        IReadOnlyList<JobApplication> applications,
        InterviewsListResponseDto interviewsOverview,
        ClientDecisionsListResponseDto decisionsOverview,
        DateTime nowUtc)
    {
        var openActiveVacancies = vacancies.Where(v => v.Status == JobPositionStatuses.Activa).ToList();
        var inEvalVacancies = vacancies.Where(v => v.Status == JobPositionStatuses.EnEvaluacion).ToList();
        var openProcessVacancies = vacancies
            .Where(v => v.Status == JobPositionStatuses.Activa || v.Status == JobPositionStatuses.EnEvaluacion)
            .ToList();

        var draftVacancies = vacancies.Count(v => v.Status == JobPositionStatuses.Borrador);
        var closedVacancies = vacancies.Count(v => v.Status == JobPositionStatuses.Cerrada);
        var cancelledVacancies = vacancies.Count(v => v.Status == JobPositionStatuses.Cancelada);

        var openPlazas = openProcessVacancies.Sum(v => v.PlazasCount);
        var totalPlazas = vacancies.Sum(v => v.PlazasCount);

        var highOrCriticalOpen = openProcessVacancies.Count(v =>
            v.Priority == JobPositionPriorities.Critica || v.Priority == JobPositionPriorities.Alta);

        var overdueTargetFill = openProcessVacancies.Count(v =>
            v.TargetFillDateUtc.HasValue && CostaRicaTimeHelper.EnsureUtc(v.TargetFillDateUtc.Value) < nowUtc);

        var totalApps = applications.Count;
        var activeApps = applications.Count(a => !JobApplicationStatuses.IsTerminal(a.Status));
        var ternaApps = applications.Count(a => a.Status == JobApplicationStatuses.TernaFinal);
        var ofertaApps = applications.Count(a => a.Status == JobApplicationStatuses.OfertaPresentada);
        var formalHires = applications.Count(a => a.Status == JobApplicationStatuses.Contratado);
        var discardedApps = applications.Count(a => a.Status == JobApplicationStatuses.Descartado);

        // Regla estricta: aprobación del cliente o entrevista favorable NO cuentan como contratación hasta que JobApplication.Status == 'Contratado'
        var approvedPendingHire = applications.Count(a =>
            a.Status != JobApplicationStatuses.Contratado &&
            a.Status != JobApplicationStatuses.Descartado &&
            a.ClientDecision != null &&
            a.ClientDecision.DecisionStatus == ClientDecisionStatuses.Aceptado);

        var favorableWithoutHire = applications.Count(a =>
            a.Status != JobApplicationStatuses.Contratado &&
            a.Interviews.Any(i =>
                i.Status == InterviewStatuses.Completada &&
                (i.ResultOutcome == InterviewOutcomes.Favorable || i.ResultOutcome == InterviewOutcomes.FavorableConObservaciones)));

        var countsByStage = applications
            .GroupBy(a => a.Status)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        var funnelStages = OrderedFunnelStages
            .Select(st =>
            {
                countsByStage.TryGetValue(st.Code, out var c);
                decimal? share = totalApps > 0
                    ? decimal.Round((decimal)c / totalApps * 100m, 1, MidpointRounding.AwayFromZero)
                    : null;

                return new HomeRecruitmentStageCountDto
                {
                    StageCode = st.Code,
                    StageLabel = st.Label,
                    SequenceOrder = st.Order,
                    ApplicationsCount = c,
                    ShareOfTotalPercent = share,
                    IsTerminal = st.IsTerminal,
                    TargetModule = st.Module
                };
            })
            .ToList();

        var appsByPosition = applications
            .GroupBy(a => a.JobPositionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var activeVacanciesSpotlight = vacancies
            .OrderBy(v => v.Status is JobPositionStatuses.Activa or JobPositionStatuses.EnEvaluacion ? 0 : 1)
            .ThenBy(v => GetPrioritySortOrder(v.Priority))
            .ThenByDescending(v => v.OpenedAtUtc)
            .Take(6)
            .Select(v =>
            {
                appsByPosition.TryGetValue(v.Id, out var posApps);
                posApps ??= new List<JobApplication>();
                var isOpen = v.Status is JobPositionStatuses.Activa or JobPositionStatuses.EnEvaluacion;
                var isOverdueFill = isOpen &&
                                    v.TargetFillDateUtc.HasValue &&
                                    CostaRicaTimeHelper.EnsureUtc(v.TargetFillDateUtc.Value) < nowUtc;

                return new HomeVacancySpotlightDto
                {
                    JobPositionId = v.Id,
                    JobCode = v.JobCode,
                    Title = v.Title,
                    ClientId = v.ClientId,
                    ClientName = v.Client?.Name ?? string.Empty,
                    ServiceId = v.ServiceId,
                    ServiceCode = v.Service?.ServiceCode,
                    Status = v.Status,
                    StatusDisplayName = VacancyManagementService.GetStatusDisplayName(v.Status),
                    Priority = v.Priority,
                    PlazasCount = v.PlazasCount,
                    TotalApplicationsCount = posApps.Count,
                    ActiveApplicationsCount = posApps.Count(a => !JobApplicationStatuses.IsTerminal(a.Status)),
                    FinalistsCount = posApps.Count(a =>
                        a.Status == JobApplicationStatuses.TernaFinal || a.Status == JobApplicationStatuses.OfertaPresentada),
                    OpenedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(v.OpenedAtUtc),
                    TargetFillDateNaturalCr = v.TargetFillDateUtc.HasValue
                        ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(v.TargetFillDateUtc.Value)
                        : null,
                    IsOverdueTargetFill = isOverdueFill,
                    IsSyntheticData = v.IsSyntheticData
                };
            })
            .ToList();

        var bpmSummary = decisionsOverview.Summary;
        var observedBpm = decisionsOverview.BpmComparison.ObservedAgileTalent360;
        var validResponseSamples = observedBpm.ValidRespondedCasesCount;
        decimal? avgResponseMinutes = validResponseSamples > 0 && bpmSummary.AverageValidResponseMinutes.HasValue
            ? decimal.Round((decimal)bpmSummary.AverageValidResponseMinutes.Value, 1, MidpointRounding.AwayFromZero)
            : null;

        var avgResponseDisplay = avgResponseMinutes.HasValue
            ? FormatDurationSpanish(avgResponseMinutes.Value)
            : "Sin datos suficientes";

        var evaluatedDeadlineResponses = bpmSummary.RespondedOnTimeCount + bpmSummary.RespondedLateCount;
        var hasComplianceData = evaluatedDeadlineResponses > 0;
        decimal? compliancePercent = hasComplianceData
            ? decimal.Round((decimal)bpmSummary.RespondedOnTimeCount / evaluatedDeadlineResponses * 100m, 1, MidpointRounding.AwayFromZero)
            : null;

        var excludedAnomalySummaries = new List<string>();
        foreach (var anomalousInt in interviewsOverview.Items.Where(i => i.HasTemporalAnomaly))
        {
            excludedAnomalySummaries.Add(
                $"INT-{anomalousInt.Id:D4} ({anomalousInt.CandidateFullName} · {anomalousInt.JobCode}): anomalía temporal histórica preservada e identificada; excluida de cálculos BPM.");
        }
        foreach (var anomalousDec in decisionsOverview.Items.Where(d => d.IsExcludedFromBpmMetrics))
        {
            excludedAnomalySummaries.Add(
                $"{anomalousDec.DecisionCode} ({anomalousDec.CandidateFullName} · {anomalousDec.PositionCode}): excluido de promedios BPM por inconsistencia de secuencia.");
        }

        var directDecisionAnomaliesCount = decisionsOverview.BpmComparison.ObservedAgileTalent360.ExcludedTemporalAnomalyRecordsCount;
        var totalExcludedAnomalies = interviewsOverview.TemporalAnomalyCount + directDecisionAnomaliesCount;

        // Agenda real de entrevistas pendientes/próximas y compromisos de decisión del cliente
        var commitments = BuildScheduledCommitments(interviewsOverview.Items, decisionsOverview.Items);

        // Cuellos de botella reales detectados desde PostgreSQL
        var bottlenecks = BuildObservedBottlenecks(
            interviewsOverview.OverduePendingCount,
            bpmSummary.OverdueDecisionsCount,
            bpmSummary.CasesRequiringFollowUpCount,
            overdueTargetFill,
            funnelStages);

        var bizagiRef = decisionsOverview.BpmComparison.AcademicBizagiDesign;

        return new HomeTalentAndBpmDto
        {
            OpenActiveVacanciesCount = openActiveVacancies.Count,
            InEvaluationVacanciesCount = inEvalVacancies.Count,
            OpenProcessVacanciesCount = openProcessVacancies.Count,
            DraftVacanciesCount = draftVacancies,
            ClosedVacanciesCount = closedVacancies,
            CancelledVacanciesCount = cancelledVacancies,
            TotalVacanciesCount = vacancies.Count,
            OpenProcessPlazasCount = openPlazas,
            TotalRegisteredPlazasCount = totalPlazas,
            HighOrCriticalOpenVacanciesCount = highOrCriticalOpen,
            OverdueTargetFillVacanciesCount = overdueTargetFill,

            RegisteredCandidatesCount = registeredCandidatesCount,
            TotalApplicationsCount = totalApps,
            ActiveApplicationsCount = activeApps,
            TernaFinalApplicationsCount = ternaApps,
            OfertaPresentadaApplicationsCount = ofertaApps,
            FinalistStageApplicationsCount = ternaApps + ofertaApps,
            FormalHiresCount = formalHires,
            DiscardedApplicationsCount = discardedApps,
            ClientApprovedPendingHireTransitionCount = approvedPendingHire,
            FavorableInterviewsWithoutFormalHireCount = favorableWithoutHire,

            TotalInterviewsCount = interviewsOverview.TotalCount,
            UpcomingInterviewsCount = interviewsOverview.UpcomingCount,
            OverduePendingInterviewsCount = interviewsOverview.OverduePendingCount,
            CompletedInterviewsCount = interviewsOverview.CompletedCount,
            BpmValidCompletedInterviewsCount = interviewsOverview.BpmValidCompletedCount,
            NoShowInterviewsCount = interviewsOverview.NoShowCount,
            CancelledInterviewsCount = interviewsOverview.CancelledCount,
            ExcludedInterviewAnomaliesCount = interviewsOverview.TemporalAnomalyCount,

            PresentedFinalistsCount = bpmSummary.TotalPresentedFinalistsCount,
            PendingClientDecisionsCount = bpmSummary.PendingDecisionsCount,
            OverdueClientDecisionsCount = bpmSummary.OverdueDecisionsCount,
            DueSoonClientDecisionsCount = bpmSummary.DueSoonDecisionsCount,
            OnTrackClientDecisionsCount = bpmSummary.OnTrackDecisionsCount,
            CasesRequiringFollowUpCount = bpmSummary.CasesRequiringFollowUpCount,
            DefinitiveClientDecisionsCount = bpmSummary.DefinitiveResponsesCount,
            ApprovedClientDecisionsCount = bpmSummary.ApprovedCount,
            RejectedClientDecisionsCount = bpmSummary.RejectedCount,
            OnHoldClientDecisionsCount = bpmSummary.OnHoldClientActionCount,

            ValidClientResponseBpmSamplesCount = validResponseSamples,
            HasSufficientDataForClientResponseAvg = avgResponseMinutes.HasValue,
            ObservedAvgClientResponseMinutes = avgResponseMinutes,
            ObservedAvgClientResponseDisplay = avgResponseDisplay,

            RespondedWithinDeadlineCount = bpmSummary.RespondedOnTimeCount,
            RespondedOutsideDeadlineCount = bpmSummary.RespondedLateCount,
            TotalEvaluatedDeadlineResponsesCount = evaluatedDeadlineResponses,
            HasSufficientDataForDeadlineCompliance = hasComplianceData,
            VerifiableClientDeadlineCompliancePercent = compliancePercent,

            TotalExcludedBpmAnomaliesCount = totalExcludedAnomalies,
            ExcludedAnomaliesSummaries = excludedAnomalySummaries,
            FunnelStages = funnelStages,
            ActiveVacanciesSpotlight = activeVacanciesSpotlight,
            UpcomingAndPendingCommitments = commitments,
            ObservedBottlenecks = bottlenecks,
            AcademicBizagiReference = new HomeAcademicBizagiNoteDto
            {
                BenchmarkCode = bizagiRef.BenchmarkCode,
                AsIsCycleMinutes = bizagiRef.TotalCycleAsIsMinutes,
                ToBeEstimatedCycleMinutes = bizagiRef.TotalCycleToBeEstimatedMinutes,
                TheoreticalReductionPercentage = bizagiRef.ExpectedCycleReductionPercentage,
                ClientDecisionWaitAsIsMinutes = bizagiRef.ClientDecisionWaitAsIsMinutes,
                ClientDecisionWaitToBeMinutes = bizagiRef.ClientDecisionWaitToBeMinutes,
                IsAcademicSimulationOnly = true,
                StrictSeparationDisclaimer =
                    "Referencia académica aislada (Taller 2 — Simulación Bizagi): As-Is 4 985 min vs. To-Be estimado 3 315 min (meta teórica de diseño -33,5 %). " +
                    "Esta estimación académica jamás se presenta ni computa como resultado operativo real de producción."
            }
        };
    }

    private static IReadOnlyList<HomeScheduledCommitmentDto> BuildScheduledCommitments(
        IReadOnlyList<InterviewListItemDto> interviews,
        IReadOnlyList<ClientDecisionListItemDto> decisions)
    {
        var list = new List<HomeScheduledCommitmentDto>();

        foreach (var iv in interviews.Where(i => i.IsPendingExecution))
        {
            var code = $"INT-{iv.Id:D4}";
            var stateCode = iv.IsOverduePending ? "Vencido" : "Programado";
            var stateLabel = iv.IsOverduePending ? "Horario vencido sin cerrar" : "Entrevista programada";

            list.Add(new HomeScheduledCommitmentDto
            {
                CommitmentId = $"iv-{iv.Id}",
                CommitmentType = "Interview",
                TypeBadgeLabel = "Entrevista",
                ReferenceCode = code,
                Title = $"{iv.InterviewType} — {iv.CandidateFullName}",
                Subtitle = $"{iv.JobCode} · {iv.JobTitle} ({iv.ClientName})",
                ResponsibleName = iv.InterviewerName,
                ScheduledOrDeadlineUtc = iv.ScheduledAtUtc,
                ScheduledOrDeadlineNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(iv.ScheduledAtUtc),
                TemporalStateCode = stateCode,
                TemporalStateLabel = stateLabel,
                TargetModule = "talento-entrevistas",
                TargetEntityType = "interview",
                TargetEntityId = iv.Id,
                IsSyntheticData = iv.IsSyntheticData
            });
        }

        foreach (var dec in decisions.Where(d => d.IsPendingClientAction))
        {
            var stateCode = dec.IsOverdue
                ? "Vencido"
                : dec.IsDueSoon
                    ? "ProximoAVencer"
                    : "Programado";
            var stateLabel = dec.IsOverdue
                ? "Plazo vencido"
                : dec.IsDueSoon
                    ? "Próximo a vencer"
                    : "En plazo de respuesta";

            list.Add(new HomeScheduledCommitmentDto
            {
                CommitmentId = $"dec-{dec.Id}",
                CommitmentType = "ClientDecision",
                TypeBadgeLabel = "Decisión cliente",
                ReferenceCode = dec.DecisionCode,
                Title = $"Respuesta cliente — {dec.CandidateFullName}",
                Subtitle = $"{dec.PositionCode} · {dec.PositionTitle} ({dec.ClientName})",
                ResponsibleName = dec.CoordinatorName,
                ScheduledOrDeadlineUtc = dec.DecisionDeadlineUtc,
                ScheduledOrDeadlineNaturalCr = dec.DecisionDeadlineSpanish,
                TemporalStateCode = stateCode,
                TemporalStateLabel = stateLabel,
                TargetModule = "talento-seguimiento",
                TargetEntityType = "clientDecision",
                TargetEntityId = dec.Id,
                IsSyntheticData = dec.IsSyntheticData
            });
        }

        return list
            .OrderBy(c => c.TemporalStateCode switch
            {
                "Vencido" => 0,
                "ProximoAVencer" => 1,
                _ => 2
            })
            .ThenBy(c => c.ScheduledOrDeadlineUtc)
            .Take(6)
            .ToList();
    }

    private static IReadOnlyList<HomeBpmBottleneckDto> BuildObservedBottlenecks(
        int overdueInterviewsCount,
        int overdueClientDecisionsCount,
        int followUpCasesCount,
        int overdueVacanciesCount,
        IReadOnlyList<HomeRecruitmentStageCountDto> funnelStages)
    {
        var bottlenecks = new List<HomeBpmBottleneckDto>();

        if (overdueClientDecisionsCount > 0 || followUpCasesCount > 0)
        {
            bottlenecks.Add(new HomeBpmBottleneckDto
            {
                BottleneckCode = "BPM_CLIENT_DECISION_WAIT",
                Area = "Decisión del cliente",
                Title = overdueClientDecisionsCount > 0
                    ? "Espera de fallo del cliente con plazos vencidos"
                    : "Expedientes presentados en espera de resolución del cliente",
                AffectedCount = Math.Max(overdueClientDecisionsCount, followUpCasesCount),
                Severity = overdueClientDecisionsCount > 0 ? "Critica" : "Alta",
                Explanation =
                    $"{overdueClientDecisionsCount} presentación(es) superaron la fecha compromiso y {followUpCasesCount} caso(s) requieren seguimiento activo con la empresa cliente.",
                TargetModule = "talento-seguimiento"
            });
        }

        if (overdueInterviewsCount > 0)
        {
            bottlenecks.Add(new HomeBpmBottleneckDto
            {
                BottleneckCode = "BPM_INTERVIEW_CLOSURE_DELAY",
                Area = "Coordinación de entrevistas",
                Title = "Entrevistas vencidas pendientes de registrar resultado",
                AffectedCount = overdueInterviewsCount,
                Severity = "Critica",
                Explanation =
                    $"{overdueInterviewsCount} entrevista(s) tienen horario programado pasado sin registro de evaluación, inasistencia o reprogramación formal.",
                TargetModule = "talento-entrevistas"
            });
        }

        if (overdueVacanciesCount > 0)
        {
            bottlenecks.Add(new HomeBpmBottleneckDto
            {
                BottleneckCode = "BPM_VACANCY_TARGET_DATE",
                Area = "Cobertura de vacantes",
                Title = "Vacantes abiertas con fecha meta de cobertura superada",
                AffectedCount = overdueVacanciesCount,
                Severity = "Alta",
                Explanation =
                    $"{overdueVacanciesCount} vacante(s) en proceso activo superaron su fecha objetivo de llenado (TargetFillDateUtc).",
                TargetModule = "talento-vacantes"
            });
        }

        var topActiveStage = funnelStages
            .Where(s => !s.IsTerminal && s.ApplicationsCount > 0)
            .OrderByDescending(s => s.ApplicationsCount)
            .ThenByDescending(s => s.SequenceOrder)
            .FirstOrDefault();

        if (topActiveStage != null)
        {
            bottlenecks.Add(new HomeBpmBottleneckDto
            {
                BottleneckCode = $"FUNNEL_CONCENTRATION_{topActiveStage.StageCode.ToUpperInvariant()}",
                Area = "Embudo de selección",
                Title = $"Mayor concentración activa en etapa «{topActiveStage.StageLabel}»",
                AffectedCount = topActiveStage.ApplicationsCount,
                Severity = "Informativa",
                Explanation =
                    $"Concentra {topActiveStage.ApplicationsCount} postulación(es) activa(s) ({topActiveStage.ShareOfTotalPercent ?? 0m:N1} % del total registrado).",
                TargetModule = topActiveStage.TargetModule
            });
        }

        return bottlenecks;
    }

    private static HomeEconomicsSectionDto BuildEconomicsSection(
        ErpOverviewResponseDto erpOverview,
        int revenueCount,
        int syntheticRevenueCount,
        int costCount,
        int syntheticCostCount)
    {
        var totalMovements = revenueCount + costCount;
        var syntheticMovements = syntheticRevenueCount + syntheticCostCount;
        var allSynthetic = totalMovements > 0 && totalMovements == syntheticMovements;

        string classificationNote = totalMovements == 0
            ? "Aún no existen ingresos ni costos registrados en PostgreSQL; los márgenes muestran «Sin datos suficientes»."
            : allSynthetic
                ? $"Los {totalMovements} movimiento(s) económicos persistidos ({revenueCount} ingreso(s), {costCount} costo(s)) corresponden a datos sintéticos de demostración académica claramente identificados."
                : $"Calculado sobre {totalMovements} movimiento(s) económicos persistidos ({totalMovements - syntheticMovements} operativo(s) real(es) y {syntheticMovements} sintético(s)).";

        var deviations = erpOverview.Services
            .Where(s => s.ProfitabilityStatusCode is "EnPerdida" or "SoloCostosSinIngreso" or "DesviacionCostoEstimado")
            .Select(s => new HomeEconomicDeviationItemDto
            {
                ServiceId = s.ServiceId,
                ServiceCode = s.ServiceCode,
                ClientName = s.ClientName,
                ContractNumber = s.ContractNumber,
                Currency = s.ContractCurrency,
                ProfitabilityStatusCode = s.ProfitabilityStatusCode,
                ProfitabilityStatusLabel = s.ProfitabilityStatusLabel,
                ComparableRecognizedRevenue = s.ComparableRecognizedRevenue,
                ComparableEstimatedCosts = s.ComparableEstimatedCosts,
                ComparableRealCosts = s.ComparableRealCosts,
                RealizedResult = s.RealizedResult,
                IsSyntheticData = s.IsSyntheticData
            })
            .ToList();

        return new HomeEconomicsSectionDto
        {
            Crc = erpOverview.CrcSummary,
            Usd = erpOverview.UsdSummary,
            TotalEvaluatedServicesCount = erpOverview.TotalServicesCount,
            ActiveOrInExecutionServicesCount = erpOverview.ActiveServicesCount,
            ProfitableServicesCount = erpOverview.ProfitableServicesCount,
            LossOrDeviationServicesCount = erpOverview.LossOrDeviationServicesCount,
            ServicesWithoutMovementsCount = erpOverview.ServicesWithoutMovementsCount,
            MixedCurrencyUncomparableServicesCount = erpOverview.MixedCurrencyUncomparableServicesCount,
            TotalFinancialMovementsCount = totalMovements,
            SyntheticFinancialMovementsCount = syntheticMovements,
            AllFinancialMovementsAreSynthetic = allSynthetic,
            FinancialDataClassificationNote = classificationNote,
            CurrencyAndAccountingRuleNote =
                "CRC y USD se conservan en su moneda original sin sumarse. Resultado realizado = Ingresos reconocidos (no anulados) − Costos reales (los costos estimados nunca se mezclan en el margen realizado). Si Ingresos reconocidos = 0, el margen no se calcula («Sin datos suficientes»).",
            ServicesWithDeviationsOrLosses = deviations
        };
    }

    private static IReadOnlyList<HomePriorityActionItemDto> BuildPriorityActions(
        IReadOnlyList<Contract> contracts,
        IReadOnlyList<Service> services,
        IReadOnlyList<JobPosition> vacancies,
        IReadOnlyList<JobApplication> applications,
        IReadOnlyList<InterviewListItemDto> interviews,
        IReadOnlyList<ClientDecisionListItemDto> decisions,
        IReadOnlyList<ErpServiceEconomicRowDto> erpServices,
        DateTime nowUtc,
        int effectiveDueSoonHours)
    {
        var rawItems = new List<(int SeverityOrder, DateTime SortUtc, HomePriorityActionItemDto Item)>();

        // 1. Decisiones del cliente vencidas (Crítica)
        foreach (var dec in decisions.Where(d => d.IsOverdue))
        {
            rawItems.Add((1, dec.DecisionDeadlineUtc, new HomePriorityActionItemDto
            {
                ActionId = $"overdue-decision-{dec.Id}",
                SeverityCode = "Critica",
                SeverityLabel = "Prioridad crítica",
                CategoryCode = "DecisionClienteVencida",
                CategoryLabel = "Decisión de cliente vencida",
                WhatHappened = "Plazo de respuesta del cliente vencido sin resolución definitiva",
                EntityCode = dec.DecisionCode,
                EntityTitle = $"{dec.CandidateFullName} → {dec.PositionCode} ({dec.PositionTitle})",
                ClientName = dec.ClientName,
                WhyAttentionNeeded =
                    "El expediente presentado al cliente superó su fecha compromiso sin fallo definitivo, generando cuello de botella en el cierre de la vacante.",
                StatusOrDueSummary = $"{dec.OutcomeDisplayName} · Venció {dec.DecisionDeadlineSpanish}",
                ReferenceDateNaturalCr = dec.DecisionDeadlineSpanish,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "talento-seguimiento",
                    EntityType = "clientDecision",
                    EntityId = dec.Id,
                    ActionLabel = $"Abrir {dec.DecisionCode}"
                },
                IsSyntheticData = dec.IsSyntheticData
            }));
        }

        // 2. Entrevistas programadas vencidas sin realizar (Crítica)
        foreach (var iv in interviews.Where(i => i.IsOverduePending))
        {
            var code = $"INT-{iv.Id:D4}";
            var schedNatural = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(iv.ScheduledAtUtc);
            rawItems.Add((1, iv.ScheduledAtUtc, new HomePriorityActionItemDto
            {
                ActionId = $"overdue-interview-{iv.Id}",
                SeverityCode = "Critica",
                SeverityLabel = "Prioridad crítica",
                CategoryCode = "EntrevistaVencida",
                CategoryLabel = "Entrevista vencida",
                WhatHappened = "Entrevista programada vencida sin registro de realización",
                EntityCode = code,
                EntityTitle = $"{iv.CandidateFullName} · {iv.JobCode} ({iv.InterviewType})",
                ClientName = iv.ClientName,
                WhyAttentionNeeded =
                    "La fecha y hora programada ya transcurrió sin cierre operativo; debe registrarse su evaluación manual, inasistencia o reprogramación formal.",
                StatusOrDueSummary = $"{iv.StatusDisplayName} · Programada {schedNatural}",
                ReferenceDateNaturalCr = schedNatural,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "talento-entrevistas",
                    EntityType = "interview",
                    EntityId = iv.Id,
                    ActionLabel = $"Abrir {code}"
                },
                IsSyntheticData = iv.IsSyntheticData
            }));
        }

        // 3. Servicios con pérdida económica realizada o costos sin ingreso (Crítica)
        foreach (var svc in erpServices.Where(s => s.ProfitabilityStatusCode is "EnPerdida" or "SoloCostosSinIngreso"))
        {
            rawItems.Add((1, nowUtc, new HomePriorityActionItemDto
            {
                ActionId = $"erp-loss-service-{svc.ServiceId}",
                SeverityCode = "Critica",
                SeverityLabel = "Prioridad crítica",
                CategoryCode = "DesviacionEconomicaCritica",
                CategoryLabel = "Alerta económica ERP",
                WhatHappened = svc.ProfitabilityStatusCode == "EnPerdida"
                    ? "Servicio activo presenta pérdida económica realizada"
                    : "Servicio registra costos reales incurridos sin ingreso reconocido",
                EntityCode = svc.ServiceCode,
                EntityTitle = $"{svc.CatalogName} · Contrato {svc.ContractNumber}",
                ClientName = svc.ClientName,
                WhyAttentionNeeded =
                    "El balance económico realizado es negativo y requiere revisión de facturación/hitos o contención de costos operativos.",
                StatusOrDueSummary = svc.ProfitabilityStatusLabel,
                ReferenceDateNaturalCr = svc.StartDateNaturalCr,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "erp",
                    EntityType = "erpService",
                    EntityId = svc.ServiceId,
                    ActionLabel = $"Expediente ERP {svc.ServiceCode}"
                },
                IsSyntheticData = svc.IsSyntheticData
            }));
        }

        // 4. Vacantes abiertas/en evaluación con fecha objetivo de cobertura vencida (Alta / Crítica según prioridad de la vacante)
        foreach (var vac in vacancies.Where(v =>
                     (v.Status == JobPositionStatuses.Activa || v.Status == JobPositionStatuses.EnEvaluacion) &&
                     v.TargetFillDateUtc.HasValue &&
                     CostaRicaTimeHelper.EnsureUtc(v.TargetFillDateUtc.Value) < nowUtc))
        {
            var dueUtc = CostaRicaTimeHelper.EnsureUtc(vac.TargetFillDateUtc!.Value);
            var dueNatural = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(dueUtc);
            var isCritVac = vac.Priority == JobPositionPriorities.Critica;

            rawItems.Add((isCritVac ? 1 : 2, dueUtc, new HomePriorityActionItemDto
            {
                ActionId = $"overdue-vacancy-{vac.Id}",
                SeverityCode = isCritVac ? "Critica" : "Alta",
                SeverityLabel = isCritVac ? "Prioridad crítica" : "Prioridad alta",
                CategoryCode = "VacantePrioritariaVencida",
                CategoryLabel = "Vacante con meta vencida",
                WhatHappened = $"Vacante abierta de prioridad {vac.Priority.ToLowerInvariant()} superó su fecha meta de cobertura",
                EntityCode = vac.JobCode,
                EntityTitle = $"{vac.Title} ({vac.PlazasCount} {(vac.PlazasCount == 1 ? "plaza" : "plazas")})",
                ClientName = vac.Client?.Name,
                WhyAttentionNeeded =
                    "El requerimiento continúa sin cierre formal después de la fecha comprometida; conviene revisar terna finalista o acelerar entrevistas.",
                StatusOrDueSummary = $"{VacancyManagementService.GetStatusDisplayName(vac.Status)} · Meta {dueNatural}",
                ReferenceDateNaturalCr = dueNatural,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "talento-vacantes",
                    EntityType = "vacancy",
                    EntityId = vac.Id,
                    ActionLabel = $"Abrir {vac.JobCode}"
                },
                IsSyntheticData = vac.IsSyntheticData
            }));
        }

        // 5. Compromisos con cliente próximos a vencer o en espera de acción (Alta)
        foreach (var dec in decisions.Where(d => !d.IsOverdue && (d.IsDueSoon || d.RequiresFollowUp)))
        {
            rawItems.Add((2, dec.DecisionDeadlineUtc, new HomePriorityActionItemDto
            {
                ActionId = $"duesoon-decision-{dec.Id}",
                SeverityCode = "Alta",
                SeverityLabel = "Prioridad alta",
                CategoryCode = "CompromisoProximoVencer",
                CategoryLabel = dec.IsDueSoon ? "Compromiso próximo a vencer" : "Seguimiento con cliente",
                WhatHappened = dec.IsDueSoon
                    ? $"Compromiso de decisión del cliente vence dentro de las próximas {effectiveDueSoonHours} h"
                    : "Finalista en espera de evaluación o información adicional del cliente",
                EntityCode = dec.DecisionCode,
                EntityTitle = $"{dec.CandidateFullName} → {dec.PositionCode} ({dec.PositionTitle})",
                ClientName = dec.ClientName,
                WhyAttentionNeeded =
                    "Requiere gestión preventiva con el contacto decisor para evitar incumplimiento del plazo de respuesta.",
                StatusOrDueSummary = $"{dec.OutcomeDisplayName} · Límite {dec.DecisionDeadlineSpanish}",
                ReferenceDateNaturalCr = dec.DecisionDeadlineSpanish,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "talento-seguimiento",
                    EntityType = "clientDecision",
                    EntityId = dec.Id,
                    ActionLabel = $"Seguimiento {dec.DecisionCode}"
                },
                IsSyntheticData = dec.IsSyntheticData
            }));
        }

        // 6. Servicios en estado PendienteActivacion o contratos aceptados sin orden operativa (Alta)
        foreach (var svc in services.Where(s => s.Status == ServiceStatuses.PendienteActivacion))
        {
            var startNatural = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(svc.StartDateUtc);
            rawItems.Add((2, svc.StartDateUtc, new HomePriorityActionItemDto
            {
                ActionId = $"pending-service-{svc.Id}",
                SeverityCode = "Alta",
                SeverityLabel = "Prioridad alta",
                CategoryCode = "ServicioPendienteActivacion",
                CategoryLabel = "Servicio pendiente de activación",
                WhatHappened = "Orden de servicio registrada en preparación aún no ha sido activada operativamente",
                EntityCode = svc.ServiceCode,
                EntityTitle = $"{svc.ServiceCatalogItem?.Name ?? "Servicio"} · Contrato {svc.Contract?.ContractNumber}",
                ClientName = svc.Client?.Name,
                WhyAttentionNeeded =
                    "Sin activación operativa formal no es posible abrir nuevas vacantes ni registrar movimientos económicos en el ERP.",
                StatusOrDueSummary = $"Pendiente de activación · Inicio previsto {startNatural}",
                ReferenceDateNaturalCr = startNatural,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "servicios",
                    EntityType = "service",
                    EntityId = svc.Id,
                    ActionLabel = $"Activar {svc.ServiceCode}"
                },
                IsSyntheticData = svc.IsSyntheticData
            }));
        }

        foreach (var ctr in contracts.Where(c =>
                     c.IsAccepted &&
                     c.Status == ContractStatuses.Aceptado &&
                     c.Service == null &&
                     (c.Client == null || c.Client.IsActive)))
        {
            var acceptedNatural = ctr.AcceptedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(ctr.AcceptedAtUtc.Value)
                : CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(ctr.CreatedAtUtc);

            rawItems.Add((2, ctr.AcceptedAtUtc ?? ctr.CreatedAtUtc, new HomePriorityActionItemDto
            {
                ActionId = $"contract-awaiting-service-{ctr.Id}",
                SeverityCode = "Alta",
                SeverityLabel = "Prioridad alta",
                CategoryCode = "ContratoSinServicioActivado",
                CategoryLabel = "Contrato pendiente de activar servicio",
                WhatHappened = "Contrato comercial aceptado aún no cuenta con orden operativa de servicio",
                EntityCode = ctr.ContractNumber,
                EntityTitle = ctr.Title,
                ClientName = ctr.Client?.Name,
                WhyAttentionNeeded =
                    "Debe activarse el servicio contratado para habilitar el inicio de operaciones de reclutamiento y el control económico ERP.",
                StatusOrDueSummary = $"Contrato aceptado · {acceptedNatural}",
                ReferenceDateNaturalCr = acceptedNatural,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "servicios",
                    EntityType = "activateServiceForContract",
                    EntityId = ctr.Id,
                    ActionLabel = $"Activar desde {ctr.ContractNumber}"
                },
                IsSyntheticData = ctr.IsSyntheticData
            }));
        }

        // 7. Aprobación del cliente aún no formalizada como Contratado en la postulación (Alta)
        foreach (var dec in decisions.Where(d =>
                     d.OutcomeCode == ClientDecisionOutcomeCodes.Aceptado &&
                     d.ApplicationStatus != JobApplicationStatuses.Contratado &&
                     d.ApplicationStatus != JobApplicationStatuses.Descartado))
        {
            rawItems.Add((2, dec.DecisionDateUtc ?? dec.CreatedAtUtc, new HomePriorityActionItemDto
            {
                ActionId = $"approved-pending-hire-{dec.Id}",
                SeverityCode = "Alta",
                SeverityLabel = "Prioridad alta",
                CategoryCode = "AprobacionPendienteContratacion",
                CategoryLabel = "Formalización de contratación",
                WhatHappened = "Candidato aprobado por el cliente aún no registra transición formal a etapa Contratado",
                EntityCode = dec.CandidateCode,
                EntityTitle = $"{dec.CandidateFullName} · {dec.PositionCode}",
                ClientName = dec.ClientName,
                WhyAttentionNeeded =
                    "Por integridad operativa, una decisión favorable del cliente no se contabiliza como contratación hasta completar la transición formal de la postulación.",
                StatusOrDueSummary = $"Etapa actual: {dec.ApplicationStageName}",
                ReferenceDateNaturalCr = dec.DecisionDateSpanish ?? dec.PresentedAtSpanish,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "talento-candidatos",
                    EntityType = "candidate",
                    EntityId = dec.CandidateId,
                    ActionLabel = $"Abrir {dec.CandidateCode}"
                },
                IsSyntheticData = dec.IsSyntheticData
            }));
        }

        // 8. Sobrecosto frente a estimación en ERP (Alta)
        foreach (var svc in erpServices.Where(s => s.ProfitabilityStatusCode == "DesviacionCostoEstimado"))
        {
            rawItems.Add((2, nowUtc, new HomePriorityActionItemDto
            {
                ActionId = $"erp-overrun-service-{svc.ServiceId}",
                SeverityCode = "Alta",
                SeverityLabel = "Prioridad alta",
                CategoryCode = "SobrecostoPresupuestario",
                CategoryLabel = "Desviación de costos ERP",
                WhatHappened = "Costos reales registrados superan la estimación presupuestaria del servicio",
                EntityCode = svc.ServiceCode,
                EntityTitle = $"{svc.CatalogName} · Contrato {svc.ContractNumber}",
                ClientName = svc.ClientName,
                WhyAttentionNeeded =
                    "Aunque el servicio mantiene margen positivo, presenta sobrecosto frente al presupuesto estimado.",
                StatusOrDueSummary = svc.ProfitabilityStatusLabel,
                ReferenceDateNaturalCr = svc.StartDateNaturalCr,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "erp",
                    EntityType = "erpService",
                    EntityId = svc.ServiceId,
                    ActionLabel = $"Revisar {svc.ServiceCode}"
                },
                IsSyntheticData = svc.IsSyntheticData
            }));
        }

        // 9. Vacantes abiertas de prioridad Alta/Crítica sin postulaciones activas en embudo (Media)
        var activeAppCountsByPosition = applications
            .Where(a => !JobApplicationStatuses.IsTerminal(a.Status))
            .GroupBy(a => a.JobPositionId)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var vac in vacancies.Where(v =>
                     (v.Status == JobPositionStatuses.Activa || v.Status == JobPositionStatuses.EnEvaluacion) &&
                     (v.Priority == JobPositionPriorities.Critica || v.Priority == JobPositionPriorities.Alta) &&
                     (!v.TargetFillDateUtc.HasValue || CostaRicaTimeHelper.EnsureUtc(v.TargetFillDateUtc.Value) >= nowUtc)))
        {
            activeAppCountsByPosition.TryGetValue(vac.Id, out var activeCount);
            if (activeCount == 0 || vac.Priority == JobPositionPriorities.Critica)
            {
                var targetLabel = vac.TargetFillDateUtc.HasValue
                    ? $"Meta {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(vac.TargetFillDateUtc.Value)}"
                    : $"Abierta {CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(vac.OpenedAtUtc)}";

                rawItems.Add((3, vac.TargetFillDateUtc ?? vac.OpenedAtUtc, new HomePriorityActionItemDto
                {
                    ActionId = $"priority-vacancy-followup-{vac.Id}",
                    SeverityCode = "Media",
                    SeverityLabel = "Seguimiento preventivo",
                    CategoryCode = "VacantePrioritariaSeguimiento",
                    CategoryLabel = "Vacante prioritaria sin candidatos activos",
                    WhatHappened = activeCount == 0
                        ? $"Vacante abierta de prioridad {vac.Priority.ToLowerInvariant()} sin postulaciones activas en el embudo"
                        : $"Vacante de prioridad crítica requiere monitoreo activo ({activeCount} postulación(es) en curso)",
                    EntityCode = vac.JobCode,
                    EntityTitle = $"{vac.Title} ({vac.PlazasCount} {(vac.PlazasCount == 1 ? "plaza" : "plazas")})",
                    ClientName = vac.Client?.Name,
                    WhyAttentionNeeded = activeCount == 0
                        ? "Conviene activar atracción y vincular candidatos para cumplir la meta de cobertura acordada con el cliente."
                        : "Por su criticidad operativa, requiere seguimiento continuo de avance hacia terna finalista.",
                    StatusOrDueSummary = $"{VacancyManagementService.GetStatusDisplayName(vac.Status)} · {targetLabel}",
                    ReferenceDateNaturalCr = vac.TargetFillDateUtc.HasValue
                        ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(vac.TargetFillDateUtc.Value)
                        : CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(vac.OpenedAtUtc),
                    Navigation = new HomeActionNavigationDto
                    {
                        Module = "talento-vacantes",
                        EntityType = "vacancy",
                        EntityId = vac.Id,
                        ActionLabel = $"Abrir {vac.JobCode}"
                    },
                    IsSyntheticData = vac.IsSyntheticData
                }));
            }
        }

        // 10. Entrevistas próximas dentro de la ventana preventiva (Media)
        foreach (var iv in interviews.Where(i =>
                     i.IsUpcoming &&
                     (i.ScheduledAtUtc - nowUtc).TotalHours <= effectiveDueSoonHours))
        {
            var code = $"INT-{iv.Id:D4}";
            var schedNatural = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(iv.ScheduledAtUtc);
            rawItems.Add((3, iv.ScheduledAtUtc, new HomePriorityActionItemDto
            {
                ActionId = $"upcoming-soon-interview-{iv.Id}",
                SeverityCode = "Media",
                SeverityLabel = "Seguimiento preventivo",
                CategoryCode = "EntrevistaProxima",
                CategoryLabel = "Entrevista próxima",
                WhatHappened = $"Entrevista programada dentro de las próximas {effectiveDueSoonHours} h",
                EntityCode = code,
                EntityTitle = $"{iv.CandidateFullName} · {iv.JobCode} ({iv.InterviewType})",
                ClientName = iv.ClientName,
                WhyAttentionNeeded =
                    "Verificar disponibilidad de entrevistador y candidato para evitar reprogramaciones o ausencias.",
                StatusOrDueSummary = $"{iv.ModalityDisplayName} · {schedNatural}",
                ReferenceDateNaturalCr = schedNatural,
                Navigation = new HomeActionNavigationDto
                {
                    Module = "talento-entrevistas",
                    EntityType = "interview",
                    EntityId = iv.Id,
                    ActionLabel = $"Ver {code}"
                },
                IsSyntheticData = iv.IsSyntheticData
            }));
        }

        var ordered = rawItems
            .OrderBy(x => x.SeverityOrder)
            .ThenBy(x => x.SortUtc)
            .ThenBy(x => x.Item.EntityCode, StringComparer.OrdinalIgnoreCase)
            .Select((x, idx) => new HomePriorityActionItemDto
            {
                ActionId = x.Item.ActionId,
                PriorityRank = idx + 1,
                SeverityCode = x.Item.SeverityCode,
                SeverityLabel = x.Item.SeverityLabel,
                CategoryCode = x.Item.CategoryCode,
                CategoryLabel = x.Item.CategoryLabel,
                WhatHappened = x.Item.WhatHappened,
                EntityCode = x.Item.EntityCode,
                EntityTitle = x.Item.EntityTitle,
                ClientName = x.Item.ClientName,
                WhyAttentionNeeded = x.Item.WhyAttentionNeeded,
                StatusOrDueSummary = x.Item.StatusOrDueSummary,
                ReferenceDateNaturalCr = x.Item.ReferenceDateNaturalCr,
                Navigation = x.Item.Navigation,
                IsSyntheticData = x.Item.IsSyntheticData
            })
            .ToList();

        return ordered;
    }

    private static IReadOnlyList<HomeCountingRuleDto> BuildCountingRules() =>
        new[]
        {
            new HomeCountingRuleDto
            {
                Section = "Comercial",
                Indicator = "Clientes activos, oportunidades y contratos aceptados",
                RuleDefinition = "Clientes con IsActive = TRUE; oportunidades agrupadas por Status ('Abierta', 'Ganada', 'Perdida') y etapa 'Negociacion'; contratos aceptados con IsAccepted = TRUE y Status = 'Aceptado', sumando AgreedAmount por moneda original (CRC / USD) sin duplicar por vacante.",
                PostgreSqlSources = "clients, commercial_opportunities, contracts"
            },
            new HomeCountingRuleDto
            {
                Section = "Servicios",
                Indicator = "Servicios activos/en ejecución vs. pendientes de activación",
                RuleDefinition = "Servicios operativos cuentan órdenes con Status IN ('Activo', 'EnEjecucion'). Pendientes de activación suman órdenes en 'PendienteActivacion' más contratos aceptados de clientes activos sin orden de servicio creada.",
                PostgreSqlSources = "services, contracts"
            },
            new HomeCountingRuleDto
            {
                Section = "Talento",
                Indicator = "Vacantes vs. Plazas y Candidatos vs. Postulaciones vs. Contrataciones",
                RuleDefinition = "Vacantes cuenta registros únicos en job_positions ('Activa' vs. 'EnEvaluacion'), separado de PlazasCount (puestos por cubrir). Candidatos cuenta personas únicas en candidates, separado de job_applications. Contrataciones cuenta exclusivamente postulaciones con Status = 'Contratado' (nunca entrevistas favorables ni aprobaciones sin transición formal).",
                PostgreSqlSources = "job_positions, candidates, job_applications"
            },
            new HomeCountingRuleDto
            {
                Section = "BPM y Entrevistas",
                Indicator = "Entrevistas, decisiones del cliente y tiempos BPM observados",
                RuleDefinition = "Entrevistas vencidas: Status IN ('Programada', 'Reprogramada') con ScheduledAtUtc < ahora UTC. Decisiones pendientes/vencidas evaluadas sobre DecisionDeadlineUtc. Tiempos BPM excluyen anomalías temporales históricas (como INT-0003) y mantienen aislada la meta teórica de Bizagi (-33,5 %).",
                PostgreSqlSources = "interviews, client_decisions, job_application_histories, bpm_benchmark_references"
            },
            new HomeCountingRuleDto
            {
                Section = "Economía ERP",
                Indicator = "Ingresos, costos reales, resultado y margen realizado por moneda",
                RuleDefinition = "CRC y USD nunca se suman. Resultado realizado = Ingresos reconocidos (EconomicStatus <> 'Anulado') − Costos reales (CostNature = 'Real'; excluye estimados). Margen % = Round((Resultado / Ingresos) × 100, 2) solo si Ingresos > 0; de lo contrario «Sin datos suficientes».",
                PostgreSqlSources = "contracts, services, service_revenue_entries, service_cost_entries"
            }
        };

    private static string GetServiceStatusDisplayName(string status) => status switch
    {
        ServiceStatuses.PendienteActivacion => "Pendiente de activación",
        ServiceStatuses.Activo => "Activo",
        ServiceStatuses.EnEjecucion => "En ejecución",
        ServiceStatuses.Suspendido => "Suspendido",
        ServiceStatuses.Finalizado => "Finalizado",
        _ => status
    };

    private static int GetPrioritySortOrder(string priority) => priority switch
    {
        JobPositionPriorities.Critica => 0,
        JobPositionPriorities.Alta => 1,
        JobPositionPriorities.Media => 2,
        JobPositionPriorities.Baja => 3,
        _ => 4
    };

    private static string FormatDurationSpanish(decimal minutes)
    {
        if (minutes < 60m)
            return $"{minutes:N0} min";

        var hours = minutes / 60m;
        if (hours < 48m)
            return $"{hours:N1} h ({minutes:N0} min)";

        var days = hours / 24m;
        return $"{days:N1} días ({minutes:N0} min)";
    }
}
