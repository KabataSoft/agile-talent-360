using System.Reflection;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Controllers;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Contracts;
using AgileTalent360.WebApi.DTOs.Erp;
using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.DTOs.Services;
using AgileTalent360.WebApi.DTOs.Vacancies;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AgileTalent360.Tests;

public class Block5ErpOperationsTests
{
    [Fact]
    public async Task DomainWorkflowRules_FinancialMarginsAndMultiCurrency_EnforcesPrecisionAndZeroDivisionSafety()
    {
        // Cero ingresos reconocidos => margen nulo y HasSufficientDataForMargin = false (nunca dividir por cero)
        var zeroRev = DomainWorkflowRules.ComputeFinancialMargin(0m, 125000m);
        Assert.Equal(-125000m, zeroRev.NetResult);
        Assert.Null(zeroRev.MarginPercentage);
        Assert.False(zeroRev.HasSufficientDataForMargin);

        // Cálculo exacto: Ingresos 1,850,000 - Costos 555,000 = 1,295,000 => Margen 70.00 %
        var profitable = DomainWorkflowRules.ComputeFinancialMargin(1850000m, 555000m);
        Assert.Equal(1295000m, profitable.NetResult);
        Assert.Equal(70.00m, profitable.MarginPercentage);
        Assert.True(profitable.HasSufficientDataForMargin);

        // Conversión multimoneda explícita: USD 1,000 a T.C. 512.50 CRC/USD = CRC 512,500.00
        var usdToCrc = DomainWorkflowRules.ConvertBetweenCrcAndUsd(
            1000m, CurrencyCodes.USD, CurrencyCodes.CRC, 512.50m);
        Assert.Equal(512500.00m, usdToCrc);

        // Conversión inversa: CRC 512,500 a USD con T.C. 512.50 = USD 1,000.00
        var crcToUsd = DomainWorkflowRules.ConvertBetweenCrcAndUsd(
            512500m, CurrencyCodes.CRC, CurrencyCodes.USD, 512.50m);
        Assert.Equal(1000.00m, crcToUsd);

        // Metadatos incompletos de tipo de cambio deben rechazarse
        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.ValidateExchangeRateMetadata(512.50m, null, "BCCR", DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.ValidateExchangeRateMetadata(512.50m, DateTime.UtcNow, "", DateTime.UtcNow));

        await Task.CompletedTask;
    }

    [Fact]
    public async Task ErpController_WriteEndpoints_AreProtectedByRequireDemoWriteAccess()
    {
        var postMethods = typeof(ErpController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpPostAttribute>().Any())
            .ToList();

        Assert.Equal(5, postMethods.Count);
        foreach (var method in postMethods)
        {
            var hasAttr = method.GetCustomAttributes<RequireDemoWriteAccessAttribute>().Any();
            Assert.True(hasAttr, $"El endpoint POST {method.Name} debe exigir [RequireDemoWriteAccess].");
        }

        // Verificar filtro en tiempo de ejecución sin clave vs. con clave válida
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [DemoWriteKeyValidator.ConfigKey] = "AT360-BLOCK5-KEY"
            })
            .Build();

        var validator = new DemoWriteKeyValidator(config);
        var attr = new RequireDemoWriteAccessAttribute();

        var unauthorizedHttp = new DefaultHttpContext();
        Assert.Equal(DemoWriteValidationOutcome.MissingOrInvalidKey, validator.Validate(unauthorizedHttp));
        Assert.NotNull(attr);

        var authorizedHttp = new DefaultHttpContext();
        authorizedHttp.Request.Headers[DemoWriteKeyValidator.HeaderName] = "AT360-BLOCK5-KEY";
        Assert.Equal(DemoWriteValidationOutcome.Authorized, validator.Validate(authorizedHttp));

        await Task.CompletedTask;
    }

    [Fact]
    public async Task ErpManagementService_FullEndToEnd_CoversAllBlock5Scenarios_OnIsolatedDatabase()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block5_test");
            options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(testDbConn)
                .Options;
        }
        else
        {
            options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;
        }

        await using var db = new ApplicationDbContext(options);
        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var httpCtx = new DefaultHttpContext();
            httpCtx.Items["DemoWriteAuthorized"] = true;
            httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 5 ERP");

            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var actorResolver = new HttpActorContextResolver(accessor);
            var auditService = new AuditService(db, actorResolver);

            // Semilla idempotente (incluyendo ampliación de catálogo de servicios y línea base BTI29 si aplica)
            var seeder = new DemoDataSeeder(db, auditService);
            await seeder.SeedControlledDemoScenarioAsync();

            var defaultConfig = new ConfigurationBuilder().AddInMemoryCollection().Build();
            var opportunityService = new OpportunityManagementService(db, auditService, actorResolver);
            var contractService = new ContractManagementService(db, auditService, actorResolver);
            var serviceMgmt = new ServiceManagementService(db, auditService, actorResolver);
            var vacancyService = new VacancyManagementService(db, auditService);
            var decisionService = new ClientDecisionManagementService(db, auditService, defaultConfig);
            var erpService = new ErpManagementService(db, auditService, actorResolver, decisionService);

            // =========================================================================
            // 1. Verificar tipos de servicios ampliados y estado inicial sin movimientos
            // =========================================================================
            var catalogs = await erpService.GetCatalogsAsync();
            Assert.Contains(catalogs.ServiceCatalogItems, s => s.Code == "REC-SEL");
            Assert.Contains(catalogs.ServiceCatalogItems, s => s.Code == "HEADHUNT-EJEC");
            Assert.Contains(catalogs.ServiceCatalogItems, s => s.Code == "STAFFING");
            Assert.Contains(catalogs.ServiceCatalogItems, s => s.Code == "OUTSOURCING");
            Assert.Contains(catalogs.ServiceCatalogItems, s => s.Code == "NOMINA");
            Assert.Contains(catalogs.ServiceCatalogItems, s => s.Code == "CONS-RRHH");

            var initialOverview = await erpService.GetOverviewAsync();
            Assert.True(initialOverview.TotalServicesCount >= 1);
            Assert.Equal(0, initialOverview.ServicesWithMovementsCount);
            Assert.Equal(initialOverview.TotalServicesCount, initialOverview.ServicesWithoutMovementsCount);
            Assert.Equal(0m, initialOverview.CrcSummary.RecognizedRevenue);
            Assert.Null(initialOverview.CrcSummary.RealizedMarginPercent);
            Assert.False(initialOverview.CrcSummary.HasSufficientDataForRealizedMargin);

            var costaSurService = catalogs.EligibleServices.First(s => s.ServiceCode == "SRV-DEMO-2026-001");
            var originalContractAgreedAmount = costaSurService.ContractAgreedAmount;
            var recorder = catalogs.TeamMembers.First();

            // =========================================================================
            // 2. Crear segundo escenario en USD (Oportunidad Ganada -> Contrato USD Aceptado -> Servicio Staffing Activo)
            //    y verificar que Oportunidad Ganada NO genera ingreso automáticamente
            // =========================================================================
            var secondClient = await db.Clients.FirstAsync(c => c.ClientCode != "CLI-DEMO-001");
            var staffingCatalog = await db.ServiceCatalogItems.FirstAsync(c => c.Code == "STAFFING");

            var usdOpp = await opportunityService.CreateOpportunityAsync(new CreateOpportunityRequestDto
            {
                ClientId = secondClient.Id,
                ServiceCatalogItemId = staffingCatalog.Id,
                ResponsibleTeamMemberId = recorder.Id,
                Title = "Staffing Bilingüe Regional USD (Prueba Bloque 5)",
                Stage = OpportunityStages.Negociacion,
                EstimatedAmount = 4800m,
                Currency = CurrencyCodes.USD,
                ExpectedCloseDate = DateTime.UtcNow.Date.AddDays(10),
                Notes = "Propuesta de staffing en dólares.",
                IsSyntheticData = true
            });

            // Verificar que crear oportunidad en negociación NO genera ingreso ni valor contratado
            var afterOppOverview = await erpService.GetOverviewAsync();
            Assert.Equal(0m, afterOppOverview.UsdSummary.RecognizedRevenue);
            Assert.Equal(0m, afterOppOverview.UsdSummary.ContractedValue);

            var usdContract = await contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = usdOpp.Opportunity.Id,
                ClientId = secondClient.Id,
                ServiceCatalogItemId = staffingCatalog.Id,
                Title = "Contrato Staffing Bilingüe Regional USD",
                FeeType = "RetainerMensual",
                AgreedAmount = 5000m,
                Currency = CurrencyCodes.USD,
                StartDate = DateTime.UtcNow.Date.AddDays(-5),
                EndDate = DateTime.UtcNow.Date.AddMonths(6),
                InitialStatus = ContractStatuses.PendienteAceptacion,
                TermsSummary = "Tarifa mensual USD 5,000 por célula técnica.",
                IsSyntheticData = true
            });

            // Verificar rechazo cuando el contrato NO está aceptado (integridad de cadena contractual)
            var unacceptedSvcEntity = new Service
            {
                ServiceCode = "SRV-NO-ACEPTADO-TEST",
                ClientId = secondClient.Id,
                OpportunityId = usdOpp.Opportunity.Id,
                ContractId = usdContract.Contract.Id, // Aún en PendienteAceptacion (IsAccepted = false)
                ServiceCatalogItemId = staffingCatalog.Id,
                Description = "Servicio sobre contrato no aceptado (prueba de rechazo)",
                Status = ServiceStatuses.PendienteActivacion,
                StartDateUtc = DateTime.UtcNow.AddDays(-1),
                CreatedAtUtc = DateTime.UtcNow.AddDays(-1),
                IsSyntheticData = true
            };
            db.Services.Add(unacceptedSvcEntity);
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<DomainValidationException>(() =>
                erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
                {
                    ServiceId = unacceptedSvcEntity.Id,
                    Concept = "Intento inválido sobre contrato sin aceptar",
                    Amount = 1000m,
                    Currency = CurrencyCodes.USD,
                    EconomicStatus = RevenueEconomicStatuses.Registrado,
                    EffectiveDateUtc = DateTime.UtcNow.AddHours(-2),
                    IsSyntheticData = true
                }));

            // Limpiar entidad temporal no aceptada antes de activar flujo oficial del contrato USD
            db.Services.Remove(unacceptedSvcEntity);
            await db.SaveChangesAsync();

            // Aceptar formalmente el contrato USD (también avanza la oportunidad a Ganada/ContratoFirmado)
            var acceptedUsdContract = await contractService.AcceptContractAsync(
                usdContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "Dirección Financiera Regional (Simulado)",
                    AcceptanceCondition = "Orden de compra internacional OC-USD-2026-09",
                    AdvanceOpportunityToSigned = true
                });
            Assert.True(acceptedUsdContract.Contract.IsAccepted);

            // Una oportunidad ganada + contrato aceptado agrega Valor Contratado ($5,000), pero CERO ingresos ERP
            var afterAcceptOverview = await erpService.GetOverviewAsync();
            Assert.Equal(5000m, afterAcceptOverview.UsdSummary.ContractedValue);
            Assert.Equal(0m, afterAcceptOverview.UsdSummary.RecognizedRevenue);

            var usdService = await serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
            {
                ContractId = usdContract.Contract.Id,
                ResponsibleTeamMemberId = recorder.Id,
                InitialStatus = ServiceStatuses.Activo,
                Description = "Operación activa de Staffing Bilingüe USD",
                StartDate = DateTime.UtcNow.Date.AddDays(-3),
                IsSyntheticData = true
            });

            // =========================================================================
            // 3. Validaciones de ingresos, prevención de duplicados, facturación/cobro y rectificación
            // =========================================================================
            var effectiveCr1 = DateTime.UtcNow.AddDays(-2);

            // Rechazar vacante incompatible (perteneciente a otro servicio/cliente)
            var otherVacancy = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = secondClient.Id,
                ServiceId = usdService.Service.Id,
                ResponsibleTeamMemberId = recorder.Id,
                Title = "Ingeniero QA Bilingüe (Servicio USD)",
                Description = "Automatización de pruebas.",
                Requirements = "Playwright, C#, Inglés C1.",
                Location = "Remoto Costa Rica",
                PlazasCount = 1,
                SalaryMin = 2400m,
                SalaryMax = 3000m,
                Currency = CurrencyCodes.USD,
                Priority = JobPositionPriorities.Alta,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = DateTime.UtcNow.Date.AddDays(-2),
                IsSyntheticData = true
            });

            await Assert.ThrowsAsync<DomainValidationException>(() =>
                erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
                {
                    ServiceId = costaSurService.ServiceId,
                    JobPositionId = otherVacancy.Vacancy.Id, // Vacante del servicio USD usada en Costa Sur
                    Concept = "Intento con vacante incompatible",
                    Amount = 500000m,
                    Currency = CurrencyCodes.CRC,
                    EconomicStatus = RevenueEconomicStatuses.Registrado,
                    EffectiveDateUtc = effectiveCr1
                }));

            // Rechazar monto <= 0 y fecha futura
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
                {
                    ServiceId = costaSurService.ServiceId,
                    Concept = "Monto cero inválido",
                    Amount = 0m,
                    Currency = CurrencyCodes.CRC,
                    EconomicStatus = RevenueEconomicStatuses.Registrado,
                    EffectiveDateUtc = effectiveCr1
                }));

            await Assert.ThrowsAsync<DomainValidationException>(() =>
                erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
                {
                    ServiceId = costaSurService.ServiceId,
                    Concept = "Fecha futura inválida",
                    Amount = 400000m,
                    Currency = CurrencyCodes.CRC,
                    EconomicStatus = RevenueEconomicStatuses.Registrado,
                    EffectiveDateUtc = DateTime.UtcNow.AddDays(3)
                }));

            // Registrar ingreso válido CRC en estado Registrado (Hito 1: ₡825,000)
            var revCrc1 = await erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
            {
                ServiceId = costaSurService.ServiceId,
                ResponsibleTeamMemberId = recorder.Id,
                Concept = "Hito 1 — Apertura y filtro curricular validado",
                Amount = 825000m,
                Currency = CurrencyCodes.CRC,
                EconomicStatus = RevenueEconomicStatuses.Registrado,
                EffectiveDateUtc = effectiveCr1,
                Observations = "Reconocimiento de primer hito contractual.",
                IsSyntheticData = true
            });

            Assert.StartsWith("ING-", revCrc1.RevenueCode);
            Assert.EndsWith("-0001", revCrc1.RevenueCode);
            Assert.Equal(825000m, revCrc1.Amount);
            Assert.Equal(0m, revCrc1.CollectedAmount);

            // Prevención de duplicados exactos
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
                {
                    ServiceId = costaSurService.ServiceId,
                    ResponsibleTeamMemberId = recorder.Id,
                    Concept = "Hito 1 — Apertura y filtro curricular validado",
                    Amount = 825000m,
                    Currency = CurrencyCodes.CRC,
                    EconomicStatus = RevenueEconomicStatuses.Registrado,
                    EffectiveDateUtc = effectiveCr1,
                    IsSyntheticData = true
                }));

            // Transición a Facturado -> ParcialmenteCobrado -> Cobrado
            var billedRev1 = await erpService.UpdateRevenueCollectionStatusAsync(revCrc1.Id, new UpdateRevenueCollectionStatusRequestDto
            {
                TargetEconomicStatus = RevenueEconomicStatuses.Facturado,
                DocumentReference = "FAC-DEMO-2026-101",
                BilledAtUtc = DateTime.UtcNow.AddDays(-1)
            });
            Assert.Equal(RevenueEconomicStatuses.Facturado, billedRev1.EconomicStatus);
            Assert.Equal(825000m, billedRev1.PendingAmount);

            var partialRev1 = await erpService.UpdateRevenueCollectionStatusAsync(revCrc1.Id, new UpdateRevenueCollectionStatusRequestDto
            {
                TargetEconomicStatus = RevenueEconomicStatuses.ParcialmenteCobrado,
                DocumentReference = "FAC-DEMO-2026-101",
                CollectedAmount = 500000m,
                CollectedAtUtc = DateTime.UtcNow.AddHours(-12),
                PaymentReference = "SINPE-EMP-9001"
            });
            Assert.Equal(500000m, partialRev1.CollectedAmount);
            Assert.Equal(325000m, partialRev1.PendingAmount);

            // Impedir disminución silenciosa de cobro ya registrado ni anulación de ingreso con cobro real
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                erpService.UpdateRevenueCollectionStatusAsync(revCrc1.Id, new UpdateRevenueCollectionStatusRequestDto
                {
                    TargetEconomicStatus = RevenueEconomicStatuses.ParcialmenteCobrado,
                    DocumentReference = "FAC-DEMO-2026-101",
                    CollectedAmount = 300000m,
                    CollectedAtUtc = DateTime.UtcNow.AddHours(-6)
                }));

            await Assert.ThrowsAsync<DomainConflictException>(() =>
                erpService.UpdateRevenueCollectionStatusAsync(revCrc1.Id, new UpdateRevenueCollectionStatusRequestDto
                {
                    TargetEconomicStatus = RevenueEconomicStatuses.Anulado,
                    ReasonOrNotes = "Intento inválido de anular ingreso ya cobrado parcialmente."
                }));

            // Emitir rectificación formal auditada (-₡25,000 por descuento pronto pago) sin alterar fila original
            var adjRev1 = await erpService.RectifyRevenueAsync(revCrc1.Id, new RectifyServiceRevenueRequestDto
            {
                AdjustmentAmount = -25000m,
                AdjustmentReason = "Nota de crédito acordada por ajuste de alcance operativo.",
                EffectiveDateUtc = DateTime.UtcNow.AddHours(-4),
                DocumentReference = "NC-DEMO-2026-01",
                ResponsibleTeamMemberId = recorder.Id
            });
            Assert.Equal(ErpEntryTypes.AjusteRectificativo, adjRev1.EntryType);
            Assert.Equal(-25000m, adjRev1.Amount);
            Assert.Equal(revCrc1.Id, adjRev1.AdjustmentOfRevenueEntryId);

            // Registrar ingreso USD en el servicio USD ($2,500 cobrado)
            var revUsd1 = await erpService.RegisterRevenueAsync(new CreateServiceRevenueRequestDto
            {
                ServiceId = usdService.Service.Id,
                JobPositionId = otherVacancy.Vacancy.Id,
                ResponsibleTeamMemberId = recorder.Id,
                Concept = "Mensualidad 1 — Célula QA Bilingüe",
                Amount = 2500m,
                Currency = CurrencyCodes.USD,
                EconomicStatus = RevenueEconomicStatuses.Cobrado,
                EffectiveDateUtc = DateTime.UtcNow.AddDays(-1),
                DocumentReference = "INV-USD-2026-01",
                BilledAtUtc = DateTime.UtcNow.AddDays(-1),
                CollectedAmount = 2500m,
                CollectedAtUtc = DateTime.UtcNow.AddHours(-5),
                PaymentReference = "SWIFT-USD-7741",
                IsSyntheticData = true
            });
            Assert.Equal(CurrencyCodes.USD, revUsd1.Currency);

            // =========================================================================
            // 4. Validaciones de costos (Estimado vs. Real, horas × tarifa, T.C. explícito y rectificación)
            // =========================================================================
            // Rechazar cálculo inconsistente horas × tarifa
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                erpService.RegisterCostAsync(new CreateServiceCostRequestDto
                {
                    ServiceId = costaSurService.ServiceId,
                    CostNature = CostNatures.Real,
                    CostCategory = CostCategories.HorasReclutamiento,
                    Concept = "Horas con importe inconsistente",
                    HoursWorked = 10m,
                    HourlyRate = 15000m,
                    Amount = 190000m, // No coincide con 150,000
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = DateTime.UtcNow.AddDays(-1)
                }));

            // Registrar Costo Estimado CRC (₡300,000) -> NO debe afectar margen realizado
            await erpService.RegisterCostAsync(new CreateServiceCostRequestDto
            {
                ServiceId = costaSurService.ServiceId,
                ResponsibleTeamMemberId = recorder.Id,
                CostNature = CostNatures.Estimado,
                CostCategory = CostCategories.HorasReclutamiento,
                Concept = "Presupuesto estimado de horas de reclutamiento senior",
                HoursWorked = 20m,
                HourlyRate = 15000m,
                Amount = 300000m,
                Currency = CurrencyCodes.CRC,
                EffectiveDateUtc = DateTime.UtcNow.AddDays(-2),
                IsSyntheticData = true
            });

            // Registrar Costo Real CRC (₡200,000)
            var realCostCrc = await erpService.RegisterCostAsync(new CreateServiceCostRequestDto
            {
                ServiceId = costaSurService.ServiceId,
                ResponsibleTeamMemberId = recorder.Id,
                CostNature = CostNatures.Real,
                CostCategory = CostCategories.HorasReclutamiento,
                Concept = "Horas reales incurridas en entrevistas y evaluación",
                HoursWorked = 10m,
                HourlyRate = 20000m,
                Amount = 200000m,
                Currency = CurrencyCodes.CRC,
                EffectiveDateUtc = DateTime.UtcNow.AddDays(-1),
                IsSyntheticData = true
            });

            // Registrar Costo Real en USD sobre servicio CRC CON tipo de cambio explícito documentado ($200 × ₡500 = ₡100,000)
            await erpService.RegisterCostAsync(new CreateServiceCostRequestDto
            {
                ServiceId = costaSurService.ServiceId,
                ResponsibleTeamMemberId = recorder.Id,
                CostNature = CostNatures.Real,
                CostCategory = CostCategories.HerramientasTecnologicas,
                Concept = "Licencia internacional de evaluación técnica",
                Amount = 200m,
                Currency = CurrencyCodes.USD,
                EffectiveDateUtc = DateTime.UtcNow.AddHours(-10),
                ExchangeRate = 500.00m,
                ExchangeRateDateUtc = DateTime.UtcNow.AddHours(-10),
                ExchangeRateSource = "BCCR tipo de cambio venta",
                DocumentReference = "PROV-INT-552",
                IsSyntheticData = true
            });

            // Rectificación auditada sobre el costo real CRC (-₡20,000) -> Neto real CRC en servicio Costa Sur = (200,000 - 20,000) + (200 * 500) = ₡280,000
            var adjCost = await erpService.RectifyCostAsync(realCostCrc.Id, new RectifyServiceCostRequestDto
            {
                AdjustmentAmount = -20000m,
                AdjustmentReason = "Reclasificación de 1 hora administrativa no imputable al servicio.",
                EffectiveDateUtc = DateTime.UtcNow.AddHours(-3),
                ResponsibleTeamMemberId = recorder.Id
            });
            Assert.Equal(ErpEntryTypes.AjusteRectificativo, adjCost.EntryType);

            // =========================================================================
            // 5. Recarga limpia desde PostgreSQL: Verificar separación CRC/USD, márgenes, contrato intacto y auditoría
            // =========================================================================
            await using (var freshDb = new ApplicationDbContext(options))
            {
                var freshAudit = new AuditService(freshDb, actorResolver);
                var freshDecision = new ClientDecisionManagementService(freshDb, freshAudit, defaultConfig);
                var freshErp = new ErpManagementService(freshDb, freshAudit, actorResolver, freshDecision);

                // Contrato original permanece intacto (no se modifica AgreedAmount al registrar ingresos)
                var freshContract = await freshDb.Contracts.FirstAsync(c => c.Id == costaSurService.ContractId);
                Assert.Equal(originalContractAgreedAmount, freshContract.AgreedAmount);

                var finalOverview = await freshErp.GetOverviewAsync();

                // Separación estricta global por moneda (sin mezclar USD en CRC ni viceversa):
                // En CRC: Ingresos reconocidos = 825,000 - 25,000 = 800,000; Costos reales en CRC = 200,000 - 20,000 = 180,000
                Assert.Equal(800000m, finalOverview.CrcSummary.RecognizedRevenue);
                Assert.Equal(500000m, finalOverview.CrcSummary.CollectedRevenue);
                Assert.Equal(300000m, finalOverview.CrcSummary.BilledPendingCollectionRevenue);
                Assert.Equal(300000m, finalOverview.CrcSummary.EstimatedCosts);
                Assert.Equal(180000m, finalOverview.CrcSummary.RealCosts);
                Assert.Equal(620000m, finalOverview.CrcSummary.RealizedResult);
                Assert.Equal(77.50m, finalOverview.CrcSummary.RealizedMarginPercent);

                // En USD: Valor contratado = $5,000; Ingreso reconocido = $2,500; Costo real en USD = $200
                Assert.Equal(5000m, finalOverview.UsdSummary.ContractedValue);
                Assert.Equal(2500m, finalOverview.UsdSummary.RecognizedRevenue);
                Assert.Equal(2500m, finalOverview.UsdSummary.CollectedRevenue);
                Assert.Equal(200m, finalOverview.UsdSummary.RealCosts);
                Assert.Equal(2300m, finalOverview.UsdSummary.RealizedResult);
                Assert.Equal(92.00m, finalOverview.UsdSummary.RealizedMarginPercent);

                // Detalle económico del servicio Costa Sur (convierte el costo USD $200 a ₡100,000 gracias al T.C. explícito 500.00):
                // Ingreso en moneda del contrato = ₡800,000; Costo real total comparable = ₡180,000 + ₡100,000 = ₡280,000
                // Resultado realizado del servicio = ₡520,000; Margen realizado = (520,000 / 800,000) * 100 = 65.00 %
                var detail = await freshErp.GetServiceEconomicDetailAsync(costaSurService.ServiceId);
                Assert.True(detail.Summary.UsesExplicitExchangeRateConversion);
                Assert.True(detail.Summary.IsComparableInContractCurrency);
                Assert.Equal(800000m, detail.Summary.ComparableRecognizedRevenue);
                Assert.Equal(280000m, detail.Summary.ComparableRealCosts);
                Assert.Equal(520000m, detail.Summary.RealizedResult);
                Assert.Equal(65.00m, detail.Summary.RealizedMarginPercent);
                Assert.Equal("Rentable", detail.Summary.ProfitabilityStatusCode);

                // Verificar auditoría transaccional registrada en audit_logs
                Assert.Contains(detail.AuditTrail, a => a.EntityName == AuditEntities.ServiceRevenueEntry && a.Details.Contains(revCrc1.RevenueCode));
                Assert.Contains(detail.AuditTrail, a => a.EntityName == AuditEntities.ServiceCostEntry);

                // Verificar propuestas de gobernanza para Inicio y Metabase (Sección 12)
                Assert.True(finalOverview.ExecutiveIndicators.GovernanceProposals.Count >= 6);
                Assert.Contains(finalOverview.ExecutiveIndicators.GovernanceProposals, p => p.Family == "Económico");
                Assert.Contains(finalOverview.ExecutiveIndicators.GovernanceProposals, p => p.Family == "BPM");

                // 6. Prevención de duplicados en costos, detección de servicio en pérdida y moneda mixta no comparable sin T.C.
                var dupCostDate = DateTime.UtcNow.AddHours(-2);
                await freshErp.RegisterCostAsync(new CreateServiceCostRequestDto
                {
                    ServiceId = usdService.Service.Id,
                    ResponsibleTeamMemberId = recorder.Id,
                    CostNature = CostNatures.Real,
                    CostCategory = CostCategories.ServiciosTerceros,
                    Concept = "Honorarios externos especializados célula QA",
                    Amount = 2900m, // > $2,500 ingreso reconocido => servicio USD entra en pérdida ($2,500 - $2,900 = -$400)
                    Currency = CurrencyCodes.USD,
                    EffectiveDateUtc = dupCostDate,
                    IsSyntheticData = true
                });

                await Assert.ThrowsAsync<DomainConflictException>(() =>
                    freshErp.RegisterCostAsync(new CreateServiceCostRequestDto
                    {
                        ServiceId = usdService.Service.Id,
                        ResponsibleTeamMemberId = recorder.Id,
                        CostNature = CostNatures.Real,
                        CostCategory = CostCategories.ServiciosTerceros,
                        Concept = "Honorarios externos especializados célula QA",
                        Amount = 2900m,
                        Currency = CurrencyCodes.USD,
                        EffectiveDateUtc = dupCostDate,
                        IsSyntheticData = true
                    }));

                var lossOverview = await freshErp.GetOverviewAsync();
                var usdRowAfterLoss = lossOverview.Services.First(s => s.ServiceId == usdService.Service.Id);
                Assert.Equal(-400m, usdRowAfterLoss.RealizedResult);
                Assert.Equal(-16.00m, usdRowAfterLoss.RealizedMarginPercent);
                Assert.True(lossOverview.LossOrDeviationServicesCount >= 1);

                // Si se registra un costo en CRC sobre el servicio USD SIN tipo de cambio explícito,
                // la transacción se conserva en CRC pero el margen por servicio se marca como no comparable (nunca inventa T.C.)
                await freshErp.RegisterCostAsync(new CreateServiceCostRequestDto
                {
                    ServiceId = usdService.Service.Id,
                    ResponsibleTeamMemberId = recorder.Id,
                    CostNature = CostNatures.Real,
                    CostCategory = CostCategories.GastosOperativosServicio,
                    Concept = "Gasto local en colones sin tipo de cambio pactado",
                    Amount = 45000m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = DateTime.UtcNow.AddHours(-1),
                    IsSyntheticData = true
                });

                var mixedOverview = await freshErp.GetOverviewAsync();
                var usdMixedRow = mixedOverview.Services.First(s => s.ServiceId == usdService.Service.Id);
                Assert.False(usdMixedRow.IsComparableInContractCurrency);
                Assert.Null(usdMixedRow.RealizedMarginPercent);
                Assert.True(mixedOverview.MixedCurrencyUncomparableServicesCount >= 1);

                // Conservación intacta de vacantes/postulaciones de línea base y compatibilidad SQL para Metabase
                var baselineVacancies = await freshDb.JobPositions.CountAsync(j => !j.IsSyntheticData);
                var baselineApps = await freshDb.JobApplications.CountAsync(a => !a.IsSyntheticData);
                Assert.Equal(0, baselineVacancies); // En base aislada de prueba solo existen datos sintéticos controlados

                if (usingPostgres)
                {
                    var sqlCheckCount = await freshDb.Database.SqlQueryRaw<int>(@"
                        SELECT COUNT(*)::int AS ""Value""
                        FROM public.services s
                        INNER JOIN public.contracts c ON c.""Id"" = s.""ContractId""
                        LEFT JOIN public.service_revenue_entries r ON r.""ServiceId"" = s.""Id""
                        LEFT JOIN public.service_cost_entries k ON k.""ServiceId"" = s.""Id""").FirstAsync();
                    Assert.True(sqlCheckCount >= 2);
                }
            }
        }
        finally
        {
            if (usingPostgres)
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }
}
