using System.Globalization;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.ClientDecisions;
using AgileTalent360.WebApi.DTOs.Erp;
using AgileTalent360.WebApi.DTOs.Interviews;
using AgileTalent360.WebApi.DTOs.Reports;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public interface IManagementReportService
{
    Task<ReportsCatalogResponseDto> GetCatalogsAsync(CancellationToken cancellationToken = default);

    Task<CommercialReportResponseDto> GetCommercialReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default);

    Task<VacanciesRecruitmentReportResponseDto> GetVacanciesRecruitmentReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default);

    Task<InterviewsSelectionReportResponseDto> GetInterviewsSelectionReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default);

    Task<ClientDecisionsBpmReportResponseDto> GetClientDecisionsBpmReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default);

    Task<EconomicErpReportResponseDto> GetEconomicErpReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default);

    Task<CsvExportFileDto> ExportReportCsvAsync(
        string reportKey,
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default);
}

public sealed class ManagementReportService : IManagementReportService
{
    public const int DefaultPageSize = 15;
    public const int MaxPageSize = 100;
    public const int MaxCsvExportRows = 5000;

    private static readonly IReadOnlyList<(string Code, string Label, int OrderIndex)> OrderedSelectionStages = new[]
    {
        (JobApplicationStatuses.Postulado, "Postulado", 1),
        (JobApplicationStatuses.FiltroCurricular, "Filtro curricular", 2),
        (JobApplicationStatuses.EnEntrevistas, "En entrevistas", 3),
        (JobApplicationStatuses.Referencias, "Verificación de referencias", 4),
        (JobApplicationStatuses.TernaFinal, "Terna finalista", 5),
        (JobApplicationStatuses.OfertaPresentada, "Oferta presentada", 6),
        (JobApplicationStatuses.Contratado, "Contratado (cierre formal)", 7),
        (JobApplicationStatuses.Descartado, "Descartado", 8)
    };

    private static readonly IReadOnlyList<(string Code, string Label)> OrderedOpportunityStages = new[]
    {
        (OpportunityStages.Contacto, "Contacto inicial"),
        (OpportunityStages.ReunionNecesidades, "Reunión de necesidades"),
        (OpportunityStages.PropuestaEnviada, "Propuesta enviada"),
        (OpportunityStages.Negociacion, "Negociación"),
        (OpportunityStages.ContratoFirmado, "Contrato firmado")
    };

    private readonly ApplicationDbContext _dbContext;
    private readonly IErpManagementService _erpService;
    private readonly IInterviewManagementService _interviewService;
    private readonly IClientDecisionManagementService _clientDecisionService;

    public ManagementReportService(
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

    public async Task<ReportsCatalogResponseDto> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ReportClientOptionDto
            {
                Id = c.Id,
                ClientCode = c.ClientCode,
                Name = c.Name,
                IsActive = c.IsActive,
                IsSyntheticData = c.IsSyntheticData
            })
            .ToListAsync(cancellationToken);

        var contracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .OrderByDescending(c => c.Id)
            .Select(c => new ReportContractOptionDto
            {
                Id = c.Id,
                ContractNumber = c.ContractNumber,
                Title = c.Title,
                ClientId = c.ClientId,
                ClientName = c.Client != null ? c.Client.Name : string.Empty,
                Currency = c.Currency,
                Status = c.Status,
                IsAccepted = c.IsAccepted
            })
            .ToListAsync(cancellationToken);

        var servicesRaw = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.ServiceCatalogItem)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var services = servicesRaw
            .Select(s => new ReportServiceOptionDto
            {
                Id = s.Id,
                ServiceCode = s.ServiceCode,
                CatalogName = s.ServiceCatalogItem?.Name ?? "Servicio contratado",
                ClientId = s.ClientId,
                ClientName = s.Client?.Name ?? string.Empty,
                ContractId = s.ContractId,
                Status = s.Status
            })
            .ToList();

        var vacancies = await _dbContext.JobPositions
            .AsNoTracking()
            .Include(p => p.Client)
            .OrderByDescending(p => p.OpenedAtUtc)
            .ThenByDescending(p => p.Id)
            .Select(p => new ReportVacancyOptionDto
            {
                Id = p.Id,
                JobCode = p.JobCode,
                Title = p.Title,
                ClientId = p.ClientId,
                ClientName = p.Client != null ? p.Client.Name : string.Empty,
                ServiceId = p.ServiceId,
                Status = p.Status,
                Priority = p.Priority
            })
            .ToListAsync(cancellationToken);

        var teamMembers = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var oppResponsibles = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Select(o => o.ResponsibleName)
            .Distinct()
            .ToListAsync(cancellationToken);

        var vacResponsibles = await _dbContext.JobPositions
            .AsNoTracking()
            .Select(p => p.ResponsibleName)
            .Distinct()
            .ToListAsync(cancellationToken);

        var interviewResponsibles = await _dbContext.Interviews
            .AsNoTracking()
            .Select(i => i.InterviewerName)
            .Distinct()
            .ToListAsync(cancellationToken);

        var serviceResponsibles = servicesRaw
            .Select(s => ResolveServiceResponsibleName(s, teamMembers))
            .Where(n => !string.IsNullOrWhiteSpace(n));

        var responsibles = teamMembers.Values
            .Where(t => t.IsActive)
            .Select(t => t.FullName)
            .Concat(oppResponsibles)
            .Concat(vacResponsibles)
            .Concat(interviewResponsibles)
            .Concat(serviceResponsibles)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var families = BuildReportFamilyCatalog();
        var statusesByFamily = BuildStatusesByFamily();

        return new ReportsCatalogResponseDto
        {
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(nowUtc),
            AuthenticationLimitationNotice =
                "Acceso restringido al entorno local de demostración universitaria: la autenticación individual y autorización por roles (RBAC) están programadas para el Bloque 6C.",
            PrivacyAndPiiNotice =
                "Minimización activa de datos personales: los reportes gerenciales y exportaciones CSV omiten correo personal, teléfono, pretensión salarial y nombre completo de candidatos, empleando código e iniciales.",
            MetabaseComplementaryNotice =
                "Este módulo opera directamente sobre PostgreSQL desde Agile Talent 360. Metabase (BTI29) permanece intacto como herramienta analítica complementaria de solo lectura.",
            MaxCsvExportRows = MaxCsvExportRows,
            Families = families,
            Clients = clients,
            Contracts = contracts,
            Services = services,
            Vacancies = vacancies,
            Responsibles = responsibles,
            Currencies = new[]
            {
                new ReportSelectOptionDto { Code = CurrencyCodes.CRC, Label = "CRC (Colones costarricenses ₡)" },
                new ReportSelectOptionDto { Code = CurrencyCodes.USD, Label = "USD (Dólares estadounidenses $)" }
            },
            Priorities = new[]
            {
                new ReportSelectOptionDto { Code = JobPositionPriorities.Critica, Label = "Crítica" },
                new ReportSelectOptionDto { Code = JobPositionPriorities.Alta, Label = "Alta" },
                new ReportSelectOptionDto { Code = JobPositionPriorities.Media, Label = "Media" },
                new ReportSelectOptionDto { Code = JobPositionPriorities.Baja, Label = "Baja" }
            },
            StatusesByFamily = statusesByFamily
        };
    }

    // ========================================================================
    // FAMILIA A: REPORTE COMERCIAL
    // ========================================================================

    public async Task<CommercialReportResponseDto> GetCommercialReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        var validated = NormalizeAndValidateQuery(query);
        var dataset = await BuildCommercialFilteredDatasetAsync(validated, cancellationToken);

        var pagedItems = ApplyPagination(dataset.Rows, validated.Page, validated.PageSize, out var pagination);

        return new CommercialReportResponseDto
        {
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(DateTime.UtcNow),
            CommercialGovernanceRule =
                "Las oportunidades ganadas y los contratos aceptados representan compromisos comerciales formalizados por moneda (CRC y USD por separado); no equivalen a facturas emitidas ni a cobros recibidos.",
            AppliedFilters = ToAppliedFiltersDto(validated),
            DataComposition = dataset.DataComposition,
            Summary = dataset.Summary,
            OpportunitiesByStageAndStatus = dataset.StageBreakdown,
            ClientSummaries = dataset.ClientSummaries,
            Items = pagedItems,
            Pagination = pagination
        };
    }

    private sealed record CommercialDatasetResult(
        CommercialReportSummaryDto Summary,
        IReadOnlyList<CommercialStageBreakdownRowDto> StageBreakdown,
        IReadOnlyList<CommercialClientSummaryRowDto> ClientSummaries,
        IReadOnlyList<CommercialReportRowDto> Rows,
        ReportDataCompositionDto DataComposition);

    private async Task<CommercialDatasetResult> BuildCommercialFilteredDatasetAsync(
        NormalizedReportQuery validated,
        CancellationToken cancellationToken)
    {
        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var opportunities = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .Include(o => o.ServiceCatalogItem)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenByDescending(o => o.Id)
            .ToListAsync(cancellationToken);

        var contracts = await _dbContext.Contracts
            .AsNoTracking()
            .OrderByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

        var services = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.ServiceCatalogItem)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var clientsById = clients.ToDictionary(c => c.Id);
        var contractsByOppId = contracts
            .GroupBy(c => c.OpportunityId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.IsAccepted).ThenByDescending(x => x.Id).First());
        var servicesByContractId = services
            .GroupBy(s => s.ContractId)
            .ToDictionary(g => g.Key, g => g.First());
        var servicesByOppId = services
            .GroupBy(s => s.OpportunityId)
            .ToDictionary(g => g.Key, g => g.First());

        var allRows = new List<(CommercialReportRowDto Dto, DateTime RefUtc)>();

        foreach (var opp in opportunities)
        {
            if (!clientsById.TryGetValue(opp.ClientId, out var client))
            {
                continue;
            }

            contractsByOppId.TryGetValue(opp.Id, out var contract);
            Service? service = null;
            if (contract != null)
            {
                servicesByContractId.TryGetValue(contract.Id, out service);
            }
            if (service == null)
            {
                servicesByOppId.TryGetValue(opp.Id, out service);
            }

            var isAcceptedContract = contract is { IsAccepted: true, Status: ContractStatuses.Aceptado };
            var contractedCrc = isAcceptedContract && contract!.Currency == CurrencyCodes.CRC ? contract.AgreedAmount : 0m;
            var contractedUsd = isAcceptedContract && contract!.Currency == CurrencyCodes.USD ? contract.AgreedAmount : 0m;

            var responsible = !string.IsNullOrWhiteSpace(opp.ResponsibleName)
                ? opp.ResponsibleName.Trim()
                : service != null
                    ? ResolveServiceResponsibleName(service, teamLookup)
                    : "Sin asignar";

            var refUtc = contract?.AcceptedAtUtc ?? opp.CreatedAtUtc;
            var relatedLinks = new List<ReportOriginLinkDto>
            {
                new()
                {
                    Module = "crm",
                    EntityType = "client",
                    EntityId = client.Id,
                    EntityCode = client.ClientCode,
                    ActionLabel = "Ver cliente"
                }
            };

            if (contract != null)
            {
                relatedLinks.Add(new ReportOriginLinkDto
                {
                    Module = "contratos",
                    EntityType = "contract",
                    EntityId = contract.Id,
                    EntityCode = contract.ContractNumber,
                    ActionLabel = "Ver contrato"
                });
            }

            if (service != null)
            {
                relatedLinks.Add(new ReportOriginLinkDto
                {
                    Module = "servicios",
                    EntityType = "service",
                    EntityId = service.Id,
                    EntityCode = service.ServiceCode,
                    ActionLabel = "Ver servicio"
                });
            }

            var rowDto = new CommercialReportRowDto
            {
                RowKey = $"OPP-{opp.Id}",
                RecordKind = "CadenaComercial",
                ClientId = client.Id,
                ClientCode = client.ClientCode,
                ClientName = client.Name,
                Industry = client.Industry,
                IsClientActive = client.IsActive,
                OpportunityId = opp.Id,
                OpportunityCode = opp.OpportunityCode,
                OpportunityTitle = opp.Title,
                OpportunityStageCode = opp.Stage,
                OpportunityStageLabel = FormatOpportunityStageLabel(opp.Stage),
                OpportunityStatusCode = opp.Status,
                OpportunityStatusLabel = FormatOpportunityStatusLabel(opp.Status),
                ProbabilityPercent = opp.Probability,
                OpportunityCurrency = opp.Currency,
                OpportunityEstimatedAmount = opp.EstimatedAmount,
                ContractId = contract?.Id,
                ContractNumber = contract?.ContractNumber,
                ContractStatusCode = contract?.Status,
                ContractStatusLabel = contract != null ? FormatContractStatusLabel(contract.Status) : null,
                IsContractAccepted = isAcceptedContract,
                ContractCurrency = contract?.Currency,
                ContractAgreedAmount = contract?.AgreedAmount,
                ContractedAcceptedAmountCrc = contractedCrc,
                ContractedAcceptedAmountUsd = contractedUsd,
                ServiceId = service?.Id,
                ServiceCode = service?.ServiceCode,
                ServiceCatalogName = service?.ServiceCatalogItem?.Name ?? opp.ServiceCatalogItem?.Name,
                ServiceStatusCode = service?.Status,
                ServiceStatusLabel = service != null ? FormatServiceStatusLabel(service.Status) : null,
                ResponsibleName = responsible,
                ReferenceDateIsoCr = FormatCostaRicaIsoDate(refUtc),
                ReferenceDateNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(refUtc),
                IsSyntheticData = opp.IsSyntheticData || client.IsSyntheticData || (contract?.IsSyntheticData ?? false) || (service?.IsSyntheticData ?? false),
                PrimaryOriginLink = new ReportOriginLinkDto
                {
                    Module = "oportunidades",
                    EntityType = "opportunity",
                    EntityId = opp.Id,
                    EntityCode = opp.OpportunityCode,
                    ActionLabel = "Abrir oportunidad"
                },
                RelatedLinks = relatedLinks
            };

            allRows.Add((rowDto, refUtc));
        }

        var clientIdsWithOpps = opportunities.Select(o => o.ClientId).ToHashSet();
        foreach (var client in clients.Where(c => !clientIdsWithOpps.Contains(c.Id)))
        {
            var refUtc = client.CreatedAtUtc;
            var rowDto = new CommercialReportRowDto
            {
                RowKey = $"CLI-{client.Id}",
                RecordKind = "ClienteSinOportunidad",
                ClientId = client.Id,
                ClientCode = client.ClientCode,
                ClientName = client.Name,
                Industry = client.Industry,
                IsClientActive = client.IsActive,
                ResponsibleName = "Sin oportunidad activa",
                ReferenceDateIsoCr = FormatCostaRicaIsoDate(refUtc),
                ReferenceDateNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(refUtc),
                IsSyntheticData = client.IsSyntheticData,
                PrimaryOriginLink = new ReportOriginLinkDto
                {
                    Module = "crm",
                    EntityType = "client",
                    EntityId = client.Id,
                    EntityCode = client.ClientCode,
                    ActionLabel = "Abrir cliente"
                },
                RelatedLinks = Array.Empty<ReportOriginLinkDto>()
            };

            allRows.Add((rowDto, refUtc));
        }

        IEnumerable<(CommercialReportRowDto Dto, DateTime RefUtc)> filtered = allRows;

        if (validated.ClientId.HasValue)
        {
            filtered = filtered.Where(r => r.Dto.ClientId == validated.ClientId.Value);
        }

        if (validated.ContractId.HasValue)
        {
            filtered = filtered.Where(r => r.Dto.ContractId == validated.ContractId.Value);
        }

        if (validated.ServiceId.HasValue)
        {
            filtered = filtered.Where(r => r.Dto.ServiceId == validated.ServiceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(validated.Responsible))
        {
            filtered = filtered.Where(r =>
                string.Equals(r.Dto.ResponsibleName, validated.Responsible, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(validated.Currency))
        {
            filtered = filtered.Where(r =>
                string.Equals(r.Dto.OpportunityCurrency, validated.Currency, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(r.Dto.ContractCurrency, validated.Currency, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(validated.Status))
        {
            filtered = validated.Status switch
            {
                "SinOportunidad" => filtered.Where(r => r.Dto.RecordKind == "ClienteSinOportunidad"),
                "ContratoAceptado" => filtered.Where(r => r.Dto.IsContractAccepted),
                "ConServicioActivo" => filtered.Where(r =>
                    r.Dto.ServiceStatusCode is ServiceStatuses.Activo or ServiceStatuses.EnEjecucion),
                _ => filtered.Where(r =>
                    string.Equals(r.Dto.OpportunityStatusCode, validated.Status, StringComparison.OrdinalIgnoreCase))
            };
        }

        if (validated.FromUtc.HasValue)
        {
            filtered = filtered.Where(r => CostaRicaTimeHelper.EnsureUtc(r.RefUtc) >= validated.FromUtc.Value);
        }

        if (validated.ToUtc.HasValue)
        {
            filtered = filtered.Where(r => CostaRicaTimeHelper.EnsureUtc(r.RefUtc) <= validated.ToUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(validated.Search))
        {
            var term = validated.Search;
            filtered = filtered.Where(r =>
                ContainsIgnoreCase(r.Dto.ClientCode, term) ||
                ContainsIgnoreCase(r.Dto.ClientName, term) ||
                ContainsIgnoreCase(r.Dto.Industry, term) ||
                ContainsIgnoreCase(r.Dto.OpportunityCode, term) ||
                ContainsIgnoreCase(r.Dto.OpportunityTitle, term) ||
                ContainsIgnoreCase(r.Dto.ContractNumber, term) ||
                ContainsIgnoreCase(r.Dto.ServiceCode, term) ||
                ContainsIgnoreCase(r.Dto.ServiceCatalogName, term) ||
                ContainsIgnoreCase(r.Dto.ResponsibleName, term));
        }

        var orderedRows = filtered
            .OrderByDescending(r => r.Dto.OpportunityId.HasValue ? 1 : 0)
            .ThenByDescending(r => r.RefUtc)
            .ThenBy(r => r.Dto.ClientName, StringComparer.OrdinalIgnoreCase)
            .Select(r => r.Dto)
            .ToList();

        // Conjuntos únicos derivados del alcance filtrado (sin duplicar contratos ni servicios)
        var scopedClientIds = orderedRows.Select(r => r.ClientId).ToHashSet();
        var scopedOppIds = orderedRows.Where(r => r.OpportunityId.HasValue).Select(r => r.OpportunityId!.Value).ToHashSet();
        var scopedContractIds = orderedRows.Where(r => r.ContractId.HasValue).Select(r => r.ContractId!.Value).ToHashSet();
        var scopedServiceIds = orderedRows.Where(r => r.ServiceId.HasValue).Select(r => r.ServiceId!.Value).ToHashSet();

        var scopedClients = clients.Where(c => scopedClientIds.Contains(c.Id)).ToList();
        var scopedOpps = opportunities.Where(o => scopedOppIds.Contains(o.Id)).ToList();
        var scopedContracts = contracts.Where(c => scopedContractIds.Contains(c.Id)).ToList();
        var scopedServices = services.Where(s => scopedServiceIds.Contains(s.Id)).ToList();

        var acceptedContracts = scopedContracts
            .Where(c => c.IsAccepted && c.Status == ContractStatuses.Aceptado)
            .ToList();

        var openOpps = scopedOpps.Where(o => o.Status == OpportunityStatuses.Abierta).ToList();
        var wonOpps = scopedOpps.Where(o => o.Status == OpportunityStatuses.Ganada).ToList();
        var lostOpps = scopedOpps.Where(o => o.Status == OpportunityStatuses.Perdida).ToList();

        var summary = new CommercialReportSummaryDto
        {
            TotalClientsInScopeCount = scopedClients.Count,
            ActiveClientsCount = scopedClients.Count(c => c.IsActive),
            InactiveClientsCount = scopedClients.Count(c => !c.IsActive),
            ClientsWithAcceptedContractsCount = acceptedContracts.Select(c => c.ClientId).Distinct().Count(),
            ClientsWithContractedServicesCount = scopedServices.Select(s => s.ClientId).Distinct().Count(),
            TotalOpportunitiesCount = scopedOpps.Count,
            OpenOpportunitiesCount = openOpps.Count,
            WonOpportunitiesCount = wonOpps.Count,
            LostOpportunitiesCount = lostOpps.Count,
            OpenPipelineCrc = openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.EstimatedAmount),
            OpenPipelineUsd = openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.EstimatedAmount),
            WeightedForecastCrc = decimal.Round(
                openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.GetWeightedForecast().Amount),
                2, MidpointRounding.AwayFromZero),
            WeightedForecastUsd = decimal.Round(
                openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.GetWeightedForecast().Amount),
                2, MidpointRounding.AwayFromZero),
            WonEstimatedCrc = wonOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.EstimatedAmount),
            WonEstimatedUsd = wonOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.EstimatedAmount),
            AcceptedContractsCount = acceptedContracts.Count,
            PendingOrDraftContractsCount = scopedContracts.Count(c =>
                c.Status is ContractStatuses.Borrador or ContractStatuses.PendienteAceptacion),
            CancelledContractsCount = scopedContracts.Count(c => c.Status == ContractStatuses.Cancelado),
            ContractedValueCrc = acceptedContracts.Where(c => c.Currency == CurrencyCodes.CRC).Sum(c => c.AgreedAmount),
            ContractedValueUsd = acceptedContracts.Where(c => c.Currency == CurrencyCodes.USD).Sum(c => c.AgreedAmount),
            TotalContractedServicesCount = scopedServices.Count,
            ActiveOrExecutionServicesCount = scopedServices.Count(s =>
                s.Status is ServiceStatuses.Activo or ServiceStatuses.EnEjecucion),
            PendingActivationServicesCount = scopedServices.Count(s => s.Status == ServiceStatuses.PendienteActivacion),
            FinalizedServicesCount = scopedServices.Count(s => s.Status == ServiceStatuses.Finalizado)
        };

        var stageBreakdown = scopedOpps
            .GroupBy(o => (o.Stage, o.Status))
            .Select(g => new CommercialStageBreakdownRowDto
            {
                StageCode = g.Key.Stage,
                StageLabel = FormatOpportunityStageLabel(g.Key.Stage),
                StatusCode = g.Key.Status,
                StatusLabel = FormatOpportunityStatusLabel(g.Key.Status),
                OpportunitiesCount = g.Count(),
                EstimatedAmountCrc = g.Where(x => x.Currency == CurrencyCodes.CRC).Sum(x => x.EstimatedAmount),
                EstimatedAmountUsd = g.Where(x => x.Currency == CurrencyCodes.USD).Sum(x => x.EstimatedAmount)
            })
            .OrderBy(b => GetOpportunityStageOrder(b.StageCode))
            .ThenBy(b => b.StatusCode)
            .ToList();

        var clientSummaries = scopedClients
            .Select(c =>
            {
                var cOpps = scopedOpps.Where(o => o.ClientId == c.Id).ToList();
                var cAccepted = acceptedContracts.Where(ct => ct.ClientId == c.Id).ToList();
                var cServices = scopedServices.Where(s => s.ClientId == c.Id).ToList();

                return new CommercialClientSummaryRowDto
                {
                    ClientId = c.Id,
                    ClientCode = c.ClientCode,
                    ClientName = c.Name,
                    Industry = c.Industry,
                    IsClientActive = c.IsActive,
                    OpenOpportunitiesCount = cOpps.Count(o => o.Status == OpportunityStatuses.Abierta),
                    WonOpportunitiesCount = cOpps.Count(o => o.Status == OpportunityStatuses.Ganada),
                    LostOpportunitiesCount = cOpps.Count(o => o.Status == OpportunityStatuses.Perdida),
                    AcceptedContractsCount = cAccepted.Count,
                    ContractedValueCrc = cAccepted.Where(ct => ct.Currency == CurrencyCodes.CRC).Sum(ct => ct.AgreedAmount),
                    ContractedValueUsd = cAccepted.Where(ct => ct.Currency == CurrencyCodes.USD).Sum(ct => ct.AgreedAmount),
                    ContractedServicesCount = cServices.Count,
                    ContractedServicesSummary = cServices
                        .Select(s => $"{s.ServiceCode} · {s.ServiceCatalogItem?.Name ?? "Servicio"} ({FormatServiceStatusLabel(s.Status)})")
                        .ToList(),
                    IsSyntheticData = c.IsSyntheticData,
                    ClientLink = new ReportOriginLinkDto
                    {
                        Module = "crm",
                        EntityType = "client",
                        EntityId = c.Id,
                        EntityCode = c.ClientCode,
                        ActionLabel = "Abrir cliente"
                    }
                };
            })
            .OrderByDescending(c => c.ContractedValueCrc + c.ContractedValueUsd > 0 ? 1 : 0)
            .ThenByDescending(c => c.AcceptedContractsCount)
            .ThenBy(c => c.ClientName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var composition = BuildDataComposition(
            orderedRows.Count,
            orderedRows.Count(r => r.IsSyntheticData));

        return new CommercialDatasetResult(summary, stageBreakdown, clientSummaries, orderedRows, composition);
    }

    // ========================================================================
    // FAMILIA B: REPORTE DE VACANTES Y RECLUTAMIENTO
    // ========================================================================

    public async Task<VacanciesRecruitmentReportResponseDto> GetVacanciesRecruitmentReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        var validated = NormalizeAndValidateQuery(query);
        var dataset = await BuildVacanciesRecruitmentDatasetAsync(validated, cancellationToken);

        var pagedItems = ApplyPagination(dataset.Rows, validated.Page, validated.PageSize, out var pagination);

        return new VacanciesRecruitmentReportResponseDto
        {
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(DateTime.UtcNow),
            DistinctionGovernanceRule =
                "Distinción estricta: una vacante puede agrupar múltiples plazas disponibles; un candidato único puede registrar postulaciones en distintas vacantes; y solo el estado formal «Contratado» cuenta como plaza cubierta.",
            AppliedFilters = ToAppliedFiltersDto(validated),
            DataComposition = dataset.DataComposition,
            Summary = dataset.Summary,
            CandidatesByStage = dataset.StageDistribution,
            VacanciesByClient = dataset.ClientBreakdown,
            Items = pagedItems,
            Pagination = pagination
        };
    }

    private sealed record VacanciesDatasetResult(
        VacanciesRecruitmentSummaryDto Summary,
        IReadOnlyList<RecruitmentStageDistributionRowDto> StageDistribution,
        IReadOnlyList<VacancyClientBreakdownRowDto> ClientBreakdown,
        IReadOnlyList<VacancyRecruitmentReportRowDto> Rows,
        ReportDataCompositionDto DataComposition);

    private async Task<VacanciesDatasetResult> BuildVacanciesRecruitmentDatasetAsync(
        NormalizedReportQuery validated,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var positionsQuery = _dbContext.JobPositions
            .AsNoTracking()
            .Include(p => p.Client)
            .Include(p => p.Service)
                .ThenInclude(s => s!.Contract)
            .AsQueryable();

        if (validated.ClientId.HasValue)
        {
            positionsQuery = positionsQuery.Where(p => p.ClientId == validated.ClientId.Value);
        }

        if (validated.ServiceId.HasValue)
        {
            positionsQuery = positionsQuery.Where(p => p.ServiceId == validated.ServiceId.Value);
        }

        if (validated.JobPositionId.HasValue)
        {
            positionsQuery = positionsQuery.Where(p => p.Id == validated.JobPositionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(validated.Priority))
        {
            positionsQuery = positionsQuery.Where(p => p.Priority == validated.Priority);
        }

        if (!string.IsNullOrWhiteSpace(validated.Status))
        {
            positionsQuery = validated.Status switch
            {
                "ProcesoAbierto" => positionsQuery.Where(p =>
                    p.Status == JobPositionStatuses.Activa || p.Status == JobPositionStatuses.EnEvaluacion),
                "ProcesoCerrado" => positionsQuery.Where(p =>
                    p.Status == JobPositionStatuses.Cerrada || p.Status == JobPositionStatuses.Cancelada),
                _ => positionsQuery.Where(p => p.Status == validated.Status)
            };
        }

        var positions = await positionsQuery
            .OrderByDescending(p => p.OpenedAtUtc)
            .ThenByDescending(p => p.Id)
            .ToListAsync(cancellationToken);

        var filteredPositions = positions.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(validated.Responsible))
        {
            filteredPositions = filteredPositions.Where(p =>
                string.Equals(p.ResponsibleName?.Trim(), validated.Responsible, StringComparison.OrdinalIgnoreCase));
        }

        if (validated.FromUtc.HasValue)
        {
            filteredPositions = filteredPositions.Where(p =>
                CostaRicaTimeHelper.EnsureUtc(p.OpenedAtUtc) >= validated.FromUtc.Value);
        }

        if (validated.ToUtc.HasValue)
        {
            filteredPositions = filteredPositions.Where(p =>
                CostaRicaTimeHelper.EnsureUtc(p.OpenedAtUtc) <= validated.ToUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(validated.Search))
        {
            var term = validated.Search;
            filteredPositions = filteredPositions.Where(p =>
                ContainsIgnoreCase(p.JobCode, term) ||
                ContainsIgnoreCase(p.Title, term) ||
                ContainsIgnoreCase(p.Location, term) ||
                ContainsIgnoreCase(p.ResponsibleName, term) ||
                ContainsIgnoreCase(p.Client?.ClientCode, term) ||
                ContainsIgnoreCase(p.Client?.Name, term) ||
                ContainsIgnoreCase(p.Service?.ServiceCode, term));
        }

        var scopedPositions = filteredPositions.ToList();
        var scopedPositionIds = scopedPositions.Select(p => p.Id).ToHashSet();

        var applications = scopedPositionIds.Count == 0
            ? new List<JobApplication>()
            : await _dbContext.JobApplications
                .AsNoTracking()
                .Where(a => scopedPositionIds.Contains(a.JobPositionId))
                .ToListAsync(cancellationToken);

        var appsByVacancy = applications
            .GroupBy(a => a.JobPositionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<VacancyRecruitmentReportRowDto>(scopedPositions.Count);

        foreach (var p in scopedPositions)
        {
            appsByVacancy.TryGetValue(p.Id, out var posApps);
            posApps ??= new List<JobApplication>();

            var formalHires = posApps.Count(a => a.Status == JobApplicationStatuses.Contratado);
            var discarded = posApps.Count(a => a.Status == JobApplicationStatuses.Descartado);
            var isOpenVacancy = p.Status is JobPositionStatuses.Activa or JobPositionStatuses.EnEvaluacion;
            var availablePlazas = isOpenVacancy ? Math.Max(0, p.PlazasCount - formalHires) : 0;

            var isTargetOverdue = isOpenVacancy &&
                                  p.TargetFillDateUtc.HasValue &&
                                  CostaRicaTimeHelper.EnsureUtc(p.TargetFillDateUtc.Value) < nowUtc;

            var earlyCount = posApps.Count(a =>
                a.Status is JobApplicationStatuses.Postulado or JobApplicationStatuses.FiltroCurricular);
            var midCount = posApps.Count(a =>
                a.Status is JobApplicationStatuses.EnEntrevistas or JobApplicationStatuses.Referencias);
            var finalistCount = posApps.Count(a =>
                a.Status is JobApplicationStatuses.TernaFinal or JobApplicationStatuses.OfertaPresentada);

            var relatedLinks = new List<ReportOriginLinkDto>
            {
                new()
                {
                    Module = "crm",
                    EntityType = "client",
                    EntityId = p.ClientId,
                    EntityCode = p.Client?.ClientCode ?? $"CLI-{p.ClientId}",
                    ActionLabel = "Ver cliente"
                }
            };

            if (p.ServiceId.HasValue && p.Service != null)
            {
                relatedLinks.Add(new ReportOriginLinkDto
                {
                    Module = "servicios",
                    EntityType = "service",
                    EntityId = p.Service.Id,
                    EntityCode = p.Service.ServiceCode,
                    ActionLabel = "Ver servicio"
                });
            }

            rows.Add(new VacancyRecruitmentReportRowDto
            {
                JobPositionId = p.Id,
                JobCode = p.JobCode,
                Title = p.Title,
                Location = p.Location,
                ClientId = p.ClientId,
                ClientCode = p.Client?.ClientCode ?? string.Empty,
                ClientName = p.Client?.Name ?? string.Empty,
                ServiceId = p.ServiceId,
                ServiceCode = p.Service?.ServiceCode,
                ContractId = p.Service?.ContractId,
                ContractNumber = p.Service?.Contract?.ContractNumber,
                IsBaselineBti29 = !p.ServiceId.HasValue && p.JobCode.StartsWith("VAC-DEMO-", StringComparison.OrdinalIgnoreCase),
                StatusCode = p.Status,
                StatusLabel = FormatVacancyStatusLabel(p.Status),
                IsProcessClosed = JobPositionStatuses.IsClosedOrCancelled(p.Status),
                PriorityCode = p.Priority,
                PriorityLabel = FormatVacancyPriorityLabel(p.Priority),
                ResponsibleName = p.ResponsibleName,
                OpenedAtIsoCr = FormatCostaRicaIsoDate(p.OpenedAtUtc),
                OpenedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(p.OpenedAtUtc),
                TargetFillDateIsoCr = p.TargetFillDateUtc.HasValue ? FormatCostaRicaIsoDate(p.TargetFillDateUtc.Value) : null,
                TargetFillDateNaturalCr = p.TargetFillDateUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(p.TargetFillDateUtc.Value)
                    : null,
                IsTargetDateOverdue = isTargetOverdue,
                ClosedAtNaturalCr = p.ClosedAtUtc.HasValue
                    ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(p.ClosedAtUtc.Value)
                    : null,
                ConfiguredPlazasCount = p.PlazasCount,
                AvailablePlazasCount = availablePlazas,
                TotalApplicationsCount = posApps.Count,
                ActiveApplicationsCount = posApps.Count - (formalHires + discarded),
                ClosedApplicationsCount = formalHires + discarded,
                UniqueCandidatesCount = posApps.Select(a => a.CandidateId).Distinct().Count(),
                EarlyStagesCount = earlyCount,
                InterviewAndReferencesCount = midCount,
                FinalistStagesCount = finalistCount,
                FormalHiresCount = formalHires,
                DiscardedCount = discarded,
                StageDistributionCompact =
                    $"Iniciales: {earlyCount} · Entrev./Ref.: {midCount} · Finalistas: {finalistCount} · Contratados: {formalHires} · Descartados: {discarded}",
                IsSyntheticData = p.IsSyntheticData,
                PrimaryOriginLink = new ReportOriginLinkDto
                {
                    Module = "talento-vacantes",
                    EntityType = "vacancy",
                    EntityId = p.Id,
                    EntityCode = p.JobCode,
                    ActionLabel = "Abrir vacante"
                },
                RelatedLinks = relatedLinks
            });
        }

        var openRows = rows.Where(r => r.StatusCode is JobPositionStatuses.Activa or JobPositionStatuses.EnEvaluacion).ToList();
        var totalApps = applications.Count;
        var formalHiresTotal = applications.Count(a => a.Status == JobApplicationStatuses.Contratado);
        var discardedTotal = applications.Count(a => a.Status == JobApplicationStatuses.Descartado);

        var summary = new VacanciesRecruitmentSummaryDto
        {
            TotalVacanciesCount = rows.Count,
            ActiveVacanciesCount = rows.Count(r => r.StatusCode == JobPositionStatuses.Activa),
            InEvaluationVacanciesCount = rows.Count(r => r.StatusCode == JobPositionStatuses.EnEvaluacion),
            OpenProcessVacanciesCount = openRows.Count,
            DraftVacanciesCount = rows.Count(r => r.StatusCode == JobPositionStatuses.Borrador),
            ClosedVacanciesCount = rows.Count(r => r.StatusCode == JobPositionStatuses.Cerrada),
            CancelledVacanciesCount = rows.Count(r => r.StatusCode == JobPositionStatuses.Cancelada),
            ClosedOrCancelledProcessesCount = rows.Count(r => r.IsProcessClosed),
            OverdueTargetVacanciesCount = rows.Count(r => r.IsTargetDateOverdue),
            TotalConfiguredPlazasCount = rows.Sum(r => r.ConfiguredPlazasCount),
            OpenVacanciesConfiguredPlazasCount = openRows.Sum(r => r.ConfiguredPlazasCount),
            AvailableUncoveredPlazasCount = rows.Sum(r => r.AvailablePlazasCount),
            TotalApplicationsCount = totalApps,
            ActiveApplicationsCount = totalApps - (formalHiresTotal + discardedTotal),
            ClosedApplicationsCount = formalHiresTotal + discardedTotal,
            UniqueCandidatesInApplicationsCount = applications.Select(a => a.CandidateId).Distinct().Count(),
            FormalHiresCount = formalHiresTotal,
            DiscardedApplicationsCount = discardedTotal
        };

        var stageDistribution = BuildStageDistribution(applications);

        var clientBreakdown = rows
            .GroupBy(r => (r.ClientId, r.ClientCode, r.ClientName))
            .Select(g =>
            {
                var clientVacIds = g.Select(x => x.JobPositionId).ToHashSet();
                var clientApps = applications.Where(a => clientVacIds.Contains(a.JobPositionId)).ToList();
                return new VacancyClientBreakdownRowDto
                {
                    ClientId = g.Key.ClientId,
                    ClientCode = g.Key.ClientCode,
                    ClientName = g.Key.ClientName,
                    TotalVacanciesCount = g.Count(),
                    OpenVacanciesCount = g.Count(x => x.StatusCode is JobPositionStatuses.Activa or JobPositionStatuses.EnEvaluacion),
                    ClosedProcessesCount = g.Count(x => x.IsProcessClosed),
                    ConfiguredPlazasCount = g.Sum(x => x.ConfiguredPlazasCount),
                    AvailablePlazasCount = g.Sum(x => x.AvailablePlazasCount),
                    ApplicationsCount = clientApps.Count,
                    UniqueCandidatesCount = clientApps.Select(a => a.CandidateId).Distinct().Count(),
                    FormalHiresCount = clientApps.Count(a => a.Status == JobApplicationStatuses.Contratado),
                    ClientLink = new ReportOriginLinkDto
                    {
                        Module = "crm",
                        EntityType = "client",
                        EntityId = g.Key.ClientId,
                        EntityCode = g.Key.ClientCode,
                        ActionLabel = "Abrir cliente"
                    }
                };
            })
            .OrderByDescending(c => c.OpenVacanciesCount)
            .ThenByDescending(c => c.ApplicationsCount)
            .ThenBy(c => c.ClientName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var composition = BuildDataComposition(rows.Count, rows.Count(r => r.IsSyntheticData));

        return new VacanciesDatasetResult(summary, stageDistribution, clientBreakdown, rows, composition);
    }

    // ========================================================================
    // FAMILIA C: REPORTE DE ENTREVISTAS Y SELECCIÓN
    // ========================================================================

    public async Task<InterviewsSelectionReportResponseDto> GetInterviewsSelectionReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        var validated = NormalizeAndValidateQuery(query);
        var dataset = await BuildInterviewsSelectionDatasetAsync(validated, cancellationToken);

        var pagedItems = ApplyPagination(dataset.Rows, validated.Page, validated.PageSize, out var pagination);

        return new InterviewsSelectionReportResponseDto
        {
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(DateTime.UtcNow),
            EvaluationGovernanceRule =
                "Las valoraciones manuales de entrevista («Favorable», «Favorable con observaciones», «No favorable») orientan el proceso de selección, pero jamás generan contrataciones automáticas.",
            PiiMinimizationNote =
                "Datos de candidatos desidentificados (código e iniciales) sin correo electrónico, teléfono ni pretensión salarial.",
            AppliedFilters = ToAppliedFiltersDto(validated),
            DataComposition = dataset.DataComposition,
            Summary = dataset.Summary,
            ManualEvaluationBreakdown = dataset.ManualEvaluations,
            ApplicationsStageDistribution = dataset.ApplicationsStageDistribution,
            Items = pagedItems,
            Pagination = pagination
        };
    }

    private sealed record InterviewsDatasetResult(
        InterviewsSelectionSummaryDto Summary,
        IReadOnlyList<ManualEvaluationBreakdownRowDto> ManualEvaluations,
        IReadOnlyList<RecruitmentStageDistributionRowDto> ApplicationsStageDistribution,
        IReadOnlyList<InterviewSelectionReportRowDto> Rows,
        ReportDataCompositionDto DataComposition);

    private async Task<InterviewsDatasetResult> BuildInterviewsSelectionDatasetAsync(
        NormalizedReportQuery validated,
        CancellationToken cancellationToken)
    {
        string? serviceStatusFilter = null;
        string? timeViewFilter = null;

        if (!string.IsNullOrWhiteSpace(validated.Status))
        {
            if (string.Equals(validated.Status, "Vencida", StringComparison.OrdinalIgnoreCase))
            {
                timeViewFilter = "overdue";
            }
            else
            {
                serviceStatusFilter = validated.Status;
            }
        }

        var interviewsOverview = await _interviewService.GetInterviewsAsync(
            search: validated.Search,
            jobPositionId: validated.JobPositionId,
            clientId: validated.ClientId,
            interviewer: validated.Responsible,
            status: serviceStatusFilter,
            scheduledFrom: validated.FromUtc,
            scheduledTo: validated.ToUtc,
            timeView: timeViewFilter,
            page: 1,
            pageSize: MaxCsvExportRows + 500,
            cancellationToken: cancellationToken);

        var items = interviewsOverview.Items.ToList();

        // Postulaciones en el alcance filtrado (por cliente / vacante, o postulaciones vinculadas cuando hay filtro específico de entrevista)
        var scopedAppsQuery = _dbContext.JobApplications
            .AsNoTracking()
            .Include(a => a.JobPosition)
            .Include(a => a.ClientDecision)
            .AsQueryable();

        if (validated.ClientId.HasValue)
        {
            scopedAppsQuery = scopedAppsQuery.Where(a => a.JobPosition != null && a.JobPosition.ClientId == validated.ClientId.Value);
        }

        if (validated.JobPositionId.HasValue)
        {
            scopedAppsQuery = scopedAppsQuery.Where(a => a.JobPositionId == validated.JobPositionId.Value);
        }

        var allPositionScopedApps = await scopedAppsQuery.ToListAsync(cancellationToken);

        var hasInterviewSpecificFilters =
            !string.IsNullOrWhiteSpace(validated.Responsible) ||
            !string.IsNullOrWhiteSpace(validated.Status) ||
            validated.FromUtc.HasValue ||
            validated.ToUtc.HasValue ||
            !string.IsNullOrWhiteSpace(validated.Search);

        List<JobApplication> scopedApplications;
        if (hasInterviewSpecificFilters)
        {
            var matchedAppIds = items.Select(i => i.JobApplicationId).ToHashSet();
            scopedApplications = allPositionScopedApps.Where(a => matchedAppIds.Contains(a.Id)).ToList();
        }
        else
        {
            scopedApplications = allPositionScopedApps;
        }

        var decisionsByAppId = allPositionScopedApps
            .Where(a => a.ClientDecision != null)
            .ToDictionary(a => a.Id, a => a.ClientDecision!);

        var rows = items.Select(i =>
        {
            decisionsByAppId.TryGetValue(i.JobApplicationId, out var linkedDecision);
            var isFormalHire = i.ApplicationStatus == JobApplicationStatuses.Contratado;
            var isPresentedToClient = linkedDecision != null ||
                                      i.ApplicationStatus is JobApplicationStatuses.TernaFinal or JobApplicationStatuses.OfertaPresentada;

            var manualOutcomeLabel = i.Status == InterviewStatuses.Completada
                ? i.ResultOutcomeDisplayName ?? "Completada sin dictamen"
                : i.IsNoShow
                    ? "Sin evaluación (Inasistencia)"
                    : i.Status == InterviewStatuses.Cancelada
                        ? "Sin evaluación (Cancelada)"
                        : "Pendiente de evaluación manual";

            var relatedLinks = new List<ReportOriginLinkDto>
            {
                new()
                {
                    Module = "talento-vacantes",
                    EntityType = "vacancy",
                    EntityId = i.JobPositionId,
                    EntityCode = i.JobCode,
                    ActionLabel = "Ver vacante"
                },
                new()
                {
                    Module = "talento-candidatos",
                    EntityType = "candidate",
                    EntityId = i.CandidateId,
                    EntityCode = i.CandidateCode,
                    ActionLabel = "Ver candidato"
                }
            };

            if (linkedDecision != null)
            {
                relatedLinks.Add(new ReportOriginLinkDto
                {
                    Module = "talento-seguimiento",
                    EntityType = "clientDecision",
                    EntityId = linkedDecision.Id,
                    EntityCode = $"DEC-{linkedDecision.Id:D4}",
                    ActionLabel = "Ver decisión cliente"
                });
            }

            return new InterviewSelectionReportRowDto
            {
                InterviewId = i.Id,
                InterviewCode = $"INT-{i.Id:D4}",
                RoundNumber = i.RoundNumber,
                InterviewType = i.InterviewType,
                ModalityLabel = i.ModalityDisplayName,
                ClientId = i.ClientId,
                ClientCode = i.ClientCode,
                ClientName = i.ClientName,
                JobPositionId = i.JobPositionId,
                JobCode = i.JobCode,
                JobTitle = i.JobTitle,
                JobApplicationId = i.JobApplicationId,
                ApplicationStatusCode = i.ApplicationStatus,
                ApplicationStageLabel = i.ApplicationStageName,
                CandidateId = i.CandidateId,
                CandidateCode = i.CandidateCode,
                CandidateDeidentifiedRef = BuildCandidateDeidentifiedRef(i.CandidateCode, i.CandidateFullName),
                InterviewerName = i.InterviewerName,
                ScheduledAtIsoCr = FormatCostaRicaIsoDateTime(i.ScheduledAtUtc),
                ScheduledAtNaturalCr = i.ScheduledAtCostaRica,
                CompletedAtNaturalCr = i.CompletedAtCostaRica,
                StatusCode = i.IsNoShow ? InterviewStatuses.FilterNoAsistio : i.Status,
                StatusLabel = i.StatusDisplayName,
                RescheduleCount = i.RescheduleCount,
                IsOverduePending = i.IsOverduePending,
                IsNoShow = i.IsNoShow,
                ManualOutcomeCode = i.ResultOutcome,
                ManualOutcomeLabel = manualOutcomeLabel,
                IsPresentedToClient = linkedDecision != null,
                LinkedDecisionCode = linkedDecision != null ? $"DEC-{linkedDecision.Id:D4}" : null,
                IsFormalHire = isFormalHire,
                HasTemporalAnomaly = i.HasTemporalAnomaly,
                TemporalAnomalyNote = i.TemporalAnomalyDetail,
                IsSyntheticData = i.IsSyntheticData,
                PrimaryOriginLink = new ReportOriginLinkDto
                {
                    Module = "talento-entrevistas",
                    EntityType = "interview",
                    EntityId = i.Id,
                    EntityCode = $"INT-{i.Id:D4}",
                    ActionLabel = "Abrir entrevista"
                },
                RelatedLinks = relatedLinks
            };
        }).ToList();

        var completedRows = items.Where(i => i.Status == InterviewStatuses.Completada).ToList();
        var completedCount = completedRows.Count;
        var favCount = completedRows.Count(i => i.ResultOutcome == InterviewOutcomes.Favorable);
        var favObsCount = completedRows.Count(i => i.ResultOutcome == InterviewOutcomes.FavorableConObservaciones);
        var noFavCount = completedRows.Count(i => i.ResultOutcome == InterviewOutcomes.NoFavorable);
        var pendingEvalCount = items.Count(i => i.IsPendingExecution);

        var summary = new InterviewsSelectionSummaryDto
        {
            TotalInterviewsCount = rows.Count,
            ScheduledPendingCount = items.Count(i => i.Status == InterviewStatuses.Programada),
            RescheduledPendingCount = items.Count(i => i.Status == InterviewStatuses.Reprogramada),
            TotalWithRescheduleHistoryCount = items.Count(i => i.Status == InterviewStatuses.Reprogramada || i.RescheduleCount > 0),
            CompletedCount = completedCount,
            CancelledCount = items.Count(i => i.Status == InterviewStatuses.Cancelada && !i.IsNoShow),
            NoShowCount = items.Count(i => i.IsNoShow),
            OverduePendingCount = items.Count(i => i.IsOverduePending),
            FavorableEvaluationsCount = favCount,
            FavorableWithObservationsCount = favObsCount,
            UnfavorableEvaluationsCount = noFavCount,
            PendingManualEvaluationCount = pendingEvalCount,
            ScopedApplicationsCount = scopedApplications.Count,
            FinalistStageApplicationsCount = scopedApplications.Count(a =>
                a.Status is JobApplicationStatuses.TernaFinal or JobApplicationStatuses.OfertaPresentada),
            FormallyPresentedFinalistsCount = scopedApplications.Count(a => a.ClientDecision != null),
            FormalHiresInScopeCount = scopedApplications.Count(a => a.Status == JobApplicationStatuses.Contratado),
            ExcludedTemporalAnomaliesCount = items.Count(i => i.HasTemporalAnomaly)
        };

        decimal ShareCompleted(int count) =>
            completedCount > 0
                ? decimal.Round((decimal)count / completedCount * 100m, 1, MidpointRounding.AwayFromZero)
                : 0m;

        var manualEvaluations = new List<ManualEvaluationBreakdownRowDto>
        {
            new()
            {
                OutcomeCode = InterviewOutcomes.Favorable,
                OutcomeLabel = "Favorable (recomendación manual)",
                InterviewsCount = favCount,
                ShareOfCompletedPercent = ShareCompleted(favCount)
            },
            new()
            {
                OutcomeCode = InterviewOutcomes.FavorableConObservaciones,
                OutcomeLabel = "Favorable con observaciones",
                InterviewsCount = favObsCount,
                ShareOfCompletedPercent = ShareCompleted(favObsCount)
            },
            new()
            {
                OutcomeCode = InterviewOutcomes.NoFavorable,
                OutcomeLabel = "No favorable",
                InterviewsCount = noFavCount,
                ShareOfCompletedPercent = ShareCompleted(noFavCount)
            }
        };

        var stageDistribution = BuildStageDistribution(scopedApplications);
        var composition = BuildDataComposition(rows.Count, rows.Count(r => r.IsSyntheticData));

        return new InterviewsDatasetResult(summary, manualEvaluations, stageDistribution, rows, composition);
    }

    // ========================================================================
    // FAMILIA D: REPORTE DE DECISIONES DEL CLIENTE Y BPM
    // ========================================================================

    public async Task<ClientDecisionsBpmReportResponseDto> GetClientDecisionsBpmReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        var validated = NormalizeAndValidateQuery(query);
        var dataset = await BuildClientDecisionsBpmDatasetAsync(validated, cancellationToken);

        var pagedItems = ApplyPagination(dataset.Rows, validated.Page, validated.PageSize, out var pagination);

        return new ClientDecisionsBpmReportResponseDto
        {
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(DateTime.UtcNow),
            BpmGovernanceRule =
                "Los tiempos observados en PostgreSQL excluyen registros con anomalías de secuencia histórica y jamás se combinan con las metas teóricas de simulación de Bizagi (Taller 2).",
            PiiMinimizationNote =
                "Datos de candidatos desidentificados (código e iniciales) sin correo electrónico, teléfono ni pretensión salarial.",
            AppliedFilters = ToAppliedFiltersDto(validated),
            DataComposition = dataset.DataComposition,
            Summary = dataset.Summary,
            AnomalyVerification = dataset.AnomalyVerification,
            ObservedBottlenecks = dataset.Bottlenecks,
            AcademicBizagiBenchmark = dataset.AcademicBenchmark,
            Items = pagedItems,
            Pagination = pagination
        };
    }

    private sealed record ClientDecisionsDatasetResult(
        ClientDecisionsBpmSummaryDto Summary,
        BpmAnomalyVerificationDto AnomalyVerification,
        IReadOnlyList<ReportBottleneckItemDto> Bottlenecks,
        IsolatedAcademicBizagiDto AcademicBenchmark,
        IReadOnlyList<ClientDecisionBpmReportRowDto> Rows,
        ReportDataCompositionDto DataComposition);

    private async Task<ClientDecisionsDatasetResult> BuildClientDecisionsBpmDatasetAsync(
        NormalizedReportQuery validated,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        string? serviceStatus = null;
        string? quickView = null;

        if (!string.IsNullOrWhiteSpace(validated.Status))
        {
            if (string.Equals(validated.Status, "Vencido", StringComparison.OrdinalIgnoreCase))
            {
                quickView = "overdue";
            }
            else
            {
                serviceStatus = validated.Status;
            }
        }

        var decisionsResponse = await _clientDecisionService.GetClientDecisionsAsync(
            search: validated.Search,
            clientId: validated.ClientId,
            jobPositionId: validated.JobPositionId,
            responsible: validated.Responsible,
            status: serviceStatus,
            quickView: quickView,
            presentedFrom: validated.FromUtc,
            presentedTo: validated.ToUtc,
            page: 1,
            pageSize: MaxCsvExportRows + 500,
            cancellationToken: cancellationToken);

        var scopedInterviewsResponse = await _interviewService.GetInterviewsAsync(
            clientId: validated.ClientId,
            jobPositionId: validated.JobPositionId,
            page: 1,
            pageSize: MaxCsvExportRows + 500,
            cancellationToken: cancellationToken);

        var items = decisionsResponse.Items.ToList();

        var validRespondedMinutes = items
            .Where(d => !d.IsExcludedFromBpmMetrics && d.ObservedPresentationToResponseMinutes.HasValue)
            .Select(d => d.ObservedPresentationToResponseMinutes!.Value)
            .ToList();

        decimal? avgResponseMin = validRespondedMinutes.Count > 0
            ? decimal.Round((decimal)validRespondedMinutes.Average(), 1, MidpointRounding.AwayFromZero)
            : null;

        var avgResponseDisplay = avgResponseMin.HasValue
            ? FormatMinutesNaturalSpanish(avgResponseMin.Value)
            : "Sin datos suficientes";

        var respondedOnTime = items.Count(d => d.SlaAlertCode == ClientDecisionSlaAlertStates.RespondidoEnPlazo);
        var respondedLate = items.Count(d => d.SlaAlertCode == ClientDecisionSlaAlertStates.RespondidoFueraDePlazo);
        var evaluatedComplianceTotal = respondedOnTime + respondedLate;
        var hasCompliance = evaluatedComplianceTotal > 0;
        decimal? compliancePct = hasCompliance
            ? decimal.Round((decimal)respondedOnTime / evaluatedComplianceTotal * 100m, 1, MidpointRounding.AwayFromZero)
            : null;

        var complianceDisplay = hasCompliance
            ? $"{compliancePct:0.0}% ({respondedOnTime} de {evaluatedComplianceTotal} en plazo)"
            : "No calculable (sin respuestas cerradas con plazo evaluado)";

        var approvedCount = items.Count(d => d.OutcomeCode == ClientDecisionOutcomeCodes.Aceptado);
        var rejectedCount = items.Count(d => d.OutcomeCode == ClientDecisionOutcomeCodes.Rechazado);
        var infoReqCount = items.Count(d => d.OutcomeCode == ClientDecisionOutcomeCodes.SolicitaInformacion);
        var evalReqCount = items.Count(d => d.OutcomeCode == ClientDecisionOutcomeCodes.SolicitaEvaluacion);
        var onHoldCount = items.Count(d =>
            d.DatabaseStatus == ClientDecisionStatuses.EnEspera && !d.IsAdministrativelyClosed);

        var summary = new ClientDecisionsBpmSummaryDto
        {
            PresentedFinalistsCount = items.Count,
            PendingDecisionsCount = items.Count(d => d.OutcomeCode == ClientDecisionOutcomeCodes.Pendiente),
            DefinitiveDecisionsCount = approvedCount + rejectedCount,
            ApprovedCount = approvedCount,
            RejectedCount = rejectedCount,
            InformationRequestsCount = infoReqCount,
            AdditionalEvaluationRequestsCount = evalReqCount,
            OnHoldTotalCount = onHoldCount,
            AdministrativelyClosedCount = items.Count(d => d.IsAdministrativelyClosed),
            OverdueCasesCount = items.Count(d => d.IsOverdue),
            DueSoonCasesCount = items.Count(d => d.IsDueSoon),
            ValidRespondedCasesForAvgCount = validRespondedMinutes.Count,
            HasCalculableResponseTimeAvg = avgResponseMin.HasValue,
            ObservedAvgResponseMinutes = avgResponseMin,
            ObservedAvgResponseDisplay = avgResponseDisplay,
            EvaluatedDeadlineCasesCount = evaluatedComplianceTotal,
            RespondedOnTimeCount = respondedOnTime,
            RespondedLateCount = respondedLate,
            HasCalculableDeadlineCompliance = hasCompliance,
            DeadlineCompliancePercent = compliancePct,
            DeadlineComplianceDisplay = complianceDisplay
        };

        // Verificación trazable y sin doble conteo de anomalías temporales
        var anomalousInterviews = scopedInterviewsResponse.Items.Where(i => i.HasTemporalAnomaly).ToList();
        var directAnomalousDecisions = items.Where(d => d.IsExcludedFromBpmMetrics).ToList();
        var upstreamAffectedDecisions = items.Where(d => !d.IsExcludedFromBpmMetrics && d.HasExcludedAnomalousInterview).ToList();

        var anomalyRecords = new List<BpmAnomalyRecordDetailDto>();
        foreach (var iv in anomalousInterviews)
        {
            anomalyRecords.Add(new BpmAnomalyRecordDetailDto
            {
                RecordCode = $"INT-{iv.Id:D4}",
                SourceEntity = "Entrevista",
                Classification = "AnomaliaDirecta",
                AnomalyCode = iv.BpmObserved.TemporalAnomalyCode ?? "ANOMALIA_SECUENCIA_ENTREVISTA",
                Explanation = iv.TemporalAnomalyDetail ?? "La fecha de finalización antecede a la cita programada.",
                ImpactOnMetrics = "Excluido de los promedios BPM de coordinación y ejecución de entrevistas.",
                OriginLink = new ReportOriginLinkDto
                {
                    Module = "talento-entrevistas",
                    EntityType = "interview",
                    EntityId = iv.Id,
                    EntityCode = $"INT-{iv.Id:D4}",
                    ActionLabel = "Inspeccionar entrevista"
                }
            });
        }

        foreach (var dec in directAnomalousDecisions)
        {
            anomalyRecords.Add(new BpmAnomalyRecordDetailDto
            {
                RecordCode = dec.DecisionCode,
                SourceEntity = "Decisión del cliente",
                Classification = "AnomaliaDirecta",
                AnomalyCode = dec.TemporalAnomalyCode ?? "ANOMALIA_SECUENCIA_DECISION",
                Explanation = dec.TemporalAnomalySummary ?? "Inconsistencia temporal entre presentación y respuesta del cliente.",
                ImpactOnMetrics = "Excluido del promedio observado de respuesta del cliente.",
                OriginLink = new ReportOriginLinkDto
                {
                    Module = "talento-seguimiento",
                    EntityType = "clientDecision",
                    EntityId = dec.Id,
                    EntityCode = dec.DecisionCode,
                    ActionLabel = "Inspeccionar decisión"
                }
            });
        }

        foreach (var dec in upstreamAffectedDecisions)
        {
            var ownTimingDetail = dec.ObservedPresentationToResponseMinutes.HasValue
                ? $"{dec.ObservedPresentationToResponseMinutes.Value} min"
                : $"estado actual: {dec.OutcomeDisplayName}";

            anomalyRecords.Add(new BpmAnomalyRecordDetailDto
            {
                RecordCode = dec.DecisionCode,
                SourceEntity = "Decisión del cliente (subtramo previo)",
                Classification = "SubtramoAfectadoPorEntrevistaAnomala",
                AnomalyCode = "SUBTRAMO_ENTREVISTA_EXCLUIDA",
                Explanation =
                    $"El expediente {dec.DecisionCode} es cronológicamente válido ({ownTimingDetail}), pero su postulación posee una entrevista previa con anomalía histórica.",
                ImpactOnMetrics =
                    "No presenta anomalía propia en el tramo del cliente; se omite únicamente el subtramo Entrevista → Presentación sin duplicar el conteo de registros anómalos.",
                OriginLink = new ReportOriginLinkDto
                {
                    Module = "talento-seguimiento",
                    EntityType = "clientDecision",
                    EntityId = dec.Id,
                    EntityCode = dec.DecisionCode,
                    ActionLabel = "Ver expediente vinculado"
                }
            });
        }

        var anomalyVerification = new BpmAnomalyVerificationDto
        {
            DirectAnomalousInterviewsCount = anomalousInterviews.Count,
            DirectAnomalousDecisionsCount = directAnomalousDecisions.Count,
            TotalDistinctAnomalousRecordsCount = anomalousInterviews.Count + directAnomalousDecisions.Count,
            DecisionsWithUpstreamInterviewSubmetricExclusionCount = upstreamAffectedDecisions.Count,
            VerifiableRuleDefinition =
                "Regla verificable: un registro es anómalo directo solo cuando sus propias marcas de tiempo violan la secuencia cronológica (CompletedAtUtc < ScheduledAtUtc en entrevistas, o DecisionDateUtc < PresentedAtUtc en decisiones). Si una decisión válida proviene de una postulación con entrevista anómala previa, se excluye únicamente el subtramo Entrevista → Presentación y no se contabiliza dos veces el mismo incidente.",
            Records = anomalyRecords
        };

        // Cuellos de botella observados reales en el alcance filtrado
        var overduePositionsCount = await _dbContext.JobPositions
            .AsNoTracking()
            .Where(p => (!validated.ClientId.HasValue || p.ClientId == validated.ClientId.Value) &&
                        (!validated.JobPositionId.HasValue || p.Id == validated.JobPositionId.Value) &&
                        (p.Status == JobPositionStatuses.Activa || p.Status == JobPositionStatuses.EnEvaluacion) &&
                        p.TargetFillDateUtc.HasValue &&
                        p.TargetFillDateUtc.Value < nowUtc)
            .CountAsync(cancellationToken);

        var bottlenecks = BuildReportBottlenecks(
            overdueDecisions: summary.OverdueCasesCount,
            infoRequestsOnHold: onHoldCount,
            overdueInterviews: scopedInterviewsResponse.OverduePendingCount,
            overdueVacancyTargets: overduePositionsCount);

        var bizagiSource = decisionsResponse.BpmComparison.AcademicBizagiDesign;
        var academicBenchmark = new IsolatedAcademicBizagiDto
        {
            BenchmarkCode = bizagiSource.BenchmarkCode,
            ProcessName = bizagiSource.ProcessName,
            AsIsTotalMinutes = bizagiSource.TotalCycleAsIsMinutes,
            ToBeEstimatedMinutes = bizagiSource.TotalCycleToBeEstimatedMinutes,
            TheoreticalReductionPercent = bizagiSource.ExpectedCycleReductionPercentage,
            ClientDecisionWaitAsIsMinutes = bizagiSource.ClientDecisionWaitAsIsMinutes,
            ClientDecisionWaitToBeMinutes = bizagiSource.ClientDecisionWaitToBeMinutes,
            InterviewCoordinationAsIsMinutes = bizagiSource.InterviewCoordinationAsIsMinutes,
            InterviewCoordinationToBeMinutes = bizagiSource.InterviewCoordinationToBeMinutes,
            IsAcademicSimulationOnly = true,
            StrictSeparationDisclaimer =
                "Referencia estrictamente académica (Simulación Bizagi Taller 2: 4 985 min As-Is vs. 3 315 min To-Be, -33,5 % teórico). Jamás se presenta ni promedia como tiempo real ejecutado en PostgreSQL."
        };

        var rows = items.Select(d =>
        {
            string? anomalyNote = null;
            if (d.IsExcludedFromBpmMetrics)
            {
                anomalyNote = d.TemporalAnomalySummary ?? "Excluido de promedio BPM por inconsistencia de secuencia.";
            }
            else if (d.HasExcludedAnomalousInterview)
            {
                anomalyNote = "Respuesta del cliente válida; subtramo Entrevista → Presentación omitido por entrevista previa anómala.";
            }

            return new ClientDecisionBpmReportRowDto
            {
                DecisionId = d.Id,
                DecisionCode = d.DecisionCode,
                ClientId = d.ClientId,
                ClientCode = d.ClientCode,
                ClientName = d.ClientName,
                JobPositionId = d.JobPositionId,
                JobCode = d.PositionCode,
                JobTitle = d.PositionTitle,
                CandidateId = d.CandidateId,
                CandidateCode = d.CandidateCode,
                CandidateDeidentifiedRef = BuildCandidateDeidentifiedRef(d.CandidateCode, d.CandidateFullName),
                CoordinatorName = d.CoordinatorName,
                PresentedAtIsoCr = FormatCostaRicaIsoDateTime(d.PresentedAtUtc),
                PresentedAtNaturalCr = d.PresentedAtSpanish,
                DecisionDeadlineIsoCr = FormatCostaRicaIsoDateTime(d.DecisionDeadlineUtc),
                DecisionDeadlineNaturalCr = d.DecisionDeadlineSpanish,
                DecisionDateNaturalCr = d.DecisionDateSpanish,
                DatabaseStatus = d.DatabaseStatus,
                OutcomeCode = d.OutcomeCode,
                OutcomeLabel = d.OutcomeDisplayName,
                IsDefinitive = d.IsDefinitive,
                IsPendingClientAction = d.IsPendingClientAction,
                IsInformationRequest = d.OutcomeCode is ClientDecisionOutcomeCodes.SolicitaInformacion or ClientDecisionOutcomeCodes.SolicitaEvaluacion,
                IsOverdue = d.IsOverdue,
                SlaAlertCode = d.SlaAlertCode,
                SlaAlertLabel = d.SlaAlertDisplayName,
                ObservedResponseMinutes = d.IsExcludedFromBpmMetrics ? null : d.ObservedPresentationToResponseMinutes,
                ObservedResponseDisplay = d.ObservedWaitDisplayLabel,
                ObservedInterviewToPresentationMinutes = d.ObservedInterviewToPresentationMinutes,
                IsExcludedFromResponseMetrics = d.IsExcludedFromBpmMetrics,
                HasUpstreamAnomalousInterviewExcluded = d.HasExcludedAnomalousInterview,
                AnomalyVerificationNote = anomalyNote,
                NextAction = d.NextAction,
                IsBaselineBti29 = d.IsBaselineBti29,
                IsSyntheticData = d.IsSyntheticData,
                PrimaryOriginLink = new ReportOriginLinkDto
                {
                    Module = "talento-seguimiento",
                    EntityType = "clientDecision",
                    EntityId = d.Id,
                    EntityCode = d.DecisionCode,
                    ActionLabel = "Abrir decisión"
                },
                RelatedLinks = new[]
                {
                    new ReportOriginLinkDto
                    {
                        Module = "talento-vacantes",
                        EntityType = "vacancy",
                        EntityId = d.JobPositionId,
                        EntityCode = d.PositionCode,
                        ActionLabel = "Ver vacante"
                    },
                    new ReportOriginLinkDto
                    {
                        Module = "talento-candidatos",
                        EntityType = "candidate",
                        EntityId = d.CandidateId,
                        EntityCode = d.CandidateCode,
                        ActionLabel = "Ver candidato"
                    },
                    new ReportOriginLinkDto
                    {
                        Module = "crm",
                        EntityType = "client",
                        EntityId = d.ClientId,
                        EntityCode = d.ClientCode,
                        ActionLabel = "Ver cliente"
                    }
                }
            };
        }).ToList();

        var composition = BuildDataComposition(rows.Count, rows.Count(r => r.IsSyntheticData));

        return new ClientDecisionsDatasetResult(
            summary,
            anomalyVerification,
            bottlenecks,
            academicBenchmark,
            rows,
            composition);
    }

    // ========================================================================
    // FAMILIA E: REPORTE ECONÓMICO ERP
    // ========================================================================

    public async Task<EconomicErpReportResponseDto> GetEconomicErpReportAsync(
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        var validated = NormalizeAndValidateQuery(query);
        var dataset = await BuildEconomicErpDatasetAsync(validated, cancellationToken);

        var pagedItems = ApplyPagination(dataset.Rows, validated.Page, validated.PageSize, out var pagination);

        return new EconomicErpReportResponseDto
        {
            GeneratedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(DateTime.UtcNow),
            FinancialGovernanceRule =
                "Separación multimoneda estricta (CRC y USD sin conversión automática). Los ingresos registrados no equivalen a dinero cobrado, y los costos estimados jamás se suman con costos reales.",
            AppliedFilters = ToAppliedFiltersDto(validated),
            DataComposition = dataset.DataComposition,
            CrcSummary = dataset.CrcSummary,
            UsdSummary = dataset.UsdSummary,
            OperationalSummary = dataset.OperationalSummary,
            ClientProfitability = dataset.ClientProfitability,
            Items = pagedItems,
            Pagination = pagination
        };
    }

    private sealed record EconomicErpDatasetResult(
        ErpCurrencyFinancialSummaryDto CrcSummary,
        ErpCurrencyFinancialSummaryDto UsdSummary,
        EconomicErpOperationalSummaryDto OperationalSummary,
        IReadOnlyList<ErpClientProfitabilityRowDto> ClientProfitability,
        IReadOnlyList<EconomicErpServiceReportRowDto> Rows,
        ReportDataCompositionDto DataComposition);

    private async Task<EconomicErpDatasetResult> BuildEconomicErpDatasetAsync(
        NormalizedReportQuery validated,
        CancellationToken cancellationToken)
    {
        var erpOverview = await _erpService.GetOverviewAsync(
            search: validated.Search,
            clientId: validated.ClientId,
            contractId: validated.ContractId,
            serviceId: validated.ServiceId,
            responsible: validated.Responsible,
            currency: validated.Currency,
            serviceStatus: validated.Status,
            dateFrom: validated.FromUtc,
            dateTo: validated.ToUtc,
            cancellationToken: cancellationToken);

        var serviceEntities = await _dbContext.Services
            .AsNoTracking()
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        var acceptedContracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Where(c => c.IsAccepted && c.Status == ContractStatuses.Aceptado)
            .ToListAsync(cancellationToken);

        var revenues = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var costs = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var scopedRevenues = revenues.AsEnumerable();
        var scopedCosts = costs.AsEnumerable();

        if (validated.FromUtc.HasValue)
        {
            scopedRevenues = scopedRevenues.Where(r => CostaRicaTimeHelper.EnsureUtc(r.EffectiveDateUtc) >= validated.FromUtc.Value);
            scopedCosts = scopedCosts.Where(c => CostaRicaTimeHelper.EnsureUtc(c.EffectiveDateUtc) >= validated.FromUtc.Value);
        }

        if (validated.ToUtc.HasValue)
        {
            scopedRevenues = scopedRevenues.Where(r => CostaRicaTimeHelper.EnsureUtc(r.EffectiveDateUtc) <= validated.ToUtc.Value);
            scopedCosts = scopedCosts.Where(c => CostaRicaTimeHelper.EnsureUtc(c.EffectiveDateUtc) <= validated.ToUtc.Value);
        }

        var scopedRevenuesList = scopedRevenues.ToList();
        var scopedCostsList = scopedCosts.ToList();

        var revenuesByService = scopedRevenuesList
            .GroupBy(r => r.ServiceId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var costsByService = scopedCostsList
            .GroupBy(c => c.ServiceId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var candidateServices = erpOverview.Services.AsEnumerable();

        // Si el usuario filtró por rango de fechas, mantener servicios iniciados en el rango o con movimientos efectivos en el rango
        var hasDateRangeFilter = validated.FromUtc.HasValue || validated.ToUtc.HasValue;
        if (hasDateRangeFilter)
        {
            candidateServices = candidateServices.Where(s =>
            {
                var hasMovementsInWindow = revenuesByService.ContainsKey(s.ServiceId) || costsByService.ContainsKey(s.ServiceId);
                if (hasMovementsInWindow)
                {
                    return true;
                }

                if (!serviceEntities.TryGetValue(s.ServiceId, out var entity))
                {
                    return false;
                }

                var startUtc = CostaRicaTimeHelper.EnsureUtc(entity.StartDateUtc);
                if (validated.FromUtc.HasValue && startUtc < validated.FromUtc.Value) return false;
                if (validated.ToUtc.HasValue && startUtc > validated.ToUtc.Value) return false;
                return true;
            });
        }

        var filteredServiceDtos = candidateServices.ToList();
        var rows = new List<EconomicErpServiceReportRowDto>(filteredServiceDtos.Count);

        foreach (var s in filteredServiceDtos)
        {
            revenuesByService.TryGetValue(s.ServiceId, out var svcRevs);
            svcRevs ??= new List<ServiceRevenueEntry>();

            var activeRevsCrc = svcRevs
                .Where(r => r.Currency == CurrencyCodes.CRC && RevenueEconomicStatuses.CountsAsRecognizedRevenue(r.EconomicStatus))
                .ToList();
            var activeRevsUsd = svcRevs
                .Where(r => r.Currency == CurrencyCodes.USD && RevenueEconomicStatuses.CountsAsRecognizedRevenue(r.EconomicStatus))
                .ToList();

            var billedCrc = activeRevsCrc.Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus)).Sum(r => r.Amount);
            var billedPendingCrc = activeRevsCrc
                .Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus))
                .Sum(r => Math.Max(0m, r.Amount - r.CollectedAmount));

            var billedUsd = activeRevsUsd.Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus)).Sum(r => r.Amount);
            var billedPendingUsd = activeRevsUsd
                .Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus))
                .Sum(r => Math.Max(0m, r.Amount - r.CollectedAmount));

            var realizedResultCrc = s.RecognizedRevenueCrc - s.RealCostsCrc;
            decimal? realizedMarginCrc = s.RecognizedRevenueCrc > 0m
                ? decimal.Round(realizedResultCrc / s.RecognizedRevenueCrc * 100m, 2, MidpointRounding.AwayFromZero)
                : null;

            var realizedResultUsd = s.RecognizedRevenueUsd - s.RealCostsUsd;
            decimal? realizedMarginUsd = s.RecognizedRevenueUsd > 0m
                ? decimal.Round(realizedResultUsd / s.RecognizedRevenueUsd * 100m, 2, MidpointRounding.AwayFromZero)
                : null;

            var startIso = serviceEntities.TryGetValue(s.ServiceId, out var entity)
                ? FormatCostaRicaIsoDate(entity.StartDateUtc)
                : string.Empty;

            rows.Add(new EconomicErpServiceReportRowDto
            {
                ServiceId = s.ServiceId,
                ServiceCode = s.ServiceCode,
                CatalogName = s.CatalogName,
                ServiceDescription = s.ServiceDescription,
                ServiceStatusCode = s.ServiceStatus,
                ServiceStatusLabel = s.ServiceStatusDisplayName,
                ClientId = s.ClientId,
                ClientCode = s.ClientCode,
                ClientName = s.ClientName,
                ContractId = s.ContractId,
                ContractNumber = s.ContractNumber,
                ContractCurrency = s.ContractCurrency,
                ContractAgreedAmount = s.ContractAgreedAmount,
                ContractedAmountCrc = s.IsContractAccepted && s.ContractCurrency == CurrencyCodes.CRC ? s.ContractAgreedAmount : 0m,
                ContractedAmountUsd = s.IsContractAccepted && s.ContractCurrency == CurrencyCodes.USD ? s.ContractAgreedAmount : 0m,
                ResponsibleName = s.ResponsibleName,
                StartDateIsoCr = startIso,
                StartDateNaturalCr = s.StartDateNaturalCr,
                LinkedVacanciesCount = s.LinkedVacanciesCount,
                RevenueEntriesCount = s.RevenueEntriesCount,
                CostEntriesCount = s.CostEntriesCount,
                RecognizedRevenueCrc = s.RecognizedRevenueCrc,
                BilledRevenueCrc = billedCrc,
                CollectedRevenueCrc = s.CollectedRevenueCrc,
                PendingCollectionCrc = s.PendingCollectionCrc,
                BilledPendingCollectionCrc = billedPendingCrc,
                EstimatedCostsCrc = s.EstimatedCostsCrc,
                RealCostsCrc = s.RealCostsCrc,
                RealizedResultCrc = realizedResultCrc,
                RealizedMarginPercentCrc = realizedMarginCrc,
                RecognizedRevenueUsd = s.RecognizedRevenueUsd,
                BilledRevenueUsd = billedUsd,
                CollectedRevenueUsd = s.CollectedRevenueUsd,
                PendingCollectionUsd = s.PendingCollectionUsd,
                BilledPendingCollectionUsd = billedPendingUsd,
                EstimatedCostsUsd = s.EstimatedCostsUsd,
                RealCostsUsd = s.RealCostsUsd,
                RealizedResultUsd = realizedResultUsd,
                RealizedMarginPercentUsd = realizedMarginUsd,
                IsComparableInContractCurrency = s.IsComparableInContractCurrency,
                ComparableEstimatedResult = s.EstimatedResult,
                ComparableEstimatedMarginPercent = s.EstimatedMarginPercent,
                HasSufficientDataForEstimatedMargin = s.HasSufficientDataForEstimatedMargin,
                ComparableRealizedResult = s.RealizedResult,
                ComparableRealizedMarginPercent = s.RealizedMarginPercent,
                HasSufficientDataForRealizedMargin = s.HasSufficientDataForRealizedMargin,
                ProfitabilityStatusCode = s.ProfitabilityStatusCode,
                ProfitabilityStatusLabel = s.ProfitabilityStatusLabel,
                MarginUnavailableReason = s.MarginUnavailableReason,
                IsSyntheticData = s.IsSyntheticData,
                PrimaryOriginLink = new ReportOriginLinkDto
                {
                    Module = "erp",
                    EntityType = "erpService",
                    EntityId = s.ServiceId,
                    EntityCode = s.ServiceCode,
                    ActionLabel = "Abrir expediente ERP"
                },
                RelatedLinks = new[]
                {
                    new ReportOriginLinkDto
                    {
                        Module = "servicios",
                        EntityType = "service",
                        EntityId = s.ServiceId,
                        EntityCode = s.ServiceCode,
                        ActionLabel = "Ver orden de servicio"
                    },
                    new ReportOriginLinkDto
                    {
                        Module = "contratos",
                        EntityType = "contract",
                        EntityId = s.ContractId,
                        EntityCode = s.ContractNumber,
                        ActionLabel = "Ver contrato"
                    },
                    new ReportOriginLinkDto
                    {
                        Module = "crm",
                        EntityType = "client",
                        EntityId = s.ClientId,
                        EntityCode = s.ClientCode,
                        ActionLabel = "Ver cliente"
                    }
                }
            });
        }

        // Si hubo filtro de fechas que redujo los servicios en alcance, alinear resúmenes y rentabilidad por cliente al subconjunto exacto
        ErpCurrencyFinancialSummaryDto crcSummary;
        ErpCurrencyFinancialSummaryDto usdSummary;
        IReadOnlyList<ErpClientProfitabilityRowDto> clientProfitability;

        if (hasDateRangeFilter && rows.Count != erpOverview.Services.Count)
        {
            var allowedServiceIds = rows.Select(r => r.ServiceId).ToHashSet();
            var allowedContractIds = rows.Select(r => r.ContractId).ToHashSet();
            var allowedClientIds = rows.Select(r => r.ClientId).ToHashSet();

            // También contemplar contratos aceptados cuya fecha de aceptación caiga dentro de la ventana (cuando no hay filtro de servicio específico)
            if (!validated.ServiceId.HasValue && string.IsNullOrWhiteSpace(validated.Responsible) && string.IsNullOrWhiteSpace(validated.Status))
            {
                foreach (var c in acceptedContracts)
                {
                    if (validated.ClientId.HasValue && c.ClientId != validated.ClientId.Value) continue;
                    if (validated.ContractId.HasValue && c.Id != validated.ContractId.Value) continue;
                    if (!string.IsNullOrWhiteSpace(validated.Currency) && c.Currency != validated.Currency) continue;

                    var cDate = CostaRicaTimeHelper.EnsureUtc(c.AcceptedAtUtc ?? c.StartDateUtc);
                    if (validated.FromUtc.HasValue && cDate < validated.FromUtc.Value) continue;
                    if (validated.ToUtc.HasValue && cDate > validated.ToUtc.Value) continue;
                    allowedContractIds.Add(c.Id);
                    allowedClientIds.Add(c.ClientId);
                }
            }

            var windowContracts = acceptedContracts.Where(c => allowedContractIds.Contains(c.Id)).ToList();
            var windowRevs = scopedRevenuesList.Where(r => allowedServiceIds.Contains(r.ServiceId)).ToList();
            var windowCosts = scopedCostsList.Where(c => allowedServiceIds.Contains(c.ServiceId)).ToList();

            crcSummary = ComputeCurrencySummary(CurrencyCodes.CRC, windowContracts, windowRevs, windowCosts);
            usdSummary = ComputeCurrencySummary(CurrencyCodes.USD, windowContracts, windowRevs, windowCosts);

            clientProfitability = erpOverview.ClientProfitability
                .Where(cp => allowedClientIds.Contains(cp.ClientId))
                .Select(cp =>
                {
                    var cliContracts = windowContracts.Where(c => c.ClientId == cp.ClientId).ToList();
                    var cliRevs = windowRevs.Where(r => r.ClientId == cp.ClientId).ToList();
                    var cliCosts = windowCosts.Where(c => c.ClientId == cp.ClientId).ToList();
                    var cliRows = rows.Where(r => r.ClientId == cp.ClientId).ToList();
                    return new ErpClientProfitabilityRowDto
                    {
                        ClientId = cp.ClientId,
                        ClientCode = cp.ClientCode,
                        ClientName = cp.ClientName,
                        Industry = cp.Industry,
                        AcceptedContractsCount = cliContracts.Count,
                        TotalServicesCount = cliRows.Count,
                        ActiveServicesCount = cliRows.Count(r =>
                            r.ServiceStatusCode is ServiceStatuses.Activo or ServiceStatuses.EnEjecucion),
                        Crc = ComputeCurrencySummary(CurrencyCodes.CRC, cliContracts, cliRevs, cliCosts),
                        Usd = ComputeCurrencySummary(CurrencyCodes.USD, cliContracts, cliRevs, cliCosts),
                        IsSyntheticData = cp.IsSyntheticData
                    };
                })
                .ToList();
        }
        else
        {
            crcSummary = erpOverview.CrcSummary;
            usdSummary = erpOverview.UsdSummary;
            clientProfitability = erpOverview.ClientProfitability;
        }

        var operationalSummary = new EconomicErpOperationalSummaryDto
        {
            TotalServicesInScopeCount = rows.Count,
            ActiveOrExecutionServicesCount = rows.Count(r =>
                r.ServiceStatusCode is ServiceStatuses.Activo or ServiceStatuses.EnEjecucion),
            ServicesWithMovementsCount = rows.Count(r => r.RevenueEntriesCount > 0 || r.CostEntriesCount > 0),
            ServicesWithoutMovementsCount = rows.Count(r => r.RevenueEntriesCount == 0 && r.CostEntriesCount == 0),
            ProfitableServicesCount = rows.Count(r => r.ProfitabilityStatusCode == "Rentable"),
            LossOrDeviationServicesCount = rows.Count(r =>
                r.ProfitabilityStatusCode is "EnPerdida" or "ConDesviacionCosto"),
            MixedCurrencyUncomparableServicesCount = rows.Count(r => !r.IsComparableInContractCurrency)
        };

        var composition = BuildDataComposition(rows.Count, rows.Count(r => r.IsSyntheticData));

        return new EconomicErpDatasetResult(
            crcSummary,
            usdSummary,
            operationalSummary,
            clientProfitability,
            rows,
            composition);
    }

    // ========================================================================
    // EXPORTACIÓN CSV (CONJUNTO FILTRADO COMPLETO + PROTECCIÓN DE FÓRMULAS)
    // ========================================================================

    public async Task<CsvExportFileDto> ExportReportCsvAsync(
        string reportKey,
        ReportQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        if (!ReportFamilyKeys.IsValid(reportKey))
        {
            throw new ArgumentException($"La familia de reporte '{reportKey}' no existe en el catálogo autorizado.", nameof(reportKey));
        }

        var normalizedKey = reportKey.Trim().ToLowerInvariant();
        var validated = NormalizeAndValidateQuery(query);
        var crDateStamp = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).ToString("yyyyMMdd_HHmm");

        return normalizedKey switch
        {
            ReportFamilyKeys.Comercial => await ExportCommercialCsvInternalAsync(validated, crDateStamp, cancellationToken),
            ReportFamilyKeys.VacantesReclutamiento => await ExportVacanciesCsvInternalAsync(validated, crDateStamp, cancellationToken),
            ReportFamilyKeys.EntrevistasSeleccion => await ExportInterviewsCsvInternalAsync(validated, crDateStamp, cancellationToken),
            ReportFamilyKeys.DecisionesBpm => await ExportDecisionsCsvInternalAsync(validated, crDateStamp, cancellationToken),
            ReportFamilyKeys.EconomicoErp => await ExportEconomicErpCsvInternalAsync(validated, crDateStamp, cancellationToken),
            _ => throw new ArgumentException($"La familia de reporte '{reportKey}' no está soportada.", nameof(reportKey))
        };
    }

    private async Task<CsvExportFileDto> ExportCommercialCsvInternalAsync(
        NormalizedReportQuery validated,
        string crDateStamp,
        CancellationToken cancellationToken)
    {
        var dataset = await BuildCommercialFilteredDatasetAsync(validated, cancellationToken);
        var isTruncated = dataset.Rows.Count > MaxCsvExportRows;
        var exportRows = dataset.Rows.Take(MaxCsvExportRows).ToList();

        var builder = new CsvExportBuilder(new[]
        {
            "Código Registro",
            "Tipo Registro",
            "Código Cliente",
            "Cliente",
            "Industria",
            "Cliente Activo",
            "Código Oportunidad",
            "Oportunidad Comercial",
            "Etapa Comercial",
            "Estado Oportunidad",
            "Probabilidad (%)",
            "Moneda Oportunidad",
            "Monto Estimado Oportunidad CRC",
            "Monto Estimado Oportunidad USD",
            "Número Contrato",
            "Estado Contrato",
            "Contrato Aceptado",
            "Valor Contratado Aceptado CRC",
            "Valor Contratado Aceptado USD",
            "Código Servicio Contratado",
            "Servicio Contratado",
            "Estado Servicio",
            "Responsable",
            "Fecha Referencia (CR)",
            "Dato Sintético"
        });

        foreach (var r in exportRows)
        {
            var estCrc = r.OpportunityCurrency == CurrencyCodes.CRC ? r.OpportunityEstimatedAmount : null;
            var estUsd = r.OpportunityCurrency == CurrencyCodes.USD ? r.OpportunityEstimatedAmount : null;

            builder.AddRow(
                CsvCellValue.Text(r.OpportunityCode ?? r.ClientCode),
                CsvCellValue.Text(r.RecordKind == "CadenaComercial" ? "Oportunidad comercial" : "Cliente sin oportunidad"),
                CsvCellValue.Text(r.ClientCode),
                CsvCellValue.Text(r.ClientName),
                CsvCellValue.Text(r.Industry),
                CsvCellValue.BoolSpanish(r.IsClientActive),
                CsvCellValue.Text(r.OpportunityCode),
                CsvCellValue.Text(r.OpportunityTitle),
                CsvCellValue.Text(r.OpportunityStageLabel),
                CsvCellValue.Text(r.OpportunityStatusLabel),
                CsvCellValue.Int(r.ProbabilityPercent),
                CsvCellValue.Text(r.OpportunityCurrency),
                CsvCellValue.Money(estCrc),
                CsvCellValue.Money(estUsd),
                CsvCellValue.Text(r.ContractNumber),
                CsvCellValue.Text(r.ContractStatusLabel),
                CsvCellValue.BoolSpanish(r.IsContractAccepted),
                CsvCellValue.Money(r.ContractedAcceptedAmountCrc),
                CsvCellValue.Money(r.ContractedAcceptedAmountUsd),
                CsvCellValue.Text(r.ServiceCode),
                CsvCellValue.Text(r.ServiceCatalogName),
                CsvCellValue.Text(r.ServiceStatusLabel),
                CsvCellValue.Text(r.ResponsibleName),
                CsvCellValue.IsoDateOrDateTime(r.ReferenceDateIsoCr),
                CsvCellValue.SyntheticLabel(r.IsSyntheticData));
        }

        return new CsvExportFileDto
        {
            FileName = $"agile_talent_360_reporte_comercial_{crDateStamp}.csv",
            ContentBytes = builder.BuildUtf8WithBomBytes(),
            ExportedRowsCount = builder.RowCount,
            IsTruncatedByLimit = isTruncated
        };
    }

    private async Task<CsvExportFileDto> ExportVacanciesCsvInternalAsync(
        NormalizedReportQuery validated,
        string crDateStamp,
        CancellationToken cancellationToken)
    {
        var dataset = await BuildVacanciesRecruitmentDatasetAsync(validated, cancellationToken);
        var isTruncated = dataset.Rows.Count > MaxCsvExportRows;
        var exportRows = dataset.Rows.Take(MaxCsvExportRows).ToList();

        var builder = new CsvExportBuilder(new[]
        {
            "Código Vacante",
            "Título Vacante",
            "Código Cliente",
            "Cliente",
            "Código Servicio",
            "Número Contrato",
            "Línea Base BTI29",
            "Estado Vacante",
            "Proceso Cerrado",
            "Prioridad",
            "Responsable Asignado",
            "Fecha Apertura (CR)",
            "Fecha Objetivo (CR)",
            "Objetivo Vencido",
            "Plazas Configuradas",
            "Plazas Disponibles",
            "Postulaciones Asociadas",
            "Postulaciones Activas",
            "Postulaciones Cerradas",
            "Candidatos Únicos",
            "Etapas Iniciales",
            "Entrevistas y Referencias",
            "Terna y Oferta Finalista",
            "Contrataciones Formales",
            "Descartados",
            "Dato Sintético"
        });

        foreach (var r in exportRows)
        {
            builder.AddRow(
                CsvCellValue.Text(r.JobCode),
                CsvCellValue.Text(r.Title),
                CsvCellValue.Text(r.ClientCode),
                CsvCellValue.Text(r.ClientName),
                CsvCellValue.Text(r.ServiceCode ?? "Sin orden vinculada"),
                CsvCellValue.Text(r.ContractNumber),
                CsvCellValue.BoolSpanish(r.IsBaselineBti29),
                CsvCellValue.Text(r.StatusLabel),
                CsvCellValue.BoolSpanish(r.IsProcessClosed),
                CsvCellValue.Text(r.PriorityLabel),
                CsvCellValue.Text(r.ResponsibleName),
                CsvCellValue.IsoDateOrDateTime(r.OpenedAtIsoCr),
                CsvCellValue.IsoDateOrDateTime(r.TargetFillDateIsoCr),
                CsvCellValue.BoolSpanish(r.IsTargetDateOverdue),
                CsvCellValue.Int(r.ConfiguredPlazasCount),
                CsvCellValue.Int(r.AvailablePlazasCount),
                CsvCellValue.Int(r.TotalApplicationsCount),
                CsvCellValue.Int(r.ActiveApplicationsCount),
                CsvCellValue.Int(r.ClosedApplicationsCount),
                CsvCellValue.Int(r.UniqueCandidatesCount),
                CsvCellValue.Int(r.EarlyStagesCount),
                CsvCellValue.Int(r.InterviewAndReferencesCount),
                CsvCellValue.Int(r.FinalistStagesCount),
                CsvCellValue.Int(r.FormalHiresCount),
                CsvCellValue.Int(r.DiscardedCount),
                CsvCellValue.SyntheticLabel(r.IsSyntheticData));
        }

        return new CsvExportFileDto
        {
            FileName = $"agile_talent_360_reporte_vacantes_reclutamiento_{crDateStamp}.csv",
            ContentBytes = builder.BuildUtf8WithBomBytes(),
            ExportedRowsCount = builder.RowCount,
            IsTruncatedByLimit = isTruncated
        };
    }

    private async Task<CsvExportFileDto> ExportInterviewsCsvInternalAsync(
        NormalizedReportQuery validated,
        string crDateStamp,
        CancellationToken cancellationToken)
    {
        var dataset = await BuildInterviewsSelectionDatasetAsync(validated, cancellationToken);
        var isTruncated = dataset.Rows.Count > MaxCsvExportRows;
        var exportRows = dataset.Rows.Take(MaxCsvExportRows).ToList();

        var builder = new CsvExportBuilder(new[]
        {
            "Código Entrevista",
            "Ronda",
            "Tipo Entrevista",
            "Modalidad",
            "Código Cliente",
            "Cliente",
            "Código Vacante",
            "Vacante",
            "Código Candidato",
            "Referencia Candidato (Desidentificada)",
            "Etapa Postulación Actual",
            "Entrevistador Responsable",
            "Fecha Programada (CR)",
            "Fecha Realización o Cierre (CR)",
            "Estado Entrevista",
            "Cantidad Reprogramaciones",
            "Entrevista Vencida",
            "Inasistencia Candidato",
            "Resultado Evaluación Manual",
            "Presentado como Finalista",
            "Expediente Decisión Cliente",
            "Contratación Formal",
            "Anomalía Temporal Excluida BPM",
            "Dato Sintético"
        });

        foreach (var r in exportRows)
        {
            builder.AddRow(
                CsvCellValue.Text(r.InterviewCode),
                CsvCellValue.Int(r.RoundNumber),
                CsvCellValue.Text(r.InterviewType),
                CsvCellValue.Text(r.ModalityLabel),
                CsvCellValue.Text(r.ClientCode),
                CsvCellValue.Text(r.ClientName),
                CsvCellValue.Text(r.JobCode),
                CsvCellValue.Text(r.JobTitle),
                CsvCellValue.Text(r.CandidateCode),
                CsvCellValue.Text(r.CandidateDeidentifiedRef),
                CsvCellValue.Text(r.ApplicationStageLabel),
                CsvCellValue.Text(r.InterviewerName),
                CsvCellValue.IsoDateOrDateTime(r.ScheduledAtIsoCr),
                CsvCellValue.Text(r.CompletedAtNaturalCr),
                CsvCellValue.Text(r.StatusLabel),
                CsvCellValue.Int(r.RescheduleCount),
                CsvCellValue.BoolSpanish(r.IsOverduePending),
                CsvCellValue.BoolSpanish(r.IsNoShow),
                CsvCellValue.Text(r.ManualOutcomeLabel),
                CsvCellValue.BoolSpanish(r.IsPresentedToClient),
                CsvCellValue.Text(r.LinkedDecisionCode),
                CsvCellValue.BoolSpanish(r.IsFormalHire),
                CsvCellValue.BoolSpanish(r.HasTemporalAnomaly),
                CsvCellValue.SyntheticLabel(r.IsSyntheticData));
        }

        return new CsvExportFileDto
        {
            FileName = $"agile_talent_360_reporte_entrevistas_seleccion_{crDateStamp}.csv",
            ContentBytes = builder.BuildUtf8WithBomBytes(),
            ExportedRowsCount = builder.RowCount,
            IsTruncatedByLimit = isTruncated
        };
    }

    private async Task<CsvExportFileDto> ExportDecisionsCsvInternalAsync(
        NormalizedReportQuery validated,
        string crDateStamp,
        CancellationToken cancellationToken)
    {
        var dataset = await BuildClientDecisionsBpmDatasetAsync(validated, cancellationToken);
        var isTruncated = dataset.Rows.Count > MaxCsvExportRows;
        var exportRows = dataset.Rows.Take(MaxCsvExportRows).ToList();

        var builder = new CsvExportBuilder(new[]
        {
            "Código Decisión",
            "Código Cliente",
            "Cliente",
            "Código Vacante",
            "Vacante",
            "Código Candidato",
            "Referencia Candidato (Desidentificada)",
            "Coordinador Responsable",
            "Fecha Presentación Finalista (CR)",
            "Fecha Límite Compromiso (CR)",
            "Fecha Respuesta Cliente (CR)",
            "Estado Base",
            "Resultado Decisión",
            "Decisión Definitiva",
            "Solicitud Información Adicional",
            "Caso Vencido",
            "Estado Plazo SLA",
            "Tiempo Respuesta Observado (min)",
            "Tiempo Entrevista a Presentación (min)",
            "Excluido Promedio Respuesta por Anomalía",
            "Subtramo Previo Entrevista Anómala Excluida",
            "Siguiente Acción Operativa",
            "Línea Base BTI29",
            "Dato Sintético"
        });

        foreach (var r in exportRows)
        {
            builder.AddRow(
                CsvCellValue.Text(r.DecisionCode),
                CsvCellValue.Text(r.ClientCode),
                CsvCellValue.Text(r.ClientName),
                CsvCellValue.Text(r.JobCode),
                CsvCellValue.Text(r.JobTitle),
                CsvCellValue.Text(r.CandidateCode),
                CsvCellValue.Text(r.CandidateDeidentifiedRef),
                CsvCellValue.Text(r.CoordinatorName),
                CsvCellValue.IsoDateOrDateTime(r.PresentedAtIsoCr),
                CsvCellValue.IsoDateOrDateTime(r.DecisionDeadlineIsoCr),
                CsvCellValue.Text(r.DecisionDateNaturalCr),
                CsvCellValue.Text(r.DatabaseStatus),
                CsvCellValue.Text(r.OutcomeLabel),
                CsvCellValue.BoolSpanish(r.IsDefinitive),
                CsvCellValue.BoolSpanish(r.IsInformationRequest),
                CsvCellValue.BoolSpanish(r.IsOverdue),
                CsvCellValue.Text(r.SlaAlertLabel),
                CsvCellValue.Int(r.ObservedResponseMinutes),
                CsvCellValue.Int(r.ObservedInterviewToPresentationMinutes),
                CsvCellValue.BoolSpanish(r.IsExcludedFromResponseMetrics),
                CsvCellValue.BoolSpanish(r.HasUpstreamAnomalousInterviewExcluded),
                CsvCellValue.Text(r.NextAction),
                CsvCellValue.BoolSpanish(r.IsBaselineBti29),
                CsvCellValue.SyntheticLabel(r.IsSyntheticData));
        }

        return new CsvExportFileDto
        {
            FileName = $"agile_talent_360_reporte_decisiones_bpm_{crDateStamp}.csv",
            ContentBytes = builder.BuildUtf8WithBomBytes(),
            ExportedRowsCount = builder.RowCount,
            IsTruncatedByLimit = isTruncated
        };
    }

    private async Task<CsvExportFileDto> ExportEconomicErpCsvInternalAsync(
        NormalizedReportQuery validated,
        string crDateStamp,
        CancellationToken cancellationToken)
    {
        var dataset = await BuildEconomicErpDatasetAsync(validated, cancellationToken);
        var isTruncated = dataset.Rows.Count > MaxCsvExportRows;
        var exportRows = dataset.Rows.Take(MaxCsvExportRows).ToList();

        var builder = new CsvExportBuilder(new[]
        {
            "Código Servicio",
            "Servicio Contratado",
            "Descripción Operativa",
            "Estado Servicio",
            "Código Cliente",
            "Cliente",
            "Número Contrato",
            "Moneda Contrato",
            "Responsable Operativo",
            "Fecha Inicio (CR)",
            "Vacantes Vinculadas",
            "Valor Contratado CRC",
            "Ingresos Registrados CRC",
            "Ingresos Facturados CRC",
            "Cobros Recibidos CRC",
            "Pendiente Cobro Total CRC",
            "Facturado Pendiente Cobro CRC",
            "Costos Estimados CRC",
            "Costos Reales CRC",
            "Resultado Económico Real CRC",
            "Margen Rentabilidad Real CRC (%)",
            "Valor Contratado USD",
            "Ingresos Registrados USD",
            "Ingresos Facturados USD",
            "Cobros Recibidos USD",
            "Pendiente Cobro Total USD",
            "Facturado Pendiente Cobro USD",
            "Costos Estimados USD",
            "Costos Reales USD",
            "Resultado Económico Real USD",
            "Margen Rentabilidad Real USD (%)",
            "Estado Rentabilidad",
            "Dato Sintético"
        });

        foreach (var r in exportRows)
        {
            builder.AddRow(
                CsvCellValue.Text(r.ServiceCode),
                CsvCellValue.Text(r.CatalogName),
                CsvCellValue.Text(r.ServiceDescription),
                CsvCellValue.Text(r.ServiceStatusLabel),
                CsvCellValue.Text(r.ClientCode),
                CsvCellValue.Text(r.ClientName),
                CsvCellValue.Text(r.ContractNumber),
                CsvCellValue.Text(r.ContractCurrency),
                CsvCellValue.Text(r.ResponsibleName),
                CsvCellValue.IsoDateOrDateTime(r.StartDateIsoCr),
                CsvCellValue.Int(r.LinkedVacanciesCount),
                CsvCellValue.Money(r.ContractedAmountCrc),
                CsvCellValue.Money(r.RecognizedRevenueCrc),
                CsvCellValue.Money(r.BilledRevenueCrc),
                CsvCellValue.Money(r.CollectedRevenueCrc),
                CsvCellValue.Money(r.PendingCollectionCrc),
                CsvCellValue.Money(r.BilledPendingCollectionCrc),
                CsvCellValue.Money(r.EstimatedCostsCrc),
                CsvCellValue.Money(r.RealCostsCrc),
                CsvCellValue.Money(r.RealizedResultCrc),
                CsvCellValue.Percent(r.RealizedMarginPercentCrc),
                CsvCellValue.Money(r.ContractedAmountUsd),
                CsvCellValue.Money(r.RecognizedRevenueUsd),
                CsvCellValue.Money(r.BilledRevenueUsd),
                CsvCellValue.Money(r.CollectedRevenueUsd),
                CsvCellValue.Money(r.PendingCollectionUsd),
                CsvCellValue.Money(r.BilledPendingCollectionUsd),
                CsvCellValue.Money(r.EstimatedCostsUsd),
                CsvCellValue.Money(r.RealCostsUsd),
                CsvCellValue.Money(r.RealizedResultUsd),
                CsvCellValue.Percent(r.RealizedMarginPercentUsd),
                CsvCellValue.Text(r.ProfitabilityStatusLabel),
                CsvCellValue.SyntheticLabel(r.IsSyntheticData));
        }

        return new CsvExportFileDto
        {
            FileName = $"agile_talent_360_reporte_economico_erp_{crDateStamp}.csv",
            ContentBytes = builder.BuildUtf8WithBomBytes(),
            ExportedRowsCount = builder.RowCount,
            IsTruncatedByLimit = isTruncated
        };
    }

    // ========================================================================
    // UTILIDADES Y REGLAS COMPARTIDAS
    // ========================================================================

    private sealed record NormalizedReportQuery(
        string? Search,
        long? ClientId,
        long? ServiceId,
        long? ContractId,
        long? JobPositionId,
        string? Responsible,
        string? Status,
        string? Priority,
        string? Currency,
        DateOnly? DateFrom,
        DateOnly? DateTo,
        DateTime? FromUtc,
        DateTime? ToUtc,
        int Page,
        int PageSize);

    private static NormalizedReportQuery NormalizeAndValidateQuery(ReportQueryParametersDto? query)
    {
        query ??= new ReportQueryParametersDto();

        if (query.DateFrom.HasValue && query.DateTo.HasValue && query.DateFrom.Value > query.DateTo.Value)
        {
            throw new ArgumentException(
                "El rango de fechas es inválido: la fecha 'Desde' no puede ser posterior a la fecha 'Hasta'.");
        }

        string? normalizedCurrency = null;
        if (!string.IsNullOrWhiteSpace(query.Currency))
        {
            var upperCurrency = query.Currency.Trim().ToUpperInvariant();
            if (!CurrencyCodes.IsValid(upperCurrency))
            {
                throw new ArgumentException(
                    $"La moneda '{query.Currency}' no es válida. Valores soportados: CRC, USD.");
            }
            normalizedCurrency = upperCurrency;
        }

        string? normalizedPriority = null;
        if (!string.IsNullOrWhiteSpace(query.Priority))
        {
            var p = query.Priority.Trim();
            if (!JobPositionPriorities.IsValid(p))
            {
                throw new ArgumentException(
                    $"La prioridad '{query.Priority}' no es válida. Valores soportados: Baja, Media, Alta, Critica.");
            }
            normalizedPriority = p;
        }

        DateTime? fromUtc = null;
        if (query.DateFrom.HasValue)
        {
            var crStartLocal = query.DateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            fromUtc = CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(crStartLocal);
        }

        DateTime? toUtc = null;
        if (query.DateTo.HasValue)
        {
            var crNextDayStartLocal = query.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            toUtc = CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(crNextDayStartLocal).AddTicks(-1);
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? DefaultPageSize : Math.Min(query.PageSize, MaxPageSize);

        return new NormalizedReportQuery(
            Search: string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            ClientId: query.ClientId is > 0 ? query.ClientId : null,
            ServiceId: query.ServiceId is > 0 ? query.ServiceId : null,
            ContractId: query.ContractId is > 0 ? query.ContractId : null,
            JobPositionId: query.JobPositionId is > 0 ? query.JobPositionId : null,
            Responsible: string.IsNullOrWhiteSpace(query.Responsible) ? null : query.Responsible.Trim(),
            Status: string.IsNullOrWhiteSpace(query.Status) ? null : query.Status.Trim(),
            Priority: normalizedPriority,
            Currency: normalizedCurrency,
            DateFrom: query.DateFrom,
            DateTo: query.DateTo,
            FromUtc: fromUtc,
            ToUtc: toUtc,
            Page: page,
            PageSize: pageSize);
    }

    private static ReportAppliedFiltersDto ToAppliedFiltersDto(NormalizedReportQuery q) => new()
    {
        Search = q.Search,
        ClientId = q.ClientId,
        ServiceId = q.ServiceId,
        ContractId = q.ContractId,
        JobPositionId = q.JobPositionId,
        Responsible = q.Responsible,
        Status = q.Status,
        Priority = q.Priority,
        Currency = q.Currency,
        DateFromIso = q.DateFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateToIso = q.DateTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    };

    private static IReadOnlyList<T> ApplyPagination<T>(
        IReadOnlyList<T> allItems,
        int requestedPage,
        int pageSize,
        out ReportPaginationDto pagination)
    {
        var total = allItems.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)total / pageSize));
        var safePage = Math.Min(requestedPage, totalPages);

        IReadOnlyList<T> paged = total == 0
            ? Array.Empty<T>()
            : allItems.Skip((safePage - 1) * pageSize).Take(pageSize).ToList();

        pagination = new ReportPaginationDto
        {
            Page = safePage,
            PageSize = pageSize,
            TotalFilteredCount = total,
            TotalPages = totalPages
        };

        return paged;
    }

    private static ReportDataCompositionDto BuildDataComposition(int totalCount, int syntheticCount)
    {
        var operationalCount = Math.Max(0, totalCount - syntheticCount);
        var hasSynthetic = syntheticCount > 0;
        var hasOperational = operationalCount > 0;

        var badge = totalCount == 0
            ? "Sin registros en el filtro actual"
            : hasSynthetic && hasOperational
                ? "Composición mixta (Demostración sintética + Operación)"
                : hasSynthetic
                    ? "Datos sintéticos de demostración universitaria"
                    : "Registros operativos";

        var notice = totalCount == 0
            ? "La consulta no devolvió registros para los filtros seleccionados."
            : $"Conjunto filtrado de {totalCount} registro(s) reales persistidos en PostgreSQL ({syntheticCount} marcados como sintéticos de demostración y {operationalCount} operativos).";

        return new ReportDataCompositionDto
        {
            TotalFilteredRecords = totalCount,
            SyntheticDemoRecordsCount = syntheticCount,
            OperationalRealRecordsCount = operationalCount,
            ContainsSyntheticDemoData = hasSynthetic,
            ContainsOperationalRealData = hasOperational,
            ClassificationBadgeLabel = badge,
            GovernanceNotice = notice
        };
    }

    public static string BuildCandidateDeidentifiedRef(string candidateCode, string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return candidateCode;
        }

        var parts = fullName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => char.IsLetter(p[0]))
            .Select(p => $"{char.ToUpperInvariant(p[0])}.")
            .Take(4)
            .ToArray();

        return parts.Length > 0
            ? $"{candidateCode} · {string.Join(' ', parts)}"
            : candidateCode;
    }

    private static IReadOnlyList<RecruitmentStageDistributionRowDto> BuildStageDistribution(
        IReadOnlyList<JobApplication> applications)
    {
        var total = applications.Count;

        return OrderedSelectionStages.Select(s =>
        {
            var stageApps = applications.Where(a => a.Status == s.Code).ToList();
            var share = total > 0
                ? decimal.Round((decimal)stageApps.Count / total * 100m, 1, MidpointRounding.AwayFromZero)
                : 0m;

            return new RecruitmentStageDistributionRowDto
            {
                OrderIndex = s.OrderIndex,
                StageCode = s.Code,
                StageLabel = s.Label,
                IsTerminalStage = JobApplicationStatuses.IsTerminal(s.Code),
                ApplicationsCount = stageApps.Count,
                UniqueCandidatesCount = stageApps.Select(a => a.CandidateId).Distinct().Count(),
                ShareOfApplicationsPercent = share
            };
        }).ToList();
    }

    private static ErpCurrencyFinancialSummaryDto ComputeCurrencySummary(
        string currency,
        IReadOnlyList<Contract> acceptedContracts,
        IReadOnlyList<ServiceRevenueEntry> revenues,
        IReadOnlyList<ServiceCostEntry> costs)
    {
        var currContracts = acceptedContracts.Where(c => c.Currency == currency).ToList();
        var currRevs = revenues
            .Where(r => r.Currency == currency && RevenueEconomicStatuses.CountsAsRecognizedRevenue(r.EconomicStatus))
            .ToList();
        var currCosts = costs.Where(c => c.Currency == currency).ToList();

        var contracted = decimal.Round(currContracts.Sum(c => c.AgreedAmount), 2, MidpointRounding.AwayFromZero);
        var recognized = decimal.Round(currRevs.Sum(r => r.Amount), 2, MidpointRounding.AwayFromZero);
        var billed = decimal.Round(
            currRevs.Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus)).Sum(r => r.Amount),
            2, MidpointRounding.AwayFromZero);
        var collected = decimal.Round(currRevs.Sum(r => r.CollectedAmount), 2, MidpointRounding.AwayFromZero);
        var pendingTotal = decimal.Round(Math.Max(0m, recognized - collected), 2, MidpointRounding.AwayFromZero);
        var billedPending = decimal.Round(
            currRevs.Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus))
                .Sum(r => Math.Max(0m, r.Amount - r.CollectedAmount)),
            2, MidpointRounding.AwayFromZero);

        var estEntries = currCosts.Where(c => c.CostNature == CostNatures.Estimado).ToList();
        var realEntries = currCosts.Where(c => c.CostNature == CostNatures.Real).ToList();

        var estCosts = decimal.Round(estEntries.Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);
        var realCosts = decimal.Round(realEntries.Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);

        var estResult = decimal.Round(contracted - estCosts, 2, MidpointRounding.AwayFromZero);
        var hasEstMargin = contracted > 0m;
        decimal? estMargin = hasEstMargin
            ? decimal.Round(estResult / contracted * 100m, 2, MidpointRounding.AwayFromZero)
            : null;

        var realResult = decimal.Round(recognized - realCosts, 2, MidpointRounding.AwayFromZero);
        var hasRealMargin = recognized > 0m;
        decimal? realMargin = hasRealMargin
            ? decimal.Round(realResult / recognized * 100m, 2, MidpointRounding.AwayFromZero)
            : null;

        return new ErpCurrencyFinancialSummaryDto
        {
            Currency = currency,
            AcceptedContractsCount = currContracts.Count,
            ContractedValue = contracted,
            RevenueEntriesCount = currRevs.Count,
            RecognizedRevenue = recognized,
            BilledRevenue = billed,
            CollectedRevenue = collected,
            PendingToCollectRevenue = pendingTotal,
            BilledPendingCollectionRevenue = billedPending,
            EstimatedCostEntriesCount = estEntries.Count,
            EstimatedCosts = estCosts,
            RealCostEntriesCount = realEntries.Count,
            RealCosts = realCosts,
            EstimatedResult = estResult,
            EstimatedMarginPercent = estMargin,
            HasSufficientDataForEstimatedMargin = hasEstMargin,
            RealizedResult = realResult,
            RealizedMarginPercent = realMargin,
            HasSufficientDataForRealizedMargin = hasRealMargin
        };
    }

    private static IReadOnlyList<ReportBottleneckItemDto> BuildReportBottlenecks(
        int overdueDecisions,
        int infoRequestsOnHold,
        int overdueInterviews,
        int overdueVacancyTargets)
    {
        var list = new List<ReportBottleneckItemDto>();

        if (overdueDecisions > 0)
        {
            list.Add(new ReportBottleneckItemDto
            {
                Code = "DECISION_CLIENTE_VENCIDA",
                StageName = "Decisión formal del cliente sobre terna finalista",
                Severity = "Crítica",
                AffectedCasesCount = overdueDecisions,
                EvidenceDetail = $"{overdueDecisions} presentación(es) de finalista superaron la fecha límite comprometida sin respuesta definitiva.",
                TargetModule = "talento-seguimiento"
            });
        }

        if (infoRequestsOnHold > 0)
        {
            list.Add(new ReportBottleneckItemDto
            {
                Code = "ESPERA_INFORMACION_ADICIONAL",
                StageName = "Solicitudes de información o evaluación complementaria",
                Severity = "Alta",
                AffectedCasesCount = infoRequestsOnHold,
                EvidenceDetail = $"{infoRequestsOnHold} expediente(s) permanecen en espera activa tras requerimientos adicionales del cliente.",
                TargetModule = "talento-seguimiento"
            });
        }

        if (overdueInterviews > 0)
        {
            list.Add(new ReportBottleneckItemDto
            {
                Code = "ENTREVISTAS_VENCIDAS",
                StageName = "Coordinación y cierre de entrevistas",
                Severity = "Alta",
                AffectedCasesCount = overdueInterviews,
                EvidenceDetail = $"{overdueInterviews} entrevista(s) programadas superaron su cita sin cierre ni reprogramación.",
                TargetModule = "talento-entrevistas"
            });
        }

        if (overdueVacancyTargets > 0)
        {
            list.Add(new ReportBottleneckItemDto
            {
                Code = "COBERTURA_VACANTE_VENCIDA",
                StageName = "Plazo objetivo de cobertura de vacantes",
                Severity = "Media",
                AffectedCasesCount = overdueVacancyTargets,
                EvidenceDetail = $"{overdueVacancyTargets} vacante(s) abierta(s) superaron la fecha objetivo de cobertura.",
                TargetModule = "talento-vacantes"
            });
        }

        return list;
    }

    private static string ResolveServiceResponsibleName(
        Service service,
        IReadOnlyDictionary<long, TeamMember> teamLookup)
    {
        var parsed = ServiceManagementService.ParseOperationalMetadata(service);
        if (parsed.ResponsibleTeamMemberId.HasValue &&
            teamLookup.TryGetValue(parsed.ResponsibleTeamMemberId.Value, out var member))
        {
            return member.FullName;
        }

        return !string.IsNullOrWhiteSpace(parsed.ResponsibleName)
            ? parsed.ResponsibleName.Trim()
            : "Sin responsable asignado";
    }

    private static string FormatCostaRicaIsoDate(DateTime utcDateTime) =>
        CostaRicaTimeHelper.ToCostaRicaTime(utcDateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string FormatCostaRicaIsoDateTime(DateTime utcDateTime) =>
        CostaRicaTimeHelper.ToCostaRicaTime(utcDateTime).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string FormatMinutesNaturalSpanish(decimal minutes)
    {
        if (minutes < 60m)
        {
            return $"{minutes:0.#} min";
        }

        var hours = minutes / 60m;
        if (hours < 24m)
        {
            return $"{hours:0.1} h ({minutes:0} min)";
        }

        var days = hours / 24m;
        return $"{days:0.1} días ({minutes:0} min)";
    }

    private static bool ContainsIgnoreCase(string? source, string term) =>
        !string.IsNullOrWhiteSpace(source) && source.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static int GetOpportunityStageOrder(string stageCode)
    {
        for (var i = 0; i < OrderedOpportunityStages.Count; i++)
        {
            if (OrderedOpportunityStages[i].Code == stageCode) return i + 1;
        }
        return 99;
    }

    private static string FormatOpportunityStageLabel(string stage) => stage switch
    {
        OpportunityStages.Contacto => "Contacto inicial",
        OpportunityStages.ReunionNecesidades => "Reunión de necesidades",
        OpportunityStages.PropuestaEnviada => "Propuesta enviada",
        OpportunityStages.Negociacion => "Negociación",
        OpportunityStages.ContratoFirmado => "Contrato firmado",
        _ => stage
    };

    private static string FormatOpportunityStatusLabel(string status) => status switch
    {
        OpportunityStatuses.Abierta => "Abierta",
        OpportunityStatuses.Ganada => "Ganada",
        OpportunityStatuses.Perdida => "Perdida",
        _ => status
    };

    private static string FormatContractStatusLabel(string status) => status switch
    {
        ContractStatuses.Borrador => "Borrador",
        ContractStatuses.PendienteAceptacion => "Pendiente de aceptación",
        ContractStatuses.Aceptado => "Aceptado",
        ContractStatuses.Cancelado => "Cancelado",
        _ => status
    };

    private static string FormatServiceStatusLabel(string status) => status switch
    {
        ServiceStatuses.PendienteActivacion => "Pendiente de activación",
        ServiceStatuses.Activo => "Activo",
        ServiceStatuses.EnEjecucion => "En ejecución",
        ServiceStatuses.Suspendido => "Suspendido",
        ServiceStatuses.Finalizado => "Finalizado",
        _ => status
    };

    private static string FormatVacancyStatusLabel(string status) => status switch
    {
        JobPositionStatuses.Borrador => "Borrador",
        JobPositionStatuses.Activa => "Activa",
        JobPositionStatuses.EnEvaluacion => "En evaluación",
        JobPositionStatuses.Cerrada => "Cerrada",
        JobPositionStatuses.Cancelada => "Cancelada",
        _ => status
    };

    private static string FormatVacancyPriorityLabel(string priority) => priority switch
    {
        JobPositionPriorities.Critica => "Crítica",
        JobPositionPriorities.Alta => "Alta",
        JobPositionPriorities.Media => "Media",
        JobPositionPriorities.Baja => "Baja",
        _ => priority
    };

    private static IReadOnlyList<ReportFamilyDescriptorDto> BuildReportFamilyCatalog() => new[]
    {
        new ReportFamilyDescriptorDto
        {
            Key = ReportFamilyKeys.Comercial,
            Code = "RPT-A-COM",
            Title = "A. Reporte Comercial y Contratación",
            ShortTitle = "Comercial y Contratos",
            Category = "CRM · Oportunidades · Contratos · Servicios",
            Description = "Cartera de clientes, oportunidades por etapa y estado, contratos aceptados, valor comercial contratado por moneda y servicios contratados.",
            DateFilterLabel = "Fecha comercial / aceptación (CR)",
            SupportedFilters = new[]
            {
                ReportFilterKeys.Search,
                ReportFilterKeys.ClientId,
                ReportFilterKeys.ContractId,
                ReportFilterKeys.ServiceId,
                ReportFilterKeys.Responsible,
                ReportFilterKeys.Status,
                ReportFilterKeys.Currency,
                ReportFilterKeys.DateRange
            },
            SourceTables = new[] { "clients", "commercial_opportunities", "contracts", "services", "service_catalog_items" },
            GovernanceRules = new[]
            {
                "Las oportunidades ganadas y contratos aceptados no se contabilizan como cobros recibidos.",
                "Separación estricta entre montos comerciales en CRC y USD."
            }
        },
        new ReportFamilyDescriptorDto
        {
            Key = ReportFamilyKeys.VacantesReclutamiento,
            Code = "RPT-B-REC",
            Title = "B. Reporte de Vacantes y Reclutamiento",
            ShortTitle = "Vacantes y Reclutamiento",
            Category = "Talento · Vacantes · Plazas · Postulaciones",
            Description = "Vacantes por cliente, estado, prioridad, responsable, fechas de apertura y objetivo, plazas disponibles, postulaciones y candidatos por etapa.",
            DateFilterLabel = "Fecha de apertura de vacante (CR)",
            SupportedFilters = new[]
            {
                ReportFilterKeys.Search,
                ReportFilterKeys.ClientId,
                ReportFilterKeys.ServiceId,
                ReportFilterKeys.JobPositionId,
                ReportFilterKeys.Responsible,
                ReportFilterKeys.Status,
                ReportFilterKeys.Priority,
                ReportFilterKeys.DateRange
            },
            SourceTables = new[] { "job_positions", "job_applications", "candidates", "selection_stages", "services" },
            GovernanceRules = new[]
            {
                "Distinción explícita entre vacantes, plazas disponibles, candidatos únicos y postulaciones asociadas.",
                "Una contratación formal ocurre únicamente cuando la postulación alcanza el estado «Contratado»."
            }
        },
        new ReportFamilyDescriptorDto
        {
            Key = ReportFamilyKeys.EntrevistasSeleccion,
            Code = "RPT-C-SEL",
            Title = "C. Reporte de Entrevistas y Selección",
            ShortTitle = "Entrevistas y Selección",
            Category = "Selección · Agenda · Evaluación Manual",
            Description = "Entrevistas programadas, reprogramadas, realizadas, canceladas, inasistencias, vencidas, dictámenes manuales y finalistas presentados.",
            DateFilterLabel = "Fecha programada de entrevista (CR)",
            SupportedFilters = new[]
            {
                ReportFilterKeys.Search,
                ReportFilterKeys.ClientId,
                ReportFilterKeys.JobPositionId,
                ReportFilterKeys.Responsible,
                ReportFilterKeys.Status,
                ReportFilterKeys.DateRange
            },
            SourceTables = new[] { "interviews", "job_applications", "job_positions", "client_decisions" },
            GovernanceRules = new[]
            {
                "Las valoraciones manuales de entrevista no generan decisiones automáticas de contratación.",
                "Minimización de PII: candidatos referenciados mediante código e iniciales."
            }
        },
        new ReportFamilyDescriptorDto
        {
            Key = ReportFamilyKeys.DecisionesBpm,
            Code = "RPT-D-BPM",
            Title = "D. Reporte de Decisiones del Cliente y BPM",
            ShortTitle = "Decisiones y BPM",
            Category = "Terna Finalista · SLA · Tiempos Observados",
            Description = "Presentaciones de finalistas, decisiones pendientes/definitivas, solicitudes adicionales, casos vencidos, tiempos observados, anomalías y cuellos de botella.",
            DateFilterLabel = "Fecha de presentación al cliente (CR)",
            SupportedFilters = new[]
            {
                ReportFilterKeys.Search,
                ReportFilterKeys.ClientId,
                ReportFilterKeys.JobPositionId,
                ReportFilterKeys.Responsible,
                ReportFilterKeys.Status,
                ReportFilterKeys.DateRange
            },
            SourceTables = new[] { "client_decisions", "interviews", "job_applications", "bpm_benchmark_references" },
            GovernanceRules = new[]
            {
                "Exclusión verificable y sin doble conteo de anomalías temporales históricas en promedios BPM.",
                "El cumplimiento de plazo se calcula únicamente cuando existen respuestas cerradas evaluables.",
                "Aislamiento absoluto entre las metas teóricas de Bizagi y los tiempos observados en PostgreSQL."
            }
        },
        new ReportFamilyDescriptorDto
        {
            Key = ReportFamilyKeys.EconomicoErp,
            Code = "RPT-E-ERP",
            Title = "E. Reporte Económico y Rentabilidad ERP",
            ShortTitle = "Económico ERP",
            Category = "ERP · Ingresos · Cobros · Costos · Márgenes",
            Description = "Valor contratado, ingresos registrados/facturados, cobros recibidos, saldos por cobrar, costos estimados vs. reales y margen por servicio y cliente.",
            DateFilterLabel = "Fecha efectiva de movimiento / servicio (CR)",
            SupportedFilters = new[]
            {
                ReportFilterKeys.Search,
                ReportFilterKeys.ClientId,
                ReportFilterKeys.ContractId,
                ReportFilterKeys.ServiceId,
                ReportFilterKeys.Responsible,
                ReportFilterKeys.Status,
                ReportFilterKeys.Currency,
                ReportFilterKeys.DateRange
            },
            SourceTables = new[] { "contracts", "services", "service_revenue_entries", "service_cost_entries", "clients" },
            GovernanceRules = new[]
            {
                "Separación estricta entre CRC y USD sin conversiones implícitas.",
                "Prohibido sumar costos estimados con costos reales.",
                "Un ingreso registrado nunca se presenta como dinero cobrado."
            }
        }
    };

    private static IReadOnlyDictionary<string, IReadOnlyList<ReportSelectOptionDto>> BuildStatusesByFamily() =>
        new Dictionary<string, IReadOnlyList<ReportSelectOptionDto>>
        {
            [ReportFamilyKeys.Comercial] = new[]
            {
                new ReportSelectOptionDto { Code = OpportunityStatuses.Abierta, Label = "Oportunidad abierta" },
                new ReportSelectOptionDto { Code = OpportunityStatuses.Ganada, Label = "Oportunidad ganada" },
                new ReportSelectOptionDto { Code = OpportunityStatuses.Perdida, Label = "Oportunidad perdida" },
                new ReportSelectOptionDto { Code = "ContratoAceptado", Label = "Con contrato aceptado" },
                new ReportSelectOptionDto { Code = "ConServicioActivo", Label = "Con servicio activo / en ejecución" },
                new ReportSelectOptionDto { Code = "SinOportunidad", Label = "Cliente sin oportunidad registrada" }
            },
            [ReportFamilyKeys.VacantesReclutamiento] = new[]
            {
                new ReportSelectOptionDto { Code = "ProcesoAbierto", Label = "Procesos abiertos (Activa + En evaluación)" },
                new ReportSelectOptionDto { Code = JobPositionStatuses.Activa, Label = "Activa" },
                new ReportSelectOptionDto { Code = JobPositionStatuses.EnEvaluacion, Label = "En evaluación" },
                new ReportSelectOptionDto { Code = JobPositionStatuses.Borrador, Label = "Borrador" },
                new ReportSelectOptionDto { Code = "ProcesoCerrado", Label = "Procesos cerrados (Cerrada + Cancelada)" },
                new ReportSelectOptionDto { Code = JobPositionStatuses.Cerrada, Label = "Cerrada" },
                new ReportSelectOptionDto { Code = JobPositionStatuses.Cancelada, Label = "Cancelada" }
            },
            [ReportFamilyKeys.EntrevistasSeleccion] = new[]
            {
                new ReportSelectOptionDto { Code = InterviewStatuses.Programada, Label = "Programada" },
                new ReportSelectOptionDto { Code = InterviewStatuses.Reprogramada, Label = "Reprogramada" },
                new ReportSelectOptionDto { Code = InterviewStatuses.Completada, Label = "Realizada (Completada)" },
                new ReportSelectOptionDto { Code = InterviewStatuses.Cancelada, Label = "Cancelada" },
                new ReportSelectOptionDto { Code = InterviewStatuses.FilterNoAsistio, Label = "No asistida (Inasistencia)" },
                new ReportSelectOptionDto { Code = "Vencida", Label = "Pendiente vencida" }
            },
            [ReportFamilyKeys.DecisionesBpm] = new[]
            {
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.Pendiente, Label = "Pendiente de respuesta" },
                new ReportSelectOptionDto { Code = "Vencido", Label = "Caso vencido" },
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.Aceptado, Label = "Aceptado por cliente" },
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.Rechazado, Label = "Rechazado por cliente" },
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.SolicitaInformacion, Label = "Solicita información adicional" },
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.SolicitaEvaluacion, Label = "Solicita evaluación adicional" },
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.EnEspera, Label = "En espera del cliente" },
                new ReportSelectOptionDto { Code = ClientDecisionOutcomeCodes.CanceladoRetirado, Label = "Cerrado administrativamente" }
            },
            [ReportFamilyKeys.EconomicoErp] = new[]
            {
                new ReportSelectOptionDto { Code = ServiceStatuses.Activo, Label = "Servicio activo" },
                new ReportSelectOptionDto { Code = ServiceStatuses.EnEjecucion, Label = "Servicio en ejecución" },
                new ReportSelectOptionDto { Code = ServiceStatuses.PendienteActivacion, Label = "Pendiente de activación" },
                new ReportSelectOptionDto { Code = ServiceStatuses.Suspendido, Label = "Suspendido" },
                new ReportSelectOptionDto { Code = ServiceStatuses.Finalizado, Label = "Finalizado" }
            }
        };
}
