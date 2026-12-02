using System.Text;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Controllers;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Reports;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AgileTalent360.Tests;

/// <summary>
/// Pruebas automatizadas del Bloque 6B — Módulo de Reportes Gerenciales Integrados.
/// Cubre sobre PostgreSQL aislado:
/// 1) Reporte comercial (clientes, oportunidades por etapa/estado, contratos aceptados, servicios contratados por cliente).
/// 2) Separación estricta de monedas CRC y USD sin mezclar montos ni confundir oportunidades ganadas con cobros recibidos.
/// 3) Reporte de vacantes y reclutamiento (vacantes != plazas != candidatos únicos != postulaciones, etapas y procesos cerrados).
/// 4) Reporte de entrevistas y selección (programadas, reprogramadas, realizadas, canceladas, inasistencias, vencidas, evaluación manual sin contratación automática).
/// 5) Reporte de decisiones del cliente y BPM (presentaciones, pendientes, definitivas, solicitudes de info, vencidos, tiempos observados, cumplimiento de plazo solo cuando sea calculable, cuellos de botella y Bizagi aislado).
/// 6) Exclusión verificable de anomalías temporales sin doble conteo entre Entrevistas, BPM e Inicio.
/// 7) Reporte económico ERP (contratado, ingresos registrados/facturados/cobrados/pendientes, costos estimados vs reales nunca sumados, rentabilidad por servicio y cliente).
/// 8) Filtros por fechas, filtros combinados, paginación acotada y estados vacíos.
/// 9) Exportación CSV UTF-8 con BOM del conjunto filtrado completo y prevención contra inyección de fórmulas CSV.
/// 10) Minimización de PII de candidatos, conservación inmutable de BTI29 (8 vacantes, 15 postulaciones, DEC-0001, INT-0003) y compatibilidad con Metabase.
/// </summary>
public class Block6BReportsTests
{
    private static (DbContextOptions<ApplicationDbContext> Options, bool UsingPostgres) CreateIsolatedDbOptions(string dbSuffix)
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var uniqueDbName = $"agile_talent_360_block6b_{dbSuffix}_{Guid.NewGuid():N}"[..48];
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", uniqueDbName);
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(testDbConn)
                .Options;
            return (options, true);
        }

        var inMemOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"block6b_{dbSuffix}_{Guid.NewGuid():N}")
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
        IHomeDashboardService DashboardService,
        IManagementReportService ReportService,
        ReportsController Controller) BuildServices(ApplicationDbContext db)
    {
        var httpCtx = new DefaultHttpContext();
        httpCtx.Items["DemoWriteAuthorized"] = true;
        httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 6B");

        var accessor = new HttpContextAccessor { HttpContext = httpCtx };
        var actorResolver = new HttpActorContextResolver(accessor);
        var auditService = new AuditService(db, actorResolver);
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();

        var seeder = new DemoDataSeeder(db, auditService);
        var decisionService = new ClientDecisionManagementService(db, auditService, config);
        var interviewService = new InterviewManagementService(db, auditService);
        var erpService = new ErpManagementService(db, auditService, actorResolver, decisionService);
        var dashboardService = new HomeDashboardService(db, erpService, interviewService, decisionService);
        var reportService = new ManagementReportService(db, erpService, interviewService, decisionService);

        var controller = new ReportsController(reportService, auditService, db)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                        new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Administrador") },
                        "Identity"))
                }
            }
        };

        return (auditService, seeder, decisionService, interviewService, erpService, dashboardService, reportService, controller);
    }

    private static DateOnly ToCrDateOnly(DateTime utc) =>
        DateOnly.FromDateTime(CostaRicaTimeHelper.ToCostaRicaTime(utc).DateTime);

    [Fact]
    public async Task Reports_WhenDatabaseIsEmpty_ReturnsSafeZeroSummaries_ValidCatalog_AndEmptyCsvWithBomAndHeaders()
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
            var (_, seeder, _, _, _, _, _, controller) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            // 1. Catálogo de 5 familias con metadatos de gobernanza y limitaciones de autenticación documentadas
            var catalogOk = Assert.IsType<OkObjectResult>((await controller.GetCatalog(CancellationToken.None)).Result);
            var catalog = Assert.IsType<ReportsCatalogResponseDto>(catalogOk.Value);
            Assert.Equal(5, catalog.Families.Count);
            Assert.Contains("Bloque 6C", catalog.AuthenticationLimitationNotice);
            Assert.Contains("Metabase", catalog.MetabaseComplementaryNotice);
            Assert.Equal(ManagementReportService.MaxCsvExportRows, catalog.MaxCsvExportRows);

            // 2. Consultas sobre las 5 familias en vacío: sin división por cero ni cifras inventadas
            var emptyQuery = new ReportQueryParametersDto { Page = 1, PageSize = 15 };

            var comOk = Assert.IsType<OkObjectResult>((await controller.GetCommercialReport(emptyQuery, CancellationToken.None)).Result);
            var com = Assert.IsType<CommercialReportResponseDto>(comOk.Value);
            Assert.Empty(com.Items);
            Assert.Equal(0, com.Pagination.TotalFilteredCount);
            Assert.Equal(0m, com.Summary.ContractedValueCrc);
            Assert.Equal(0m, com.Summary.ContractedValueUsd);

            var vacOk = Assert.IsType<OkObjectResult>((await controller.GetVacanciesRecruitmentReport(emptyQuery, CancellationToken.None)).Result);
            var vac = Assert.IsType<VacanciesRecruitmentReportResponseDto>(vacOk.Value);
            Assert.Empty(vac.Items);
            Assert.Equal(0, vac.Summary.TotalVacanciesCount);
            Assert.Equal(0, vac.Summary.AvailableUncoveredPlazasCount);

            var ivOk = Assert.IsType<OkObjectResult>((await controller.GetInterviewsSelectionReport(emptyQuery, CancellationToken.None)).Result);
            var iv = Assert.IsType<InterviewsSelectionReportResponseDto>(ivOk.Value);
            Assert.Empty(iv.Items);
            Assert.Equal(0, iv.Summary.TotalInterviewsCount);

            var decOk = Assert.IsType<OkObjectResult>((await controller.GetClientDecisionsBpmReport(emptyQuery, CancellationToken.None)).Result);
            var dec = Assert.IsType<ClientDecisionsBpmReportResponseDto>(decOk.Value);
            Assert.Empty(dec.Items);
            Assert.False(dec.Summary.HasCalculableResponseTimeAvg);
            Assert.Null(dec.Summary.ObservedAvgResponseMinutes);
            Assert.False(dec.Summary.HasCalculableDeadlineCompliance);
            Assert.Null(dec.Summary.DeadlineCompliancePercent);
            Assert.True(dec.AcademicBizagiBenchmark.IsAcademicSimulationOnly);

            var erpOk = Assert.IsType<OkObjectResult>((await controller.GetEconomicErpReport(emptyQuery, CancellationToken.None)).Result);
            var erp = Assert.IsType<EconomicErpReportResponseDto>(erpOk.Value);
            Assert.Empty(erp.Items);
            Assert.Equal(0m, erp.CrcSummary.ContractedValue);
            Assert.Equal(0m, erp.UsdSummary.ContractedValue);
            Assert.Null(erp.CrcSummary.RealizedMarginPercent);
            Assert.Null(erp.UsdSummary.RealizedMarginPercent);

            // 3. Exportación CSV en vacío: UTF-8 BOM + encabezados en español + 0 filas de datos
            var csvAction = await controller.ExportReportCsv(ReportFamilyKeys.EconomicoErp, emptyQuery, CancellationToken.None);
            var fileResult = Assert.IsType<FileContentResult>(csvAction);
            Assert.Equal("text/csv; charset=utf-8", fileResult.ContentType);
            Assert.Equal("0", controller.Response.Headers["X-Export-Row-Count"].ToString());
            Assert.True(fileResult.FileContents.Length >= 3);
            Assert.Equal(0xEF, fileResult.FileContents[0]);
            Assert.Equal(0xBB, fileResult.FileContents[1]);
            Assert.Equal(0xBF, fileResult.FileContents[2]);

            var csvText = Encoding.UTF8.GetString(fileResult.FileContents, 3, fileResult.FileContents.Length - 3);
            Assert.Contains("Código Servicio", csvText);
            Assert.Contains("Valor Contratado CRC", csvText);
            Assert.Contains("Valor Contratado USD", csvText);

            // 4. Validación de rango de fechas invertido y clave de reporte inválida (HTTP 400)
            var invalidDates = new ReportQueryParametersDto
            {
                DateFrom = new DateOnly(2026, 5, 20),
                DateTo = new DateOnly(2026, 5, 10)
            };
            Assert.IsType<BadRequestObjectResult>((await controller.GetCommercialReport(invalidDates, CancellationToken.None)).Result);
            Assert.IsType<BadRequestObjectResult>(await controller.ExportReportCsv("sql-libre-no-permitido", emptyQuery, CancellationToken.None));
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
    public async Task Reports_EnterpriseScenario_ValidatesAllFiveFamilies_Currencies_BpmAnomalies_ErpRules_AndPiiMinimization()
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
            var (_, seeder, _, _, erpService, dashboardService, reportService, controller) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            var nowUtc = DateTime.UtcNow;
            var catalog = await db.ServiceCatalogItems.FirstAsync(c => c.Code == "REC-SEL");

            var recruiterA = new TeamMember
            {
                MemberCode = "TM-6B-01",
                FullName = "Valeria Rojas Soto",
                Email = "vrojas@agiletalent.cr",
                RoleTitle = "Líder de Selección",
                Department = "Operaciones",
                IsActive = true,
                IsSyntheticData = true
            };
            var recruiterB = new TeamMember
            {
                MemberCode = "TM-6B-02",
                FullName = "Andrés Jiménez Mora",
                Email = "ajimenez@agiletalent.cr",
                RoleTitle = "Consultor Senior",
                Department = "Operaciones",
                IsActive = true,
                IsSyntheticData = false
            };
            db.TeamMembers.AddRange(recruiterA, recruiterB);
            await db.SaveChangesAsync();

            // 1. Tres clientes: CRC activo, USD activo y un cliente inactivo sin oportunidades
            var clientCrc = new Client
            {
                ClientCode = "CLI-6B-001",
                Name = "Cooperativa Financiera Central",
                TaxId = "3-004-771122",
                Industry = "Banca y Finanzas",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-25)
            };
            var clientUsd = new Client
            {
                ClientCode = "CLI-6B-002",
                Name = "Pacific Cloud Systems Inc.",
                TaxId = "3-101-889900",
                Industry = "Tecnología",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-20)
            };
            var clientInactive = new Client
            {
                ClientCode = "CLI-6B-003",
                Name = "Manufacturas del Valle S.A.",
                TaxId = "3-101-334455",
                Industry = "Manufactura",
                Country = "Costa Rica",
                IsActive = false,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-40)
            };
            db.Clients.AddRange(clientCrc, clientUsd, clientInactive);
            await db.SaveChangesAsync();

            // 2. Oportunidades (1 abierta CRC, 1 abierta USD, 2 ganadas, 1 perdida)
            var oppOpenCrc = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6B-001",
                ClientId = clientCrc.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Búsqueda Jefatura de Tesorería",
                Stage = OpportunityStages.Negociacion,
                Status = OpportunityStatuses.Abierta,
                EstimatedAmount = 2_400_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 80,
                ResponsibleName = recruiterA.FullName,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-12)
            };
            var oppOpenUsd = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6B-002",
                ClientId = clientUsd.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Hiring DevOps Squad",
                Stage = OpportunityStages.PropuestaEnviada,
                Status = OpportunityStatuses.Abierta,
                EstimatedAmount = 9_000m,
                Currency = CurrencyCodes.USD,
                Probability = 60,
                ResponsibleName = recruiterB.FullName,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-10)
            };
            var oppWonCrc = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6B-003",
                ClientId = clientCrc.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Reclutamiento Riesgos y Auditoría",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 3_600_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 100,
                ResponsibleName = recruiterA.FullName,
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-22)
            };
            var oppWonUsd = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6B-004",
                ClientId = clientUsd.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Cloud Security Architects",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 7_500m,
                Currency = CurrencyCodes.USD,
                Probability = 100,
                ResponsibleName = recruiterB.FullName,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-18)
            };
            var oppLostUsd = new CommercialOpportunity
            {
                OpportunityCode = "OPP-6B-005",
                ClientId = clientUsd.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Soporte Nivel 1 Bilingüe",
                Stage = OpportunityStages.PropuestaEnviada,
                Status = OpportunityStatuses.Perdida,
                EstimatedAmount = 4_000m,
                Currency = CurrencyCodes.USD,
                Probability = 60,
                LossReason = "Presupuesto pospuesto por casa matriz",
                ResponsibleName = recruiterB.FullName,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-15)
            };
            db.CommercialOpportunities.AddRange(oppOpenCrc, oppOpenUsd, oppWonCrc, oppWonUsd, oppLostUsd);
            await db.SaveChangesAsync();

            // 3. Contratos: 2 aceptados (CRC 3,600,000 y USD 7,500) + 1 pendiente de aceptación (CRC 1,100,000 que NO suma a valor contratado)
            var ctrCrcAccepted = new Contract
            {
                ContractNumber = "CTR-6B-001",
                ClientId = clientCrc.Id,
                OpportunityId = oppWonCrc.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Contrato Marco Riesgos 2026",
                FeeType = "TarifaFija",
                AgreedAmount = 3_600_000m,
                Currency = CurrencyCodes.CRC,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-20),
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-20)
            };
            ctrCrcAccepted.RegisterClientAcceptance("Gerencia General", nowUtc.AddDays(-20));

            var ctrUsdAccepted = new Contract
            {
                ContractNumber = "CTR-6B-002",
                ClientId = clientUsd.Id,
                OpportunityId = oppWonUsd.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Master Recruiting Agreement USD",
                FeeType = "TarifaFija",
                AgreedAmount = 7_500m,
                Currency = CurrencyCodes.USD,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-17),
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-17)
            };
            ctrUsdAccepted.RegisterClientAcceptance("VP Engineering", nowUtc.AddDays(-17));

            var ctrCrcDraft = new Contract
            {
                ContractNumber = "CTR-6B-003",
                ClientId = clientCrc.Id,
                OpportunityId = oppOpenCrc.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Adenda Evaluación Psicométrica",
                FeeType = "TarifaFija",
                AgreedAmount = 1_100_000m,
                Currency = CurrencyCodes.CRC,
                Status = ContractStatuses.PendienteAceptacion,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-3),
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-3)
            };
            db.Contracts.AddRange(ctrCrcAccepted, ctrUsdAccepted, ctrCrcDraft);
            await db.SaveChangesAsync();

            // 4. Servicios contratados (1 EnEjecucion CRC, 1 PendienteActivacion USD)
            var svcCrc = new Service
            {
                ServiceCode = "SRV-6B-001",
                ClientId = clientCrc.Id,
                OpportunityId = oppWonCrc.Id,
                ContractId = ctrCrcAccepted.Id,
                ServiceCatalogItemId = catalog.Id,
                Description = $"[Resp:{recruiterA.FullName} — Líder de Selección] Selección Riesgos y Auditoría",
                Status = ServiceStatuses.EnEjecucion,
                StartDateUtc = nowUtc.AddDays(-19),
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-19)
            };
            var svcUsd = new Service
            {
                ServiceCode = "SRV-6B-002",
                ClientId = clientUsd.Id,
                OpportunityId = oppWonUsd.Id,
                ContractId = ctrUsdAccepted.Id,
                ServiceCatalogItemId = catalog.Id,
                Description = $"[Resp:{recruiterB.FullName} — Consultor Senior] Cloud Security Recruiting",
                Status = ServiceStatuses.PendienteActivacion,
                StartDateUtc = nowUtc.AddDays(-16),
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-16)
            };
            db.Services.AddRange(svcCrc, svcUsd);
            await db.SaveChangesAsync();

            // 5. Vacantes: 3 vacantes con 6 plazas totales (3 en VAC-001 con 1 contratado => 2 plazas disponibles; 2 en VAC-002 => 2 disponibles; 1 en VAC-003 cerrada => 0 disponibles)
            var vac1OpenOverdue = new JobPosition
            {
                JobCode = "VAC-6B-001",
                ServiceId = svcCrc.Id,
                ClientId = clientCrc.Id,
                ResponsibleTeamMemberId = recruiterA.Id,
                ResponsibleName = recruiterA.FullName,
                Title = "Jefe de Riesgo Operativo",
                Description = "Supervisión integral de riesgos.",
                Location = "San José",
                PlazasCount = 3,
                Status = JobPositionStatuses.Activa,
                Priority = JobPositionPriorities.Alta,
                OpenedAtUtc = nowUtc.AddDays(-18),
                TargetFillDateUtc = nowUtc.AddDays(-2), // Vencida
                IsSyntheticData = false
            };
            var vac2Eval = new JobPosition
            {
                JobCode = "VAC-6B-002",
                ServiceId = svcUsd.Id,
                ClientId = clientUsd.Id,
                ResponsibleTeamMemberId = recruiterB.Id,
                ResponsibleName = recruiterB.FullName,
                Title = "Principal Cloud Architect",
                Description = "Diseño multi-región.",
                Location = "Remoto CR",
                PlazasCount = 2,
                Status = JobPositionStatuses.EnEvaluacion,
                Priority = JobPositionPriorities.Media,
                OpenedAtUtc = nowUtc.AddDays(-14),
                TargetFillDateUtc = nowUtc.AddDays(12),
                IsSyntheticData = true
            };
            var vac3Closed = new JobPosition
            {
                JobCode = "VAC-6B-003",
                ServiceId = svcCrc.Id,
                ClientId = clientCrc.Id,
                ResponsibleTeamMemberId = recruiterA.Id,
                ResponsibleName = recruiterA.FullName,
                Title = "Auditor Interno Senior",
                Description = "Auditoría financiera.",
                Location = "Heredia",
                PlazasCount = 1,
                Status = JobPositionStatuses.Cerrada,
                Priority = JobPositionPriorities.Baja,
                OpenedAtUtc = nowUtc.AddDays(-19),
                ClosedAtUtc = nowUtc.AddDays(-1),
                IsSyntheticData = false
            };
            db.JobPositions.AddRange(vac1OpenOverdue, vac2Eval, vac3Closed);
            await db.SaveChangesAsync();

            // 6. Candidatos con PII sensible (correo, teléfono, ubicación) que NO debe filtrarse en reportes C/D ni sus CSV
            var cand1 = new Candidate
            {
                CandidateCode = "CAN-6B-001",
                FullName = "Sofía Madrigal Castro",
                Email = "sofia.personal.privado@gmail.com",
                Phone = "+506 8899-1122",
                Location = "Residencial Privado Los Laureles Casa 14",
                Headline = "Especialista en Riesgo Bancario",
                Skills = "Basilea III, R, SQL",
                ExperienceSummary = "9 años en entidades supervisadas",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-17)
            };
            var cand2 = new Candidate
            {
                CandidateCode = "CAN-6B-002",
                FullName = "Diego Vargas Solano",
                Email = "diego.confidencial@yahoo.com",
                Phone = "+506 7711-3344",
                Location = "Condominio Privado Curridabat Apt 9B",
                Headline = "Cloud Security Lead",
                Skills = "AWS, Kubernetes, Terraform",
                ExperienceSummary = "7 años en infraestructura cloud",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-15)
            };
            db.Candidates.AddRange(cand1, cand2);
            await db.SaveChangesAsync();

            // 5 postulaciones (de solo 2 candidatos únicos!) para comprobar Vacantes (3) != Plazas (6) != Candidatos únicos (2) != Postulaciones (5)
            var app1HiredInVac1 = new JobApplication
            {
                JobPositionId = vac1OpenOverdue.Id,
                CandidateId = cand1.Id,
                Status = JobApplicationStatuses.Contratado,
                ApplicationDateUtc = nowUtc.AddDays(-16),
                IsSyntheticData = false
            };
            var app2TernaWithAnomaly = new JobApplication
            {
                JobPositionId = vac1OpenOverdue.Id,
                CandidateId = cand2.Id,
                Status = JobApplicationStatuses.TernaFinal,
                ApplicationDateUtc = nowUtc.AddDays(-14),
                IsSyntheticData = true
            };
            var app3InfoReqOverdue = new JobApplication
            {
                JobPositionId = vac2Eval.Id,
                CandidateId = cand1.Id,
                Status = JobApplicationStatuses.TernaFinal,
                ApplicationDateUtc = nowUtc.AddDays(-12),
                IsSyntheticData = true
            };
            var app4InterviewsFavorableNotHired = new JobApplication
            {
                JobPositionId = vac2Eval.Id,
                CandidateId = cand2.Id,
                Status = JobApplicationStatuses.EnEntrevistas,
                ApplicationDateUtc = nowUtc.AddDays(-10),
                IsSyntheticData = true
            };
            var app5Discarded = new JobApplication
            {
                JobPositionId = vac3Closed.Id,
                CandidateId = cand1.Id,
                Status = JobApplicationStatuses.Descartado,
                ApplicationDateUtc = nowUtc.AddDays(-18),
                IsSyntheticData = false
            };
            db.JobApplications.AddRange(
                app1HiredInVac1,
                app2TernaWithAnomaly,
                app3InfoReqOverdue,
                app4InterviewsFavorableNotHired,
                app5Discarded);
            await db.SaveChangesAsync();

            // 7. Entrevistas:
            // - ivScheduledOverdue (Programada vencida)
            // - ivRescheduledFuture ([Reprog:1] Reprogramada futura)
            // - ivCompletedFavorable (Completada con evaluación manual Favorable en app4 -> NO convierte en Contratado)
            // - ivCancelled (Cancelada)
            // - ivNoShow ([NoShow] Cancelada / inasistencia)
            // - ivDirectAnomaly (Completada antes de ScheduledAtUtc en app2 -> estilo INT-0003)
            var ivScheduledOverdue = new Interview
            {
                JobApplicationId = app4InterviewsFavorableNotHired.Id,
                InterviewType = "Entrevista Técnica Cloud",
                ModalityOrLocation = "[Mod:Virtual] Teams",
                InterviewerName = recruiterB.FullName,
                ScheduledAtUtc = nowUtc.AddDays(-2),
                Status = InterviewStatuses.Programada,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-5)
            };
            var ivRescheduledFuture = new Interview
            {
                JobApplicationId = app4InterviewsFavorableNotHired.Id,
                InterviewType = "Entrevista Panel Arquitectura",
                ModalityOrLocation = "[Mod:Virtual][Reprog:2] Zoom",
                InterviewerName = recruiterB.FullName,
                ScheduledAtUtc = nowUtc.AddDays(2),
                Status = InterviewStatuses.Reprogramada,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-3)
            };
            var ivCompletedFavorable = new Interview
            {
                JobApplicationId = app4InterviewsFavorableNotHired.Id,
                InterviewType = "Entrevista Inicial de Filtro",
                ModalityOrLocation = "[Mod:Virtual] Teams",
                InterviewerName = recruiterB.FullName,
                ScheduledAtUtc = nowUtc.AddDays(-7),
                CompletedAtUtc = nowUtc.AddDays(-7).AddMinutes(50),
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                FeedbackNotes = "Valoración manual favorable; requiere decisión formal posterior.",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-8)
            };
            var ivCancelled = new Interview
            {
                JobApplicationId = app3InfoReqOverdue.Id,
                InterviewType = "Entrevista Exploratoria",
                ModalityOrLocation = "[Mod:Telefonica] Teléfono",
                InterviewerName = recruiterB.FullName,
                ScheduledAtUtc = nowUtc.AddDays(-6),
                Status = InterviewStatuses.Cancelada,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-7)
            };
            var ivNoShow = new Interview
            {
                JobApplicationId = app5Discarded.Id,
                InterviewType = "Entrevista Técnica",
                ModalityOrLocation = "[Mod:Presencial] Oficinas Escazú",
                InterviewerName = recruiterA.FullName,
                ScheduledAtUtc = nowUtc.AddDays(-15),
                Status = InterviewStatuses.Cancelada,
                ResultOutcome = InterviewOutcomes.AusenciaCandidato,
                FeedbackNotes = "[INASISTENCIA REGISTRADA] No se presentó a la sesión.",
                IsSyntheticData = false,
                CreatedAtUtc = nowUtc.AddDays(-16)
            };
            var ivDirectAnomaly = new Interview
            {
                JobApplicationId = app2TernaWithAnomaly.Id,
                InterviewType = "Entrevista Histórica Anómala",
                ModalityOrLocation = "[Mod:Virtual] Teams",
                InterviewerName = recruiterA.FullName,
                ScheduledAtUtc = nowUtc.AddDays(-3),
                CompletedAtUtc = nowUtc.AddDays(-6), // Anomalía directa estilo INT-0003 (completada 3 días antes de programada)
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-7)
            };
            db.Interviews.AddRange(
                ivScheduledOverdue,
                ivRescheduledFuture,
                ivCompletedFavorable,
                ivCancelled,
                ivNoShow,
                ivDirectAnomaly);
            await db.SaveChangesAsync();

            // 8. Decisiones del cliente y BPM:
            // - dec1ValidWithUpstreamAnomaly (en app2TernaWithAnomaly: respuesta propia válida en 120 min dentro del plazo, pero subtramo entrevista->presentación excluye ivDirectAnomaly, exacto caso DEC-0002 + INT-0003!)
            // - dec2InfoReqOverdue (en app3InfoReqOverdue: EnEspera con [SubOutcome:SolicitaMasInformacion] y plazo vencido)
            var presentedApp2Utc = nowUtc.AddDays(-2);
            var dec1ValidWithUpstreamAnomaly = new ClientDecision
            {
                JobApplicationId = app2TernaWithAnomaly.Id,
                DecisionDeadlineUtc = presentedApp2Utc.AddDays(2),
                DecisionStatus = ClientDecisionStatuses.Aceptado,
                DecisionDateUtc = presentedApp2Utc.AddMinutes(120), // 120 min (2.0 h), dentro de plazo
                DecidedByContact = "Gerencia de Riesgos",
                Observations = "Aprobado en comité, pendiente formalizar oferta.",
                IsSyntheticData = true,
                CreatedAtUtc = presentedApp2Utc
            };
            var dec2InfoReqOverdue = new ClientDecision
            {
                JobApplicationId = app3InfoReqOverdue.Id,
                DecisionDeadlineUtc = nowUtc.AddDays(-1), // Vencido
                DecisionStatus = ClientDecisionStatuses.EnEspera,
                DecidedByContact = "VP Engineering",
                Observations = "Favor adjuntar certificaciones AWS. [CtrlDec:SubEstado=SolicitaInformacion]",
                IsSyntheticData = true,
                CreatedAtUtc = nowUtc.AddDays(-4)
            };
            db.ClientDecisions.AddRange(dec1ValidWithUpstreamAnomaly, dec2InfoReqOverdue);
            await db.SaveChangesAsync();

            // 9. Movimientos ERP estrictamente separados en CRC y USD:
            // SRV-6B-001 (CRC): Ingreso Registrado (no facturado) 400,000 + Ingreso Facturado ParcialmenteCobrado 2,000,000 (Cobrado 1,200,000)
            // => Reconocido CRC = 2,400,000 | Facturado CRC = 2,000,000 | Cobrado CRC = 1,200,000 | Pendiente cobro total CRC = 1,200,000 | Facturado pend. cobro = 800,000
            // Costo Estimado CRC = 900,000 | Costo Real CRC = 600,000 (NUNCA sumados: Resultado Realizado = 2,400,000 - 600,000 = 1,800,000; Margen = 75.00%)
            // SRV-6B-002 (USD): Ingreso Facturado 3,000 USD (Cobrado 0) | Costo Real USD = 3,600 USD => Resultado USD = -600 USD (-20.00%, EnPerdida)
            db.ServiceRevenueEntries.AddRange(
                new ServiceRevenueEntry
                {
                    RevenueCode = "ING-6B-0001",
                    ClientId = clientCrc.Id,
                    ContractId = ctrCrcAccepted.Id,
                    ServiceId = svcCrc.Id,
                    RecordedByName = "Finanzas QA",
                    EntryType = ErpEntryTypes.Registro,
                    EconomicStatus = RevenueEconomicStatuses.Registrado, // Registrado != dinero recibido ni facturado
                    Concept = "Hito inicial registrado pendiente de facturar",
                    Amount = 400_000m,
                    CollectedAmount = 0m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = nowUtc.AddDays(-8),
                    IsSyntheticData = false,
                    CreatedAtUtc = nowUtc.AddDays(-8)
                },
                new ServiceRevenueEntry
                {
                    RevenueCode = "ING-6B-0002",
                    ClientId = clientCrc.Id,
                    ContractId = ctrCrcAccepted.Id,
                    ServiceId = svcCrc.Id,
                    RecordedByName = "Finanzas QA",
                    EntryType = ErpEntryTypes.Registro,
                    EconomicStatus = RevenueEconomicStatuses.ParcialmenteCobrado,
                    Concept = "Factura terna finalista riesgos",
                    Amount = 2_000_000m,
                    CollectedAmount = 1_200_000m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = nowUtc.AddDays(-5),
                    BilledAtUtc = nowUtc.AddDays(-5),
                    CollectedAtUtc = nowUtc.AddDays(-3),
                    IsSyntheticData = false,
                    CreatedAtUtc = nowUtc.AddDays(-5)
                },
                new ServiceRevenueEntry
                {
                    RevenueCode = "ING-6B-0003",
                    ClientId = clientUsd.Id,
                    ContractId = ctrUsdAccepted.Id,
                    ServiceId = svcUsd.Id,
                    RecordedByName = "Finanzas QA",
                    EntryType = ErpEntryTypes.Registro,
                    EconomicStatus = RevenueEconomicStatuses.Facturado,
                    Concept = "Retainer fee cloud search",
                    Amount = 3_000m,
                    CollectedAmount = 0m,
                    Currency = CurrencyCodes.USD,
                    EffectiveDateUtc = nowUtc.AddDays(-4),
                    BilledAtUtc = nowUtc.AddDays(-4),
                    IsSyntheticData = true,
                    CreatedAtUtc = nowUtc.AddDays(-4)
                });

            db.ServiceCostEntries.AddRange(
                new ServiceCostEntry
                {
                    CostCode = "CST-6B-0001",
                    ClientId = clientCrc.Id,
                    ContractId = ctrCrcAccepted.Id,
                    ServiceId = svcCrc.Id,
                    RecordedByName = "Finanzas QA",
                    EntryType = ErpEntryTypes.Registro,
                    CostNature = CostNatures.Estimado,
                    CostCategory = CostCategories.HorasReclutamiento,
                    Concept = "Presupuesto estimado horas consultoría",
                    Amount = 900_000m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = nowUtc.AddDays(-15),
                    IsSyntheticData = false,
                    CreatedAtUtc = nowUtc.AddDays(-15)
                },
                new ServiceCostEntry
                {
                    CostCode = "CST-6B-0002",
                    ClientId = clientCrc.Id,
                    ContractId = ctrCrcAccepted.Id,
                    ServiceId = svcCrc.Id,
                    RecordedByName = "Finanzas QA",
                    EntryType = ErpEntryTypes.Registro,
                    CostNature = CostNatures.Real,
                    CostCategory = CostCategories.EvaluacionesEntrevistas,
                    Concept = "Pruebas técnicas y horas ejecutadas",
                    Amount = 600_000m,
                    Currency = CurrencyCodes.CRC,
                    EffectiveDateUtc = nowUtc.AddDays(-4),
                    IsSyntheticData = false,
                    CreatedAtUtc = nowUtc.AddDays(-4)
                },
                new ServiceCostEntry
                {
                    CostCode = "CST-6B-0003",
                    ClientId = clientUsd.Id,
                    ContractId = ctrUsdAccepted.Id,
                    ServiceId = svcUsd.Id,
                    RecordedByName = "Finanzas QA",
                    EntryType = ErpEntryTypes.Registro,
                    CostNature = CostNatures.Real,
                    CostCategory = CostCategories.PublicacionesCaptacion,
                    Concept = "Licencias internacionales sourcing",
                    Amount = 3_600m,
                    Currency = CurrencyCodes.USD,
                    EffectiveDateUtc = nowUtc.AddDays(-3),
                    IsSyntheticData = true,
                    CreatedAtUtc = nowUtc.AddDays(-3)
                });
            await db.SaveChangesAsync();

            var defaultQuery = new ReportQueryParametersDto { Page = 1, PageSize = 25 };

            // =========================================================================
            // A. VERIFICACIÓN REPORTE COMERCIAL
            // =========================================================================
            var commercial = await reportService.GetCommercialReportAsync(defaultQuery);
            Assert.Equal(3, commercial.Summary.TotalClientsInScopeCount);
            Assert.Equal(2, commercial.Summary.ActiveClientsCount);
            Assert.Equal(1, commercial.Summary.InactiveClientsCount);
            Assert.Equal(5, commercial.Summary.TotalOpportunitiesCount);
            Assert.Equal(2, commercial.Summary.OpenOpportunitiesCount);
            Assert.Equal(2, commercial.Summary.WonOpportunitiesCount);
            Assert.Equal(1, commercial.Summary.LostOpportunitiesCount);
            Assert.Equal(2, commercial.Summary.AcceptedContractsCount);
            Assert.Equal(1, commercial.Summary.PendingOrDraftContractsCount);
            // Valor contratado solo incluye contratos aceptados/activos, separados en CRC y USD
            Assert.Equal(3_600_000m, commercial.Summary.ContractedValueCrc);
            Assert.Equal(7_500m, commercial.Summary.ContractedValueUsd);
            Assert.Equal(2, commercial.Summary.TotalContractedServicesCount);
            Assert.Contains("cobro", commercial.CommercialGovernanceRule, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(commercial.ClientSummaries, c =>
                c.ClientId == clientCrc.Id &&
                c.AcceptedContractsCount == 1 &&
                c.ContractedServicesCount == 1 &&
                c.ContractedValueCrc == 3_600_000m &&
                c.ContractedValueUsd == 0m);

            // =========================================================================
            // B. VERIFICACIÓN REPORTE DE VACANTES Y RECLUTAMIENTO
            // =========================================================================
            var vacancies = await reportService.GetVacanciesRecruitmentReportAsync(defaultQuery);
            Assert.Equal(3, vacancies.Summary.TotalVacanciesCount);
            Assert.Equal(2, vacancies.Summary.OpenProcessVacanciesCount);
            Assert.Equal(1, vacancies.Summary.ClosedOrCancelledProcessesCount);
            Assert.Equal(1, vacancies.Summary.OverdueTargetVacanciesCount);
            // Distinción estricta: 3 vacantes != 6 plazas configuradas != 4 plazas disponibles != 2 candidatos únicos != 5 postulaciones
            Assert.Equal(6, vacancies.Summary.TotalConfiguredPlazasCount);
            Assert.Equal(4, vacancies.Summary.AvailableUncoveredPlazasCount); // (3 - 1 contratado en VAC-001) + (2 en VAC-002) + 0 en cerrada = 4
            Assert.Equal(5, vacancies.Summary.TotalApplicationsCount);
            Assert.Equal(2, vacancies.Summary.UniqueCandidatesInApplicationsCount);
            Assert.Equal(1, vacancies.Summary.FormalHiresCount);
            Assert.Equal(1, vacancies.Summary.DiscardedApplicationsCount);

            var vac1Row = Assert.Single(vacancies.Items, v => v.JobPositionId == vac1OpenOverdue.Id);
            Assert.Equal(3, vac1Row.ConfiguredPlazasCount);
            Assert.Equal(2, vac1Row.AvailablePlazasCount);
            Assert.True(vac1Row.IsTargetDateOverdue);
            Assert.Equal("talento-vacantes", vac1Row.PrimaryOriginLink.Module);
            Assert.Equal("vacancy", vac1Row.PrimaryOriginLink.EntityType);

            // =========================================================================
            // C. VERIFICACIÓN REPORTE DE ENTREVISTAS Y SELECCIÓN + NO CONTRATACIÓN AUTOMÁTICA + PII
            // =========================================================================
            var interviews = await reportService.GetInterviewsSelectionReportAsync(defaultQuery);
            Assert.Equal(6, interviews.Summary.TotalInterviewsCount);
            Assert.Equal(1, interviews.Summary.ScheduledPendingCount);
            Assert.Equal(1, interviews.Summary.RescheduledPendingCount);
            Assert.Equal(2, interviews.Summary.CompletedCount);
            Assert.Equal(1, interviews.Summary.CancelledCount); // cancelada operativa (sin solapar con inasistencias)
            Assert.Equal(1, interviews.Summary.NoShowCount);
            Assert.Equal(1, interviews.Summary.OverduePendingCount);
            Assert.Equal(2, interviews.Summary.FavorableEvaluationsCount);
            Assert.Equal(2, interviews.Summary.FormallyPresentedFinalistsCount);
            Assert.Equal(1, interviews.Summary.ExcludedTemporalAnomaliesCount);

            // La entrevista con evaluación manual Favorable en app4 NO convierte la postulación en Contratado
            var favRow = Assert.Single(interviews.Items, i => i.InterviewId == ivCompletedFavorable.Id);
            Assert.Equal(InterviewOutcomes.Favorable, favRow.ManualOutcomeCode);
            Assert.False(favRow.IsFormalHire);
            Assert.Equal(JobApplicationStatuses.EnEntrevistas, favRow.ApplicationStatusCode);

            // Minimización de PII: solo código + iniciales ("CAN-6B-002 · D. V. S."), sin nombre completo ni correo
            Assert.Contains("CAN-6B-002", favRow.CandidateDeidentifiedRef);
            Assert.Contains("D. V. S.", favRow.CandidateDeidentifiedRef);
            Assert.DoesNotContain("Diego Vargas Solano", favRow.CandidateDeidentifiedRef);

            // =========================================================================
            // D. VERIFICACIÓN REPORTE DE DECISIONES Y BPM + REGLA VERIFICABLE DE ANOMALÍAS
            // =========================================================================
            var decisions = await reportService.GetClientDecisionsBpmReportAsync(defaultQuery);
            Assert.Equal(2, decisions.Summary.PresentedFinalistsCount);
            Assert.Equal(0, decisions.Summary.PendingDecisionsCount);
            Assert.Equal(1, decisions.Summary.DefinitiveDecisionsCount);
            Assert.Equal(1, decisions.Summary.ApprovedCount);
            Assert.Equal(1, decisions.Summary.InformationRequestsCount);
            Assert.Equal(1, decisions.Summary.OverdueCasesCount);

            // Promedio observado calculado solo sobre la decisión respondida válida (120 min) y cumplimiento de plazo verificable (100%)
            Assert.True(decisions.Summary.HasCalculableResponseTimeAvg);
            Assert.Equal(120.0m, decisions.Summary.ObservedAvgResponseMinutes);
            Assert.True(decisions.Summary.HasCalculableDeadlineCompliance);
            Assert.Equal(100.0m, decisions.Summary.DeadlineCompliancePercent);

            // Verificación exacta sin doble conteo entre Inicio y Reporte D:
            // 1 entrevista anómala directa (ivDirectAnomaly) + 0 decisiones anómalas directas = 1 registro anómalo único,
            // mientras 1 decisión válida (dec1) documenta la exclusión en su subtramo previo entrevista->presentación.
            Assert.Equal(1, decisions.AnomalyVerification.DirectAnomalousInterviewsCount);
            Assert.Equal(0, decisions.AnomalyVerification.DirectAnomalousDecisionsCount);
            Assert.Equal(1, decisions.AnomalyVerification.TotalDistinctAnomalousRecordsCount);
            Assert.Equal(1, decisions.AnomalyVerification.DecisionsWithUpstreamInterviewSubmetricExclusionCount);

            var home = await dashboardService.GetHomeDashboardAsync();
            Assert.Equal(
                decisions.AnomalyVerification.TotalDistinctAnomalousRecordsCount,
                home.TalentAndBpm.TotalExcludedBpmAnomaliesCount);

            // Separación absoluta de Bizagi y presencia de cuellos de botella observados reales
            Assert.True(decisions.AcademicBizagiBenchmark.IsAcademicSimulationOnly);
            Assert.Equal(33.50m, decisions.AcademicBizagiBenchmark.TheoreticalReductionPercent);
            Assert.NotEmpty(decisions.ObservedBottlenecks);

            // =========================================================================
            // E. VERIFICACIÓN REPORTE ECONÓMICO ERP (CRC vs USD, Estimado vs Real, Registrado != Cobrado)
            // =========================================================================
            var erp = await reportService.GetEconomicErpReportAsync(defaultQuery);
            var execIndicators = await erpService.GetExecutiveIndicatorsAsync();

            Assert.Equal(3_600_000m, erp.CrcSummary.ContractedValue);
            Assert.Equal(2_400_000m, erp.CrcSummary.RecognizedRevenue);
            Assert.Equal(2_000_000m, erp.CrcSummary.BilledRevenue);
            Assert.Equal(1_200_000m, erp.CrcSummary.CollectedRevenue); // Ingreso registrado (400k) y saldo facturado (800k) NO son cobro recibido
            Assert.Equal(1_200_000m, erp.CrcSummary.PendingToCollectRevenue);
            Assert.Equal(800_000m, erp.CrcSummary.BilledPendingCollectionRevenue);
            Assert.Equal(900_000m, erp.CrcSummary.EstimatedCosts);
            Assert.Equal(600_000m, erp.CrcSummary.RealCosts);
            // Costos estimados (900k) y reales (600k) NUNCA se suman: 2,400,000 - 600,000 = 1,800,000 (75.00%)
            Assert.Equal(1_800_000m, erp.CrcSummary.RealizedResult);
            Assert.Equal(75.00m, erp.CrcSummary.RealizedMarginPercent);

            Assert.Equal(7_500m, erp.UsdSummary.ContractedValue);
            Assert.Equal(3_000m, erp.UsdSummary.RecognizedRevenue);
            Assert.Equal(3_000m, erp.UsdSummary.BilledRevenue);
            Assert.Equal(0m, erp.UsdSummary.CollectedRevenue);
            Assert.Equal(3_000m, erp.UsdSummary.PendingToCollectRevenue);
            Assert.Equal(0m, erp.UsdSummary.EstimatedCosts);
            Assert.Equal(3_600m, erp.UsdSummary.RealCosts);
            Assert.Equal(-600m, erp.UsdSummary.RealizedResult);
            Assert.Equal(-20.00m, erp.UsdSummary.RealizedMarginPercent);

            // Coherencia exacta con IErpManagementService
            Assert.Equal(execIndicators.RealizedResultCrc, erp.CrcSummary.RealizedResult);
            Assert.Equal(execIndicators.RealizedResultUsd, erp.UsdSummary.RealizedResult);
            Assert.Equal(2, erp.ClientProfitability.Count);
            Assert.Equal(1, erp.OperationalSummary.ProfitableServicesCount);
            Assert.Equal(1, erp.OperationalSummary.LossOrDeviationServicesCount);

            // Verificación de no exposición de PII en JSON y CSV de entrevistas y decisiones
            var ivCsv = await reportService.ExportReportCsvAsync(ReportFamilyKeys.EntrevistasSeleccion, defaultQuery);
            var ivCsvText = Encoding.UTF8.GetString(ivCsv.ContentBytes);
            Assert.DoesNotContain("sofia.personal.privado@gmail.com", ivCsvText);
            Assert.DoesNotContain("diego.confidencial@yahoo.com", ivCsvText);
            Assert.DoesNotContain("8899-1122", ivCsvText);
            Assert.DoesNotContain("Sofía Madrigal Castro", ivCsvText);
            Assert.DoesNotContain("Diego Vargas Solano", ivCsvText);
            Assert.Contains("CAN-6B-002 · D. V. S.", ivCsvText);

            var decCsv = await reportService.ExportReportCsvAsync(ReportFamilyKeys.DecisionesBpm, defaultQuery);
            var decCsvText = Encoding.UTF8.GetString(decCsv.ContentBytes);
            Assert.DoesNotContain("sofia.personal.privado@gmail.com", decCsvText);
            Assert.DoesNotContain("Sofía Madrigal Castro", decCsvText);
            Assert.Contains("CAN-6B-001 · S. M. C.", decCsvText);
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
    public async Task Reports_DateFilters_CombinedFilters_Pagination_AndFullFilteredCsvExport_WorkConsistently()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("filters");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, _, _, reportService, _) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            var nowUtc = new DateTime(2026, 4, 15, 18, 0, 0, DateTimeKind.Utc);
            var catalog = await db.ServiceCatalogItems.FirstAsync(c => c.Code == "REC-SEL");

            var clientA = new Client
            {
                ClientCode = "CLI-FLT-01",
                Name = "Grupo Agroindustrial Norte",
                TaxId = "3-101-101010",
                Industry = "Agroindustria",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true
            };
            var clientB = new Client
            {
                ClientCode = "CLI-FLT-02",
                Name = "Retail Digital Centroamérica",
                TaxId = "3-101-202020",
                Industry = "Comercio",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true
            };
            db.Clients.AddRange(clientA, clientB);
            await db.SaveChangesAsync();

            var oppA = new CommercialOpportunity
            {
                OpportunityCode = "OPP-FLT-01",
                ClientId = clientA.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Oportunidad Agro",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 2_000_000m,
                Currency = CurrencyCodes.CRC,
                Probability = 100,
                ResponsibleName = "Laura Campos",
                IsSyntheticData = true
            };
            var oppB = new CommercialOpportunity
            {
                OpportunityCode = "OPP-FLT-02",
                ClientId = clientB.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Oportunidad Digital",
                Stage = OpportunityStages.ContratoFirmado,
                Status = OpportunityStatuses.Ganada,
                EstimatedAmount = 5_000m,
                Currency = CurrencyCodes.USD,
                Probability = 100,
                ResponsibleName = "Marco Solís",
                IsSyntheticData = true
            };
            db.CommercialOpportunities.AddRange(oppA, oppB);
            await db.SaveChangesAsync();

            var ctrA = new Contract
            {
                ContractNumber = "CTR-FLT-01",
                ClientId = clientA.Id,
                OpportunityId = oppA.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Contrato Reclutamiento Agro",
                FeeType = "TarifaFija",
                AgreedAmount = 2_000_000m,
                Currency = CurrencyCodes.CRC,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-30),
                IsSyntheticData = true
            };
            ctrA.RegisterClientAcceptance("Gerencia Agro", nowUtc.AddDays(-30));

            var ctrB = new Contract
            {
                ContractNumber = "CTR-FLT-02",
                ClientId = clientB.Id,
                OpportunityId = oppB.Id,
                ServiceCatalogItemId = catalog.Id,
                Title = "Contrato Digital USD",
                FeeType = "TarifaFija",
                AgreedAmount = 5_000m,
                Currency = CurrencyCodes.USD,
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                StartDateUtc = nowUtc.AddDays(-25),
                IsSyntheticData = true
            };
            ctrB.RegisterClientAcceptance("Gerencia Digital", nowUtc.AddDays(-25));
            db.Contracts.AddRange(ctrA, ctrB);
            await db.SaveChangesAsync();

            var svcA = new Service
            {
                ServiceCode = "SRV-FLT-01",
                ClientId = clientA.Id,
                OpportunityId = oppA.Id,
                ContractId = ctrA.Id,
                ServiceCatalogItemId = catalog.Id,
                Description = "[Resp:Laura Campos — Consultora] Servicio Planta Norte",
                Status = ServiceStatuses.EnEjecucion,
                StartDateUtc = nowUtc.AddDays(-29),
                IsSyntheticData = true
            };
            var svcB = new Service
            {
                ServiceCode = "SRV-FLT-02",
                ClientId = clientB.Id,
                OpportunityId = oppB.Id,
                ContractId = ctrB.Id,
                ServiceCatalogItemId = catalog.Id,
                Description = "[Resp:Marco Solís — Consultor] Servicio E-commerce",
                Status = ServiceStatuses.Activo,
                StartDateUtc = nowUtc.AddDays(-24),
                IsSyntheticData = true
            };
            db.Services.AddRange(svcA, svcB);
            await db.SaveChangesAsync();

            // 4 vacantes con fechas de apertura escalonadas, prioridades y responsables distintos
            var openDateOld = new DateTime(2026, 3, 5, 16, 0, 0, DateTimeKind.Utc);
            var openDateMid1 = new DateTime(2026, 4, 2, 16, 0, 0, DateTimeKind.Utc);
            var openDateMid2 = new DateTime(2026, 4, 8, 16, 0, 0, DateTimeKind.Utc);
            var openDateRecent = new DateTime(2026, 4, 14, 16, 0, 0, DateTimeKind.Utc);

            db.JobPositions.AddRange(
                new JobPosition
                {
                    JobCode = "VAC-FLT-01",
                    ClientId = clientA.Id,
                    ServiceId = svcA.Id,
                    Title = "Ingeniero Agrónomo",
                    Description = "Campo",
                    Location = "San Carlos",
                    PlazasCount = 2,
                    Status = JobPositionStatuses.Activa,
                    Priority = JobPositionPriorities.Alta,
                    ResponsibleName = "Laura Campos",
                    OpenedAtUtc = openDateOld,
                    IsSyntheticData = true
                },
                new JobPosition
                {
                    JobCode = "VAC-FLT-02",
                    ClientId = clientA.Id,
                    ServiceId = svcA.Id,
                    Title = "Supervisor de Calidad",
                    Description = "Planta",
                    Location = "Alajuela",
                    PlazasCount = 1,
                    Status = JobPositionStatuses.Activa,
                    Priority = JobPositionPriorities.Alta,
                    ResponsibleName = "Laura Campos",
                    OpenedAtUtc = openDateMid1,
                    IsSyntheticData = true
                },
                new JobPosition
                {
                    JobCode = "VAC-FLT-03",
                    ClientId = clientA.Id,
                    ServiceId = svcA.Id,
                    Title = "Coordinador Logístico",
                    Description = "Bodega",
                    Location = "Alajuela",
                    PlazasCount = 1,
                    Status = JobPositionStatuses.EnEvaluacion,
                    Priority = JobPositionPriorities.Media,
                    ResponsibleName = "Laura Campos",
                    OpenedAtUtc = openDateMid2,
                    IsSyntheticData = true
                },
                new JobPosition
                {
                    JobCode = "VAC-FLT-04",
                    ClientId = clientB.Id,
                    ServiceId = svcB.Id,
                    Title = "Product Owner E-Commerce",
                    Description = "Digital",
                    Location = "San José",
                    PlazasCount = 2,
                    Status = JobPositionStatuses.Activa,
                    Priority = JobPositionPriorities.Alta,
                    ResponsibleName = "Marco Solís",
                    OpenedAtUtc = openDateRecent,
                    IsSyntheticData = true
                });
            await db.SaveChangesAsync();

            // 1. Filtro por rango de fechas (solo vacantes abiertas entre 2026-04-01 y 2026-04-10 => VAC-FLT-02 y VAC-FLT-03)
            var dateFiltered = await reportService.GetVacanciesRecruitmentReportAsync(new ReportQueryParametersDto
            {
                DateFrom = ToCrDateOnly(new DateTime(2026, 4, 1, 16, 0, 0, DateTimeKind.Utc)),
                DateTo = ToCrDateOnly(new DateTime(2026, 4, 10, 16, 0, 0, DateTimeKind.Utc)),
                Page = 1,
                PageSize = 10
            });
            Assert.Equal(2, dateFiltered.Pagination.TotalFilteredCount);
            Assert.Contains(dateFiltered.Items, v => v.JobCode == "VAC-FLT-02");
            Assert.Contains(dateFiltered.Items, v => v.JobCode == "VAC-FLT-03");

            // 2. Filtros combinados: ClientId + ServiceId + Responsible + Priority + Status => exactamente 2 (VAC-FLT-01 y VAC-FLT-02)
            var combinedQuery = new ReportQueryParametersDto
            {
                ClientId = clientA.Id,
                ServiceId = svcA.Id,
                Responsible = "Laura Campos",
                Priority = JobPositionPriorities.Alta,
                Status = JobPositionStatuses.Activa,
                Page = 1,
                PageSize = 1 // Paginación forzada a 1 fila por página
            };
            var page1 = await reportService.GetVacanciesRecruitmentReportAsync(combinedQuery);
            Assert.Equal(2, page1.Pagination.TotalFilteredCount);
            Assert.Equal(2, page1.Pagination.TotalPages);
            Assert.Single(page1.Items);
            Assert.False(page1.Pagination.HasPreviousPage);
            Assert.True(page1.Pagination.HasNextPage);

            var page2 = await reportService.GetVacanciesRecruitmentReportAsync(new ReportQueryParametersDto
            {
                ClientId = clientA.Id,
                ServiceId = svcA.Id,
                Responsible = "Laura Campos",
                Priority = JobPositionPriorities.Alta,
                Status = JobPositionStatuses.Activa,
                Page = 2,
                PageSize = 1
            });
            Assert.Single(page2.Items);
            Assert.True(page2.Pagination.HasPreviousPage);
            Assert.False(page2.Pagination.HasNextPage);
            Assert.NotEqual(page1.Items[0].JobCode, page2.Items[0].JobCode);

            // 3. La exportación CSV respeta los filtros combinados y exporta el conjunto filtrado COMPLETO (las 2 filas), no solo la página 1!
            var csv = await reportService.ExportReportCsvAsync(ReportFamilyKeys.VacantesReclutamiento, combinedQuery);
            Assert.Equal(2, csv.ExportedRowsCount);
            Assert.False(csv.IsTruncatedByLimit);
            var csvContent = Encoding.UTF8.GetString(csv.ContentBytes);
            Assert.Contains("VAC-FLT-01", csvContent);
            Assert.Contains("VAC-FLT-02", csvContent);
            Assert.DoesNotContain("VAC-FLT-03", csvContent);
            Assert.DoesNotContain("VAC-FLT-04", csvContent);

            // 4. Filtro combinado por moneda USD en ERP => solo SRV-FLT-02
            var erpUsdOnly = await reportService.GetEconomicErpReportAsync(new ReportQueryParametersDto
            {
                Currency = CurrencyCodes.USD,
                ContractId = ctrB.Id
            });
            var usdRow = Assert.Single(erpUsdOnly.Items);
            Assert.Equal("SRV-FLT-02", usdRow.ServiceCode);
            Assert.Equal(5_000m, usdRow.ContractedAmountUsd);
            Assert.Equal(0m, usdRow.ContractedAmountCrc);

            // 5. Filtro sin coincidencias => resultado vacío limpio
            var noMatches = await reportService.GetVacanciesRecruitmentReportAsync(new ReportQueryParametersDto
            {
                ClientId = clientB.Id,
                Priority = JobPositionPriorities.Baja
            });
            Assert.Empty(noMatches.Items);
            Assert.Equal(0, noMatches.Pagination.TotalFilteredCount);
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
    public void CsvExportBuilder_SanitizesFormulaInjection_PreservesNegativeDecimals_AndEscapesQuotesCommasNewlines()
    {
        var builder = new CsvExportBuilder(new[] { "Cliente", "Observación", "Resultado Económico CRC", "Dato Sintético" });

        builder.AddRow(
            CsvCellValue.Text("=CMD|' /C calc'!A0"),
            CsvCellValue.Text("   +HYPERLINK(\"http://attacker.example\",\"Abrir\")\nSegunda línea con \"comillas\", y coma"),
            CsvCellValue.Money(-185450.75m),
            CsvCellValue.BoolSpanish(true));

        builder.AddRow(
            CsvCellValue.Text("@SUM(A1:A10)"),
            CsvCellValue.Text("-1+1"),
            CsvCellValue.Money(0m),
            CsvCellValue.BoolSpanish(false));

        var bytes = builder.BuildUtf8WithBomBytes();

        // Verificar UTF-8 BOM para Excel
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

        // Todas las celdas de texto riesgosas quedan neutralizadas con apóstrofo inicial
        Assert.Contains("'=CMD|' /C calc'!A0", text);
        Assert.Contains("\"'   +HYPERLINK(\"\"http://attacker.example\"\",\"\"Abrir\"\")\nSegunda línea con \"\"comillas\"\", y coma\"", text);
        Assert.Contains("'@SUM(A1:A10)", text);
        Assert.Contains("'-1+1", text);

        // El decimal negativo real NO es prefijado con apóstrofo para conservar operaciones numéricas en hojas de cálculo
        Assert.Contains(",-185450.75,Sí", text);
        Assert.DoesNotContain("'-185450.75", text);
    }

    [Fact]
    public async Task Reports_DeadlineCompliance_WhenNoRespondedDecisionsHaveEvaluatedDeadlines_ReportsNotCalculable()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("sla_uncalc");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, _, _, reportService, _) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();

            var client = new Client
            {
                ClientCode = "CLI-SLA-01",
                Name = "Cliente Evaluación Pendiente",
                TaxId = "3-101-998877",
                Industry = "Servicios",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true
            };
            db.Clients.Add(client);
            await db.SaveChangesAsync();

            var vacancy = new JobPosition
            {
                JobCode = "VAC-SLA-01",
                ClientId = client.Id,
                Title = "Analista Financiero",
                Description = "Análisis presupuestario",
                Location = "San José",
                PlazasCount = 1,
                Status = JobPositionStatuses.EnEvaluacion,
                Priority = JobPositionPriorities.Media,
                ResponsibleName = "Consultor Demo",
                OpenedAtUtc = DateTime.UtcNow.AddDays(-5),
                IsSyntheticData = true
            };
            db.JobPositions.Add(vacancy);
            await db.SaveChangesAsync();

            var candidate = new Candidate
            {
                CandidateCode = "CAN-SLA-01",
                FullName = "Patricia Mora Elizondo",
                Email = "pmora@correo.cr",
                IsSyntheticData = true
            };
            db.Candidates.Add(candidate);
            await db.SaveChangesAsync();

            var app = new JobApplication
            {
                JobPositionId = vacancy.Id,
                CandidateId = candidate.Id,
                Status = JobApplicationStatuses.TernaFinal,
                ApplicationDateUtc = DateTime.UtcNow.AddDays(-4),
                IsSyntheticData = true
            };
            db.JobApplications.Add(app);
            await db.SaveChangesAsync();

            // Solo existe una decisión pendiente sin respuesta definitiva todavía => cumplimiento de plazos NO es calculable
            db.ClientDecisions.Add(new ClientDecision
            {
                JobApplicationId = app.Id,
                DecisionDeadlineUtc = DateTime.UtcNow.AddDays(2),
                DecisionStatus = ClientDecisionStatuses.Pendiente,
                DecidedByContact = "Gerencia Financiera",
                IsSyntheticData = true,
                CreatedAtUtc = DateTime.UtcNow.AddHours(-6)
            });
            await db.SaveChangesAsync();

            var report = await reportService.GetClientDecisionsBpmReportAsync(new ReportQueryParametersDto());
            Assert.Equal(1, report.Summary.PresentedFinalistsCount);
            Assert.Equal(1, report.Summary.PendingDecisionsCount);
            Assert.False(report.Summary.HasCalculableDeadlineCompliance);
            Assert.Null(report.Summary.DeadlineCompliancePercent);
            Assert.Contains("No calculable", report.Summary.DeadlineComplianceDisplay);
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
    public async Task Reports_ProtectsBti29Baseline_DEC0001_INT0003_FinancialMovements_AndMetabaseReadOnlyQueries()
    {
        var (options, usingPostgres) = CreateIsolatedDbOptions("bti29_mb");
        await using var db = new ApplicationDbContext(options);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        try
        {
            var (_, seeder, _, _, _, _, reportService, _) = BuildServices(db);
            await seeder.EnsureReferenceCatalogsAsync();
            var seedResult = await seeder.SeedControlledDemoScenarioAsync();
            Assert.False(seedResult.WasAlreadySeeded);

            // Recrear sobre el escenario BTI29 los hitos protegidos: DEC-0001, INT-0003 y movimientos financieros existentes
            var ternaApp = await db.JobApplications.FirstAsync(a => a.Status == JobApplicationStatuses.TernaFinal);
            var dec1 = new ClientDecision
            {
                JobApplicationId = ternaApp.Id,
                DecisionDeadlineUtc = DateTime.UtcNow.AddDays(-3),
                DecisionStatus = ClientDecisionStatuses.Pendiente,
                DecidedByContact = "Contacto Demo BTI29",
                Observations = "Registro protegido DEC-0001",
                IsSyntheticData = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-7)
            };
            var int3 = new Interview
            {
                JobApplicationId = ternaApp.Id,
                InterviewType = "Entrevista Técnica INT-0003",
                ModalityOrLocation = "[Mod:Virtual] Teams",
                InterviewerName = "Reclutadora Demo",
                ScheduledAtUtc = new DateTime(2026, 12, 3, 20, 15, 0, DateTimeKind.Utc),
                CompletedAtUtc = new DateTime(2026, 11, 30, 22, 30, 0, DateTimeKind.Utc),
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                IsSyntheticData = true,
                CreatedAtUtc = new DateTime(2026, 11, 28, 14, 0, 0, DateTimeKind.Utc)
            };
            var demoService = await db.Services.FirstAsync();
            var rev = new ServiceRevenueEntry
            {
                RevenueCode = "ING-BTI-0001",
                ClientId = demoService.ClientId,
                ContractId = demoService.ContractId,
                ServiceId = demoService.Id,
                RecordedByName = "Finanzas BTI29",
                EntryType = ErpEntryTypes.Registro,
                EconomicStatus = RevenueEconomicStatuses.Cobrado,
                Concept = "Anticipo protegido BTI29",
                Amount = 500_000m,
                CollectedAmount = 500_000m,
                Currency = CurrencyCodes.CRC,
                EffectiveDateUtc = DateTime.UtcNow.AddDays(-2),
                BilledAtUtc = DateTime.UtcNow.AddDays(-2),
                CollectedAtUtc = DateTime.UtcNow.AddDays(-1),
                IsSyntheticData = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-2)
            };
            db.ClientDecisions.Add(dec1);
            db.Interviews.Add(int3);
            db.ServiceRevenueEntries.Add(rev);
            await db.SaveChangesAsync();

            var vacBefore = await db.JobPositions.CountAsync();
            var appBefore = await db.JobApplications.CountAsync();
            var decStatusBefore = dec1.DecisionStatus;
            var intCompletedBefore = int3.CompletedAtUtc;
            var revAmountBefore = rev.Amount;
            var auditBefore = await db.AuditLogs.CountAsync();

            Assert.Equal(8, vacBefore);
            Assert.Equal(15, appBefore);

            // Ejecutar lectura completa de catálogo, las 5 familias de reportes y las 5 exportaciones CSV
            var query = new ReportQueryParametersDto { Page = 1, PageSize = 25 };
            _ = await reportService.GetCatalogsAsync();
            var com = await reportService.GetCommercialReportAsync(query);
            var vac = await reportService.GetVacanciesRecruitmentReportAsync(query);
            var iv = await reportService.GetInterviewsSelectionReportAsync(query);
            var dec = await reportService.GetClientDecisionsBpmReportAsync(query);
            var erp = await reportService.GetEconomicErpReportAsync(query);

            foreach (var key in ReportFamilyKeys.All)
            {
                var csv = await reportService.ExportReportCsvAsync(key, query);
                Assert.True(csv.ExportedRowsCount >= 1);
            }

            Assert.Equal(8, vac.Summary.TotalVacanciesCount);
            Assert.Equal(15, vac.Summary.TotalApplicationsCount);
            Assert.True(com.DataComposition.ContainsSyntheticDemoData);
            Assert.Equal(500_000m, erp.CrcSummary.CollectedRevenue);
            Assert.Equal(1, dec.AnomalyVerification.TotalDistinctAnomalousRecordsCount);

            // Ningún registro BTI29, decisión, entrevista, movimiento financiero ni audit_log fue modificado
            Assert.Equal(8, await db.JobPositions.CountAsync());
            Assert.Equal(15, await db.JobApplications.CountAsync());
            Assert.Equal(decStatusBefore, (await db.ClientDecisions.AsNoTracking().SingleAsync(d => d.Id == dec1.Id)).DecisionStatus);
            Assert.Equal(intCompletedBefore, (await db.Interviews.AsNoTracking().SingleAsync(i => i.Id == int3.Id)).CompletedAtUtc);
            Assert.Equal(revAmountBefore, (await db.ServiceRevenueEntries.AsNoTracking().SingleAsync(r => r.Id == rev.Id)).Amount);
            Assert.Equal(auditBefore, await db.AuditLogs.CountAsync());

            // Verificar compatibilidad de esquema PostgreSQL y consultas relacionales usadas por Metabase (BTI29)
            if (usingPostgres)
            {
                var baseTables = await db.Database
                    .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'")
                    .SingleAsync();
                Assert.True(baseTables >= 19);

                var metabaseJoinCount = await db.Database
                    .SqlQueryRaw<int>(@"
                        SELECT COUNT(*)::int AS ""Value""
                        FROM job_applications ja
                        INNER JOIN job_positions jp ON jp.""Id"" = ja.""JobPositionId""
                        INNER JOIN candidates c ON c.""Id"" = ja.""CandidateId""
                        INNER JOIN clients cl ON cl.""Id"" = jp.""ClientId""")
                    .SingleAsync();
                Assert.Equal(15, metabaseJoinCount);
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
