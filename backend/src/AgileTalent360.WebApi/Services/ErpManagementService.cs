using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Erp;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public interface IErpManagementService
{
    Task<ErpCatalogsResponseDto> GetCatalogsAsync(CancellationToken cancellationToken = default);

    Task<ErpOverviewResponseDto> GetOverviewAsync(
        string? search = null,
        long? clientId = null,
        long? contractId = null,
        long? serviceId = null,
        string? responsible = null,
        string? currency = null,
        string? serviceStatus = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        CancellationToken cancellationToken = default);

    Task<ErpRevenuesListResponseDto> GetRevenuesAsync(
        string? search = null,
        long? clientId = null,
        long? contractId = null,
        long? serviceId = null,
        string? currency = null,
        string? economicStatus = null,
        string? responsible = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        CancellationToken cancellationToken = default);

    Task<ErpCostsListResponseDto> GetCostsAsync(
        string? search = null,
        long? clientId = null,
        long? contractId = null,
        long? serviceId = null,
        string? currency = null,
        string? costNature = null,
        string? costCategory = null,
        string? responsible = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        CancellationToken cancellationToken = default);

    Task<ErpServiceEconomicDetailDto> GetServiceEconomicDetailAsync(
        long serviceId,
        CancellationToken cancellationToken = default);

    Task<ErpRevenueEntryDto> RegisterRevenueAsync(
        CreateServiceRevenueRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ErpRevenueEntryDto> UpdateRevenueCollectionStatusAsync(
        long revenueId,
        UpdateRevenueCollectionStatusRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ErpRevenueEntryDto> RectifyRevenueAsync(
        long revenueId,
        RectifyServiceRevenueRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ErpCostEntryDto> RegisterCostAsync(
        CreateServiceCostRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ErpCostEntryDto> RectifyCostAsync(
        long costId,
        RectifyServiceCostRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ErpExecutiveIndicatorsDto> GetExecutiveIndicatorsAsync(
        CancellationToken cancellationToken = default);
}

public sealed partial class ErpManagementService : IErpManagementService
{
    private const string AuditModule = "ERP - Ingresos, Costos y Rentabilidad";

    [GeneratedRegex(@"(\d+)$", RegexOptions.Compiled)]
    private static partial Regex TrailingDigitsRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IActorContextResolver _actorResolver;
    private readonly IClientDecisionManagementService _clientDecisionService;

    public ErpManagementService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        IActorContextResolver actorResolver,
        IClientDecisionManagementService clientDecisionService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _actorResolver = actorResolver;
        _clientDecisionService = clientDecisionService;
    }

    public async Task<ErpCatalogsResponseDto> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var clients = await _dbContext.Clients
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new ErpClientOptionDto
            {
                Id = c.Id,
                ClientCode = c.ClientCode,
                Name = c.Name,
                Industry = c.Industry,
                IsActive = c.IsActive
            })
            .ToListAsync(cancellationToken);

        var contracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Service)
            .OrderByDescending(c => c.IsAccepted)
            .ThenByDescending(c => c.Id)
            .Select(c => new ErpContractOptionDto
            {
                Id = c.Id,
                ContractNumber = c.ContractNumber,
                Title = c.Title,
                ClientId = c.ClientId,
                ClientName = c.Client != null ? c.Client.Name : string.Empty,
                FeeType = c.FeeType,
                AgreedAmount = c.AgreedAmount,
                Currency = c.Currency,
                Status = c.Status,
                IsAccepted = c.IsAccepted,
                ServiceId = c.Service != null ? c.Service.Id : null,
                ServiceCode = c.Service != null ? c.Service.ServiceCode : null,
                ServiceStatus = c.Service != null ? c.Service.Status : null
            })
            .ToListAsync(cancellationToken);

        var services = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Opportunity)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .Where(s =>
                s.Status != ServiceStatuses.PendienteActivacion &&
                s.Contract != null &&
                s.Contract.IsAccepted &&
                s.Contract.Status == ContractStatuses.Aceptado)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var eligibleServices = services.Select(s =>
        {
            var (respId, respName, cleanDesc) = ResolveServiceResponsible(s, teamLookup);
            return new ErpEligibleServiceOptionDto
            {
                ServiceId = s.Id,
                ServiceCode = s.ServiceCode,
                Description = cleanDesc,
                Status = s.Status,
                StatusDisplayName = GetServiceStatusDisplayName(s.Status),
                ClientId = s.ClientId,
                ClientCode = s.Client?.ClientCode ?? string.Empty,
                ClientName = s.Client?.Name ?? string.Empty,
                OpportunityId = s.OpportunityId,
                OpportunityCode = s.Opportunity?.OpportunityCode ?? string.Empty,
                ContractId = s.ContractId,
                ContractNumber = s.Contract!.ContractNumber,
                ContractTitle = s.Contract.Title,
                FeeType = s.Contract.FeeType,
                ContractAgreedAmount = s.Contract.AgreedAmount,
                ContractCurrency = s.Contract.Currency,
                ContractStartDateCostaRica = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(s.Contract.StartDateUtc),
                ServiceCatalogItemId = s.ServiceCatalogItemId,
                CatalogCode = s.ServiceCatalogItem?.Code ?? string.Empty,
                CatalogName = s.ServiceCatalogItem?.Name ?? string.Empty,
                ResponsibleTeamMemberId = respId,
                ResponsibleName = respName,
                LinkedVacancies = s.JobPositions
                    .OrderByDescending(j => j.Id)
                    .Select(j => new ErpLinkedVacancyOptionDto
                    {
                        Id = j.Id,
                        JobCode = j.JobCode,
                        Title = j.Title,
                        Status = j.Status
                    })
                    .ToList(),
                IsSyntheticData = s.IsSyntheticData
            };
        }).ToList();

        var teamMembers = teamLookup.Values
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .Select(t => new ErpTeamMemberOptionDto
            {
                Id = t.Id,
                MemberCode = t.MemberCode,
                FullName = t.FullName,
                RoleTitle = t.RoleTitle,
                Department = t.Department
            })
            .ToList();

        var catalogItems = await _dbContext.ServiceCatalogItems
            .AsNoTracking()
            .Include(c => c.Services)
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.IsOperationalInCurrentPhase)
            .ThenBy(c => c.Id)
            .Select(c => new ErpCatalogDescriptorDto
            {
                Id = c.Id,
                Code = c.Code,
                Name = c.Name,
                Description = c.Description,
                IsOperationalInCurrentPhase = c.IsOperationalInCurrentPhase,
                RegisteredServicesCount = c.Services.Count
            })
            .ToListAsync(cancellationToken);

        return new ErpCatalogsResponseDto
        {
            Clients = clients,
            Contracts = contracts,
            EligibleServices = eligibleServices,
            TeamMembers = teamMembers,
            ServiceCatalogItems = catalogItems,
            RevenueEconomicStatuses = new[]
            {
                new ErpCodeLabelDto
                {
                    Code = RevenueEconomicStatuses.Registrado,
                    Label = "Ingreso registrado (Devengado)",
                    Description = "Ingreso reconocido operativamente por prestación/hito, pendiente de emitir orden de cobro."
                },
                new ErpCodeLabelDto
                {
                    Code = RevenueEconomicStatuses.Facturado,
                    Label = "Facturado / Orden de cobro",
                    Description = "Documento de cobro emitido al cliente; pendiente de recibir el pago efectivo."
                },
                new ErpCodeLabelDto
                {
                    Code = RevenueEconomicStatuses.ParcialmenteCobrado,
                    Label = "Cobro parcial recibido",
                    Description = "Parte del importe ya fue efectivamente recibida; resta saldo pendiente por cobrar."
                },
                new ErpCodeLabelDto
                {
                    Code = RevenueEconomicStatuses.Cobrado,
                    Label = "Cobrado en su totalidad",
                    Description = "Dinero efectivamente recibido por el 100 % del ingreso reconocido."
                },
                new ErpCodeLabelDto
                {
                    Code = RevenueEconomicStatuses.Anulado,
                    Label = "Anulado formalmente",
                    Description = "Registro sin cobro previo dejado sin efecto con justificación y trazabilidad en auditoría."
                }
            },
            CostNatures = new[]
            {
                new ErpCodeLabelDto
                {
                    Code = CostNatures.Real,
                    Label = "Costo real registrado",
                    Description = "Costo efectivamente incurrido y documentado; participa en el cálculo de rentabilidad realizada."
                },
                new ErpCodeLabelDto
                {
                    Code = CostNatures.Estimado,
                    Label = "Costo estimado (Presupuesto)",
                    Description = "Costo previsto para prestar el servicio; solo participa en el margen estimado, nunca en rentabilidad real."
                }
            },
            CostCategories = new[]
            {
                new ErpCodeLabelDto { Code = CostCategories.HorasReclutamiento, Label = CostCategories.GetDisplayName(CostCategories.HorasReclutamiento) },
                new ErpCodeLabelDto { Code = CostCategories.EvaluacionesEntrevistas, Label = CostCategories.GetDisplayName(CostCategories.EvaluacionesEntrevistas) },
                new ErpCodeLabelDto { Code = CostCategories.ServiciosTerceros, Label = CostCategories.GetDisplayName(CostCategories.ServiciosTerceros) },
                new ErpCodeLabelDto { Code = CostCategories.PublicacionesCaptacion, Label = CostCategories.GetDisplayName(CostCategories.PublicacionesCaptacion) },
                new ErpCodeLabelDto { Code = CostCategories.HerramientasTecnologicas, Label = CostCategories.GetDisplayName(CostCategories.HerramientasTecnologicas) },
                new ErpCodeLabelDto { Code = CostCategories.GastosOperativosServicio, Label = CostCategories.GetDisplayName(CostCategories.GastosOperativosServicio) }
            }
        };
    }

    public async Task<ErpOverviewResponseDto> GetOverviewAsync(
        string? search = null,
        long? clientId = null,
        long? contractId = null,
        long? serviceId = null,
        string? responsible = null,
        string? currency = null,
        string? serviceStatus = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        CancellationToken cancellationToken = default)
    {
        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var allAcceptedContracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Where(c => c.IsAccepted && c.Status == ContractStatuses.Aceptado)
            .ToListAsync(cancellationToken);

        var allServices = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Opportunity)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var allRevenues = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Include(r => r.AdjustmentOfRevenueEntry)
            .ToListAsync(cancellationToken);

        var allCosts = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Include(c => c.AdjustmentOfCostEntry)
            .ToListAsync(cancellationToken);

        // Aplicar rango de fechas a los movimientos si fue solicitado
        var normFromUtc = dateFrom.HasValue ? CostaRicaTimeHelper.EnsureUtc(dateFrom.Value) : (DateTime?)null;
        var normToUtc = dateTo.HasValue ? CostaRicaTimeHelper.EnsureUtc(dateTo.Value) : (DateTime?)null;

        IEnumerable<Contract> scopedContracts = allAcceptedContracts;
        IEnumerable<Service> scopedServices = allServices;
        IEnumerable<ServiceRevenueEntry> scopedRevenues = allRevenues;
        IEnumerable<ServiceCostEntry> scopedCosts = allCosts;

        if (clientId.HasValue && clientId.Value > 0)
        {
            scopedContracts = scopedContracts.Where(c => c.ClientId == clientId.Value);
            scopedServices = scopedServices.Where(s => s.ClientId == clientId.Value);
            scopedRevenues = scopedRevenues.Where(r => r.ClientId == clientId.Value);
            scopedCosts = scopedCosts.Where(c => c.ClientId == clientId.Value);
        }

        if (contractId.HasValue && contractId.Value > 0)
        {
            scopedContracts = scopedContracts.Where(c => c.Id == contractId.Value);
            scopedServices = scopedServices.Where(s => s.ContractId == contractId.Value);
            scopedRevenues = scopedRevenues.Where(r => r.ContractId == contractId.Value);
            scopedCosts = scopedCosts.Where(c => c.ContractId == contractId.Value);
        }

        if (serviceId.HasValue && serviceId.Value > 0)
        {
            var svc = allServices.FirstOrDefault(s => s.Id == serviceId.Value);
            scopedServices = scopedServices.Where(s => s.Id == serviceId.Value);
            scopedContracts = svc != null ? scopedContracts.Where(c => c.Id == svc.ContractId) : Enumerable.Empty<Contract>();
            scopedRevenues = scopedRevenues.Where(r => r.ServiceId == serviceId.Value);
            scopedCosts = scopedCosts.Where(c => c.ServiceId == serviceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(currency) && CurrencyCodes.IsValid(currency.Trim().ToUpperInvariant()))
        {
            var curr = currency.Trim().ToUpperInvariant();
            scopedContracts = scopedContracts.Where(c => c.Currency == curr);
            scopedServices = scopedServices.Where(s => s.Contract?.Currency == curr);
            scopedRevenues = scopedRevenues.Where(r => r.Currency == curr);
            scopedCosts = scopedCosts.Where(c => c.Currency == curr);
        }

        if (!string.IsNullOrWhiteSpace(serviceStatus))
        {
            var st = serviceStatus.Trim();
            scopedServices = scopedServices.Where(s => s.Status == st);
            var matchingContractIds = scopedServices.Select(s => s.ContractId).ToHashSet();
            scopedContracts = scopedContracts.Where(c => matchingContractIds.Contains(c.Id));
            var matchingServiceIds = scopedServices.Select(s => s.Id).ToHashSet();
            scopedRevenues = scopedRevenues.Where(r => matchingServiceIds.Contains(r.ServiceId));
            scopedCosts = scopedCosts.Where(c => matchingServiceIds.Contains(c.ServiceId));
        }

        if (normFromUtc.HasValue)
        {
            scopedRevenues = scopedRevenues.Where(r => r.EffectiveDateUtc >= normFromUtc.Value);
            scopedCosts = scopedCosts.Where(c => c.EffectiveDateUtc >= normFromUtc.Value);
        }

        if (normToUtc.HasValue)
        {
            scopedRevenues = scopedRevenues.Where(r => r.EffectiveDateUtc <= normToUtc.Value);
            scopedCosts = scopedCosts.Where(c => c.EffectiveDateUtc <= normToUtc.Value);
        }

        var availableResponsibles = allServices
            .Select(s => ResolveServiceResponsible(s, teamLookup).ResponsibleName)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r)
            .ToList();

        var serviceRows = scopedServices
            .Select(s => BuildServiceEconomicRow(
                s,
                scopedRevenues.Where(r => r.ServiceId == s.Id).ToList(),
                scopedCosts.Where(c => c.ServiceId == s.Id).ToList(),
                teamLookup))
            .ToList();

        if (!string.IsNullOrWhiteSpace(responsible))
        {
            var respTerm = responsible.Trim();
            serviceRows = serviceRows
                .Where(r => string.Equals(r.ResponsibleName, respTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var allowedServiceIds = serviceRows.Select(r => r.ServiceId).ToHashSet();
            var allowedContractIds = serviceRows.Select(r => r.ContractId).ToHashSet();
            scopedContracts = scopedContracts.Where(c => allowedContractIds.Contains(c.Id));
            scopedRevenues = scopedRevenues.Where(r => allowedServiceIds.Contains(r.ServiceId));
            scopedCosts = scopedCosts.Where(c => allowedServiceIds.Contains(c.ServiceId));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            serviceRows = serviceRows.Where(r =>
                r.ServiceCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ServiceDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ClientName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ClientCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ContractNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ContractTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.CatalogName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ResponsibleName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();

            var allowedServiceIds = serviceRows.Select(r => r.ServiceId).ToHashSet();
            var allowedContractIds = serviceRows.Select(r => r.ContractId).ToHashSet();
            scopedContracts = scopedContracts.Where(c => allowedContractIds.Contains(c.Id));
            scopedRevenues = scopedRevenues.Where(r => allowedServiceIds.Contains(r.ServiceId));
            scopedCosts = scopedCosts.Where(c => allowedServiceIds.Contains(c.ServiceId));
        }

        var scopedContractsList = scopedContracts.ToList();
        var scopedRevenuesList = scopedRevenues.ToList();
        var scopedCostsList = scopedCosts.ToList();

        var crcSummary = BuildCurrencySummary(CurrencyCodes.CRC, scopedContractsList, scopedRevenuesList, scopedCostsList);
        var usdSummary = BuildCurrencySummary(CurrencyCodes.USD, scopedContractsList, scopedRevenuesList, scopedCostsList);

        // Rentabilidad por cliente (sin duplicar por vacante ni sumar CRC + USD)
        var clientIdsInScope = scopedContractsList.Select(c => c.ClientId)
            .Concat(serviceRows.Select(s => s.ClientId))
            .Distinct()
            .ToHashSet();

        var clientsInScope = await _dbContext.Clients
            .AsNoTracking()
            .Where(c => clientIdsInScope.Contains(c.Id))
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var clientProfitability = clientsInScope.Select(cli =>
        {
            var cliContracts = scopedContractsList.Where(c => c.ClientId == cli.Id).ToList();
            var cliServices = serviceRows.Where(s => s.ClientId == cli.Id).ToList();
            var cliRevs = scopedRevenuesList.Where(r => r.ClientId == cli.Id).ToList();
            var cliCosts = scopedCostsList.Where(c => c.ClientId == cli.Id).ToList();

            return new ErpClientProfitabilityRowDto
            {
                ClientId = cli.Id,
                ClientCode = cli.ClientCode,
                ClientName = cli.Name,
                Industry = cli.Industry,
                AcceptedContractsCount = cliContracts.Count,
                TotalServicesCount = cliServices.Count,
                ActiveServicesCount = cliServices.Count(s =>
                    s.ServiceStatus == ServiceStatuses.Activo || s.ServiceStatus == ServiceStatuses.EnEjecucion),
                Crc = BuildCurrencySummary(CurrencyCodes.CRC, cliContracts, cliRevs, cliCosts),
                Usd = BuildCurrencySummary(CurrencyCodes.USD, cliContracts, cliRevs, cliCosts),
                IsSyntheticData = cli.IsSyntheticData
            };
        }).ToList();

        var executiveIndicators = await BuildExecutiveIndicatorsAsync(
            allAcceptedContracts,
            allServices,
            allRevenues,
            allCosts,
            cancellationToken);

        return new ErpOverviewResponseDto
        {
            CrcSummary = crcSummary,
            UsdSummary = usdSummary,
            TotalServicesCount = serviceRows.Count,
            ActiveServicesCount = serviceRows.Count(s =>
                s.ServiceStatus == ServiceStatuses.Activo || s.ServiceStatus == ServiceStatuses.EnEjecucion),
            ServicesWithMovementsCount = serviceRows.Count(s => s.RevenueEntriesCount > 0 || s.CostEntriesCount > 0),
            ServicesWithoutMovementsCount = serviceRows.Count(s => s.RevenueEntriesCount == 0 && s.CostEntriesCount == 0),
            ProfitableServicesCount = serviceRows.Count(s => s.ProfitabilityStatusCode == "Rentable"),
            LossOrDeviationServicesCount = serviceRows.Count(s =>
                s.ProfitabilityStatusCode is "EnPerdida" or "SoloCostosSinIngreso" or "DesviacionCostoEstimado"),
            MixedCurrencyUncomparableServicesCount = serviceRows.Count(s => s.ProfitabilityStatusCode == "MonedaMixtaSinTipoCambio"),
            Services = serviceRows,
            ClientProfitability = clientProfitability,
            ExecutiveIndicators = executiveIndicators,
            AvailableResponsibles = availableResponsibles
        };
    }

    public async Task<ErpExecutiveIndicatorsDto> GetExecutiveIndicatorsAsync(
        CancellationToken cancellationToken = default)
    {
        var allAcceptedContracts = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Client)
            .Where(c => c.IsAccepted && c.Status == ContractStatuses.Aceptado)
            .ToListAsync(cancellationToken);

        var allServices = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Opportunity)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var allRevenues = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Include(r => r.AdjustmentOfRevenueEntry)
            .ToListAsync(cancellationToken);

        var allCosts = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Include(c => c.AdjustmentOfCostEntry)
            .ToListAsync(cancellationToken);

        return await BuildExecutiveIndicatorsAsync(
            allAcceptedContracts,
            allServices,
            allRevenues,
            allCosts,
            cancellationToken);
    }

    public async Task<ErpRevenuesListResponseDto> GetRevenuesAsync(
        string? search = null,
        long? clientId = null,
        long? contractId = null,
        long? serviceId = null,
        string? currency = null,
        string? economicStatus = null,
        string? responsible = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Contract)
            .Include(r => r.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(r => r.JobPosition)
            .Include(r => r.AdjustmentOfRevenueEntry)
            .OrderByDescending(r => r.EffectiveDateUtc)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

        IEnumerable<ServiceRevenueEntry> filtered = entries;

        if (clientId.HasValue && clientId.Value > 0)
            filtered = filtered.Where(r => r.ClientId == clientId.Value);

        if (contractId.HasValue && contractId.Value > 0)
            filtered = filtered.Where(r => r.ContractId == contractId.Value);

        if (serviceId.HasValue && serviceId.Value > 0)
            filtered = filtered.Where(r => r.ServiceId == serviceId.Value);

        if (!string.IsNullOrWhiteSpace(currency) && CurrencyCodes.IsValid(currency.Trim().ToUpperInvariant()))
        {
            var curr = currency.Trim().ToUpperInvariant();
            filtered = filtered.Where(r => r.Currency == curr);
        }

        if (!string.IsNullOrWhiteSpace(economicStatus))
            filtered = filtered.Where(r => r.EconomicStatus == economicStatus.Trim());

        if (!string.IsNullOrWhiteSpace(responsible))
            filtered = filtered.Where(r => r.RecordedByName.Contains(responsible.Trim(), StringComparison.OrdinalIgnoreCase));

        if (dateFrom.HasValue)
        {
            var normFrom = CostaRicaTimeHelper.EnsureUtc(dateFrom.Value);
            filtered = filtered.Where(r => r.EffectiveDateUtc >= normFrom);
        }

        if (dateTo.HasValue)
        {
            var normTo = CostaRicaTimeHelper.EnsureUtc(dateTo.Value);
            filtered = filtered.Where(r => r.EffectiveDateUtc <= normTo);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(r =>
                r.RevenueCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.Concept.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (r.DocumentReference?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.PaymentReference?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.Client?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.Contract?.ContractNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.Service?.ServiceCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var list = filtered.ToList();
        var activeCrc = list.Where(r => r.Currency == CurrencyCodes.CRC && r.EconomicStatus != RevenueEconomicStatuses.Anulado).ToList();
        var activeUsd = list.Where(r => r.Currency == CurrencyCodes.USD && r.EconomicStatus != RevenueEconomicStatuses.Anulado).ToList();

        var recCrc = decimal.Round(activeCrc.Sum(r => r.Amount), 2, MidpointRounding.AwayFromZero);
        var colCrc = decimal.Round(activeCrc.Sum(r => r.CollectedAmount), 2, MidpointRounding.AwayFromZero);

        var recUsd = decimal.Round(activeUsd.Sum(r => r.Amount), 2, MidpointRounding.AwayFromZero);
        var colUsd = decimal.Round(activeUsd.Sum(r => r.CollectedAmount), 2, MidpointRounding.AwayFromZero);

        return new ErpRevenuesListResponseDto
        {
            Items = list.Select(MapRevenueEntryDto).ToList(),
            TotalCount = list.Count,
            TotalRecognizedCrc = recCrc,
            TotalCollectedCrc = colCrc,
            TotalPendingCrc = Math.Max(0m, decimal.Round(recCrc - colCrc, 2, MidpointRounding.AwayFromZero)),
            TotalRecognizedUsd = recUsd,
            TotalCollectedUsd = colUsd,
            TotalPendingUsd = Math.Max(0m, decimal.Round(recUsd - colUsd, 2, MidpointRounding.AwayFromZero))
        };
    }

    public async Task<ErpCostsListResponseDto> GetCostsAsync(
        string? search = null,
        long? clientId = null,
        long? contractId = null,
        long? serviceId = null,
        string? currency = null,
        string? costNature = null,
        string? costCategory = null,
        string? responsible = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Contract)
            .Include(c => c.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(c => c.JobPosition)
            .Include(c => c.AdjustmentOfCostEntry)
            .OrderByDescending(c => c.EffectiveDateUtc)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

        IEnumerable<ServiceCostEntry> filtered = entries;

        if (clientId.HasValue && clientId.Value > 0)
            filtered = filtered.Where(c => c.ClientId == clientId.Value);

        if (contractId.HasValue && contractId.Value > 0)
            filtered = filtered.Where(c => c.ContractId == contractId.Value);

        if (serviceId.HasValue && serviceId.Value > 0)
            filtered = filtered.Where(c => c.ServiceId == serviceId.Value);

        if (!string.IsNullOrWhiteSpace(currency) && CurrencyCodes.IsValid(currency.Trim().ToUpperInvariant()))
        {
            var curr = currency.Trim().ToUpperInvariant();
            filtered = filtered.Where(c => c.Currency == curr);
        }

        if (!string.IsNullOrWhiteSpace(costNature))
            filtered = filtered.Where(c => c.CostNature == costNature.Trim());

        if (!string.IsNullOrWhiteSpace(costCategory))
            filtered = filtered.Where(c => c.CostCategory == costCategory.Trim());

        if (!string.IsNullOrWhiteSpace(responsible))
            filtered = filtered.Where(c => c.RecordedByName.Contains(responsible.Trim(), StringComparison.OrdinalIgnoreCase));

        if (dateFrom.HasValue)
        {
            var normFrom = CostaRicaTimeHelper.EnsureUtc(dateFrom.Value);
            filtered = filtered.Where(c => c.EffectiveDateUtc >= normFrom);
        }

        if (dateTo.HasValue)
        {
            var normTo = CostaRicaTimeHelper.EnsureUtc(dateTo.Value);
            filtered = filtered.Where(c => c.EffectiveDateUtc <= normTo);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(c =>
                c.CostCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Concept.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.DocumentReference?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Client?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Contract?.ContractNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Service?.ServiceCode.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var list = filtered.ToList();

        return new ErpCostsListResponseDto
        {
            Items = list.Select(MapCostEntryDto).ToList(),
            TotalCount = list.Count,
            TotalEstimatedCrc = decimal.Round(list.Where(c => c.Currency == CurrencyCodes.CRC && c.CostNature == CostNatures.Estimado).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero),
            TotalRealCrc = decimal.Round(list.Where(c => c.Currency == CurrencyCodes.CRC && c.CostNature == CostNatures.Real).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero),
            TotalEstimatedUsd = decimal.Round(list.Where(c => c.Currency == CurrencyCodes.USD && c.CostNature == CostNatures.Estimado).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero),
            TotalRealUsd = decimal.Round(list.Where(c => c.Currency == CurrencyCodes.USD && c.CostNature == CostNatures.Real).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero)
        };
    }

    public async Task<ErpServiceEconomicDetailDto> GetServiceEconomicDetailAsync(
        long serviceId,
        CancellationToken cancellationToken = default)
    {
        var service = await _dbContext.Services
            .AsNoTracking()
            .Include(s => s.Client)
            .Include(s => s.Opportunity)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .Include(s => s.JobPositions)
            .FirstOrDefaultAsync(s => s.Id == serviceId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el servicio con Id #{serviceId}.");

        var teamLookup = await _dbContext.TeamMembers
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var revenues = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Contract)
            .Include(r => r.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(r => r.JobPosition)
            .Include(r => r.AdjustmentOfRevenueEntry)
            .Where(r => r.ServiceId == serviceId)
            .OrderByDescending(r => r.EffectiveDateUtc)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

        var costs = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Contract)
            .Include(c => c.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(c => c.JobPosition)
            .Include(c => c.AdjustmentOfCostEntry)
            .Where(c => c.ServiceId == serviceId)
            .OrderByDescending(c => c.EffectiveDateUtc)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

        var summary = BuildServiceEconomicRow(service, revenues, costs, teamLookup);

        var categoryBreakdown = costs
            .GroupBy(c => new { c.CostCategory, c.Currency })
            .OrderBy(g => g.Key.Currency)
            .ThenBy(g => g.Key.CostCategory)
            .Select(g => new ErpCostCategoryBreakdownDto
            {
                CostCategory = g.Key.CostCategory,
                CostCategoryLabel = CostCategories.GetDisplayName(g.Key.CostCategory),
                Currency = g.Key.Currency,
                EstimatedAmount = decimal.Round(g.Where(x => x.CostNature == CostNatures.Estimado).Sum(x => x.Amount), 2, MidpointRounding.AwayFromZero),
                RealAmount = decimal.Round(g.Where(x => x.CostNature == CostNatures.Real).Sum(x => x.Amount), 2, MidpointRounding.AwayFromZero),
                EntriesCount = g.Count()
            })
            .ToList();

        var revenueCodes = revenues.Select(r => r.RevenueCode).ToHashSet();
        var costCodes = costs.Select(c => c.CostCode).ToHashSet();
        var serviceEntityIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            service.ServiceCode,
            service.Id.ToString(),
            service.Contract?.ContractNumber ?? string.Empty
        };

        var auditLogs = await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(a =>
                (a.EntityId != null && (
                    revenueCodes.Contains(a.EntityId) ||
                    costCodes.Contains(a.EntityId) ||
                    serviceEntityIds.Contains(a.EntityId))))
            .OrderByDescending(a => a.Timestamp)
            .ThenByDescending(a => a.Id)
            .Take(60)
            .ToListAsync(cancellationToken);

        return new ErpServiceEconomicDetailDto
        {
            Summary = summary,
            ContractAcceptedBy = service.Contract?.AcceptedByClientContact,
            ContractAcceptedAtNaturalCr = service.Contract?.AcceptedAtUtc.HasValue == true
                ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(service.Contract.AcceptedAtUtc.Value)
                : null,
            ContractTermsSummary = service.Contract?.TermsSummary,
            LinkedVacancies = service.JobPositions
                .OrderByDescending(j => j.Id)
                .Select(j => new ErpLinkedVacancyOptionDto
                {
                    Id = j.Id,
                    JobCode = j.JobCode,
                    Title = j.Title,
                    Status = j.Status
                })
                .ToList(),
            CostCategoryBreakdown = categoryBreakdown,
            RevenueEntries = revenues.Select(MapRevenueEntryDto).ToList(),
            CostEntries = costs.Select(MapCostEntryDto).ToList(),
            AuditTrail = auditLogs.Select(a => new ErpAuditTrailItemDto
            {
                Id = a.Id,
                Module = a.Module,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                Action = a.Action,
                ActorType = a.ActorType,
                PerformedBy = a.PerformedBy,
                TimestampNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(a.Timestamp),
                Details = a.Details ?? string.Empty,
                IsSyntheticData = a.IsSyntheticData
            }).ToList()
        };
    }

    public async Task<ErpRevenueEntryDto> RegisterRevenueAsync(
        CreateServiceRevenueRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var service = await _dbContext.Services
            .Include(s => s.Client)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe el servicio con Id #{request.ServiceId}.");

        JobPosition? linkedVacancy = null;
        if (request.JobPositionId.HasValue && request.JobPositionId.Value > 0)
        {
            linkedVacancy = await _dbContext.JobPositions
                .FirstOrDefaultAsync(j => j.Id == request.JobPositionId.Value, cancellationToken)
                ?? throw new DomainNotFoundException($"No existe la vacante con Id #{request.JobPositionId.Value}.");
        }

        try
        {
            DomainWorkflowRules.ValidateErpServiceChain(service, request.ClientId, request.ContractId, linkedVacancy);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var normalizedCurrency = request.Currency.Trim().ToUpperInvariant();
        DateTime normalizedEffectiveUtc;
        (decimal NormalizedAmount, decimal NormalizedCollected, DateTime? NormalizedBilledUtc, DateTime? NormalizedCollectedUtc) validatedValues;
        (decimal? NormalizedRate, DateTime? NormalizedDateUtc, string? NormalizedSource) validatedFx;

        try
        {
            normalizedEffectiveUtc = DomainWorkflowRules.ValidateEffectiveFinancialDate(
                request.EffectiveDateUtc,
                service.Contract!);

            validatedValues = DomainWorkflowRules.ValidateRevenueRegistrationValues(
                request.Amount,
                normalizedCurrency,
                request.EconomicStatus.Trim(),
                normalizedEffectiveUtc,
                request.CollectedAmount,
                request.BilledAtUtc,
                request.CollectedAtUtc,
                request.Concept);

            validatedFx = DomainWorkflowRules.ValidateExchangeRateMetadata(
                request.ExchangeRate,
                request.ExchangeRateDateUtc,
                request.ExchangeRateSource);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var trimmedConcept = request.Concept.Trim();
        var trimmedDocRef = string.IsNullOrWhiteSpace(request.DocumentReference) ? null : request.DocumentReference.Trim();

        // Prevención de duplicados en ingresos del mismo servicio
        if (!string.IsNullOrWhiteSpace(trimmedDocRef))
        {
            var duplicateDoc = await _dbContext.ServiceRevenueEntries
                .AnyAsync(r =>
                    r.ServiceId == service.Id &&
                    r.EntryType == ErpEntryTypes.Registro &&
                    r.EconomicStatus != RevenueEconomicStatuses.Anulado &&
                    r.DocumentReference != null &&
                    r.DocumentReference.ToLower() == trimmedDocRef.ToLower(),
                    cancellationToken);

            if (duplicateDoc)
            {
                throw new DomainConflictException(
                    $"Ya existe un ingreso activo en el servicio '{service.ServiceCode}' con la referencia documental '{trimmedDocRef}'.");
            }
        }

        var effectiveDayStart = normalizedEffectiveUtc.Date;
        var effectiveDayEnd = effectiveDayStart.AddDays(1);
        var duplicateMovement = await _dbContext.ServiceRevenueEntries
            .AnyAsync(r =>
                r.ServiceId == service.Id &&
                r.EntryType == ErpEntryTypes.Registro &&
                r.EconomicStatus != RevenueEconomicStatuses.Anulado &&
                r.Currency == normalizedCurrency &&
                r.Amount == validatedValues.NormalizedAmount &&
                r.Concept.ToLower() == trimmedConcept.ToLower() &&
                r.EffectiveDateUtc >= effectiveDayStart &&
                r.EffectiveDateUtc < effectiveDayEnd,
                cancellationToken);

        if (duplicateMovement)
        {
            throw new DomainConflictException(
                $"Prevención de duplicado: ya existe un ingreso idéntico registrado en '{service.ServiceCode}' con el mismo concepto, monto, moneda y fecha efectiva.");
        }

        var (resolvedMemberId, resolvedRecorderName) = await ResolveRecorderAsync(
            request.ResponsibleTeamMemberId,
            request.RecordedByName,
            cancellationToken);

        var isSynthetic = request.IsSyntheticData || service.IsSyntheticData;

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextRevenueCodeAsync(cancellationToken);
                var entry = new ServiceRevenueEntry
                {
                    RevenueCode = nextCode,
                    ClientId = service.ClientId,
                    ContractId = service.ContractId,
                    ServiceId = service.Id,
                    JobPositionId = linkedVacancy?.Id,
                    ResponsibleTeamMemberId = resolvedMemberId,
                    RecordedByName = resolvedRecorderName,
                    EntryType = ErpEntryTypes.Registro,
                    Concept = trimmedConcept,
                    Amount = validatedValues.NormalizedAmount,
                    Currency = normalizedCurrency,
                    EconomicStatus = request.EconomicStatus.Trim(),
                    EffectiveDateUtc = normalizedEffectiveUtc,
                    DocumentReference = trimmedDocRef,
                    BilledAtUtc = validatedValues.NormalizedBilledUtc,
                    CollectedAmount = validatedValues.NormalizedCollected,
                    CollectedAtUtc = validatedValues.NormalizedCollectedUtc,
                    PaymentReference = string.IsNullOrWhiteSpace(request.PaymentReference) ? null : request.PaymentReference.Trim(),
                    ExchangeRate = validatedFx.NormalizedRate,
                    ExchangeRateDateUtc = validatedFx.NormalizedDateUtc,
                    ExchangeRateSource = validatedFx.NormalizedSource,
                    Observations = string.IsNullOrWhiteSpace(request.Observations) ? null : request.Observations.Trim(),
                    IsSyntheticData = isSynthetic,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.ServiceRevenueEntries.Add(entry);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var detailMsg =
                    $"Ingreso {nextCode} registrado en servicio {service.ServiceCode} (Contrato {service.Contract!.ContractNumber}): " +
                    $"{normalizedCurrency} {validatedValues.NormalizedAmount:N2} [{entry.EconomicStatus}] — Concepto: {trimmedConcept}. Responsable: {resolvedRecorderName}.";

                return (entry.Id, nextCode, detailMsg);
            },
            AuditModule,
            AuditEntities.ServiceRevenueEntry,
            "RegistrarIngresoServicio",
            isSyntheticData: isSynthetic,
            cancellationToken: cancellationToken);

        return await LoadRevenueEntryDtoAsync(createdId, cancellationToken);
    }

    public async Task<ErpRevenueEntryDto> UpdateRevenueCollectionStatusAsync(
        long revenueId,
        UpdateRevenueCollectionStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.ServiceRevenueEntries
            .Include(r => r.Service)
            .Include(r => r.Contract)
            .FirstOrDefaultAsync(r => r.Id == revenueId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el ingreso con Id #{revenueId}.");

        if (entry.EntryType != ErpEntryTypes.Registro)
        {
            throw new DomainValidationException(
                "Los asientos rectificativos no gestionan estado de facturación/cobro independiente; gestiones de cobro aplican sobre el registro principal.");
        }

        if (entry.EconomicStatus == RevenueEconomicStatuses.Anulado)
        {
            throw new DomainConflictException(
                $"El ingreso '{entry.RevenueCode}' ya fue anulado formalmente y no admite cambios posteriores.");
        }

        var targetStatus = request.TargetEconomicStatus?.Trim() ?? string.Empty;
        if (!RevenueEconomicStatuses.IsValid(targetStatus))
        {
            throw new DomainValidationException($"El estado económico destino '{targetStatus}' no es válido.");
        }

        if (targetStatus == RevenueEconomicStatuses.Anulado)
        {
            if (entry.CollectedAmount > 0m)
            {
                throw new DomainConflictException(
                    $"No se permite anular el ingreso '{entry.RevenueCode}' porque ya registra cobros recibidos ({entry.Currency} {entry.CollectedAmount:N2}). Utilice un ajuste rectificativo auditado.");
            }

            if (string.IsNullOrWhiteSpace(request.ReasonOrNotes) || request.ReasonOrNotes.Trim().Length < 10)
            {
                throw new DomainValidationException(
                    "Para anular formalmente un ingreso sin cobros es obligatorio indicar el motivo (mínimo 10 caracteres).");
            }
        }

        var (resolvedMemberId, resolvedRecorderName) = await ResolveRecorderAsync(
            request.ResponsibleTeamMemberId,
            request.RecordedByName,
            cancellationToken);

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var prevStatus = entry.EconomicStatus;
                var prevCollected = entry.CollectedAmount;

                if (targetStatus == RevenueEconomicStatuses.Anulado)
                {
                    entry.EconomicStatus = RevenueEconomicStatuses.Anulado;
                    entry.CollectedAmount = 0m;
                    entry.CollectedAtUtc = null;
                    entry.UpdatedAtUtc = DateTime.UtcNow;
                    var noteAppend = $"[Anulación formal: {request.ReasonOrNotes!.Trim()}]";
                    entry.Observations = string.IsNullOrWhiteSpace(entry.Observations)
                        ? noteAppend
                        : $"{entry.Observations}\n{noteAppend}";
                }
                else
                {
                    (decimal _, decimal normCol, DateTime? normBilled, DateTime? normColUtc) validated;
                    try
                    {
                        validated = DomainWorkflowRules.ValidateRevenueRegistrationValues(
                            entry.Amount,
                            entry.Currency,
                            targetStatus,
                            entry.EffectiveDateUtc,
                            request.CollectedAmount ?? (targetStatus == RevenueEconomicStatuses.Cobrado ? entry.Amount : null),
                            request.BilledAtUtc ?? entry.BilledAtUtc,
                            request.CollectedAtUtc ?? entry.CollectedAtUtc ?? DateTime.UtcNow,
                            entry.Concept);
                    }
                    catch (InvalidOperationException ex)
                    {
                        throw new DomainValidationException(ex.Message);
                    }

                    if (validated.normCol < prevCollected)
                    {
                        throw new DomainConflictException(
                            $"No se permite disminuir silenciosamente un cobro previamente registrado ({entry.Currency} {prevCollected:N2} → {validated.normCol:N2}).");
                    }

                    entry.EconomicStatus = targetStatus;
                    entry.CollectedAmount = validated.normCol;
                    entry.BilledAtUtc = validated.normBilled;
                    entry.CollectedAtUtc = validated.normColUtc;
                    if (!string.IsNullOrWhiteSpace(request.DocumentReference))
                        entry.DocumentReference = request.DocumentReference.Trim();
                    if (!string.IsNullOrWhiteSpace(request.PaymentReference))
                        entry.PaymentReference = request.PaymentReference.Trim();
                    if (resolvedMemberId.HasValue)
                        entry.ResponsibleTeamMemberId = resolvedMemberId;
                    entry.RecordedByName = resolvedRecorderName;
                    if (!string.IsNullOrWhiteSpace(request.ReasonOrNotes))
                    {
                        entry.Observations = string.IsNullOrWhiteSpace(entry.Observations)
                            ? request.ReasonOrNotes.Trim()
                            : $"{entry.Observations}\n{request.ReasonOrNotes.Trim()}";
                    }
                    entry.UpdatedAtUtc = DateTime.UtcNow;
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                var details =
                    $"Actualización económica de {entry.RevenueCode} en servicio {entry.Service?.ServiceCode}: " +
                    $"{prevStatus} → {entry.EconomicStatus} (Cobrado: {entry.Currency} {prevCollected:N2} → {entry.CollectedAmount:N2}). Responsable: {resolvedRecorderName}.";
                return (entry.Id, entry.RevenueCode, details);
            },
            AuditModule,
            AuditEntities.ServiceRevenueEntry,
            targetStatus == RevenueEconomicStatuses.Anulado ? "AnularIngresoSinCobro" : "ActualizarEstadoCobroIngreso",
            isSyntheticData: entry.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await LoadRevenueEntryDtoAsync(entry.Id, cancellationToken);
    }

    public async Task<ErpRevenueEntryDto> RectifyRevenueAsync(
        long revenueId,
        RectifyServiceRevenueRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var baseEntry = await _dbContext.ServiceRevenueEntries
            .Include(r => r.Service)
            .Include(r => r.Contract)
            .Include(r => r.Adjustments)
            .FirstOrDefaultAsync(r => r.Id == revenueId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe el ingreso base con Id #{revenueId}.");

        if (baseEntry.EntryType != ErpEntryTypes.Registro || baseEntry.EconomicStatus == RevenueEconomicStatuses.Anulado)
        {
            throw new DomainValidationException(
                "Únicamente se pueden emitir rectificaciones sobre registros principales de ingreso activos (no anulados).");
        }

        var roundedAdj = decimal.Round(request.AdjustmentAmount, 2, MidpointRounding.AwayFromZero);
        if (roundedAdj == 0m)
        {
            throw new DomainValidationException("El monto del ajuste rectificativo no puede ser cero.");
        }

        if (string.IsNullOrWhiteSpace(request.AdjustmentReason) || request.AdjustmentReason.Trim().Length < 10)
        {
            throw new DomainValidationException(
                "Es obligatorio documentar el motivo formal de la rectificación (mínimo 10 caracteres).");
        }

        var existingAdjustmentsSum = baseEntry.Adjustments
            .Where(a => a.EconomicStatus != RevenueEconomicStatuses.Anulado)
            .Sum(a => a.Amount);
        var resultingNet = decimal.Round(baseEntry.Amount + existingAdjustmentsSum + roundedAdj, 2, MidpointRounding.AwayFromZero);

        if (resultingNet < 0m)
        {
            throw new DomainValidationException(
                $"El ajuste dejaría el ingreso neto de '{baseEntry.RevenueCode}' en valor negativo ({baseEntry.Currency} {resultingNet:N2}).");
        }

        if (resultingNet < baseEntry.CollectedAmount)
        {
            throw new DomainValidationException(
                $"El ingreso neto resultante ({baseEntry.Currency} {resultingNet:N2}) no puede quedar por debajo del cobro efectivamente recibido ({baseEntry.Currency} {baseEntry.CollectedAmount:N2}).");
        }

        DateTime normalizedEffectiveUtc;
        (decimal? NormalizedRate, DateTime? NormalizedDateUtc, string? NormalizedSource) validatedFx;
        try
        {
            normalizedEffectiveUtc = DomainWorkflowRules.ValidateEffectiveFinancialDate(
                request.EffectiveDateUtc,
                baseEntry.Contract!);

            validatedFx = DomainWorkflowRules.ValidateExchangeRateMetadata(
                request.ExchangeRate ?? baseEntry.ExchangeRate,
                request.ExchangeRateDateUtc ?? baseEntry.ExchangeRateDateUtc,
                request.ExchangeRateSource ?? baseEntry.ExchangeRateSource);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var (resolvedMemberId, resolvedRecorderName) = await ResolveRecorderAsync(
            request.ResponsibleTeamMemberId,
            request.RecordedByName,
            cancellationToken);

        var adjId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextRevenueCodeAsync(cancellationToken);
                var adj = new ServiceRevenueEntry
                {
                    RevenueCode = nextCode,
                    ClientId = baseEntry.ClientId,
                    ContractId = baseEntry.ContractId,
                    ServiceId = baseEntry.ServiceId,
                    JobPositionId = baseEntry.JobPositionId,
                    ResponsibleTeamMemberId = resolvedMemberId,
                    RecordedByName = resolvedRecorderName,
                    EntryType = ErpEntryTypes.AjusteRectificativo,
                    AdjustmentOfRevenueEntryId = baseEntry.Id,
                    AdjustmentReason = request.AdjustmentReason.Trim(),
                    Concept = string.IsNullOrWhiteSpace(request.Concept)
                        ? $"Rectificación sobre {baseEntry.RevenueCode}: {baseEntry.Concept}"
                        : request.Concept.Trim(),
                    Amount = roundedAdj,
                    Currency = baseEntry.Currency,
                    EconomicStatus = RevenueEconomicStatuses.CountsAsBilled(baseEntry.EconomicStatus)
                        ? RevenueEconomicStatuses.Facturado
                        : RevenueEconomicStatuses.Registrado,
                    EffectiveDateUtc = normalizedEffectiveUtc,
                    DocumentReference = string.IsNullOrWhiteSpace(request.DocumentReference) ? null : request.DocumentReference.Trim(),
                    CollectedAmount = 0m,
                    ExchangeRate = validatedFx.NormalizedRate,
                    ExchangeRateDateUtc = validatedFx.NormalizedDateUtc,
                    ExchangeRateSource = validatedFx.NormalizedSource,
                    Observations = request.AdjustmentReason.Trim(),
                    IsSyntheticData = baseEntry.IsSyntheticData,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.ServiceRevenueEntries.Add(adj);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var details =
                    $"Rectificación auditada {nextCode} aplicada a {baseEntry.RevenueCode} en servicio {baseEntry.Service?.ServiceCode}: " +
                    $"{baseEntry.Currency} {roundedAdj:N2}. Motivo: {adj.AdjustmentReason}.";
                return (adj.Id, nextCode, details);
            },
            AuditModule,
            AuditEntities.ServiceRevenueEntry,
            "RectificarIngresoServicio",
            isSyntheticData: baseEntry.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await LoadRevenueEntryDtoAsync(adjId, cancellationToken);
    }

    public async Task<ErpCostEntryDto> RegisterCostAsync(
        CreateServiceCostRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var service = await _dbContext.Services
            .Include(s => s.Client)
            .Include(s => s.Contract)
            .Include(s => s.ServiceCatalogItem)
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe el servicio con Id #{request.ServiceId}.");

        JobPosition? linkedVacancy = null;
        if (request.JobPositionId.HasValue && request.JobPositionId.Value > 0)
        {
            linkedVacancy = await _dbContext.JobPositions
                .FirstOrDefaultAsync(j => j.Id == request.JobPositionId.Value, cancellationToken)
                ?? throw new DomainNotFoundException($"No existe la vacante con Id #{request.JobPositionId.Value}.");
        }

        try
        {
            DomainWorkflowRules.ValidateErpServiceChain(service, request.ClientId, request.ContractId, linkedVacancy);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var normalizedCurrency = request.Currency.Trim().ToUpperInvariant();
        var trimmedNature = request.CostNature.Trim();
        var trimmedCategory = request.CostCategory.Trim();

        DateTime normalizedEffectiveUtc;
        (decimal NormalizedAmount, decimal? NormalizedHours, decimal? NormalizedHourlyRate) validatedCost;
        (decimal? NormalizedRate, DateTime? NormalizedDateUtc, string? NormalizedSource) validatedFx;

        try
        {
            normalizedEffectiveUtc = DomainWorkflowRules.ValidateEffectiveFinancialDate(
                request.EffectiveDateUtc,
                service.Contract!,
                allowFutureEstimatedDate: trimmedNature == CostNatures.Estimado);

            validatedCost = DomainWorkflowRules.ValidateCostRegistrationValues(
                request.Amount,
                normalizedCurrency,
                trimmedNature,
                trimmedCategory,
                request.HoursWorked,
                request.HourlyRate,
                request.Concept);

            validatedFx = DomainWorkflowRules.ValidateExchangeRateMetadata(
                request.ExchangeRate,
                request.ExchangeRateDateUtc,
                request.ExchangeRateSource);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var trimmedConcept = request.Concept.Trim();
        var trimmedDocRef = string.IsNullOrWhiteSpace(request.DocumentReference) ? null : request.DocumentReference.Trim();

        if (!string.IsNullOrWhiteSpace(trimmedDocRef))
        {
            var duplicateDoc = await _dbContext.ServiceCostEntries
                .AnyAsync(c =>
                    c.ServiceId == service.Id &&
                    c.EntryType == ErpEntryTypes.Registro &&
                    c.CostNature == trimmedNature &&
                    c.DocumentReference != null &&
                    c.DocumentReference.ToLower() == trimmedDocRef.ToLower(),
                    cancellationToken);

            if (duplicateDoc)
            {
                throw new DomainConflictException(
                    $"Ya existe un costo ({trimmedNature}) en '{service.ServiceCode}' con la referencia documental '{trimmedDocRef}'.");
            }
        }

        var effectiveDayStart = normalizedEffectiveUtc.Date;
        var effectiveDayEnd = effectiveDayStart.AddDays(1);
        var duplicateCost = await _dbContext.ServiceCostEntries
            .AnyAsync(c =>
                c.ServiceId == service.Id &&
                c.EntryType == ErpEntryTypes.Registro &&
                c.CostNature == trimmedNature &&
                c.CostCategory == trimmedCategory &&
                c.Currency == normalizedCurrency &&
                c.Amount == validatedCost.NormalizedAmount &&
                c.Concept.ToLower() == trimmedConcept.ToLower() &&
                c.EffectiveDateUtc >= effectiveDayStart &&
                c.EffectiveDateUtc < effectiveDayEnd,
                cancellationToken);

        if (duplicateCost)
        {
            throw new DomainConflictException(
                $"Prevención de duplicado: ya existe un costo ({trimmedNature}) idéntico en '{service.ServiceCode}' con la misma categoría, concepto, importe, moneda y fecha.");
        }

        var (resolvedMemberId, resolvedRecorderName) = await ResolveRecorderAsync(
            request.ResponsibleTeamMemberId,
            request.RecordedByName,
            cancellationToken);

        var isSynthetic = request.IsSyntheticData || service.IsSyntheticData;

        var createdId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextCostCodeAsync(cancellationToken);
                var entry = new ServiceCostEntry
                {
                    CostCode = nextCode,
                    ClientId = service.ClientId,
                    ContractId = service.ContractId,
                    ServiceId = service.Id,
                    JobPositionId = linkedVacancy?.Id,
                    ResponsibleTeamMemberId = resolvedMemberId,
                    RecordedByName = resolvedRecorderName,
                    CostNature = trimmedNature,
                    EntryType = ErpEntryTypes.Registro,
                    CostCategory = trimmedCategory,
                    Concept = trimmedConcept,
                    HoursWorked = validatedCost.NormalizedHours,
                    HourlyRate = validatedCost.NormalizedHourlyRate,
                    Amount = validatedCost.NormalizedAmount,
                    Currency = normalizedCurrency,
                    EffectiveDateUtc = normalizedEffectiveUtc,
                    DocumentReference = trimmedDocRef,
                    ExchangeRate = validatedFx.NormalizedRate,
                    ExchangeRateDateUtc = validatedFx.NormalizedDateUtc,
                    ExchangeRateSource = validatedFx.NormalizedSource,
                    Observations = string.IsNullOrWhiteSpace(request.Observations) ? null : request.Observations.Trim(),
                    IsSyntheticData = isSynthetic,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.ServiceCostEntries.Add(entry);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var detailMsg =
                    $"Costo {trimmedNature} {nextCode} registrado en servicio {service.ServiceCode}: " +
                    $"{normalizedCurrency} {validatedCost.NormalizedAmount:N2} [{CostCategories.GetDisplayName(trimmedCategory)}] — {trimmedConcept}. Responsable: {resolvedRecorderName}.";
                return (entry.Id, nextCode, detailMsg);
            },
            AuditModule,
            AuditEntities.ServiceCostEntry,
            trimmedNature == CostNatures.Estimado ? "RegistrarCostoEstimadoServicio" : "RegistrarCostoRealServicio",
            isSyntheticData: isSynthetic,
            cancellationToken: cancellationToken);

        return await LoadCostEntryDtoAsync(createdId, cancellationToken);
    }

    public async Task<ErpCostEntryDto> RectifyCostAsync(
        long costId,
        RectifyServiceCostRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var baseCost = await _dbContext.ServiceCostEntries
            .Include(c => c.Service)
            .Include(c => c.Contract)
            .Include(c => c.Adjustments)
            .FirstOrDefaultAsync(c => c.Id == costId, cancellationToken)
            ?? throw new DomainNotFoundException($"No existe el registro de costo base con Id #{costId}.");

        if (baseCost.EntryType != ErpEntryTypes.Registro)
        {
            throw new DomainValidationException("Únicamente se pueden emitir rectificaciones sobre registros principales de costo.");
        }

        var roundedAdj = decimal.Round(request.AdjustmentAmount, 2, MidpointRounding.AwayFromZero);
        if (roundedAdj == 0m)
        {
            throw new DomainValidationException("El monto del ajuste rectificativo de costo no puede ser cero.");
        }

        if (string.IsNullOrWhiteSpace(request.AdjustmentReason) || request.AdjustmentReason.Trim().Length < 10)
        {
            throw new DomainValidationException(
                "Es obligatorio documentar el motivo formal de rectificación de costo (mínimo 10 caracteres).");
        }

        var existingAdjSum = baseCost.Adjustments.Sum(a => a.Amount);
        var resultingNet = decimal.Round(baseCost.Amount + existingAdjSum + roundedAdj, 2, MidpointRounding.AwayFromZero);
        if (resultingNet < 0m)
        {
            throw new DomainValidationException(
                $"El ajuste dejaría el costo neto de '{baseCost.CostCode}' en valor negativo ({baseCost.Currency} {resultingNet:N2}).");
        }

        DateTime normalizedEffectiveUtc;
        (decimal? NormalizedRate, DateTime? NormalizedDateUtc, string? NormalizedSource) validatedFx;
        try
        {
            normalizedEffectiveUtc = DomainWorkflowRules.ValidateEffectiveFinancialDate(
                request.EffectiveDateUtc,
                baseCost.Contract!,
                allowFutureEstimatedDate: baseCost.CostNature == CostNatures.Estimado);

            validatedFx = DomainWorkflowRules.ValidateExchangeRateMetadata(
                request.ExchangeRate ?? baseCost.ExchangeRate,
                request.ExchangeRateDateUtc ?? baseCost.ExchangeRateDateUtc,
                request.ExchangeRateSource ?? baseCost.ExchangeRateSource);
        }
        catch (InvalidOperationException ex)
        {
            throw new DomainValidationException(ex.Message);
        }

        var (resolvedMemberId, resolvedRecorderName) = await ResolveRecorderAsync(
            request.ResponsibleTeamMemberId,
            request.RecordedByName,
            cancellationToken);

        var adjId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextCostCodeAsync(cancellationToken);
                var adj = new ServiceCostEntry
                {
                    CostCode = nextCode,
                    ClientId = baseCost.ClientId,
                    ContractId = baseCost.ContractId,
                    ServiceId = baseCost.ServiceId,
                    JobPositionId = baseCost.JobPositionId,
                    ResponsibleTeamMemberId = resolvedMemberId,
                    RecordedByName = resolvedRecorderName,
                    CostNature = baseCost.CostNature,
                    EntryType = ErpEntryTypes.AjusteRectificativo,
                    AdjustmentOfCostEntryId = baseCost.Id,
                    AdjustmentReason = request.AdjustmentReason.Trim(),
                    CostCategory = baseCost.CostCategory,
                    Concept = string.IsNullOrWhiteSpace(request.Concept)
                        ? $"Rectificación sobre {baseCost.CostCode}: {baseCost.Concept}"
                        : request.Concept.Trim(),
                    Amount = roundedAdj,
                    Currency = baseCost.Currency,
                    EffectiveDateUtc = normalizedEffectiveUtc,
                    DocumentReference = string.IsNullOrWhiteSpace(request.DocumentReference) ? null : request.DocumentReference.Trim(),
                    ExchangeRate = validatedFx.NormalizedRate,
                    ExchangeRateDateUtc = validatedFx.NormalizedDateUtc,
                    ExchangeRateSource = validatedFx.NormalizedSource,
                    Observations = request.AdjustmentReason.Trim(),
                    IsSyntheticData = baseCost.IsSyntheticData,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.ServiceCostEntries.Add(adj);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var details =
                    $"Rectificación de costo {nextCode} aplicada a {baseCost.CostCode} ({baseCost.CostNature}) en servicio {baseCost.Service?.ServiceCode}: " +
                    $"{baseCost.Currency} {roundedAdj:N2}. Motivo: {adj.AdjustmentReason}.";
                return (adj.Id, nextCode, details);
            },
            AuditModule,
            AuditEntities.ServiceCostEntry,
            "RectificarCostoServicio",
            isSyntheticData: baseCost.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await LoadCostEntryDtoAsync(adjId, cancellationToken);
    }

    // =========================================================================
    // MÉTODOS PRIVADOS DE AGREGACIÓN ECONÓMICA Y MAPEO
    // =========================================================================

    private static ErpCurrencyFinancialSummaryDto BuildCurrencySummary(
        string currency,
        IReadOnlyList<Contract> acceptedContracts,
        IReadOnlyList<ServiceRevenueEntry> revenues,
        IReadOnlyList<ServiceCostEntry> costs)
    {
        var currContracts = acceptedContracts.Where(c => c.Currency == currency).ToList();
        var contractedVal = decimal.Round(currContracts.Sum(c => c.AgreedAmount), 2, MidpointRounding.AwayFromZero);

        var currRevs = revenues
            .Where(r => r.Currency == currency && r.EconomicStatus != RevenueEconomicStatuses.Anulado)
            .ToList();

        var recognizedRev = decimal.Round(currRevs.Sum(r => r.Amount), 2, MidpointRounding.AwayFromZero);
        var billedRev = decimal.Round(
            currRevs.Where(r => RevenueEconomicStatuses.CountsAsBilled(r.EconomicStatus)).Sum(r => r.Amount),
            2,
            MidpointRounding.AwayFromZero);
        var collectedRev = decimal.Round(currRevs.Sum(r => r.CollectedAmount), 2, MidpointRounding.AwayFromZero);
        var pendingToCollect = Math.Max(0m, decimal.Round(recognizedRev - collectedRev, 2, MidpointRounding.AwayFromZero));
        var billedPending = Math.Max(0m, decimal.Round(billedRev - collectedRev, 2, MidpointRounding.AwayFromZero));

        var currEstCosts = costs.Where(c => c.Currency == currency && c.CostNature == CostNatures.Estimado).ToList();
        var currRealCosts = costs.Where(c => c.Currency == currency && c.CostNature == CostNatures.Real).ToList();

        var estCostsSum = decimal.Round(currEstCosts.Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);
        var realCostsSum = decimal.Round(currRealCosts.Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);

        var hasEstCosts = currEstCosts.Count > 0;
        var estCalc = DomainWorkflowRules.ComputeFinancialMargin(contractedVal, estCostsSum);
        var realCalc = DomainWorkflowRules.ComputeFinancialMargin(recognizedRev, realCostsSum);

        return new ErpCurrencyFinancialSummaryDto
        {
            Currency = currency,
            AcceptedContractsCount = currContracts.Count,
            ContractedValue = contractedVal,
            RevenueEntriesCount = currRevs.Count,
            RecognizedRevenue = recognizedRev,
            BilledRevenue = billedRev,
            CollectedRevenue = collectedRev,
            PendingToCollectRevenue = pendingToCollect,
            BilledPendingCollectionRevenue = billedPending,
            EstimatedCostEntriesCount = currEstCosts.Count,
            EstimatedCosts = estCostsSum,
            RealCostEntriesCount = currRealCosts.Count,
            RealCosts = realCostsSum,
            EstimatedResult = estCalc.NetResult,
            EstimatedMarginPercent = hasEstCosts ? estCalc.MarginPercentage : null,
            HasSufficientDataForEstimatedMargin = hasEstCosts && estCalc.HasSufficientDataForMargin,
            RealizedResult = realCalc.NetResult,
            RealizedMarginPercent = realCalc.MarginPercentage,
            HasSufficientDataForRealizedMargin = realCalc.HasSufficientDataForMargin
        };
    }

    private static ErpServiceEconomicRowDto BuildServiceEconomicRow(
        Service service,
        IReadOnlyList<ServiceRevenueEntry> serviceRevenues,
        IReadOnlyList<ServiceCostEntry> serviceCosts,
        IReadOnlyDictionary<long, TeamMember> teamLookup)
    {
        var (respId, respName, cleanDesc) = ResolveServiceResponsible(service, teamLookup);
        var contractCurr = service.Contract?.Currency ?? CurrencyCodes.CRC;
        var contractAgreed = decimal.Round(service.Contract?.AgreedAmount ?? 0m, 2, MidpointRounding.AwayFromZero);
        var isContractAccepted = service.Contract?.IsAccepted == true && service.Contract.Status == ContractStatuses.Aceptado;

        var activeRevs = serviceRevenues
            .Where(r => r.EconomicStatus != RevenueEconomicStatuses.Anulado)
            .ToList();

        var revCrc = decimal.Round(activeRevs.Where(r => r.Currency == CurrencyCodes.CRC).Sum(r => r.Amount), 2, MidpointRounding.AwayFromZero);
        var colCrc = decimal.Round(activeRevs.Where(r => r.Currency == CurrencyCodes.CRC).Sum(r => r.CollectedAmount), 2, MidpointRounding.AwayFromZero);
        var estCostCrc = decimal.Round(serviceCosts.Where(c => c.Currency == CurrencyCodes.CRC && c.CostNature == CostNatures.Estimado).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);
        var realCostCrc = decimal.Round(serviceCosts.Where(c => c.Currency == CurrencyCodes.CRC && c.CostNature == CostNatures.Real).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);

        var revUsd = decimal.Round(activeRevs.Where(r => r.Currency == CurrencyCodes.USD).Sum(r => r.Amount), 2, MidpointRounding.AwayFromZero);
        var colUsd = decimal.Round(activeRevs.Where(r => r.Currency == CurrencyCodes.USD).Sum(r => r.CollectedAmount), 2, MidpointRounding.AwayFromZero);
        var estCostUsd = decimal.Round(serviceCosts.Where(c => c.Currency == CurrencyCodes.USD && c.CostNature == CostNatures.Estimado).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);
        var realCostUsd = decimal.Round(serviceCosts.Where(c => c.Currency == CurrencyCodes.USD && c.CostNature == CostNatures.Real).Sum(c => c.Amount), 2, MidpointRounding.AwayFromZero);

        // Evaluar comparabilidad en la moneda del contrato sin inventar jamás tipos de cambio
        var crossRevsWithoutRate = activeRevs.Any(r => r.Currency != contractCurr && !r.ExchangeRate.HasValue);
        var crossCostsWithoutRate = serviceCosts.Any(c => c.Currency != contractCurr && !c.ExchangeRate.HasValue);
        var isComparable = !crossRevsWithoutRate && !crossCostsWithoutRate;
        var usesFx = activeRevs.Any(r => r.Currency != contractCurr && r.ExchangeRate.HasValue) ||
                     serviceCosts.Any(c => c.Currency != contractCurr && c.ExchangeRate.HasValue);

        string? fxNotes = null;
        string? uncomparableReason = null;
        decimal? compRev = null;
        decimal? compCol = null;
        decimal? compPending = null;
        decimal? compEstCost = null;
        decimal? compRealCost = null;
        decimal? estResult = null;
        decimal? estMarginPct = null;
        bool hasEstMargin = false;
        decimal? realResult = null;
        decimal? realMarginPct = null;
        bool hasRealMargin = false;
        bool hasCostOverrun = false;

        if (!isComparable)
        {
            uncomparableReason =
                $"Existen movimientos en moneda distinta a la del contrato ({contractCurr}) sin tipo de cambio explícito documentado. Los importes se muestran separados por moneda.";
        }
        else
        {
            compRev = decimal.Round(activeRevs.Sum(r =>
                r.Currency == contractCurr
                    ? r.Amount
                    : DomainWorkflowRules.ConvertBetweenCrcAndUsd(r.Amount, r.Currency, contractCurr, r.ExchangeRate!.Value)),
                2, MidpointRounding.AwayFromZero);

            compCol = decimal.Round(activeRevs.Sum(r =>
                r.Currency == contractCurr
                    ? r.CollectedAmount
                    : DomainWorkflowRules.ConvertBetweenCrcAndUsd(r.CollectedAmount, r.Currency, contractCurr, r.ExchangeRate!.Value)),
                2, MidpointRounding.AwayFromZero);

            compPending = Math.Max(0m, decimal.Round(compRev.Value - compCol.Value, 2, MidpointRounding.AwayFromZero));

            compEstCost = decimal.Round(serviceCosts
                .Where(c => c.CostNature == CostNatures.Estimado)
                .Sum(c => c.Currency == contractCurr
                    ? c.Amount
                    : DomainWorkflowRules.ConvertBetweenCrcAndUsd(c.Amount, c.Currency, contractCurr, c.ExchangeRate!.Value)),
                2, MidpointRounding.AwayFromZero);

            compRealCost = decimal.Round(serviceCosts
                .Where(c => c.CostNature == CostNatures.Real)
                .Sum(c => c.Currency == contractCurr
                    ? c.Amount
                    : DomainWorkflowRules.ConvertBetweenCrcAndUsd(c.Amount, c.Currency, contractCurr, c.ExchangeRate!.Value)),
                2, MidpointRounding.AwayFromZero);

            var hasSvcEstCosts = serviceCosts.Any(c => c.CostNature == CostNatures.Estimado);
            var estCalc = DomainWorkflowRules.ComputeFinancialMargin(isContractAccepted ? contractAgreed : 0m, compEstCost.Value);
            estResult = hasSvcEstCosts ? estCalc.NetResult : null;
            estMarginPct = hasSvcEstCosts ? estCalc.MarginPercentage : null;
            hasEstMargin = hasSvcEstCosts && estCalc.HasSufficientDataForMargin;

            var realCalc = DomainWorkflowRules.ComputeFinancialMargin(compRev.Value, compRealCost.Value);
            realResult = realCalc.NetResult;
            realMarginPct = realCalc.MarginPercentage;
            hasRealMargin = realCalc.HasSufficientDataForMargin;

            hasCostOverrun = compEstCost.Value > 0m && compRealCost.Value > compEstCost.Value;

            if (usesFx)
            {
                var sources = activeRevs.Where(r => r.Currency != contractCurr && r.ExchangeRate.HasValue)
                    .Select(r => $"{r.ExchangeRate:N2} ({r.ExchangeRateSource})")
                    .Concat(serviceCosts.Where(c => c.Currency != contractCurr && c.ExchangeRate.HasValue)
                        .Select(c => $"{c.ExchangeRate:N2} ({c.ExchangeRateSource})"))
                    .Distinct();
                fxNotes = $"Conversión explícita documentada a {contractCurr} aplicando TC CRC/USD: {string.Join("; ", sources)}.";
            }
        }

        var (profCode, profLabel) = DetermineProfitabilityStatus(
            activeRevs.Count,
            serviceCosts.Count,
            isComparable,
            compRev,
            compRealCost,
            realResult,
            hasCostOverrun);

        return new ErpServiceEconomicRowDto
        {
            ServiceId = service.Id,
            ServiceCode = service.ServiceCode,
            ServiceDescription = cleanDesc,
            ServiceStatus = service.Status,
            ServiceStatusDisplayName = GetServiceStatusDisplayName(service.Status),
            ClientId = service.ClientId,
            ClientCode = service.Client?.ClientCode ?? string.Empty,
            ClientName = service.Client?.Name ?? string.Empty,
            OpportunityId = service.OpportunityId,
            OpportunityCode = service.Opportunity?.OpportunityCode ?? string.Empty,
            ContractId = service.ContractId,
            ContractNumber = service.Contract?.ContractNumber ?? string.Empty,
            ContractTitle = service.Contract?.Title ?? string.Empty,
            FeeType = service.Contract?.FeeType ?? string.Empty,
            ContractAgreedAmount = contractAgreed,
            ContractCurrency = contractCurr,
            IsContractAccepted = isContractAccepted,
            CatalogCode = service.ServiceCatalogItem?.Code ?? string.Empty,
            CatalogName = service.ServiceCatalogItem?.Name ?? string.Empty,
            ResponsibleTeamMemberId = respId,
            ResponsibleName = respName,
            LinkedVacanciesCount = service.JobPositions.Count,
            RevenueEntriesCount = activeRevs.Count,
            CostEntriesCount = serviceCosts.Count,
            RecognizedRevenueCrc = revCrc,
            CollectedRevenueCrc = colCrc,
            PendingCollectionCrc = Math.Max(0m, decimal.Round(revCrc - colCrc, 2, MidpointRounding.AwayFromZero)),
            EstimatedCostsCrc = estCostCrc,
            RealCostsCrc = realCostCrc,
            RecognizedRevenueUsd = revUsd,
            CollectedRevenueUsd = colUsd,
            PendingCollectionUsd = Math.Max(0m, decimal.Round(revUsd - colUsd, 2, MidpointRounding.AwayFromZero)),
            EstimatedCostsUsd = estCostUsd,
            RealCostsUsd = realCostUsd,
            IsComparableInContractCurrency = isComparable,
            UsesExplicitExchangeRateConversion = usesFx,
            ExchangeRateNotes = fxNotes,
            MarginUnavailableReason = uncomparableReason ?? (compRev == 0m ? "Sin ingresos reconocidos aún para calcular margen realizado." : null),
            ComparableRecognizedRevenue = compRev,
            ComparableCollectedRevenue = compCol,
            ComparablePendingCollection = compPending,
            ComparableEstimatedCosts = compEstCost,
            ComparableRealCosts = compRealCost,
            EstimatedResult = estResult,
            EstimatedMarginPercent = estMarginPct,
            HasSufficientDataForEstimatedMargin = hasEstMargin,
            RealizedResult = realResult,
            RealizedMarginPercent = realMarginPct,
            HasSufficientDataForRealizedMargin = hasRealMargin,
            HasCostOverrunVsEstimate = hasCostOverrun,
            ProfitabilityStatusCode = profCode,
            ProfitabilityStatusLabel = profLabel,
            StartDateNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(service.StartDateUtc),
            IsSyntheticData = service.IsSyntheticData
        };
    }

    private static (string Code, string Label) DetermineProfitabilityStatus(
        int activeRevCount,
        int costCount,
        bool isComparable,
        decimal? compRev,
        decimal? compRealCost,
        decimal? realResult,
        bool hasCostOverrun)
    {
        if (activeRevCount == 0 && costCount == 0)
            return ("SinMovimientos", "Sin movimientos económicos");

        if (!isComparable)
            return ("MonedaMixtaSinTipoCambio", "Monedas mixtas sin TC explícito");

        if ((compRev ?? 0m) <= 0m && (compRealCost ?? 0m) > 0m)
            return ("SoloCostosSinIngreso", "Costos incurridos sin ingreso reconocido");

        if ((compRev ?? 0m) <= 0m && (compRealCost ?? 0m) == 0m)
            return ("SoloPresupuesto", "Solo estimación presupuestaria");

        if ((realResult ?? 0m) < 0m)
            return ("EnPerdida", "En pérdida realizada");

        if (hasCostOverrun)
            return ("DesviacionCostoEstimado", "Rentable con sobrecosto frente a estimación");

        if ((realResult ?? 0m) == 0m)
            return ("EnPuntoEquilibrio", "En punto de equilibrio");

        return ("Rentable", "Rentable (Margen positivo)");
    }

    private async Task<ErpExecutiveIndicatorsDto> BuildExecutiveIndicatorsAsync(
        IReadOnlyList<Contract> allAcceptedContracts,
        IReadOnlyList<Service> allServices,
        IReadOnlyList<ServiceRevenueEntry> allRevenues,
        IReadOnlyList<ServiceCostEntry> allCosts,
        CancellationToken cancellationToken)
    {
        var opportunities = await _dbContext.CommercialOpportunities
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var openVacanciesCount = await _dbContext.JobPositions
            .AsNoTracking()
            .CountAsync(j => j.Status == JobPositionStatuses.Activa || j.Status == JobPositionStatuses.EnEvaluacion, cancellationToken);

        var activeAppsCount = await _dbContext.JobApplications
            .AsNoTracking()
            .CountAsync(a => a.Status != JobApplicationStatuses.Contratado && a.Status != JobApplicationStatuses.Descartado, cancellationToken);

        var hiredAppsCount = await _dbContext.JobApplications
            .AsNoTracking()
            .CountAsync(a => a.Status == JobApplicationStatuses.Contratado, cancellationToken);

        var openOpps = opportunities.Where(o => o.Status == OpportunityStatuses.Abierta).ToList();
        var wonOppsCount = opportunities.Count(o => o.Status == OpportunityStatuses.Ganada);

        var weightedCrc = decimal.Round(
            openOpps.Where(o => o.Currency == CurrencyCodes.CRC).Sum(o => o.GetWeightedForecast().Amount),
            2, MidpointRounding.AwayFromZero);
        var weightedUsd = decimal.Round(
            openOpps.Where(o => o.Currency == CurrencyCodes.USD).Sum(o => o.GetWeightedForecast().Amount),
            2, MidpointRounding.AwayFromZero);

        var globalCrc = BuildCurrencySummary(CurrencyCodes.CRC, allAcceptedContracts, allRevenues, allCosts);
        var globalUsd = BuildCurrencySummary(CurrencyCodes.USD, allAcceptedContracts, allRevenues, allCosts);

        var activeServicesCount = allServices.Count(s =>
            s.Status == ServiceStatuses.Activo || s.Status == ServiceStatuses.EnEjecucion);

        var decisionsOverview = await _clientDecisionService.GetClientDecisionsAsync(
            dueSoonHours: AcademicBpmBenchmarks.DefaultDueSoonThresholdHours,
            page: 1,
            pageSize: 1,
            cancellationToken: cancellationToken);

        var bpmSummary = decisionsOverview.Summary;
        var observedBpm = decisionsOverview.BpmComparison.ObservedAgileTalent360;

        var anomalousInterviewsCount = await _dbContext.Interviews
            .AsNoTracking()
            .Where(i => i.Status == InterviewStatuses.Completada && i.CompletedAtUtc != null)
            .ToListAsync(cancellationToken);

        var intAnomalies = anomalousInterviewsCount.Count(i =>
            DomainWorkflowRules.EvaluateInterviewTemporalCoherence(i).IsExcludedFromBpmMetrics);

        var totalExcludedAnomalies = intAnomalies + bpmSummary.TemporalAnomaliesExcludedCount;

        decimal? observedAvgWaitMinutes = bpmSummary.AverageValidResponseMinutes.HasValue
            ? decimal.Round((decimal)bpmSummary.AverageValidResponseMinutes.Value, 2, MidpointRounding.AwayFromZero)
            : null;

        return new ErpExecutiveIndicatorsDto
        {
            OpenOpportunitiesCount = openOpps.Count,
            WonOpportunitiesCount = wonOppsCount,
            WeightedPipelineCrc = weightedCrc,
            WeightedPipelineUsd = weightedUsd,
            AcceptedContractsCount = allAcceptedContracts.Count,

            ActiveServicesCount = activeServicesCount,
            OpenVacanciesCount = openVacanciesCount,
            ActiveApplicationsCount = activeAppsCount,
            HiredApplicationsCount = hiredAppsCount,

            ContractedValueCrc = globalCrc.ContractedValue,
            ContractedValueUsd = globalUsd.ContractedValue,
            RecognizedRevenueCrc = globalCrc.RecognizedRevenue,
            RecognizedRevenueUsd = globalUsd.RecognizedRevenue,
            RealCostsCrc = globalCrc.RealCosts,
            RealCostsUsd = globalUsd.RealCosts,
            RealizedResultCrc = globalCrc.RealizedResult,
            RealizedResultUsd = globalUsd.RealizedResult,
            RealizedMarginPercentCrc = globalCrc.RealizedMarginPercent,
            RealizedMarginPercentUsd = globalUsd.RealizedMarginPercent,

            PendingClientDecisionsCount = bpmSummary.PendingDecisionsCount,
            OverdueClientDecisionsCount = bpmSummary.OverdueDecisionsCount,
            ObservedAvgClientDecisionWaitMinutes = observedAvgWaitMinutes,
            ValidClientDecisionBpmSamplesCount = observedBpm.ValidRespondedCasesCount,
            ExcludedTemporalAnomaliesCount = totalExcludedAnomalies,
            AcademicBizagiTargetMinutes = AcademicBpmBenchmarks.ToBeEstimatedMinutes,

            GovernanceProposals = new[]
            {
                new ErpIndicatorGovernanceProposalItemDto
                {
                    Family = "Operativo",
                    IndicatorName = "Procesos / Servicios activos",
                    CurrentDashboardState = "Hardcodeado en Inicio ('12')",
                    RealPostgreSqlSource = "COUNT(services WHERE Status IN ('Activo', 'EnEjecucion'))",
                    CurrentObservedValue = $"{activeServicesCount} servicio(s)",
                    TargetDestination = "Inicio y Metabase",
                    Bti29SafetyNote = "Lectura pura; no modifica vacantes ni postulaciones BTI29."
                },
                new ErpIndicatorGovernanceProposalItemDto
                {
                    Family = "Operativo",
                    IndicatorName = "Vacantes abiertas y en evaluación",
                    CurrentDashboardState = "Hardcodeado en Inicio ('18')",
                    RealPostgreSqlSource = "COUNT(job_positions WHERE Status IN ('Activa', 'EnEvaluacion'))",
                    CurrentObservedValue = $"{openVacanciesCount} vacante(s)",
                    TargetDestination = "Inicio y Metabase",
                    Bti29SafetyNote = "Compatible 100 % con los reportes actuales de BTI29."
                },
                new ErpIndicatorGovernanceProposalItemDto
                {
                    Family = "Operativo",
                    IndicatorName = "Postulaciones activas en embudo",
                    CurrentDashboardState = "Hardcodeado en Inicio ('48')",
                    RealPostgreSqlSource = "COUNT(job_applications WHERE Status NOT IN ('Contratado', 'Descartado'))",
                    CurrentObservedValue = $"{activeAppsCount} postulación(es)",
                    TargetDestination = "Inicio y Metabase",
                    Bti29SafetyNote = "Respeta las 15 postulaciones base BTI29 sin alteración."
                },
                new ErpIndicatorGovernanceProposalItemDto
                {
                    Family = "BPM",
                    IndicatorName = "Cumplimiento de plazos y espera de decisión del cliente",
                    CurrentDashboardState = "Hardcodeado en Inicio ('92%')",
                    RealPostgreSqlSource = "client_decisions + interviews (excluyendo anomalías históricas como INT-0003)",
                    CurrentObservedValue = observedAvgWaitMinutes.HasValue
                        ? $"{observedAvgWaitMinutes.Value:N0} min prom. ({bpmSummary.OverdueDecisionsCount} vencida(s))"
                        : $"Sin datos suficientes ({bpmSummary.OverdueDecisionsCount} vencida(s))",
                    TargetDestination = "Inicio y Metabase",
                    Bti29SafetyNote = "Separa estrictamente datos operativos frente al objetivo académico Bizagi (3.315 min)."
                },
                new ErpIndicatorGovernanceProposalItemDto
                {
                    Family = "Comercial",
                    IndicatorName = "Valor contratado aceptado por moneda",
                    CurrentDashboardState = "No expuesto aún en Inicio",
                    RealPostgreSqlSource = "SUM(contracts.AgreedAmount) GROUP BY Currency WHERE IsAccepted = TRUE",
                    CurrentObservedValue = $"CRC {globalCrc.ContractedValue:N2} | USD {globalUsd.ContractedValue:N2}",
                    TargetDestination = "Metabase (Tablero Ejecutivo Fase 3) e Inicio",
                    Bti29SafetyNote = "Conserva separación estricta CRC vs. USD sin conversiones implícitas."
                },
                new ErpIndicatorGovernanceProposalItemDto
                {
                    Family = "Económico",
                    IndicatorName = "Resultado y margen realizado por moneda",
                    CurrentDashboardState = "Nuevo en Bloque 5 (Operación ERP)",
                    RealPostgreSqlSource = "service_revenue_entries (no anulados) − service_cost_entries (CostNature = 'Real')",
                    CurrentObservedValue = $"CRC {globalCrc.RealizedResult:N2} ({(globalCrc.RealizedMarginPercent.HasValue ? $"{globalCrc.RealizedMarginPercent.Value:N2}%" : "Sin datos suficientes")}) | USD {globalUsd.RealizedResult:N2}",
                    TargetDestination = "Metabase (rol solo lectura metabase_reader)",
                    Bti29SafetyNote = "Tablas aditivas nuevas con permiso SELECT automático para metabase_reader; reportes BTI29 intactos."
                }
            }
        };
    }

    private static (long? ResponsibleTeamMemberId, string ResponsibleName, string CleanDescription) ResolveServiceResponsible(
        Service service,
        IReadOnlyDictionary<long, TeamMember> teamLookup)
    {
        var meta = ServiceManagementService.ParseOperationalMetadata(service);
        var resolvedId = meta.ResponsibleTeamMemberId
            ?? service.Opportunity?.ResponsibleTeamMemberId
            ?? service.JobPositions.FirstOrDefault()?.ResponsibleTeamMemberId;

        TeamMember? tm = null;
        if (resolvedId.HasValue)
        {
            teamLookup.TryGetValue(resolvedId.Value, out tm);
        }

        var resolvedName = meta.ResponsibleName
            ?? tm?.FullName
            ?? service.Opportunity?.ResponsibleName
            ?? service.JobPositions.FirstOrDefault()?.ResponsibleName
            ?? "Equipo de Operaciones";

        return (resolvedId, resolvedName, meta.CleanDescription);
    }

    private async Task<(long? TeamMemberId, string RecorderName)> ResolveRecorderAsync(
        long? requestedMemberId,
        string? requestedName,
        CancellationToken cancellationToken)
    {
        if (requestedMemberId.HasValue && requestedMemberId.Value > 0)
        {
            var member = await _dbContext.TeamMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == requestedMemberId.Value && t.IsActive, cancellationToken)
                ?? throw new DomainNotFoundException($"No existe un responsable activo con Id #{requestedMemberId.Value}.");

            return (member.Id, member.FullName);
        }

        if (!string.IsNullOrWhiteSpace(requestedName))
        {
            return (null, requestedName.Trim());
        }

        var actor = _actorResolver.ResolveCurrentActor();
        return (null, actor.ActorIdentifier);
    }

    private async Task<string> GenerateNextRevenueCodeAsync(CancellationToken cancellationToken)
    {
        var codes = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Select(r => r.RevenueCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in codes)
        {
            var m = TrailingDigitsRegex().Match(code);
            if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n > maxSeq)
                maxSeq = n;
        }

        return $"ING-2026-{maxSeq + 1:D4}";
    }

    private async Task<string> GenerateNextCostCodeAsync(CancellationToken cancellationToken)
    {
        var codes = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Select(c => c.CostCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in codes)
        {
            var m = TrailingDigitsRegex().Match(code);
            if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n > maxSeq)
                maxSeq = n;
        }

        return $"CST-2026-{maxSeq + 1:D4}";
    }

    private async Task<ErpRevenueEntryDto> LoadRevenueEntryDtoAsync(long id, CancellationToken cancellationToken)
    {
        var entry = await _dbContext.ServiceRevenueEntries
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Contract)
            .Include(r => r.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(r => r.JobPosition)
            .Include(r => r.AdjustmentOfRevenueEntry)
            .FirstAsync(r => r.Id == id, cancellationToken);

        return MapRevenueEntryDto(entry);
    }

    private async Task<ErpCostEntryDto> LoadCostEntryDtoAsync(long id, CancellationToken cancellationToken)
    {
        var entry = await _dbContext.ServiceCostEntries
            .AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Contract)
            .Include(c => c.Service!)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(c => c.JobPosition)
            .Include(c => c.AdjustmentOfCostEntry)
            .FirstAsync(c => c.Id == id, cancellationToken);

        return MapCostEntryDto(entry);
    }

    private static ErpRevenueEntryDto MapRevenueEntryDto(ServiceRevenueEntry r)
    {
        var pending = r.EntryType == ErpEntryTypes.Registro && r.EconomicStatus != RevenueEconomicStatuses.Anulado
            ? Math.Max(0m, decimal.Round(r.Amount - r.CollectedAmount, 2, MidpointRounding.AwayFromZero))
            : 0m;

        return new ErpRevenueEntryDto
        {
            Id = r.Id,
            RevenueCode = r.RevenueCode,
            ClientId = r.ClientId,
            ClientCode = r.Client?.ClientCode ?? string.Empty,
            ClientName = r.Client?.Name ?? string.Empty,
            ContractId = r.ContractId,
            ContractNumber = r.Contract?.ContractNumber ?? string.Empty,
            ContractCurrency = r.Contract?.Currency ?? r.Currency,
            ServiceId = r.ServiceId,
            ServiceCode = r.Service?.ServiceCode ?? string.Empty,
            CatalogName = r.Service?.ServiceCatalogItem?.Name ?? string.Empty,
            JobPositionId = r.JobPositionId,
            JobCode = r.JobPosition?.JobCode,
            JobTitle = r.JobPosition?.Title,
            ResponsibleTeamMemberId = r.ResponsibleTeamMemberId,
            RecordedByName = r.RecordedByName,
            EntryType = r.EntryType,
            EntryTypeLabel = r.EntryType == ErpEntryTypes.AjusteRectificativo ? "Ajuste rectificativo" : "Registro de ingreso",
            AdjustmentOfRevenueEntryId = r.AdjustmentOfRevenueEntryId,
            AdjustmentOfRevenueCode = r.AdjustmentOfRevenueEntry?.RevenueCode,
            AdjustmentReason = r.AdjustmentReason,
            Concept = r.Concept,
            Amount = r.Amount,
            Currency = r.Currency,
            EconomicStatus = r.EconomicStatus,
            EconomicStatusLabel = GetRevenueStatusLabel(r.EconomicStatus),
            EffectiveDateUtcIso = CostaRicaTimeHelper.EnsureUtc(r.EffectiveDateUtc).ToString("o"),
            EffectiveDateNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(r.EffectiveDateUtc),
            DocumentReference = r.DocumentReference,
            BilledAtNaturalCr = r.BilledAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(r.BilledAtUtc.Value)
                : null,
            CollectedAmount = r.CollectedAmount,
            PendingAmount = pending,
            CollectedAtNaturalCr = r.CollectedAtUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(r.CollectedAtUtc.Value)
                : null,
            PaymentReference = r.PaymentReference,
            ExchangeRate = r.ExchangeRate,
            ExchangeRateDateNaturalCr = r.ExchangeRateDateUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(r.ExchangeRateDateUtc.Value)
                : null,
            ExchangeRateSource = r.ExchangeRateSource,
            Observations = r.Observations,
            IsSyntheticData = r.IsSyntheticData,
            CreatedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(r.CreatedAtUtc)
        };
    }

    private static ErpCostEntryDto MapCostEntryDto(ServiceCostEntry c)
    {
        return new ErpCostEntryDto
        {
            Id = c.Id,
            CostCode = c.CostCode,
            ClientId = c.ClientId,
            ClientCode = c.Client?.ClientCode ?? string.Empty,
            ClientName = c.Client?.Name ?? string.Empty,
            ContractId = c.ContractId,
            ContractNumber = c.Contract?.ContractNumber ?? string.Empty,
            ContractCurrency = c.Contract?.Currency ?? c.Currency,
            ServiceId = c.ServiceId,
            ServiceCode = c.Service?.ServiceCode ?? string.Empty,
            CatalogName = c.Service?.ServiceCatalogItem?.Name ?? string.Empty,
            JobPositionId = c.JobPositionId,
            JobCode = c.JobPosition?.JobCode,
            JobTitle = c.JobPosition?.Title,
            ResponsibleTeamMemberId = c.ResponsibleTeamMemberId,
            RecordedByName = c.RecordedByName,
            CostNature = c.CostNature,
            CostNatureLabel = c.CostNature == CostNatures.Estimado ? "Costo estimado" : "Costo real registrado",
            EntryType = c.EntryType,
            EntryTypeLabel = c.EntryType == ErpEntryTypes.AjusteRectificativo ? "Ajuste rectificativo" : "Registro de costo",
            AdjustmentOfCostEntryId = c.AdjustmentOfCostEntryId,
            AdjustmentOfCostCode = c.AdjustmentOfCostEntry?.CostCode,
            AdjustmentReason = c.AdjustmentReason,
            CostCategory = c.CostCategory,
            CostCategoryLabel = CostCategories.GetDisplayName(c.CostCategory),
            Concept = c.Concept,
            HoursWorked = c.HoursWorked,
            HourlyRate = c.HourlyRate,
            Amount = c.Amount,
            Currency = c.Currency,
            EffectiveDateUtcIso = CostaRicaTimeHelper.EnsureUtc(c.EffectiveDateUtc).ToString("o"),
            EffectiveDateNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(c.EffectiveDateUtc),
            DocumentReference = c.DocumentReference,
            ExchangeRate = c.ExchangeRate,
            ExchangeRateDateNaturalCr = c.ExchangeRateDateUtc.HasValue
                ? CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(c.ExchangeRateDateUtc.Value)
                : null,
            ExchangeRateSource = c.ExchangeRateSource,
            Observations = c.Observations,
            IsSyntheticData = c.IsSyntheticData,
            CreatedAtNaturalCr = CostaRicaTimeHelper.FormatCostaRicaNaturalSpanish(c.CreatedAtUtc)
        };
    }

    private static string GetRevenueStatusLabel(string status) => status switch
    {
        RevenueEconomicStatuses.Registrado => "Ingreso registrado",
        RevenueEconomicStatuses.Facturado => "Facturado",
        RevenueEconomicStatuses.ParcialmenteCobrado => "Cobro parcial",
        RevenueEconomicStatuses.Cobrado => "Cobrado",
        RevenueEconomicStatuses.Anulado => "Anulado",
        _ => status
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
}
