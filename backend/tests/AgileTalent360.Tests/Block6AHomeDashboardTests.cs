using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Controllers;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Dashboard;
using AgileTalent360.WebApi.DTOs.Erp;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AgileTalent360.Tests;

public class Block6AHomeDashboardTests
{
    private static (DbContextOptions<ApplicationDbContext> Options, bool UsingPostgres) CreateIsolatedDbOptions(string dbSuffix)
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var uniqueDbName = $"agile_talent_360_block6a_{dbSuffix}_{Guid.NewGuid():N}"[..48];
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", uniqueDbName);
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(testDbConn)
                .Options;
            return (options, true);
        }

        var inMemOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"block6a_{dbSuffix}_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return (inMemOptions, false);
    }

    private static (
        IAuditService AuditService,
        IDemoDataSeeder Seeder,
        IClientDecisionManagementService DecisionService,
        IInterviewManagementService InterviewService,
        IErpManagementService ErpService,
        IHomeDashboardService DashboardService) BuildServices(ApplicationDbContext db)
    {
        var httpCtx = new DefaultHttpContext();
        httpCtx.Items["DemoWriteAuthorized"] = true;
        httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 6A");

        var accessor = new HttpContextAccessor { HttpContext = httpCtx };
        var actorResolver = new HttpActorContextResolver(accessor);
        var auditService = new AuditService(db, actorResolver);
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();

        var seeder = new DemoDataSeeder(db, auditService);
        var decisionService = new ClientDecisionManagementService(db, auditService, config);
        var interviewService = new InterviewManagementService(db, auditService);
        var erpService = new ErpManagementService(db, auditService, actorResolver, decisionService);
        var dashboardService = new HomeDashboardService(db, erpService, interviewService, decisionService);

        return (auditService, seeder, decisionService, interviewService, erpService, dashboardService);
    }

    /// <summary>
    /// Escenario 11: Ausencia total de datos y denominadores cero (sin división por cero,
    /// sin porcentajes inventados ni antiguo 92 %, mostrando «Sin datos suficientes»).
    /// </summary>
    [Fact]
    public async Task HomeDashboard_WhenDatabaseIsEmpty_ReturnsZeroCountsAndSafeNullRatios()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("empty");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, erpService, dashboardService) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            var controller = new DashboardController(dashboardService);
            var actionResult = await controller.GetHomeDashboard();
            var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
            var dto = Assert.IsType<HomeDashboardResponseDto>(okResult.Value);

            Assert.False(dto.DataComposition.HasAnyPersistedRecords);
            Assert.Equal(0, dto.DataComposition.TotalCoreRecordsEvaluated);

            // Resumen ejecutivo todo en cero, sin valores estáticos demostrativos (12, 18, 48, 92%)
            Assert.Equal(0, dto.ExecutiveSummary.ActiveOrInExecutionServicesCount);
            Assert.Equal(0, dto.ExecutiveSummary.OpenProcessVacanciesCount);
            Assert.Equal(0, dto.ExecutiveSummary.ActiveApplicationsCount);
            Assert.Equal(0, dto.ExecutiveSummary.RegisteredCandidatesCount);
            Assert.Equal(0, dto.ExecutiveSummary.PriorityAttentionCount);

            // Denominadores cero protegidos
            Assert.Null(dto.Economics.Crc.RealizedMarginPercent);
            Assert.False(dto.Economics.Crc.HasSufficientDataForRealizedMargin);
            Assert.Null(dto.Economics.Usd.RealizedMarginPercent);
            Assert.False(dto.Economics.Usd.HasSufficientDataForRealizedMargin);

            Assert.False(dto.TalentAndBpm.HasSufficientDataForClientResponseAvg);
            Assert.Null(dto.TalentAndBpm.ObservedAvgClientResponseMinutes);
            Assert.Equal("Sin datos suficientes", dto.TalentAndBpm.ObservedAvgClientResponseDisplay);

            Assert.False(dto.TalentAndBpm.HasSufficientDataForDeadlineCompliance);
            Assert.Null(dto.TalentAndBpm.VerifiableClientDeadlineCompliancePercent);

            // Sin alertas ficticias
            Assert.Empty(dto.PriorityActions);

            // Consistencia con GET /api/erp/executive-indicators
            var erpController = new ErpController(erpService);
            var execAction = await erpController.GetExecutiveIndicators();
            var execOk = Assert.IsType<OkObjectResult>(execAction.Result);
            var execDto = Assert.IsType<ErpExecutiveIndicatorsDto>(execOk.Value);
            Assert.Equal(0m, execDto.ContractedValueCrc);
            Assert.Equal(0m, execDto.ContractedValueUsd);
            Assert.Null(execDto.RealizedMarginPercentCrc);
            Assert.Null(execDto.RealizedMarginPercentUsd);
        }
        finally
        {
            if (usingPostgres)
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }

    /// <summary>
    /// Escenarios 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12 y 14:
    /// Verifica sobre PostgreSQL aislado todos los conteos comerciales, contratos multimoneda (CRC/USD sin duplicar por vacante),
    /// servicios activos vs. pendientes de activación, vacantes vs. plazas, candidatos vs. postulaciones vs. contrataciones formales,
    /// entrevistas próximas/vencidas/válidas, exclusión BPM de anomalía temporal (estilo INT-0003), decisiones del cliente,
    /// ingresos/costos/márgenes/desviaciones ERP, priorización de Atención requerida y enlaces de navegación a expedientes.
    /// </summary>
    [Fact]
    public async Task HomeDashboard_ComprehensiveEnterpriseScenario_ValidatesAllKpisRulesCurrenciesBpmAndNavigation()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("enterprise");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, erpService, dashboardService) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            var nowUtc = DateTime.UtcNow;
            var catalogItem = await db.ServiceCatalogItems.FirstAsync(c => c.Code == "REC-SEL");
            var teamMember = new TeamMember
            {
                MemberCode = "TM-6A-01",
                FullName = "Carolina Méndez",
                Email = "cmendez@agiletalent360.cr",
                RoleTitle = "Líder Reclutamiento",
                Department = "Reclutamiento y Selección",
                IsActive = true,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-40)
            };
            db.TeamMembers.Add(teamMember);
            await db.SaveChangesAsync();

            // 1. Clientes: 2 activos (1 sintético, 1 real) + 1 inactivo
            var clientCrc = new Client
            {
                ClientCode = "CLI-6A-001",
                Name = "Corporación Valle Central S.A.",
                TaxId = "3-101-600001",
                Industry = "Finanzas",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-30)
            };
            var clientUsd = new Client
            {
                ClientCode = "CLI-6A-002",
                Name = "Global Cloud Labs CR",
                TaxId = "3-101-600002",
                Industry = "Tecnología",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-25)
            };
            var clientInactive = new Client
            {
                ClientCode = "CLI-6A-003",
                Name = "Cliente Histórico Inactivo",
                TaxId = "3-101-600003",
                Industry = "Comercio",
                Country = "Costa Rica",
                IsActive = false,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-60)
            };
            db.Clients.AddRange(clientCrc, clientUsd, clientInactive);
            await db.SaveChangesAsync();

            var contactCrc = new ClientContact
            {
                ClientId = clientCrc.Id,
                FullName = "Laura Solano",
                JobTitle = "Directora RRHH",
                Email = "lsolano@vallecentral.cr",
                IsPrimary = true,
                IsActive = true,
                IsSyntheticData = false
            };
            db.ClientContacts.Add(contactCrc);
            await db.SaveChangesAsync();

            // 2. Oportunidades: 2 abiertas (1 en Negociacion CRC, 1 en PropuestaEnviada USD), 3 ganadas, 1 perdida
            var oppOpenNegCrc = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-001",
                ClientId = clientCrc.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Búsqueda Jefaturas Comerciales",
                Stage = OpportunityStages.Negociacion,
                Status = OpportunityStatuses.Abierta,
                EstimatedAmount = 2_000_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 80,
                ResponsibleName = "Valeria Rojas",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-15)
            };
            var oppOpenPropUsd = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-002",
                ClientId = clientUsd.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Staffing Ingenieros Datos",
                Stage = OpportunityStages.PropuestaEnviada,
                Status = OpportunityStatuses.Abierta,
                EstimatedAmount = 4_500m,
                Currency = CurrencyCodes.USD,
                Probability = 60,
                ResponsibleName = "Valeria Rojas",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-12)
            };
            var oppWonCrc1 = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-003",
                ClientId = clientCrc.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Reclutamiento Gerencial CRC",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 3_000_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 100,
                ResponsibleName = "Valeria Rojas",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-20)
            };
            var oppWonCrc2 = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-004",
                ClientId = clientCrc.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Evaluación Ejecutiva Pendiente Orden",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 1_200_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 100,
                ResponsibleName = "Valeria Rojas",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-10)
            };
            var oppWonUsd = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-005",
                ClientId = clientUsd.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Headhunting Cloud Architect USD",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 6_000m,
                Currency = CurrencyCodes.USD,
                Probability = 100,
                ResponsibleName = "Valeria Rojas",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-18)
            };
            var oppLost = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-006",
                ClientId = clientUsd.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Proceso Desestimado",
                Stage = OpportunityStages.PropuestaEnviada,
                Status = OpportunityStatuses.Perdida,
                EstimatedAmount = 1_500m,
                Currency = CurrencyCodes.USD,
                Probability = 60,
                ResponsibleName = "Valeria Rojas",
                LossReason = "Presupuesto pospuesto",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-22)
            };
            db.CommercialOpportunities.AddRange(
                oppOpenNegCrc, oppOpenPropUsd, oppWonCrc1, oppWonCrc2, oppWonUsd, oppLost);
            await db.SaveChangesAsync();

            // 3. Contratos: 3 aceptados (CRC 3,000,000 + CRC 1,200,000 = CRC 4,200,000; USD 6,000) + 1 borrador no aceptado
            var ctrCrcActive = new Contract
            {
                ContractNumber = "CTR-6A-001",
                ClientId = clientCrc.Id,
                OpportunityId = oppWonCrc1.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Contrato Reclutamiento CRC",
                FeeType = "TarifaFija",
                AgreedAmount = 3_000_000m,
                Currency = CurrencyCodes.CRC,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-18),
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-19)
            };
            ctrCrcActive.RegisterClientAcceptance("Laura Solano", nowUtc.AddDays(-18));

            var ctrCrcWithoutService = new Contract
            {
                ContractNumber = "CTR-6A-002",
                ClientId = clientCrc.Id,
                OpportunityId = oppWonCrc2.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Contrato Aceptado Sin Orden de Servicio",
                FeeType = "TarifaFija",
                AgreedAmount = 1_200_000m,
                Currency = CurrencyCodes.CRC,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-5),
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-6)
            };
            ctrCrcWithoutService.RegisterClientAcceptance("Laura Solano", nowUtc.AddDays(-5));

            var ctrUsdPendingSvc = new Contract
            {
                ContractNumber = "CTR-6A-003",
                ClientId = clientUsd.Id,
                OpportunityId = oppWonUsd.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Contrato Headhunting USD",
                FeeType = "TarifaFija",
                AgreedAmount = 6_000m,
                Currency = CurrencyCodes.USD,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-14),
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-15)
            };
            ctrUsdPendingSvc.RegisterClientAcceptance("CTO Global Cloud", nowUtc.AddDays(-14));

            var ctrDraft = new Contract
            {
                ContractNumber = "CTR-6A-004",
                ClientId = clientCrc.Id,
                OpportunityId = oppOpenNegCrc.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Borrador No Aceptado",
                FeeType = "Porcentaje",
                AgreedAmount = 9_999_999m,
                Currency = CurrencyCodes.CRC,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-1)
            };
            db.Contracts.AddRange(ctrCrcActive, ctrCrcWithoutService, ctrUsdPendingSvc, ctrDraft);
            await db.SaveChangesAsync();

            // 4. Servicios: 1 Activo (con 3 vacantes vinculadas para probar NO duplicación de valor contratado) + 1 PendienteActivacion
            var svcActiveCrc = new Service
            {
                ServiceCode = "SRV-6A-001",
                ClientId = clientCrc.Id,
                OpportunityId = oppWonCrc1.Id,
                ContractId = ctrCrcActive.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Description = "[Resp:Carolina Méndez — Líder Reclutamiento] Servicio Activo Multivacante",
                Status = ServiceStatuses.Activo,
                StartDateUtc = nowUtc.AddDays(-17),
                IsSyntheticData = false
            };
            var svcPendingUsd = new Service
            {
                ServiceCode = "SRV-6A-002",
                ClientId = clientUsd.Id,
                OpportunityId = oppWonUsd.Id,
                ContractId = ctrUsdPendingSvc.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Description = "Servicio en preparación pendiente de activación",
                Status = ServiceStatuses.PendienteActivacion,
                StartDateUtc = nowUtc.AddDays(-3),
                IsSyntheticData = true
            };
            db.Services.AddRange(svcActiveCrc, svcPendingUsd);
            await db.SaveChangesAsync();

            // 5. Vacantes vinculadas a SRV-6A-001: 1 Activa (3 plazas, meta vencida), 1 EnEvaluacion (2 plazas), 1 Cerrada (1 plaza) => 2 procesos abiertos pero 5 plazas abiertas
            var vacOpenOverdue = new JobPosition
            {
                JobCode = "VAC-6A-001",
                ServiceId = svcActiveCrc.Id,
                ClientId = clientCrc.Id,
                ResponsibleTeamMemberId = teamMember.Id,
                ResponsibleName = teamMember.FullName,
                Title = "Gerente de Riesgo Financiero",
                Description = "Liderazgo integral de riesgo financiero.",
                Location = "San José",
                PlazasCount = 3,
                Status = JobPositionStatuses.Activa,
                Priority = JobPositionPriorities.Critica,
                OpenedAtUtc = nowUtc.AddDays(-16),
                TargetFillDateUtc = nowUtc.AddDays(-2), // Meta vencida
                IsSyntheticData = false
            };
            var vacInEval = new JobPosition
            {
                JobCode = "VAC-6A-002",
                ServiceId = svcActiveCrc.Id,
                ClientId = clientCrc.Id,
                ResponsibleTeamMemberId = teamMember.Id,
                ResponsibleName = teamMember.FullName,
                Title = "Especialista de Cumplimiento",
                Description = "Monitoreo regulatorio.",
                Location = "Heredia",
                PlazasCount = 2,
                Status = JobPositionStatuses.EnEvaluacion,
                Priority = JobPositionPriorities.Alta,
                OpenedAtUtc = nowUtc.AddDays(-14),
                TargetFillDateUtc = nowUtc.AddDays(10),
                IsSyntheticData = false
            };
            var vacClosed = new JobPosition
            {
                JobCode = "VAC-6A-003",
                ServiceId = svcActiveCrc.Id,
                ClientId = clientCrc.Id,
                ResponsibleTeamMemberId = teamMember.Id,
                ResponsibleName = teamMember.FullName,
                Title = "Analista Senior Contable",
                Description = "Cierre contable corporativo.",
                Location = "Escazú",
                PlazasCount = 1,
                Status = JobPositionStatuses.Cerrada,
                Priority = JobPositionPriorities.Media,
                OpenedAtUtc = nowUtc.AddDays(-16),
                ClosedAtUtc = nowUtc.AddDays(-1),
                IsSyntheticData = false
            };
            db.JobPositions.AddRange(vacOpenOverdue, vacInEval, vacClosed);
            await db.SaveChangesAsync();

            // 6. Candidatos (2 personas únicas) vs Postulaciones (4 postulaciones distintas!)
            var cand1 = new Candidate
            {
                CandidateCode = "CAN-6A-001",
                FullName = "Mariana Brenes Mora",
                Email = "mbrenes@correo.cr",
                Headline = "Jefa de Riesgo",
                Skills = "Riesgos, Basilea, SQL",
                ExperienceSummary = "8 años en banca corporativa",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-15)
            };
            var cand2 = new Candidate
            {
                CandidateCode = "CAN-6A-002",
                FullName = "Esteban Quirós Vega",
                Email = "equiros@correo.cr",
                Headline = "Auditor Senior",
                Skills = "Auditoría, NIIF, Excel",
                ExperienceSummary = "6 años en firmas financieras",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-14)
            };
            db.Candidates.AddRange(cand1, cand2);
            await db.SaveChangesAsync();

            // Postulación 1: TernaFinal con decisión del cliente VENCIDA
            var app1OverdueDec = new JobApplication
            {
                JobPositionId = vacOpenOverdue.Id,
                CandidateId = cand1.Id,
                Status = JobApplicationStatuses.TernaFinal,
                ApplicationDateUtc = nowUtc.AddDays(-12),
                IsSyntheticData = false
            };
            // Postulación 2: OfertaPresentada con APROBACIÓN del cliente pero AÚN NO Contratado (NO debe contarse como contratación formal)
            var app2ApprovedNotHired = new JobApplication
            {
                JobPositionId = vacInEval.Id,
                CandidateId = cand1.Id,
                Status = JobApplicationStatuses.OfertaPresentada,
                ApplicationDateUtc = nowUtc.AddDays(-11),
                IsSyntheticData = false
            };
            // Postulación 3: EnEntrevistas con entrevista favorable + 1 entrevista vencida + 1 anomalía histórica
            var app3Interviews = new JobApplication
            {
                JobPositionId = vacInEval.Id,
                CandidateId = cand2.Id,
                Status = JobApplicationStatuses.EnEntrevistas,
                ApplicationDateUtc = nowUtc.AddDays(-10),
                IsSyntheticData = true
            };
            // Postulación 4: Contratado formalmente
            var app4FormalHire = new JobApplication
            {
                JobPositionId = vacClosed.Id,
                CandidateId = cand2.Id,
                Status = JobApplicationStatuses.Contratado,
                ApplicationDateUtc = nowUtc.AddDays(-15),
                IsSyntheticData = false
            };
            db.JobApplications.AddRange(app1OverdueDec, app2ApprovedNotHired, app3Interviews, app4FormalHire);
            await db.SaveChangesAsync();

            // 7. Entrevistas: 1 próxima, 1 vencida pendiente, 1 completada válida Favorable, 1 anomalía histórica (CompletedAtUtc 3 días antes de ScheduledAtUtc)
            var ivUpcoming = new Interview
            {
                JobApplicationId = app3Interviews.Id,
                InterviewType = "Entrevista con Cliente / Gerencia",
                ModalityOrLocation = "[Mod:Virtual] Videollamada Teams",
                InterviewerName = "Carolina Méndez",
                ScheduledAtUtc = nowUtc.AddHours(12),
                Status = InterviewStatuses.Programada,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-1)
            };
            var ivOverdue = new Interview
            {
                JobApplicationId = app3Interviews.Id,
                InterviewType = "Entrevista Técnica y Competencias",
                ModalityOrLocation = "[Mod:Virtual] Videollamada Teams",
                InterviewerName = "Carolina Méndez",
                ScheduledAtUtc = nowUtc.AddDays(-2),
                Status = InterviewStatuses.Programada,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-5)
            };
            var ivCompletedValid = new Interview
            {
                JobApplicationId = app3Interviews.Id,
                InterviewType = "Entrevista Inicial de Filtro",
                ModalityOrLocation = "[Mod:Virtual] Videollamada Teams",
                InterviewerName = "Carolina Méndez",
                ScheduledAtUtc = nowUtc.AddDays(-6),
                CompletedAtUtc = nowUtc.AddDays(-6).AddMinutes(45),
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                FeedbackNotes = "Excelente dominio técnico",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-7)
            };
            var ivHistoricalAnomaly = new Interview
            {
                JobApplicationId = app1OverdueDec.Id,
                InterviewType = "Entrevista Técnica Histórica",
                ModalityOrLocation = "[Mod:Virtual] Videollamada Teams",
                InterviewerName = "Carolina Méndez",
                ScheduledAtUtc = nowUtc.AddDays(-4),
                CompletedAtUtc = nowUtc.AddDays(-7), // Anomalía histórica como INT-0003: realizada 3 días antes de lo programado
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                FeedbackNotes = "Dato sintético con inconsistencia histórica conocida",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-8)
            };
            db.Interviews.AddRange(ivUpcoming, ivOverdue, ivCompletedValid, ivHistoricalAnomaly);
            await db.SaveChangesAsync();

            // 8. Decisiones del cliente: 1 pendiente vencida + 1 respondida Aceptado en plazo (360 min = 6.0 h)
            var presented2Utc = nowUtc.AddDays(-5);
            var decOverdue = new ClientDecision
            {
                JobApplicationId = app1OverdueDec.Id,
                DecisionDeadlineUtc = nowUtc.AddDays(-1), // Vencida
                DecisionStatus = ClientDecisionStatuses.Pendiente,
                DecidedByContact = contactCrc.FullName,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-6)
            };
            var decApprovedValid = new ClientDecision
            {
                JobApplicationId = app2ApprovedNotHired.Id,
                DecisionDeadlineUtc = presented2Utc.AddDays(2),
                DecisionStatus = ClientDecisionStatuses.Aceptado,
                DecisionDateUtc = presented2Utc.AddMinutes(360), // Respondida en 360 min dentro del plazo
                DecidedByContact = contactCrc.FullName,
                Observations = "Candidata aprobada para oferta económica",
                IsSyntheticData = false,
                CreatedAtUtc = presented2Utc
            };
            db.ClientDecisions.AddRange(decOverdue, decApprovedValid);
            await db.SaveChangesAsync();

            // 9. Movimientos ERP en SRV-6A-001 (CRC):
            // Ingreso Facturado parcialmente cobrado: Monto 1,500,000 CRC, Cobrado 500,000 CRC => Facturado pend. cobro = 1,000,000 CRC
            // Costo Estimado: 400,000 CRC (aislado) | Costo Real: 300,000 CRC => Resultado = 1,200,000 CRC | Margen = 80.00 %
            db.ServiceRevenueEntries.Add(new ServiceRevenueEntry
            {
                RevenueCode = "ING-6A-0001",
                ClientId = clientCrc.Id,
                ContractId = ctrCrcActive.Id,
                ServiceId = svcActiveCrc.Id,
                RecordedByName = "Finanzas Demo",
                EntryType = ErpEntryTypes.Registro,
                EconomicStatus = RevenueEconomicStatuses.ParcialmenteCobrado,
                Concept = "Primer hito de reclutamiento",
                Amount = 1_500_000m,
                CollectedAmount = 500_000m,
                Currency = CurrencyCodes.CRC,
                EffectiveDateUtc = nowUtc.AddDays(-4),
                BilledAtUtc = nowUtc.AddDays(-4),
                CollectedAtUtc = nowUtc.AddDays(-2),
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-4)
            });
            db.ServiceCostEntries.AddRange(
                new ServiceCostEntry
                {
                    CostCode = "CST-6A-0001",
                    ClientId = clientCrc.Id,
                    ContractId = ctrCrcActive.Id,
                    ServiceId = svcActiveCrc.Id,
                    RecordedByName = "Finanzas Demo",
                    EntryType = ErpEntryTypes.Registro,
                    CostNature = CostNatures.Estimado,
                    CostCategory = CostCategories.HorasReclutamiento,
                    Concept = "Presupuesto estimado horas",
                    Amount = 400_000m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = nowUtc.AddDays(-10),
                    IsSyntheticData = true,
                    CreatedAtUtc = nowUtc.AddDays(-10)
                },
                new ServiceCostEntry
                {
                    CostCode = "CST-6A-0002",
                    ClientId = clientCrc.Id,
                    ContractId = ctrCrcActive.Id,
                    ServiceId = svcActiveCrc.Id,
                    RecordedByName = "Finanzas Demo",
                    EntryType = ErpEntryTypes.Registro,
                    CostNature = CostNatures.Real,
                    CostCategory = CostCategories.HorasReclutamiento,
                    Concept = "Horas reales ejecutadas",
                    Amount = 300_000m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = nowUtc.AddDays(-3),
                    IsSyntheticData = true,
                    CreatedAtUtc = nowUtc.AddDays(-3)
                });
            await db.SaveChangesAsync();

            // Ejecutar Dashboard de Inicio
            var home = await dashboardService.GetHomeDashboardAsync(dueSoonHours: 24);
            var exec = await erpService.GetExecutiveIndicatorsAsync();

            // Verificación de composición mixta (datos reales + sintéticos)
            Assert.True(home.DataComposition.HasAnyPersistedRecords);
            Assert.True(home.DataComposition.ContainsSyntheticDemoData);
            Assert.True(home.DataComposition.ContainsOperationalRealData);

            // Escenarios 1 y 2: Comercial y Contratos por moneda (sin duplicar los ₡3.000.000 por tener 3 vacantes)
            Assert.Equal(2, home.CommercialAndServices.ActiveClientsCount);
            Assert.Equal(1, home.CommercialAndServices.InactiveClientsCount);
            Assert.Equal(2, home.CommercialAndServices.OpenOpportunitiesCount);
            Assert.Equal(1, home.CommercialAndServices.InNegotiationOpportunitiesCount);
            Assert.Equal(1, home.CommercialAndServices.ProposalSentOpportunitiesCount);
            Assert.Equal(3, home.CommercialAndServices.WonOpportunitiesCount);
            Assert.Equal(1, home.CommercialAndServices.LostOpportunitiesCount);

            Assert.Equal(3, home.CommercialAndServices.AcceptedContractsCount);
            Assert.Equal(1, home.CommercialAndServices.PendingOrDraftContractsCount);
            Assert.Equal(4_200_000.00m, home.CommercialAndServices.ContractedValueCrc);
            Assert.Equal(6_000.00m, home.CommercialAndServices.ContractedValueUsd);

            // Escenario 3: Servicios activos vs pendientes de activación (1 orden pendiente + 1 contrato aceptado sin orden = 2)
            Assert.Equal(1, home.CommercialAndServices.ActiveOrInExecutionServicesCount);
            Assert.Equal(1, home.CommercialAndServices.PendingActivationServiceOrdersCount);
            Assert.Equal(1, home.CommercialAndServices.AcceptedContractsAwaitingServiceOrderCount);
            Assert.Equal(2, home.CommercialAndServices.PendingActivationTotalCount);

            // Escenario 4 y 5: Vacantes vs plazas, Candidatos vs postulaciones vs contrataciones formales
            Assert.Equal(1, home.TalentAndBpm.OpenActiveVacanciesCount);
            Assert.Equal(1, home.TalentAndBpm.InEvaluationVacanciesCount);
            Assert.Equal(2, home.TalentAndBpm.OpenProcessVacanciesCount);
            Assert.Equal(5, home.TalentAndBpm.OpenProcessPlazasCount); // 3 + 2 plazas != 2 vacantes
            Assert.Equal(1, home.TalentAndBpm.ClosedVacanciesCount);

            Assert.Equal(2, home.TalentAndBpm.RegisteredCandidatesCount);
            Assert.Equal(4, home.TalentAndBpm.TotalApplicationsCount);
            Assert.Equal(3, home.TalentAndBpm.ActiveApplicationsCount);
            Assert.Equal(2, home.TalentAndBpm.FinalistStageApplicationsCount); // 1 TernaFinal + 1 OfertaPresentada
            Assert.Equal(1, home.TalentAndBpm.FormalHiresCount); // Solo app4FormalHire; app2 aprobada NO cuenta como contratación
            Assert.Equal(1, home.TalentAndBpm.ClientApprovedPendingHireTransitionCount);

            // Escenarios 6, 7 y 8: Entrevistas, Decisiones y Exclusión de anomalía BPM
            Assert.Equal(4, home.TalentAndBpm.TotalInterviewsCount);
            Assert.Equal(1, home.TalentAndBpm.UpcomingInterviewsCount);
            Assert.Equal(1, home.TalentAndBpm.OverduePendingInterviewsCount);
            Assert.Equal(2, home.TalentAndBpm.CompletedInterviewsCount);
            Assert.Equal(1, home.TalentAndBpm.BpmValidCompletedInterviewsCount);
            Assert.Equal(1, home.TalentAndBpm.ExcludedInterviewAnomaliesCount);
            Assert.Contains(home.TalentAndBpm.ExcludedAnomaliesSummaries, s => s.Contains($"INT-{ivHistoricalAnomaly.Id:D4}"));

            Assert.Equal(2, home.TalentAndBpm.PresentedFinalistsCount);
            Assert.Equal(1, home.TalentAndBpm.PendingClientDecisionsCount);
            Assert.Equal(1, home.TalentAndBpm.OverdueClientDecisionsCount);
            Assert.True(home.TalentAndBpm.HasSufficientDataForClientResponseAvg);
            Assert.Equal(360.0m, home.TalentAndBpm.ObservedAvgClientResponseMinutes);
            Assert.True(home.TalentAndBpm.HasSufficientDataForDeadlineCompliance);
            Assert.Equal(100.0m, home.TalentAndBpm.VerifiableClientDeadlineCompliancePercent);

            // Separación estricta de meta teórica Bizagi (-33,5 %)
            Assert.True(home.TalentAndBpm.AcademicBizagiReference.IsAcademicSimulationOnly);
            Assert.Equal(33.50m, home.TalentAndBpm.AcademicBizagiReference.TheoreticalReductionPercentage);

            // Escenarios 9 y 10: Monedas CRC y USD separadas, ingresos vs cobros vs costos reales vs estimados
            Assert.Equal(4_200_000.00m, home.Economics.Crc.ContractedValue);
            Assert.Equal(1_500_000.00m, home.Economics.Crc.RecognizedRevenue);
            Assert.Equal(500_000.00m, home.Economics.Crc.CollectedRevenue);
            Assert.Equal(1_000_000.00m, home.Economics.Crc.BilledPendingCollectionRevenue);
            Assert.Equal(400_000.00m, home.Economics.Crc.EstimatedCosts);
            Assert.Equal(300_000.00m, home.Economics.Crc.RealCosts);
            Assert.Equal(1_200_000.00m, home.Economics.Crc.RealizedResult);
            Assert.Equal(80.00m, home.Economics.Crc.RealizedMarginPercent);

            Assert.Equal(6_000.00m, home.Economics.Usd.ContractedValue);
            Assert.Equal(0m, home.Economics.Usd.RecognizedRevenue);
            Assert.Null(home.Economics.Usd.RealizedMarginPercent);
            Assert.False(home.Economics.Usd.HasSufficientDataForRealizedMargin);

            // Coherencia exacta entre /api/dashboard/home y /api/erp/executive-indicators
            Assert.Equal(exec.ContractedValueCrc, home.Economics.Crc.ContractedValue);
            Assert.Equal(exec.ContractedValueUsd, home.Economics.Usd.ContractedValue);
            Assert.Equal(exec.RealizedResultCrc, home.Economics.Crc.RealizedResult);
            Assert.Equal(exec.RealizedMarginPercentCrc, home.Economics.Crc.RealizedMarginPercent);

            // Escenarios 12 y 14: Alertas de Atención Requerida reales y navegación directa a expedientes
            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "DecisionClienteVencida" &&
                a.Navigation.Module == "talento-seguimiento" &&
                a.Navigation.EntityType == "clientDecision" &&
                a.Navigation.EntityId == decOverdue.Id);

            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "EntrevistaVencida" &&
                a.Navigation.Module == "talento-entrevistas" &&
                a.Navigation.EntityType == "interview" &&
                a.Navigation.EntityId == ivOverdue.Id);

            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "VacantePrioritariaVencida" &&
                a.Navigation.Module == "talento-vacantes" &&
                a.Navigation.EntityType == "vacancy" &&
                a.Navigation.EntityId == vacOpenOverdue.Id);

            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "ServicioPendienteActivacion" &&
                a.Navigation.Module == "servicios" &&
                a.Navigation.EntityType == "service" &&
                a.Navigation.EntityId == svcPendingUsd.Id);

            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "ContratoSinServicioActivado" &&
                a.Navigation.Module == "servicios" &&
                a.Navigation.EntityType == "activateServiceForContract" &&
                a.Navigation.EntityId == ctrCrcWithoutService.Id);

            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "AprobacionPendienteContratacion" &&
                a.Navigation.Module == "talento-candidatos" &&
                a.Navigation.EntityType == "candidate" &&
                a.Navigation.EntityId == cand1.Id);
        }
        finally
        {
            if (usingPostgres)
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }

    /// <summary>
    /// Escenarios 10, 13 y 15:
    /// Verifica detección de servicios en pérdida económica ERP, protección de lectura sin mutación sobre la línea base BTI29
    /// sembrada por DemoDataSeeder (8 vacantes BTI29, 15 postulaciones BTI29, DEC-0001) y compatibilidad relacional para Metabase.
    /// </summary>
    [Fact]
    public async Task HomeDashboard_ProtectsBti29Baseline_DetectsErpLosses_AndPreservesMetabaseRelationalQueries()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("bti29");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, _, dashboardService) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();
            var seedResult = await seeder.SeedControlledDemoScenarioAsync();
            Assert.False(seedResult.WasAlreadySeeded);

            // Incorporar decisión DEC-0001 y entrevista anómala histórica estilo INT-0003 sobre las postulaciones BTI29
            var ternaApp = await db.JobApplications.FirstAsync(a => a.Status == JobApplicationStatuses.TernaFinal);
            db.ClientDecisions.Add(new ClientDecision
            {
                JobApplicationId = ternaApp.Id,
                DecisionDeadlineUtc = DateTime.UtcNow.AddDays(-3),
                DecisionStatus = ClientDecisionStatuses.Pendiente,
                DecidedByContact = "Contacto Demo BTI29",
                Observations = "Caso equivalente a DEC-0001 vencido",
                IsSyntheticData = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-7)
            });
            db.Interviews.Add(new Interview
            {
                JobApplicationId = ternaApp.Id,
                InterviewType = "Entrevista Histórica INT-0003",
                ModalityOrLocation = "[Mod:Virtual] Teams",
                InterviewerName = "Reclutadora Demo",
                ScheduledAtUtc = new DateTime(2026, 12, 3, 16, 0, 0, DateTimeKind.Utc),
                CompletedAtUtc = new DateTime(2026, 11, 30, 15, 0, 0, DateTimeKind.Utc),
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                IsSyntheticData = true,
                CreatedAtUtc = new DateTime(2026, 11, 28, 14, 0, 0, DateTimeKind.Utc)
            });
            await db.SaveChangesAsync();

            var vacCountBefore = await db.JobPositions.CountAsync();
            var appCountBefore = await db.JobApplications.CountAsync();
            var decCountBefore = await db.ClientDecisions.CountAsync();
            var ivCountBefore = await db.Interviews.CountAsync();
            var auditCountBefore = await db.AuditLogs.CountAsync();

            Assert.Equal(8, vacCountBefore);
            Assert.Equal(15, appCountBefore);
            Assert.Equal(1, decCountBefore);
            Assert.Equal(1, ivCountBefore);

            // Agregar un costo real sobre el servicio demo para verificar alerta de pérdida realizada sin ingresos
            var demoService = await db.Services.FirstAsync();
            db.ServiceCostEntries.Add(new ServiceCostEntry
            {
                CostCode = "CST-BTI-0001",
                ClientId = demoService.ClientId,
                ContractId = demoService.ContractId,
                ServiceId = demoService.Id,
                RecordedByName = "QA Bloque 6A",
                EntryType = ErpEntryTypes.Registro,
                CostNature = CostNatures.Real,
                CostCategory = CostCategories.PublicacionesCaptacion,
                Concept = "Pauta inicial reclutamiento",
                Amount = 95_000m,
                Currency = CurrencyCodes.CRC,
                EffectiveDateUtc = DateTime.UtcNow.AddHours(-2),
                IsSyntheticData = true,
                CreatedAtUtc = DateTime.UtcNow.AddHours(-2)
            });
            await db.SaveChangesAsync();

            var home = await dashboardService.GetHomeDashboardAsync();

            // Todos los registros BTI29 + costo sintético están marcados como datos sintéticos de demostración
            Assert.True(home.DataComposition.ContainsSyntheticDemoData);
            Assert.False(home.DataComposition.ContainsOperationalRealData);
            Assert.Equal(8, home.TalentAndBpm.TotalVacanciesCount);
            Assert.Equal(15, home.TalentAndBpm.TotalApplicationsCount);

            // Detecta pérdida económica realizada y genera alerta crítica navegable a ERP
            Assert.Equal(1, home.Economics.LossOrDeviationServicesCount);
            Assert.Single(home.Economics.ServicesWithDeviationsOrLosses);
            Assert.Contains(home.PriorityActions, a =>
                a.CategoryCode == "DesviacionEconomicaCritica" &&
                a.Navigation.Module == "erp" &&
                a.Navigation.EntityId == demoService.Id);

            // La consulta de Inicio es estrictamente de lectura: no altera BTI29 ni audit_logs
            Assert.Equal(vacCountBefore, await db.JobPositions.CountAsync());
            Assert.Equal(appCountBefore, await db.JobApplications.CountAsync());
            Assert.Equal(decCountBefore, await db.ClientDecisions.CountAsync());
            Assert.Equal(ivCountBefore, await db.Interviews.CountAsync());
            Assert.Equal(auditCountBefore + 0, await db.AuditLogs.CountAsync());

            // Compatibilidad relacional con vistas analíticas estilo Metabase sobre PostgreSQL
            if (usingPostgres)
            {
                var publicTablesCount = await db.Database
                    .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'")
                    .SingleAsync();
                Assert.True(publicTablesCount >= 19);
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

    [Fact]
    public async Task HomeDashboard_DueSoonWindowAndAcademicBizagiSeparation_ClampsHoursAndGeneratesUpcomingAlerts()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("duesoon");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, _, dashboardService) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            var nowUtc = DateTime.UtcNow;
            var catalogItem = await db.ServiceCatalogItems.FirstAsync(c => c.Code == "REC-SEL");

            var client = new Client
            {
                ClientCode = "CLI-6A-DS1",
                Name = "Cliente Compromisos Próximos",
                TaxId = "3-101-600991",
                Industry = "Servicios",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = false
            };
            db.Clients.Add(client);
            await db.SaveChangesAsync();

            var opp = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6A-DS1",
                ClientId = client.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Oportunidad Compromiso Próximo",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 1_000_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 100,
                ResponsibleName = "Valeria Rojas",
                IsSyntheticData = false
            };
            db.CommercialOpportunities.Add(opp);
            await db.SaveChangesAsync();

            var contract = new Contract
            {
                ContractNumber = "CTR-6A-DS1",
                ClientId = client.Id,
                OpportunityId = opp.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Title = "Contrato Compromisos",
                FeeType = "TarifaFija",
                AgreedAmount = 1_000_000m,
                Currency = CurrencyCodes.CRC,
                StartDateUtc = nowUtc.AddDays(-5),
                IsSyntheticData = false
            };
            contract.RegisterClientAcceptance("Gerencia Cliente", nowUtc.AddDays(-5));
            db.Contracts.Add(contract);
            await db.SaveChangesAsync();

            var service = new Service
            {
                ServiceCode = "SRV-6A-DS1",
                ClientId = client.Id,
                OpportunityId = opp.Id,
                ContractId = contract.Id,
                ServiceCatalogItemId = catalogItem.Id,
                Description = "Servicio Activo",
                Status = ServiceStatuses.EnEjecucion,
                StartDateUtc = nowUtc.AddDays(-4),
                IsSyntheticData = false
            };
            db.Services.Add(service);
            await db.SaveChangesAsync();

            var vacancy = new JobPosition
            {
                JobCode = "VAC-6A-DS1",
                ServiceId = service.Id,
                ClientId = client.Id,
                Title = "Coordinador de Operaciones",
                Description = "Coordinación operativa",
                Location = "San José",
                PlazasCount = 1,
                Status = JobPositionStatuses.EnEvaluacion,
                Priority = JobPositionPriorities.Alta,
                OpenedAtUtc = nowUtc.AddDays(-4),
                IsSyntheticData = false
            };
            db.JobPositions.Add(vacancy);

            var candidate = new Candidate
            {
                CandidateCode = "CAN-6A-DS1",
                FullName = "Daniela Mora Castro",
                Email = "dmora@correo.cr",
                Headline = "Coordinadora",
                Skills = "Operaciones",
                IsSyntheticData = false
            };
            db.Candidates.Add(candidate);
            await db.SaveChangesAsync();

            var app = new JobApplication
            {
                JobPositionId = vacancy.Id,
                CandidateId = candidate.Id,
                Status = JobApplicationStatuses.TernaFinal,
                ApplicationDateUtc = nowUtc.AddDays(-3),
                IsSyntheticData = false
            };
            db.JobApplications.Add(app);
            await db.SaveChangesAsync();

            // Decisión pendiente cuyo plazo vence en 6 horas (dentro de ventana de 48h, fuera de ventana mínima de 1h)
            db.ClientDecisions.Add(new ClientDecision
            {
                JobApplicationId = app.Id,
                DecisionDeadlineUtc = nowUtc.AddHours(6),
                DecisionStatus = ClientDecisionStatuses.Pendiente,
                DecidedByContact = "Gerencia Cliente",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-1)
            });
            await db.SaveChangesAsync();

            var invalidNegativeFallback = await dashboardService.GetHomeDashboardAsync(dueSoonHours: -25);
            Assert.Equal(AcademicBpmBenchmarks.DefaultDueSoonThresholdHours, invalidNegativeFallback.AppliedDueSoonThresholdHours);

            var oneHourWindow = await dashboardService.GetHomeDashboardAsync(dueSoonHours: 1);
            Assert.Equal(1, oneHourWindow.AppliedDueSoonThresholdHours);
            Assert.DoesNotContain(oneHourWindow.PriorityActions, a => a.CategoryCode == "CompromisoProximoVencer");

            var defaultWindow = await dashboardService.GetHomeDashboardAsync(dueSoonHours: 48);
            Assert.Equal(48, defaultWindow.AppliedDueSoonThresholdHours);
            Assert.Contains(defaultWindow.PriorityActions, a =>
                a.CategoryCode == "CompromisoProximoVencer" &&
                a.Navigation.Module == "talento-seguimiento");

            // Meta académica Bizagi separada explícitamente de resultados observados (sin respuestas cerradas aún)
            Assert.True(defaultWindow.TalentAndBpm.AcademicBizagiReference.IsAcademicSimulationOnly);
            Assert.Equal(AcademicBpmBenchmarks.AsIsMinutes, defaultWindow.TalentAndBpm.AcademicBizagiReference.AsIsCycleMinutes);
            Assert.Equal(AcademicBpmBenchmarks.ToBeEstimatedMinutes, defaultWindow.TalentAndBpm.AcademicBizagiReference.ToBeEstimatedCycleMinutes);
            Assert.Equal(AcademicBpmBenchmarks.ExpectedReductionPercentage, defaultWindow.TalentAndBpm.AcademicBizagiReference.TheoreticalReductionPercentage);
            Assert.False(defaultWindow.TalentAndBpm.HasSufficientDataForClientResponseAvg);
            Assert.Equal("Sin datos suficientes", defaultWindow.TalentAndBpm.ObservedAvgClientResponseDisplay);
        }
        finally
        {
            if (usingPostgres)
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }

    [Fact]
    public async Task SystemInfoController_ExposesBlock6AExecutiveHomeDashboardMetadata()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("sysinfo");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, _, _) = BuildServices(db);
            var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
            var controller = new SystemInfoController(db, seeder, config);
            var result = controller.GetInfo();
            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);

            var json = System.Text.Json.JsonSerializer.Serialize(ok.Value);
            Assert.Contains("Bloque 6A", json);
            Assert.Contains("Dashboard de Inicio", json);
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
