using System.Reflection;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Controllers;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.DTOs.Candidates;
using AgileTalent360.WebApi.DTOs.ClientDecisions;
using AgileTalent360.WebApi.DTOs.Interviews;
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
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AgileTalent360.Tests;

public class Block4C2ClientDecisionsTests
{
    [Fact]
    public async Task ClientDecisionManagementService_FullEndToEnd_CoversAll15MandatoryBlock4C2Scenarios_OnIsolatedDatabase()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block4c2_test");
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
            httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 4C.2");

            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var actorResolver = new HttpActorContextResolver(accessor);
            var auditService = new AuditService(db, actorResolver);
            var seeder = new DemoDataSeeder(db, auditService);
            await seeder.SeedControlledDemoScenarioAsync();

            var defaultConfig = new ConfigurationBuilder().AddInMemoryCollection().Build();
            var vacancyService = new VacancyManagementService(db, auditService);
            var candidateService = new CandidateAndApplicationService(db, auditService, actorResolver);
            var interviewService = new InterviewManagementService(db, auditService);
            var decisionService = new ClientDecisionManagementService(db, auditService, defaultConfig);

            // Verificar catálogos iniciales y preservación de semilla BTI29
            var vacCatalogs = await vacancyService.GetFormCatalogsAsync();
            var costaSurClient = vacCatalogs.Clients.First(c => c.ClientCode == "CLI-DEMO-001");
            var otherClient = vacCatalogs.Clients.First(c => c.ClientCode != "CLI-DEMO-001");
            var costaSurService = vacCatalogs.Services.First(s => s.ServiceCode == "SRV-DEMO-2026-001");
            var coordinator = vacCatalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-003");

            // Crear 2 vacantes sintéticas nuevas (Vacante A y Vacante B) sin tocar las 8 vacantes ni las 15 postulaciones BTI29
            var vacancyA = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = costaSurClient.Id,
                ServiceId = costaSurService.Id,
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                Title = "Jefatura de Transformación Digital (Prueba 4C.2 A)",
                Description = "Liderazgo de proyectos BPM y analítica operativa.",
                Requirements = "Ingeniería Industrial o Sistemas, BPMN, gestión con clientes.",
                Location = "San José, Costa Rica",
                PlazasCount = 1,
                SalaryMin = 2100000m,
                SalaryMax = 2600000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Alta,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).Date.AddDays(-20),
                TargetFillDate = DateTime.UtcNow.Date.AddDays(30),
                IsSyntheticData = true
            });

            var vacancyB = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = costaSurClient.Id,
                ServiceId = costaSurService.Id,
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                Title = "Coordinación de Operaciones Comerciales (Prueba 4C.2 B)",
                Description = "Coordinación de cuentas corporativas.",
                Requirements = "Administración de Negocios, CRM, negociación.",
                Location = "Heredia, Costa Rica",
                PlazasCount = 1,
                SalaryMin = 1750000m,
                SalaryMax = 2150000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Media,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).Date.AddDays(-20),
                TargetFillDate = DateTime.UtcNow.Date.AddDays(25),
                IsSyntheticData = true
            });

            // Crear 2 candidatos sintéticos: Candidato 1 (postulado a Vacante A y Vacante B) y Candidato 2 (segundo finalista en Vacante A)
            var candidate1 = await candidateService.CreateCandidateAsync(new CreateCandidateRequestDto
            {
                FullName = "Mariana Esquivel Solano (Prueba 4C.2)",
                Email = "mariana.esquivel.4c2@demo-atp.cr",
                Phone = "+506 8811-4201",
                Location = "San José, Costa Rica",
                Headline = "Especialista Senior en Procesos BPM",
                Skills = "BPMN, Bizagi, SQL, Liderazgo",
                ExpectedSalary = 2300000m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true,
                IsSyntheticData = true
            });

            var candidate2 = await candidateService.CreateCandidateAsync(new CreateCandidateRequestDto
            {
                FullName = "Esteban Brenes Mora (Prueba 4C.2)",
                Email = "esteban.brenes.4c2@demo-atp.cr",
                Phone = "+506 8811-4202",
                Location = "Cartago, Costa Rica",
                Headline = "Gerente de Proyectos Empresariales",
                Skills = "PMO, Transformación Digital, KPIs",
                ExpectedSalary = 2450000m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true,
                IsSyntheticData = true
            });

            var app1VacA = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                CandidateId = candidate1.Candidate.Id,
                JobPositionId = vacancyA.Vacancy.Id,
                AlignmentDecision = ProfileAlignmentDecisions.CumpleRequisitos,
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                Observations = "Perfil alineado para Vacante A.",
                IsSyntheticData = true
            });

            var app2VacA = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                CandidateId = candidate2.Candidate.Id,
                JobPositionId = vacancyA.Vacancy.Id,
                AlignmentDecision = ProfileAlignmentDecisions.CumpleRequisitos,
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                Observations = "Segundo candidato competitivo para terna de Vacante A.",
                IsSyntheticData = true
            });

            var app1VacB = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                CandidateId = candidate1.Candidate.Id,
                JobPositionId = vacancyB.Vacancy.Id,
                AlignmentDecision = ProfileAlignmentDecisions.CumpleRequisitos,
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                Observations = "Postulación independiente de Mariana en Vacante B.",
                IsSyntheticData = true
            });

            // Avanzar postulaciones por sus etapas reales de negocio hasta elegibilidad de terna
            foreach (var appId in new[] { app1VacA.Id, app2VacA.Id, app1VacB.Id })
            {
                await candidateService.TransitionApplicationStageAsync(appId, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = JobApplicationStatuses.FiltroCurricular,
                    Notes = "Supera revisión curricular."
                });
                await candidateService.TransitionApplicationStageAsync(appId, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = JobApplicationStatuses.EnEntrevistas,
                    Notes = "Pasa a fase de entrevistas."
                });
            }

            // Ajustar las marcas históricas de postulación y etapas previas a hace 15-12 días para simular un ciclo real de varios días
            var syntheticAppIds = new[] { app1VacA.Id, app2VacA.Id, app1VacB.Id };
            var syntheticApps = await db.JobApplications.Where(a => syntheticAppIds.Contains(a.Id)).ToListAsync();
            foreach (var sa in syntheticApps)
            {
                sa.ApplicationDateUtc = DateTime.UtcNow.AddDays(-15);
            }
            var syntheticHistories = await db.JobApplicationHistories.Where(h => syntheticAppIds.Contains(h.JobApplicationId)).ToListAsync();
            foreach (var sh in syntheticHistories)
            {
                sh.ChangedAtUtc = DateTime.UtcNow.AddDays(-12);
            }
            await db.SaveChangesAsync();

            // Registrar una entrevista válida realizada hace 3 horas en app1VacA para medir tiempo real Entrevista -> Presentación
            var nowUtc = DateTime.UtcNow;
            var nowCr = DateTime.SpecifyKind(nowUtc.AddHours(-6), DateTimeKind.Unspecified);
            var interviewDoneCr = nowCr.AddHours(-3);

            var validInterview = await interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
            {
                JobApplicationId = app1VacA.Id,
                InterviewType = "Entrevista Técnica BPM",
                ScheduledAt = interviewDoneCr.AddMinutes(-5),
                InterviewerTeamMemberId = coordinator.TeamMemberId,
                Modality = InterviewModalities.Virtual,
                IsSyntheticData = true
            });
            await interviewService.RecordInterviewResultAsync(validInterview.Interview.Id, new RecordInterviewResultRequestDto
            {
                ResultOutcome = InterviewOutcomes.Favorable,
                CompletedAt = interviewDoneCr,
                RecordedByTeamMemberId = coordinator.TeamMemberId,
                FeedbackNotes = "Recomendación favorable para integrar terna finalista."
            });

            // Avanzar app1VacA explícitamente a TernaFinal
            await candidateService.TransitionApplicationStageAsync(app1VacA.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.Referencias,
                Notes = "Referencias laborales verificadas."
            });
            await candidateService.TransitionApplicationStageAsync(app1VacA.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.TernaFinal,
                Notes = "Seleccionada formalmente como finalista."
            });

            // =========================================================================
            // ESCENARIO 2: Rechazo de postulación inexistente
            // =========================================================================
            await Assert.ThrowsAsync<DomainNotFoundException>(() =>
                decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
                {
                    JobApplicationId = 999999,
                    PresentedAt = nowCr.AddHours(-2),
                    DecisionDeadline = nowCr.AddHours(24),
                    CoordinatorName = coordinator.FullName,
                    PresentationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    PresentationSummary = "Intento sobre postulación inexistente."
                }));

            // =========================================================================
            // ESCENARIO 3: Rechazo de cliente o vacante incompatible (relación cruzada)
            // =========================================================================
            var wrongClientEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
                decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
                {
                    JobApplicationId = app1VacA.Id,
                    ClientId = otherClient.Id, // Cliente cruzado inválido
                    JobPositionId = vacancyA.Vacancy.Id,
                    CandidateId = candidate1.Candidate.Id,
                    PresentedAt = nowCr.AddHours(-2),
                    DecisionDeadline = nowCr.AddHours(24),
                    CoordinatorName = coordinator.FullName,
                    PresentationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    PresentationSummary = "Intento con empresa cliente cruzada."
                }));
            Assert.Contains("cliente", wrongClientEx.Message, StringComparison.OrdinalIgnoreCase);

            var wrongVacancyEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
                decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
                {
                    JobApplicationId = app1VacA.Id,
                    ClientId = costaSurClient.Id,
                    JobPositionId = vacancyB.Vacancy.Id, // Vacante cruzada inválida
                    CandidateId = candidate1.Candidate.Id,
                    PresentedAt = nowCr.AddHours(-2),
                    DecisionDeadline = nowCr.AddHours(24),
                    CoordinatorName = coordinator.FullName,
                    PresentationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    PresentationSummary = "Intento con vacante cruzada."
                }));
            Assert.Contains("vacante", wrongVacancyEx.Message, StringComparison.OrdinalIgnoreCase);

            // =========================================================================
            // ESCENARIO 1: Presentación válida de finalista (+ múltiples finalistas por vacante)
            // =========================================================================
            // app1VacA presentada hace 2 horas (1 hora después de su entrevista realizada -> 60 min Entrevista->Presentación)
            var presented1Cr = nowCr.AddHours(-2);
            var deadline1PendingOnTimeCr = nowCr.AddHours(36); // En plazo (> 24h umbral)

            var dec1 = await decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
            {
                JobApplicationId = app1VacA.Id,
                ClientId = costaSurClient.Id,
                JobPositionId = vacancyA.Vacancy.Id,
                CandidateId = candidate1.Candidate.Id,
                PresentedAt = presented1Cr,
                DecisionDeadline = deadline1PendingOnTimeCr,
                CoordinatorTeamMemberId = coordinator.TeamMemberId,
                CoordinatorName = coordinator.FullName,
                PresentationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                PresentationSummary = "Presentación ejecutiva de Mariana Esquivel con validación técnica favorable.",
                InternalObservations = "Prioridad alta para gerencia.",
                NextAction = "Confirmar revisión con gerencia de Hotel Costa Sur."
            });

            Assert.Equal(ClientDecisionStatuses.Pendiente, dec1.Decision.DatabaseStatus);
            Assert.Equal(ClientDecisionOutcomeCodes.Pendiente, dec1.Decision.OutcomeCode);
            Assert.Equal(ClientDecisionSlaAlertStates.EnPlazo, dec1.Decision.SlaAlertCode);
            Assert.False(dec1.Decision.IsOverdue);
            Assert.Equal(60, dec1.CaseBpm.MinutesLastValidInterviewToPresentation);

            // Segundo finalista en la MISMA Vacante A (app2VacA está en EnEntrevistas: sin transición explícita debe rechazarse, y con transición explícita auditada se acepta)
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
                {
                    JobApplicationId = app2VacA.Id,
                    PresentedAt = nowCr.AddHours(-5),
                    DecisionDeadline = nowCr.AddHours(-1),
                    CoordinatorName = coordinator.FullName,
                    PresentationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    PresentationSummary = "Intento sin transición explícita a Terna Final.",
                    ExplicitPromoteToTernaFinal = false
                }));

            // Presentar segundo finalista autorizando transición explícita a TernaFinal y con fecha límite ya superada (-1h) -> VENCIDA
            var dec2Overdue = await decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
            {
                JobApplicationId = app2VacA.Id,
                PresentedAt = nowCr.AddHours(-5),
                DecisionDeadline = nowCr.AddHours(-1), // Ya venció hace 1 hora
                CoordinatorTeamMemberId = coordinator.TeamMemberId,
                CoordinatorName = coordinator.FullName,
                PresentationChannel = ClientCommunicationChannels.ReunionVirtual,
                PresentationSummary = "Segundo finalista presentado para comparación de terna en Vacante A.",
                ExplicitPromoteToTernaFinal = true,
                StagePromotionNotes = "Autorización explícita tras validación de competencias."
            });

            Assert.Equal(JobApplicationStatuses.TernaFinal, dec2Overdue.Decision.ApplicationStatus);

            // =========================================================================
            // ESCENARIO 4: Rechazo de duplicados activos para la misma postulación
            // =========================================================================
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                decisionService.PresentFinalistAsync(new PresentFinalistRequestDto
                {
                    JobApplicationId = app1VacA.Id,
                    PresentedAt = nowCr.AddHours(-1),
                    DecisionDeadline = nowCr.AddHours(20),
                    CoordinatorName = coordinator.FullName,
                    PresentationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    PresentationSummary = "Intento duplicado sobre la misma postulación."
                }));

            // =========================================================================
            // ESCENARIO 7: Diferencia clara entre decisión pendiente (EnPlazo) y vencida (Vencido)
            // =========================================================================
            Assert.True(dec1.Decision.IsPendingClientAction);
            Assert.False(dec1.Decision.IsOverdue);
            Assert.Equal(ClientDecisionSlaAlertStates.EnPlazo, dec1.Decision.SlaAlertCode);

            Assert.True(dec2Overdue.Decision.IsPendingClientAction);
            Assert.True(dec2Overdue.Decision.IsOverdue);
            Assert.Equal(ClientDecisionSlaAlertStates.Vencido, dec2Overdue.Decision.SlaAlertCode);
            Assert.True(dec2Overdue.Decision.OverdueMinutes >= 55);

            var onlyOverdueList = await decisionService.GetClientDecisionsAsync(quickView: "overdue");
            Assert.Contains(onlyOverdueList.Items, i => i.Id == dec2Overdue.Decision.Id);
            Assert.DoesNotContain(onlyOverdueList.Items, i => i.Id == dec1.Decision.Id);

            // Registrar dos acciones de seguimiento en dec1 (+30 min y +75 min tras presentación -> intervalos de 30 min y 45 min)
            await decisionService.RecordFollowUpActionAsync(dec1.Decision.Id, new RecordClientFollowUpRequestDto
            {
                ActionType = ClientFollowUpActionTypes.ContactoCliente,
                OccurredAt = presented1Cr.AddMinutes(30),
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                ResponsibleName = coordinator.FullName,
                CommunicationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                ClientContactName = "Laura Jiménez",
                Notes = "Confirmada recepción de carpeta ejecutiva por parte del cliente."
            });

            var afterSecondFollowUp = await decisionService.RecordFollowUpActionAsync(dec1.Decision.Id, new RecordClientFollowUpRequestDto
            {
                ActionType = ClientFollowUpActionTypes.RecordatorioRealizado,
                OccurredAt = presented1Cr.AddMinutes(75),
                ResponsibleTeamMemberId = coordinator.TeamMemberId,
                ResponsibleName = coordinator.FullName,
                CommunicationChannel = ClientCommunicationChannels.LlamadaEjecutiva,
                ClientContactName = "Laura Jiménez",
                Notes = "Gerencia confirma que emitirá decisión hoy mismo."
            });
            Assert.True(afterSecondFollowUp.FollowUpTimeline.Count >= 2);

            // =========================================================================
            // ESCENARIO 6: Rechazo de fechas inconsistentes (anteriores a presentación o futuras)
            // =========================================================================
            var beforePresentationEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
                decisionService.RecordClientDecisionAsync(dec1.Decision.Id, new RecordClientDecisionRequestDto
                {
                    OutcomeCode = ClientDecisionOutcomeCodes.Aceptado,
                    DecisionDate = presented1Cr.AddMinutes(-20), // Anterior a presentación
                    CommunicationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    ReasonOrObservations = "Fecha inválida anterior a presentación.",
                    RecordedByName = coordinator.FullName,
                    NextStep = "Ninguno"
                }));
            Assert.Contains("anterior", beforePresentationEx.Message, StringComparison.OrdinalIgnoreCase);

            var futureResponseEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
                decisionService.RecordClientDecisionAsync(dec1.Decision.Id, new RecordClientDecisionRequestDto
                {
                    OutcomeCode = ClientDecisionOutcomeCodes.Aceptado,
                    DecisionDate = nowCr.AddHours(4), // En el futuro
                    CommunicationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    ReasonOrObservations = "Fecha inválida futura.",
                    RecordedByName = coordinator.FullName,
                    NextStep = "Ninguno"
                }));
            Assert.Contains("futur", futureResponseEx.Message, StringComparison.OrdinalIgnoreCase);

            // =========================================================================
            // ESCENARIO 5 & 8: Registro válido de respuesta + Cálculo exacto de tiempo observado
            // =========================================================================
            // Respuesta recibida exactamente +90 minutos después de presentada (dentro del plazo)
            var response1Cr = presented1Cr.AddMinutes(90);
            var approvedDec1 = await decisionService.RecordClientDecisionAsync(dec1.Decision.Id, new RecordClientDecisionRequestDto
            {
                OutcomeCode = ClientDecisionOutcomeCodes.Aceptado,
                DecisionDate = response1Cr,
                DecidedByContact = "Laura Jiménez (Directora Operaciones)",
                CommunicationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                ReasonOrObservations = "Candidata aprobada por unanimidad técnica y cultural.",
                RecordedByTeamMemberId = coordinator.TeamMemberId,
                RecordedByName = coordinator.FullName,
                NextStep = "Estructurar propuesta económica formal."
            });

            Assert.Equal(ClientDecisionStatuses.Aceptado, approvedDec1.Decision.DatabaseStatus);
            Assert.Equal(ClientDecisionOutcomeCodes.Aceptado, approvedDec1.Decision.OutcomeCode);
            Assert.True(approvedDec1.Decision.IsDefinitive);
            Assert.Equal(ClientDecisionSlaAlertStates.RespondidoEnPlazo, approvedDec1.Decision.SlaAlertCode);
            Assert.Equal(90, approvedDec1.Decision.ObservedPresentationToResponseMinutes);
            Assert.Equal(90, approvedDec1.CaseBpm.MinutesPresentationToResponse);
            Assert.Equal(60, approvedDec1.CaseBpm.MinutesLastValidInterviewToPresentation);
            Assert.True(approvedDec1.CaseBpm.IsCaseValidForBpmAverages);

            // Reglas 9 y 10 de negocio: NO cierra automáticamente la vacante ni cambia automáticamente la etapa de la postulación
            Assert.Equal(JobPositionStatuses.Activa, approvedDec1.Decision.PositionStatus);
            Assert.Equal(JobApplicationStatuses.TernaFinal, approvedDec1.Decision.ApplicationStatus);

            // Regla 4 de negocio: No sobrescribir silenciosamente decisiones definitivas
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                decisionService.RecordClientDecisionAsync(dec1.Decision.Id, new RecordClientDecisionRequestDto
                {
                    OutcomeCode = ClientDecisionOutcomeCodes.Rechazado,
                    DecisionDate = response1Cr.AddMinutes(5),
                    CommunicationChannel = ClientCommunicationChannels.InformeEjecutivoCorreo,
                    ReasonOrObservations = "Intento de sobrescritura sin confirmación formal.",
                    RecordedByName = coordinator.FullName,
                    NextStep = "Cerrar",
                    IsFormalCorrection = false
                }));

            // =========================================================================
            // ESCENARIO 9: Exclusión de tiempos anómalos de los promedios BPM
            // =========================================================================
            // Simular en app1VacB tanto una entrevista histórica anómala (patrón INT-0003) como un registro histórico de decisión con fecha anterior a presentación
            var anomalousInterview = new Interview
            {
                JobApplicationId = app1VacB.Id,
                RoundNumber = 1,
                InterviewType = "Entrevista Histórica Anómala (Patrón INT-0003)",
                ScheduledAtUtc = nowUtc.AddDays(-10),
                CompletedAtUtc = nowUtc.AddDays(-13),
                CreatedAtUtc = nowUtc.AddDays(-14),
                InterviewerName = coordinator.FullName,
                ModalityOrLocation = "Virtual",
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                IsSyntheticData = true
            };
            db.Interviews.Add(anomalousInterview);

            var anomalousDecisionEntity = new ClientDecision
            {
                JobApplicationId = app1VacB.Id,
                CreatedAtUtc = nowUtc.AddDays(-8),
                DecisionDeadlineUtc = nowUtc.AddDays(-5),
                DecisionDateUtc = nowUtc.AddDays(-9), // Anterior a presentación (anomalía histórica)
                DecisionStatus = ClientDecisionStatuses.Rechazado,
                DecidedByContact = "Registro Histórico Sintético",
                Observations = "Caso histórico sintético con inconsistencia temporal para validar exclusión BPM.",
                IsSyntheticData = true
            };
            db.ClientDecisions.Add(anomalousDecisionEntity);
            await db.SaveChangesAsync();

            // =========================================================================
            // Recarga limpia desde PostgreSQL: Escenarios 8, 9, 10, 11, 12, 14 y 15
            // =========================================================================
            await using (var freshDb = new ApplicationDbContext(options))
            {
                var freshAudit = new AuditService(freshDb, actorResolver);
                var freshDecisionSvc = new ClientDecisionManagementService(freshDb, freshAudit, defaultConfig);
                var freshVacancySvc = new VacancyManagementService(freshDb, freshAudit);
                var freshCandidateSvc = new CandidateAndApplicationService(freshDb, freshAudit, actorResolver);

                var listWithBpm = await freshDecisionSvc.GetClientDecisionsAsync(dueSoonHours: 24, page: 1, pageSize: 20);
                var bpmSummary = listWithBpm.Summary;
                var bpmComparison = listWithBpm.BpmComparison;

                // El promedio válido SOLO debe tomar dec1 (90 min) y EXCLUIR anomalousDecisionEntity
                Assert.True(bpmSummary.TemporalAnomaliesExcludedCount >= 1);
                Assert.Equal(1, bpmComparison.ObservedAgileTalent360.ValidRespondedCasesCount);
                Assert.Equal(90.0, bpmSummary.AverageValidResponseMinutes);

                // Separación estricta entre estimación académica Bizagi y resultados observados
                Assert.Equal(1440m, bpmComparison.AcademicBizagiDesign.ClientDecisionWaitAsIsMinutes);
                Assert.Equal(480m, bpmComparison.AcademicBizagiDesign.ClientDecisionWaitToBeMinutes);
                Assert.Equal(4985m, bpmComparison.AcademicBizagiDesign.TotalCycleAsIsMinutes);
                Assert.Equal(3315m, bpmComparison.AcademicBizagiDesign.TotalCycleToBeEstimatedMinutes);
                Assert.Equal(90.0, bpmComparison.ObservedAgileTalent360.AveragePresentationToResponseMinutes);

                // Verificar anomalía identificada y excluida sin ocultar el registro
                var anomalousDetail = await freshDecisionSvc.GetClientDecisionDetailAsync(anomalousDecisionEntity.Id);
                Assert.True(anomalousDetail.Decision.HasTemporalAnomaly);
                Assert.True(anomalousDetail.Decision.IsExcludedFromBpmMetrics);
                Assert.Null(anomalousDetail.Decision.ObservedPresentationToResponseMinutes);
                Assert.Null(anomalousDetail.CaseBpm.MinutesLastValidInterviewToPresentation); // INT anómala tampoco se usa
                Assert.True(anomalousDetail.CaseBpm.HasAnomalousInterviewExcluded);

                // ESCENARIO 10: Historial de auditoría e intervalos persistidos entre seguimientos
                var reloadedDec1 = await freshDecisionSvc.GetClientDecisionDetailAsync(dec1.Decision.Id);
                Assert.Contains(reloadedDec1.AuditTrail, a => a.Action == "FinalistPresentedToClient");
                Assert.Contains(reloadedDec1.AuditTrail, a => a.Action == "ClientFollowUpRecorded");
                Assert.Contains(reloadedDec1.AuditTrail, a => a.Action == "ClientDecisionRecorded");
                Assert.True(reloadedDec1.FollowUpTimeline.Count >= 3); // Presentación/seguimientos + respuesta recibida

                // ESCENARIO 11: Acceso a decisiones desde Vacantes
                var vacADetail = await freshVacancySvc.GetVacancyDetailAsync(vacancyA.Vacancy.Id);
                Assert.Equal(2, vacADetail.Vacancy.PresentedFinalistsCount);
                Assert.Equal(1, vacADetail.Vacancy.PendingClientDecisionsCount);
                Assert.Equal(1, vacADetail.Vacancy.ApprovedClientDecisionsCount);
                Assert.All(vacADetail.Applications, a => Assert.NotNull(a.ClientDecision));

                // ESCENARIO 12: Acceso a decisiones desde Candidatos (independiente por cada postulación)
                var cand1Detail = await freshCandidateSvc.GetCandidateDetailAsync(candidate1.Candidate.Id);
                Assert.Equal(2, cand1Detail.Applications.Count);
                var candAppA = cand1Detail.Applications.Single(a => a.JobPositionId == vacancyA.Vacancy.Id);
                var candAppB = cand1Detail.Applications.Single(a => a.JobPositionId == vacancyB.Vacancy.Id);
                Assert.NotNull(candAppA.ClientDecision);
                Assert.Equal(ClientDecisionOutcomeCodes.Aceptado, candAppA.ClientDecision!.OutcomeCode);
                Assert.NotNull(candAppB.ClientDecision);
                Assert.Equal(ClientDecisionOutcomeCodes.Rechazado, candAppB.ClientDecision!.OutcomeCode);
                Assert.Null(candAppB.ClientDecision.ObservedWaitMinutes); // Anomalía excluida del cálculo de espera observada

                // ESCENARIO 14: Conservación intacta de línea base BTI29
                var bti29VacCount = await freshDb.JobPositions.CountAsync(jp => jp.JobCode.StartsWith("VAC-DEMO-"));
                var bti29AppCount = await freshDb.JobApplications
                    .Include(a => a.JobPosition)
                    .CountAsync(a => a.JobPosition!.JobCode.StartsWith("VAC-DEMO-"));
                Assert.Equal(8, bti29VacCount);
                Assert.Equal(15, bti29AppCount);

                // ESCENARIO 15: Compatibilidad con consultas SQL de Metabase sobre client_decisions
                if (usingPostgres)
                {
                    await using var conn = freshDb.Database.GetDbConnection();
                    await conn.OpenAsync();
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        SELECT
                            cd.""DecisionStatus"",
                            COUNT(cd.""Id"") AS ""TotalDecisiones""
                        FROM client_decisions cd
                        INNER JOIN job_applications ja ON ja.""Id"" = cd.""JobApplicationId""
                        INNER JOIN job_positions jp ON jp.""Id"" = ja.""JobPositionId""
                        INNER JOIN clients cl ON cl.""Id"" = jp.""ClientId""
                        GROUP BY cd.""DecisionStatus""
                        ORDER BY cd.""DecisionStatus"";";

                    var statusCounts = new Dictionary<string, long>();
                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        statusCounts[reader.GetString(0)] = reader.GetInt64(1);
                    }

                    Assert.True(statusCounts.ContainsKey(ClientDecisionStatuses.Aceptado));
                    Assert.True(statusCounts.ContainsKey(ClientDecisionStatuses.Pendiente));
                    Assert.True(statusCounts.ContainsKey(ClientDecisionStatuses.Rechazado));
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

    [Fact]
    public async Task ClientDecisionsController_WriteProtection_EnforcesRequireDemoWriteAccess_OnAllMutatingEndpoints()
    {
        // ESCENARIO 13: Protección de escritura verificada tanto en atributos de controlador como en filtro HTTP
        var controllerType = typeof(ClientDecisionsController);
        var mutatingMethods = new[]
        {
            nameof(ClientDecisionsController.PresentFinalist),
            nameof(ClientDecisionsController.RecordClientDecision),
            nameof(ClientDecisionsController.UpdateDecisionDeadline),
            nameof(ClientDecisionsController.RecordFollowUpAction)
        };

        foreach (var methodName in mutatingMethods)
        {
            var method = controllerType.GetMethod(methodName);
            Assert.NotNull(method);
            var hasAttr = method!.GetCustomAttribute<RequireDemoWriteAccessAttribute>() != null;
            Assert.True(hasAttr, $"El endpoint mutador {methodName} debe exigir [RequireDemoWriteAccess].");
        }

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [DemoWriteKeyValidator.ConfigKey] = "CLAVE-DEMO-SECRETA-4C2"
            })
            .Build();

        var validator = new DemoWriteKeyValidator(config);
        var filter = new DemoWriteAuthorizationFilter(validator, NullLogger<DemoWriteAuthorizationFilter>.Instance);

        // 1. Sin cabecera X-Demo-Write-Key -> Bloqueado con 401/403 ObjectResult
        var unauthorizedHttp = new DefaultHttpContext();
        var unauthorizedCtx = new ActionExecutingContext(
            new ActionContext(unauthorizedHttp, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller: new object());

        var nextCalled = false;
        await filter.OnActionExecutionAsync(unauthorizedCtx, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(unauthorizedCtx, new List<IFilterMetadata>(), new object()));
        });

        Assert.False(nextCalled);
        var blockedResult = Assert.IsAssignableFrom<ObjectResult>(unauthorizedCtx.Result);
        Assert.Contains(blockedResult.StatusCode, new int?[] { StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden });

        // 1b. Con cabecera inválida -> Bloqueado con 403 Forbidden
        var wrongKeyHttp = new DefaultHttpContext();
        wrongKeyHttp.Request.Headers[DemoWriteKeyValidator.HeaderName] = "CLAVE-INCORRECTA";
        var wrongKeyCtx = new ActionExecutingContext(
            new ActionContext(wrongKeyHttp, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller: new object());

        var wrongNextCalled = false;
        await filter.OnActionExecutionAsync(wrongKeyCtx, () =>
        {
            wrongNextCalled = true;
            return Task.FromResult(new ActionExecutedContext(wrongKeyCtx, new List<IFilterMetadata>(), new object()));
        });

        Assert.False(wrongNextCalled);
        var forbiddenResult = Assert.IsAssignableFrom<ObjectResult>(wrongKeyCtx.Result);
        Assert.Contains(forbiddenResult.StatusCode, new int?[] { StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden });

        // 2. Con cabecera válida -> Autorizado
        var authorizedHttp = new DefaultHttpContext();
        authorizedHttp.Request.Headers[DemoWriteKeyValidator.HeaderName] = "CLAVE-DEMO-SECRETA-4C2";
        var authorizedCtx = new ActionExecutingContext(
            new ActionContext(authorizedHttp, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller: new object());

        var authorizedNextCalled = false;
        await filter.OnActionExecutionAsync(authorizedCtx, () =>
        {
            authorizedNextCalled = true;
            return Task.FromResult(new ActionExecutedContext(authorizedCtx, new List<IFilterMetadata>(), new object()));
        });

        Assert.True(authorizedNextCalled);
        Assert.Null(authorizedCtx.Result);
    }
}
