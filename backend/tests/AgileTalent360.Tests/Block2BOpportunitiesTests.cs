using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block2BOpportunitiesTests
{
    [Fact]
    public async Task OpportunityManagementService_Lifecycle_KanbanRules_CurrencySeparation_Activities_AndAudit()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block2b_test");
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
        httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 2B");

        var accessor = new HttpContextAccessor { HttpContext = httpCtx };
        var actorResolver = new HttpActorContextResolver(accessor);
        var auditService = new AuditService(db, actorResolver);
        var seeder = new DemoDataSeeder(db, auditService);
        await seeder.SeedControlledDemoScenarioAsync();

        var oppService = new OpportunityManagementService(db, auditService, actorResolver);

        var catalogs = await oppService.GetFormCatalogsAsync();
        Assert.Equal(5, catalogs.StageDefinitions.Count);
        Assert.NotEmpty(catalogs.ActiveClients);
        Assert.NotEmpty(catalogs.ServiceCatalogItems);
        Assert.NotEmpty(catalogs.TeamMembers);

        var activeClient = catalogs.ActiveClients.First();
        var serviceItem = catalogs.ServiceCatalogItems.First(s => s.Code == "REC-SEL");
        var teamMember = catalogs.TeamMembers.First();

        // 1. Prohibir crear directamente en «Contrato Firmado» sin contrato aceptado
        await Assert.ThrowsAsync<DomainContractFormalizationRequiredException>(() =>
            oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
            {
                ClientId = activeClient.Id,
                ServiceCatalogItemId = serviceItem.Id,
                ResponsibleTeamMemberId = teamMember.Id,
                Title = "Intento Directo Contrato Firmado",
                Stage = OpportunityStages.ContratoFirmado,
                EstimatedAmount = 1200000m,
                Currency = CurrencyCodes.CRC,
                ExpectedCloseDate = DateTime.UtcNow.AddDays(15),
                IsSyntheticData = true
            }));

        // 2. Crear oportunidad en CRC (moneda por defecto) en etapa Contacto (10%)
        var createdCrc = await oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
        {
            ClientId = activeClient.Id,
            ServiceCatalogItemId = serviceItem.Id,
            ResponsibleTeamMemberId = teamMember.Id,
            Title = "Reclutamiento Jefatura Contable",
            Stage = OpportunityStages.Contacto,
            EstimatedAmount = 2000000m,
            Currency = CurrencyCodes.CRC,
            ExpectedCloseDate = DateTime.UtcNow.AddDays(20),
            Notes = "Oportunidad de prueba en colones.",
            IsSyntheticData = true
        });

        Assert.StartsWith("OPP-2026-", createdCrc.Opportunity.OpportunityCode);
        Assert.Equal(10, createdCrc.Opportunity.Probability);
        Assert.Equal(200000m, createdCrc.Opportunity.WeightedForecastAmount);
        Assert.Equal(CurrencyCodes.CRC, createdCrc.Opportunity.Currency);
        Assert.Single(createdCrc.StageHistories);

        // 3. Evitar duplicado evidente abierto para el mismo cliente
        await Assert.ThrowsAsync<DomainConflictException>(() =>
            oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
            {
                ClientId = activeClient.Id,
                ServiceCatalogItemId = serviceItem.Id,
                ResponsibleTeamMemberId = teamMember.Id,
                Title = "  reclutamiento   jefatura contable ",
                Stage = OpportunityStages.ReunionNecesidades,
                EstimatedAmount = 1800000m,
                Currency = CurrencyCodes.CRC,
                ExpectedCloseDate = DateTime.UtcNow.AddDays(25),
                IsSyntheticData = true
            }));

        // 4. Crear oportunidad en USD y comprobar que los KPIs NO sumen CRC + USD
        var createdUsd = await oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
        {
            ClientId = activeClient.Id,
            ServiceCatalogItemId = serviceItem.Id,
            ResponsibleTeamMemberId = teamMember.Id,
            Title = "Búsqueda Arquitecto Cloud Regional",
            Stage = OpportunityStages.ReunionNecesidades,
            EstimatedAmount = 5000m,
            Currency = CurrencyCodes.USD,
            ExpectedCloseDate = DateTime.UtcNow.AddDays(30),
            IsSyntheticData = true
        });

        Assert.Equal(30, createdUsd.Opportunity.Probability);
        Assert.Equal(1500m, createdUsd.Opportunity.WeightedForecastAmount);

        var board = await oppService.GetOpportunitiesAsync();
        Assert.Equal(2000000m, board.OpenPipelineCrc);
        Assert.Equal(200000m, board.OpenWeightedForecastCrc);
        // En el seed inicial existe OPP-DEMO-2026-002 abierta por 3,200 USD (60% = 1,920 USD) + 5,000 USD (30% = 1,500 USD)
        Assert.Equal(8200m, board.OpenPipelineUsd);
        Assert.Equal(3420m, board.OpenWeightedForecastUsd);

        // 5. Avanzar etapas en el Kanban y bloquear salto a «Contrato Firmado» sin contrato aceptado
        var movedToPropuesta = await oppService.TransitionStageAsync(
            createdCrc.Opportunity.Id,
            new TransitionOpportunityStageRequestDto
            {
                TargetStage = OpportunityStages.PropuestaEnviada,
                Notes = "Propuesta económica remitida a gerencia."
            });

        Assert.Equal(OpportunityStages.PropuestaEnviada, movedToPropuesta.Opportunity.Stage);
        Assert.Equal(60, movedToPropuesta.Opportunity.Probability);
        Assert.Equal(2, movedToPropuesta.StageHistories.Count);

        // Sin contrato: arrastrar a Contrato Firmado debe ser bloqueado
        await Assert.ThrowsAsync<DomainContractFormalizationRequiredException>(() =>
            oppService.TransitionStageAsync(
                createdCrc.Opportunity.Id,
                new TransitionOpportunityStageRequestDto
                {
                    TargetStage = OpportunityStages.ContratoFirmado
                }));

        // Con contrato en Borrador (no aceptado): sigue bloqueado
        var draftContract = new Contract
        {
            ContractNumber = "CTR-TEST-2B-001",
            ClientId = activeClient.Id,
            OpportunityId = createdCrc.Opportunity.Id,
            ServiceCatalogItemId = serviceItem.Id,
            Title = "Contrato Borrador Prueba 2B",
            FeeType = "TarifaFija",
            AgreedAmount = 2000000m,
            Currency = CurrencyCodes.CRC,
            StartDateUtc = DateTime.UtcNow,
            Status = ContractStatuses.Borrador,
            IsAccepted = false,
            IsSyntheticData = true
        };
        db.Contracts.Add(draftContract);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<DomainContractFormalizationRequiredException>(() =>
            oppService.TransitionStageAsync(
                createdCrc.Opportunity.Id,
                new TransitionOpportunityStageRequestDto
                {
                    TargetStage = OpportunityStages.ContratoFirmado
                }));

        // Al registrar aceptación formal del cliente en el contrato, ya se habilita Contrato Firmado (100%, Ganada), sin crear servicio automático
        draftContract.RegisterClientAcceptance("Gerencia General Cliente");
        await db.SaveChangesAsync();

        var wonDetail = await oppService.TransitionStageAsync(
            createdCrc.Opportunity.Id,
            new TransitionOpportunityStageRequestDto
            {
                TargetStage = OpportunityStages.ContratoFirmado,
                Notes = "Contrato formalizado y aceptado."
            });

        Assert.Equal(OpportunityStages.ContratoFirmado, wonDetail.Opportunity.Stage);
        Assert.Equal(100, wonDetail.Opportunity.Probability);
        Assert.Equal(OpportunityStatuses.Ganada, wonDetail.Opportunity.Status);
        Assert.True(wonDetail.Opportunity.IsContractAccepted);
        Assert.False(await db.Services.AnyAsync(s => s.OpportunityId == createdCrc.Opportunity.Id));

        // Prohibir retroceder una oportunidad Ganada a etapas abiertas
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            oppService.TransitionStageAsync(
                createdCrc.Opportunity.Id,
                new TransitionOpportunityStageRequestDto
                {
                    TargetStage = OpportunityStages.Negociacion
                }));

        // 6. Actividades comerciales: vencidas, próximas y completadas con resultado
        var overdueAct = await oppService.CreateActivityAsync(
            createdUsd.Opportunity.Id,
            new CreateCommercialActivityRequestDto
            {
                ActivityType = "Llamada",
                Description = "Llamada de seguimiento sobre banda salarial",
                ScheduledAt = DateTime.UtcNow.AddDays(-2),
                ResponsibleName = teamMember.FullName,
                IsCompleted = false,
                IsSyntheticData = true
            });

        Assert.True(overdueAct.IsOverdue);
        Assert.Equal("Vencida", overdueAct.Status);

        var overdueFiltered = await oppService.GetOpportunitiesAsync(onlyOverdueActivities: true);
        Assert.Contains(overdueFiltered.Items, i => i.Id == createdUsd.Opportunity.Id);

        var completedAct = await oppService.UpdateActivityAsync(
            createdUsd.Opportunity.Id,
            overdueAct.Id,
            new UpdateCommercialActivityRequestDto
            {
                ActivityType = "Llamada",
                Description = "Llamada de seguimiento sobre banda salarial",
                Outcome = "Cliente confirmó presupuesto y solicitó reunión técnica",
                ScheduledAt = overdueAct.ScheduledAtUtc,
                ResponsibleName = teamMember.FullName,
                IsCompleted = true
            });

        Assert.True(completedAct.IsCompleted);
        Assert.False(completedAct.IsOverdue);
        Assert.Equal("Completada", completedAct.Status);
        Assert.Equal("Cliente confirmó presupuesto y solicitó reunión técnica", completedAct.Outcome);

        // 7. Cerrar oportunidad USD como Perdida (requiere motivo y bloquea cambios posteriores de etapa)
        var lostDetail = await oppService.CloseOpportunityLostAsync(
            createdUsd.Opportunity.Id,
            new CloseOpportunityLostRequestDto
            {
                LossReason = "Congelamiento presupuestario del cliente hasta próximo trimestre."
            });

        Assert.Equal(OpportunityStatuses.Perdida, lostDetail.Opportunity.Status);
        Assert.Equal(0m, lostDetail.Opportunity.WeightedForecastAmount);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            oppService.TransitionStageAsync(
                createdUsd.Opportunity.Id,
                new TransitionOpportunityStageRequestDto
                {
                    TargetStage = OpportunityStages.Negociacion
                }));

        // 8. Comprobar bitácora transaccional audit_logs
        var oppAuditLogs = await db.AuditLogs
            .Where(a => a.Module == "CRM - Oportunidades")
            .ToListAsync();

        Assert.True(oppAuditLogs.Count >= 6);
        Assert.All(oppAuditLogs, log =>
        {
            Assert.Equal(ActorTypes.DemoProtectedOperator, log.ActorType);
            Assert.Contains("QA Académico Bloque 2B", log.PerformedBy);
        });

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
