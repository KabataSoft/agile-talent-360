using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Contracts;
using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block3AContractsTests
{
    [Fact]
    public async Task ContractManagementService_EndToEndCommercialFormalization_Validations_Duplicates_Currency_AndAudit()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block3a_test");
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

        var httpCtx = new DefaultHttpContext();
        httpCtx.Items["DemoWriteAuthorized"] = true;
        httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 3A");

        var accessor = new HttpContextAccessor { HttpContext = httpCtx };
        var actorResolver = new HttpActorContextResolver(accessor);
        var auditService = new AuditService(db, actorResolver);
        var seeder = new DemoDataSeeder(db, auditService);
        await seeder.SeedControlledDemoScenarioAsync();

        var clientService = new ClientManagementService(db, auditService);
        var oppService = new OpportunityManagementService(db, auditService, actorResolver);
        var contractService = new ContractManagementService(db, auditService, actorResolver);

        var oppCatalogs = await oppService.GetFormCatalogsAsync();
        var biomedClient = oppCatalogs.ActiveClients.First(c => c.ClientCode == "CLI-DEMO-003");
        var logisticaClient = oppCatalogs.ActiveClients.First(c => c.ClientCode == "CLI-DEMO-004");
        var recSel = oppCatalogs.ServiceCatalogItems.First(s => s.Code == "REC-SEL");
        var respMember = oppCatalogs.TeamMembers.First();

        // 1. Crear oportunidad en CRC y llevarla a Negociación (80%)
        var oppCrc = await oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
        {
            ClientId = biomedClient.Id,
            ServiceCatalogItemId = recSel.Id,
            ResponsibleTeamMemberId = respMember.Id,
            Title = "Reclutamiento Ingeniero de Validación de Calidad",
            Stage = OpportunityStages.Negociacion,
            EstimatedAmount = 2400000m,
            Currency = CurrencyCodes.CRC,
            ExpectedCloseDate = DateTime.UtcNow.AddDays(14),
            IsSyntheticData = true
        });

        Assert.Equal(80, oppCrc.Opportunity.Probability);

        // 2. Prohibir crear contrato directamente como Aceptado, con cliente distinto o con moneda distinta
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = oppCrc.Opportunity.Id,
                ServiceCatalogItemId = recSel.Id,
                Title = "Contrato Inválido Directo Aceptado",
                FeeType = "TarifaFija",
                AgreedAmount = 2400000m,
                Currency = CurrencyCodes.CRC,
                StartDate = DateTime.UtcNow,
                InitialStatus = ContractStatuses.Aceptado,
                IsSyntheticData = true
            }));

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = oppCrc.Opportunity.Id,
                ClientId = logisticaClient.Id, // Cliente erróneo
                ServiceCatalogItemId = recSel.Id,
                Title = "Contrato Cliente Erróneo",
                FeeType = "TarifaFija",
                AgreedAmount = 2400000m,
                Currency = CurrencyCodes.CRC,
                StartDate = DateTime.UtcNow,
                InitialStatus = ContractStatuses.Borrador,
                IsSyntheticData = true
            }));

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = oppCrc.Opportunity.Id,
                ServiceCatalogItemId = recSel.Id,
                Title = "Contrato Moneda Distinta",
                FeeType = "TarifaFija",
                AgreedAmount = 4500m,
                Currency = CurrencyCodes.USD, // Oportunidad está en CRC
                StartDate = DateTime.UtcNow,
                InitialStatus = ContractStatuses.Borrador,
                IsSyntheticData = true
            }));

        // 3. Crear contrato comercial válido en Borrador
        var createdContract = await contractService.CreateContractAsync(new CreateContractRequestDto
        {
            OpportunityId = oppCrc.Opportunity.Id,
            ClientId = biomedClient.Id,
            ServiceCatalogItemId = recSel.Id,
            Title = "Contrato de Reclutamiento Especializado - BioMed Dispositivos CR",
            FeeType = "TarifaFija",
            AgreedAmount = 2350000m,
            Currency = CurrencyCodes.CRC,
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(60),
            InitialStatus = ContractStatuses.Borrador,
            TermsSummary = "Garantía de reposición de 60 días naturales. Pago 50% al inicio y 50% contra contratación.",
            IsSyntheticData = true
        });

        Assert.StartsWith("CTR-2026-", createdContract.Contract.ContractNumber);
        Assert.False(createdContract.Contract.IsAccepted);
        Assert.Equal(ContractStatuses.Borrador, createdContract.Contract.Status);
        Assert.Null(createdContract.Contract.OperationalServiceId);

        // 4. Rechazar contrato duplicado para la misma oportunidad
        await Assert.ThrowsAsync<DomainConflictException>(() =>
            contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = oppCrc.Opportunity.Id,
                ServiceCatalogItemId = recSel.Id,
                Title = "Intento Contrato Duplicado",
                FeeType = "TarifaFija",
                AgreedAmount = 2350000m,
                Currency = CurrencyCodes.CRC,
                StartDate = DateTime.UtcNow,
                InitialStatus = ContractStatuses.Borrador,
                IsSyntheticData = true
            }));

        // 5. Bloquear paso de oportunidad a «Contrato Firmado» mientras el contrato NO haya sido aceptado
        await Assert.ThrowsAsync<DomainContractFormalizationRequiredException>(() =>
            oppService.TransitionStageAsync(
                oppCrc.Opportunity.Id,
                new TransitionOpportunityStageRequestDto
                {
                    TargetStage = OpportunityStages.ContratoFirmado
                }));

        // 6. Pasar borrador a PendienteAceptacion y validar rechazo de aceptaciones inválidas
        var pendingContract = await contractService.UpdateContractAsync(
            createdContract.Contract.Id,
            new UpdateContractRequestDto
            {
                ServiceCatalogItemId = recSel.Id,
                Title = "Contrato de Reclutamiento Especializado - BioMed Dispositivos CR",
                FeeType = "TarifaFija",
                AgreedAmount = 2350000m,
                Currency = CurrencyCodes.CRC,
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(60),
                Status = ContractStatuses.PendienteAceptacion,
                TermsSummary = "Garantía de reposición de 60 días naturales."
            });

        Assert.Equal(ContractStatuses.PendienteAceptacion, pendingContract.Contract.Status);
        Assert.False(pendingContract.Contract.IsAccepted);

        // Aceptación sin representante válido -> rechazada
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            contractService.AcceptContractAsync(
                createdContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "  ",
                    AcceptanceCondition = "Orden de compra aprobada"
                }));

        // Aceptación sin condición válida -> rechazada
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            contractService.AcceptContractAsync(
                createdContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "Mónica Villalobos Araya",
                    AcceptanceCondition = "OK"
                }));

        // Aceptación con fecha futura -> rechazada
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            contractService.AcceptContractAsync(
                createdContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "Mónica Villalobos Araya",
                    AcceptanceCondition = "Orden de compra institucional",
                    AcceptedAt = DateTime.UtcNow.AddDays(3)
                }));

        // 7. Formalizar aceptación válida con avance transaccional automático de la oportunidad a «Contrato Firmado (100% · Ganada)»
        var acceptedContract = await contractService.AcceptContractAsync(
            createdContract.Contract.Id,
            new AcceptContractRequestDto
            {
                AcceptedByClientContact = "Mónica Villalobos Araya - Gerente de Planta y Talento",
                AcceptanceCondition = "Confirmación mediante orden de compra OC-BIOMED-2026-88 (escenario simulado)",
                AdvanceOpportunityToSigned = true
            });

        Assert.True(acceptedContract.Contract.IsAccepted);
        Assert.Equal(ContractStatuses.Aceptado, acceptedContract.Contract.Status);
        Assert.Equal(OpportunityStages.ContratoFirmado, acceptedContract.Contract.OpportunityStage);
        Assert.Equal(OpportunityStatuses.Ganada, acceptedContract.Contract.OpportunityStatus);
        // En Bloque 3A NO se crea automáticamente el servicio operativo (queda listo para Bloque 3B)
        Assert.Null(acceptedContract.Contract.OperationalServiceId);

        // 8. Verificar no doble formalización ni edición posterior de contrato aceptado
        await Assert.ThrowsAsync<DomainConflictException>(() =>
            contractService.AcceptContractAsync(
                createdContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "Mónica Villalobos Araya",
                    AcceptanceCondition = "Segundo intento duplicado"
                }));

        await Assert.ThrowsAsync<DomainConflictException>(() =>
            contractService.UpdateContractAsync(
                createdContract.Contract.Id,
                new UpdateContractRequestDto
                {
                    ServiceCatalogItemId = recSel.Id,
                    Title = "Intento Alterar Contrato Aceptado",
                    FeeType = "TarifaFija",
                    AgreedAmount = 100m,
                    Currency = CurrencyCodes.CRC,
                    StartDate = DateTime.UtcNow.Date,
                    Status = ContractStatuses.Borrador
                }));

        // 9. Comprobar integración con Historial Comercial del Cliente y separación monetaria CRC vs USD
        var biomedDetail = await clientService.GetClientDetailAsync(biomedClient.Id);
        Assert.Single(biomedDetail.CommercialHistory.Contracts);
        Assert.Equal(createdContract.Contract.ContractNumber, biomedDetail.CommercialHistory.Contracts[0].ContractNumber);
        Assert.True(biomedDetail.CommercialHistory.Contracts[0].IsAccepted);

        // También formalizar la oportunidad existente en USD (OPP-DEMO-2026-002 de Grupo Nova) sin avance automático primero, y luego moverla en el Kanban
        var novaOpp = (await oppService.GetOpportunitiesAsync(search: "OPP-DEMO-2026-002")).Items.Single();
        var usdContract = await contractService.CreateContractAsync(new CreateContractRequestDto
        {
            OpportunityId = novaOpp.Id,
            ServiceCatalogItemId = novaOpp.ServiceCatalogItemId,
            Title = "Contrato Búsqueda Analista Financiero - Grupo Nova",
            FeeType = "TarifaFija",
            AgreedAmount = 3200m,
            Currency = CurrencyCodes.USD,
            StartDate = DateTime.UtcNow.Date,
            InitialStatus = ContractStatuses.PendienteAceptacion,
            IsSyntheticData = true
        });

        await contractService.AcceptContractAsync(
            usdContract.Contract.Id,
            new AcceptContractRequestDto
            {
                AcceptedByClientContact = "Roberto Chacón Brenes - Director Financiero",
                AcceptanceCondition = "Aprobación formal por correo corporativo de Dirección Financiera (simulado)",
                AdvanceOpportunityToSigned = false // Probar también el paso posterior explícito desde Kanban
            });

        var kanbanMovedToSigned = await oppService.TransitionStageAsync(
            novaOpp.Id,
            new TransitionOpportunityStageRequestDto
            {
                TargetStage = OpportunityStages.ContratoFirmado,
                Notes = "Avance en Kanban habilitado tras aceptación de contrato."
            });
        Assert.Equal(OpportunityStages.ContratoFirmado, kanbanMovedToSigned.Opportunity.Stage);
        Assert.Equal(OpportunityStatuses.Ganada, kanbanMovedToSigned.Opportunity.Status);

        var summaryList = await contractService.GetContractsAsync();
        // CTR-DEMO-2026-001 (1,650,000 CRC) + CTR nuevo BioMed (2,350,000 CRC) = 4,000,000 CRC aceptados
        Assert.Equal(4000000m, summaryList.AcceptedAmountCrc);
        // CTR nuevo Grupo Nova = 3,200 USD aceptados (sin mezclar con CRC)
        Assert.Equal(3200m, summaryList.AcceptedAmountUsd);
        // 2 contratos nuevos aceptados sin servicio operativo activado aún (preparación Bloque 3B)
        Assert.Equal(2, summaryList.ReadyForServiceActivationCount);

        // 10. Comprobar bitácora transaccional audit_logs
        var contractAudits = await db.AuditLogs
            .Where(a => a.Module == "CRM - Contratos")
            .ToListAsync();
        Assert.True(contractAudits.Count >= 5);
        Assert.All(contractAudits, a =>
        {
            Assert.Equal(ActorTypes.DemoProtectedOperator, a.ActorType);
            Assert.Contains("QA Académico Bloque 3A", a.PerformedBy);
        });

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
