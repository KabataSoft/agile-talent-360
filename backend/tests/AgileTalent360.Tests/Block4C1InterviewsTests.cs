using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.DTOs.Candidates;
using AgileTalent360.WebApi.DTOs.Interviews;
using AgileTalent360.WebApi.DTOs.Vacancies;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block4C1InterviewsTests
{
    [Fact]
    public async Task InterviewManagementService_Schedule_RejectInvalidAppAndDates_Conflicts_Reschedule_Cancel_NoShow_ManualResults_MultiRounds_CrossVacancyIndependence_InvalidTransitions_ReloadPersistence_Audit_VacancyCandidateIntegration_AndMetabaseCompatibility()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block4c1_test");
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
            httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 4C.1");

            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var actorResolver = new HttpActorContextResolver(accessor);
            var auditService = new AuditService(db, actorResolver);
            var seeder = new DemoDataSeeder(db, auditService);
            await seeder.SeedControlledDemoScenarioAsync();

            var interviewService = new InterviewManagementService(db, auditService);
            var vacancyService = new VacancyManagementService(db, auditService);
            var candidateService = new CandidateAndApplicationService(db, auditService, actorResolver);

            // Verificar estado limpio inicial de entrevistas tras DemoDataSeeder
            var initialList = await interviewService.GetInterviewsAsync(page: 1, pageSize: 20);
            Assert.Equal(0, initialList.TotalCount);

            var vacCatalogs = await vacancyService.GetFormCatalogsAsync();
            var costaSurClient = vacCatalogs.Clients.First(c => c.ClientCode == "CLI-DEMO-001");
            var costaSurService = vacCatalogs.Services.First(s => s.ServiceCode == "SRV-DEMO-2026-001");
            var interviewerCarolina = vacCatalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-003");
            var interviewerAndres = vacCatalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-004");

            // Crear 2 vacantes nuevas sintéticas para no alterar las 8 vacantes ni las 15 postulaciones base de BTI29
            var vacancyA = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = costaSurClient.Id,
                ServiceId = costaSurService.Id,
                ResponsibleTeamMemberId = interviewerCarolina.TeamMemberId,
                Title = "Arquitectura de Soluciones Cloud (Prueba 4C.1 A)",
                Description = "Diseño de microservicios empresariales y plataformas cloud.",
                Requirements = ".NET 8, PostgreSQL, Docker, Arquitectura Limpia.",
                Location = "San José, Costa Rica",
                PlazasCount = 1,
                SalaryMin = 2200000m,
                SalaryMax = 2800000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Alta,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).Date,
                TargetFillDate = DateTime.UtcNow.Date.AddDays(30),
                IsSyntheticData = true
            });

            var vacancyB = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = costaSurClient.Id,
                ServiceId = costaSurService.Id,
                ResponsibleTeamMemberId = interviewerAndres.TeamMemberId,
                Title = "Liderazgo Técnico de Integración (Prueba 4C.1 B)",
                Description = "Coordinación técnica de integraciones corporativas.",
                Requirements = "APIs REST, SQL avanzado, liderazgo de equipos.",
                Location = "Heredia, Costa Rica",
                PlazasCount = 1,
                SalaryMin = 2100000m,
                SalaryMax = 2600000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Media,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = CostaRicaTimeHelper.ToCostaRicaTime(DateTime.UtcNow).Date,
                TargetFillDate = DateTime.UtcNow.Date.AddDays(30),
                IsSyntheticData = true
            });

            // Crear candidato sintético y postularlo a AMBAS vacantes (independencia entre postulaciones)
            var candidate = await candidateService.CreateCandidateAsync(new CreateCandidateRequestDto
            {
                FullName = "Esteban Solano Mora (Simulado 4C.1)",
                Email = "esteban.solano.4c1@candidatos-sinteticos.example",
                Phone = "+506 8811-2233",
                Location = "San José, Costa Rica",
                Headline = "Arquitecto Senior de Software",
                Skills = ".NET 8, PostgreSQL, React, Docker",
                ExperienceSummary = "9 años diseñando plataformas empresariales en Centroamérica.",
                EducationSummary = "Ingeniería en Computación",
                ExpectedSalary = 2400000m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true,
                IsSyntheticData = true
            });

            var appA = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                CandidateId = candidate.Candidate.Id,
                JobPositionId = vacancyA.Vacancy.Id,
                ResponsibleTeamMemberId = interviewerCarolina.TeamMemberId,
                Observations = "Postulación inicial para Vacante A.",
                IsSyntheticData = true
            });

            appA = await candidateService.TransitionApplicationStageAsync(appA.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.FiltroCurricular,
                ResponsibleTeamMemberId = interviewerCarolina.TeamMemberId,
                Notes = "Pasa a evaluación curricular inicial."
            });

            var appB = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                CandidateId = candidate.Candidate.Id,
                JobPositionId = vacancyB.Vacancy.Id,
                ResponsibleTeamMemberId = interviewerAndres.TeamMemberId,
                Observations = "Segunda postulación independiente del mismo candidato.",
                IsSyntheticData = true
            });

            // 0. Verificar catálogos SQL traducibles en PostgreSQL (postulaciones elegibles, modalidades y responsables)
            var catalogsCheck = await interviewService.GetCatalogsAsync();
            Assert.Contains(catalogsCheck.EligibleApplications, e => e.ApplicationId == appA.Id);
            Assert.Contains(catalogsCheck.EligibleApplications, e => e.ApplicationId == appB.Id);
            Assert.Equal(3, catalogsCheck.Modalities.Count);
            Assert.NotEmpty(catalogsCheck.Interviewers);

            // 1. Rechazo de postulación inexistente
            await Assert.ThrowsAsync<DomainNotFoundException>(() =>
                interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
                {
                    JobApplicationId = 999999,
                    InterviewType = "Entrevista Inicial",
                    ScheduledAt = new DateTime(2026, 6, 15, 9, 0, 0, DateTimeKind.Unspecified),
                    InterviewerTeamMemberId = interviewerCarolina.TeamMemberId,
                    Modality = InterviewModalities.Virtual,
                    IsSyntheticData = true
                }));

            // 2. Rechazo de fechas inválidas (más de 365 días en el pasado o más de 2 años en el futuro)
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
                {
                    JobApplicationId = appA.Id,
                    InterviewType = "Entrevista con fecha inválida antigua",
                    ScheduledAt = DateTime.UtcNow.AddDays(-400),
                    InterviewerTeamMemberId = interviewerCarolina.TeamMemberId,
                    Modality = InterviewModalities.Virtual,
                    IsSyntheticData = true
                }));

            await Assert.ThrowsAsync<DomainValidationException>(() =>
                interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
                {
                    JobApplicationId = appA.Id,
                    InterviewType = "Entrevista con fecha lejana inválida",
                    ScheduledAt = DateTime.UtcNow.AddDays(900),
                    InterviewerTeamMemberId = interviewerCarolina.TeamMemberId,
                    Modality = InterviewModalities.Virtual,
                    IsSyntheticData = true
                }));

            // 3. Programación válida Ronda #1 en Postulación A (sin avanzar automáticamente la etapa de la postulación)
            var slotR1Cr = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-6).Date.AddDays(3).AddHours(10), DateTimeKind.Unspecified);
            var scheduledR1 = await interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
            {
                JobApplicationId = appA.Id,
                RoundNumber = 1,
                InterviewType = "Entrevista de Filtro y Competencias",
                ScheduledAt = slotR1Cr,
                InterviewerTeamMemberId = interviewerCarolina.TeamMemberId,
                Modality = InterviewModalities.Virtual,
                LocationOrLinkDetail = "Sala virtual Teams Corporativo",
                PreparationNotes = "Validar experiencia en arquitectura PostgreSQL y liderazgo.",
                IsSyntheticData = true
            });

            Assert.Equal(1, scheduledR1.Interview.RoundNumber);
            Assert.Equal(InterviewStatuses.Programada, scheduledR1.Interview.Status);
            Assert.Equal(InterviewModalities.Virtual, scheduledR1.Interview.Modality);
            Assert.Equal("2. Evaluación Curricular", scheduledR1.Interview.ApplicationStageName); // NO avanzó automáticamente

            // 4. Rechazo de conflicto de horario (mismo candidato en otra vacante a la misma hora con otro entrevistador)
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
                {
                    JobApplicationId = appB.Id,
                    InterviewType = "Entrevista con choque horario del candidato",
                    ScheduledAt = slotR1Cr.AddMinutes(15),
                    InterviewerTeamMemberId = interviewerAndres.TeamMemberId,
                    Modality = InterviewModalities.Presencial,
                    IsSyntheticData = true
                }));

            // 5. Reprogramación con motivo y trazabilidad
            var rescheduledSlotCr = slotR1Cr.AddHours(4);
            var rescheduledR1 = await interviewService.RescheduleInterviewAsync(
                scheduledR1.Interview.Id,
                new RescheduleInterviewRequestDto
                {
                    NewScheduledAt = rescheduledSlotCr,
                    Modality = InterviewModalities.Presencial,
                    LocationOrLinkDetail = "Oficina Sabana Sur, Sala 2",
                    Reason = "Reprogramación solicitada por agenda ejecutiva del cliente."
                });

            Assert.Equal(InterviewStatuses.Reprogramada, rescheduledR1.Interview.Status);
            Assert.Equal(1, rescheduledR1.Interview.RescheduleCount);
            Assert.Equal(InterviewModalities.Presencial, rescheduledR1.Interview.Modality);
            Assert.Contains("agenda ejecutiva", rescheduledR1.Interview.LastStatusReason);

            // 5b. Rechazo de realización prematura: entrevista sigue programada a futuro (+3 días) y no puede completarse hoy sin reprogramar primero
            var prematureAttemptCr = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-6), DateTimeKind.Unspecified);
            var prematureEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
                interviewService.RecordInterviewResultAsync(
                    scheduledR1.Interview.Id,
                    new RecordInterviewResultRequestDto
                    {
                        ResultOutcome = InterviewOutcomes.Favorable,
                        CompletedAt = prematureAttemptCr,
                        RecordedByTeamMemberId = interviewerCarolina.TeamMemberId,
                        FeedbackNotes = "Intento inválido de completar entrevista agendada para dentro de 3 días."
                    }));
            Assert.Contains("reprogramación formal y auditada", prematureEx.Message);

            // 5c. Si la entrevista se adelantó a hoy, primero se ejecuta reprogramación formal y auditada dentro de la ventana operativa (ej. +10 min, dentro de tolerancia de 15 min)
            var advancedValidSlotCr = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-6).AddMinutes(10), DateTimeKind.Unspecified);
            var rescheduledToTodayR1 = await interviewService.RescheduleInterviewAsync(
                scheduledR1.Interview.Id,
                new RescheduleInterviewRequestDto
                {
                    NewScheduledAt = advancedValidSlotCr,
                    Modality = InterviewModalities.Presencial,
                    LocationOrLinkDetail = "Oficina Sabana Sur, Sala 2",
                    Reason = "Adelanto acordado formalmente con candidato y gerencia para realizar sesión hoy."
                });
            Assert.Equal(2, rescheduledToTodayR1.Interview.RescheduleCount);

            // 5d. Rechazo de fecha efectiva futura al registrar realización
            var futureCompletionCr = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-6).AddHours(2), DateTimeKind.Unspecified);
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                interviewService.RecordInterviewResultAsync(
                    scheduledR1.Interview.Id,
                    new RecordInterviewResultRequestDto
                    {
                        ResultOutcome = InterviewOutcomes.Favorable,
                        CompletedAt = futureCompletionCr,
                        RecordedByTeamMemberId = interviewerCarolina.TeamMemberId,
                        FeedbackNotes = "Intento inválido con fecha efectiva futura."
                    }));

            // 6. Registro válido de realización y resultados manuales en Ronda #1 (dentro de tolerancia operativa de 15 min, sin IA ni avance automático de etapa)
            var executedSlotCr = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-6), DateTimeKind.Unspecified);
            var completedR1 = await interviewService.RecordInterviewResultAsync(
                scheduledR1.Interview.Id,
                new RecordInterviewResultRequestDto
                {
                    ResultOutcome = InterviewOutcomes.Favorable,
                    CompletedAt = executedSlotCr,
                    RecordedByTeamMemberId = interviewerCarolina.TeamMemberId,
                    ManualEvaluation = "Sólido criterio arquitectónico y claridad comunicativa.",
                    ReviewedCompetencies = "Arquitectura .NET 8, Modelado PostgreSQL, Comunicación",
                    FeedbackNotes = "Demostró dominio práctico en sistemas transaccionales multi-módulo.",
                    SuggestedNextStep = "Programar segunda ronda técnica profunda."
                });

            Assert.Equal(InterviewStatuses.Completada, completedR1.Interview.Status);
            Assert.Equal("Realizada", completedR1.Interview.StatusDisplayName);
            Assert.Equal(InterviewOutcomes.Favorable, completedR1.Interview.ResultOutcome);
            Assert.False(completedR1.Interview.HasTemporalAnomaly);
            Assert.False(completedR1.Interview.IsExcludedFromBpmMetrics);
            Assert.False(completedR1.Interview.BpmObserved.IsExcludedFromBpmSequenceMetrics);
            Assert.Equal("Sólido criterio arquitectónico y claridad comunicativa.", completedR1.Interview.ManualEvaluation);
            Assert.Equal("Arquitectura .NET 8, Modelado PostgreSQL, Comunicación", completedR1.Interview.ReviewedCompetencies);
            Assert.Equal("Programar segunda ronda técnica profunda.", completedR1.Interview.SuggestedNextStep);
            Assert.NotNull(completedR1.Interview.BpmObserved.ObservedMinutesFilterToRegistration);
            Assert.NotNull(completedR1.Interview.BpmObserved.ObservedMinutesRegistrationToExecution);
            Assert.True(completedR1.Interview.BpmObserved.ObservedMinutesRegistrationToExecution >= 0);
            Assert.NotNull(completedR1.Interview.BpmObserved.ObservedMinutesScheduledToExecution);
            Assert.InRange(completedR1.Interview.BpmObserved.ObservedMinutesScheduledToExecution!.Value, -15, 5);
            Assert.Equal("2. Evaluación Curricular", completedR1.Interview.ApplicationStageName); // Sigue en su etapa hasta transición explícita

            // Transición inválida: no se puede cancelar ni reprogramar una entrevista ya realizada
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                interviewService.CancelInterviewAsync(completedR1.Interview.Id, new CancelInterviewRequestDto
                {
                    CancellationReason = "Intento inválido sobre entrevista realizada."
                }));

            // 7. Varias entrevistas (Ronda #2 y Ronda #3) para la misma postulación A
            var slotR2Cr = slotR1Cr.AddDays(2);
            var scheduledR2 = await interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
            {
                JobApplicationId = appA.Id,
                InterviewType = "Entrevista Técnica Profunda (Ronda 2)",
                ScheduledAt = slotR2Cr,
                InterviewerTeamMemberId = interviewerAndres.TeamMemberId,
                Modality = InterviewModalities.Hibrida,
                LocationOrLinkDetail = "Sesión híbrida con pizarra de arquitectura",
                IsSyntheticData = true
            });
            Assert.Equal(2, scheduledR2.Interview.RoundNumber);
            Assert.Equal(2, scheduledR2.ApplicationRounds.Count);

            // Registrar «No asistió» (AusenciaCandidato) en Ronda #2 y verificar que NO infla CompletedCount y que bloquea marcarla luego como realizada
            var noShowR2 = await interviewService.CancelInterviewAsync(
                scheduledR2.Interview.Id,
                new CancelInterviewRequestDto
                {
                    CancellationType = InterviewOutcomes.AusenciaCandidato,
                    CancellationReason = "El candidato notificó imprevisto médico y no pudo conectarse a la sesión."
                });

            Assert.Equal(InterviewStatuses.Cancelada, noShowR2.Interview.Status);
            Assert.True(noShowR2.Interview.IsNoShow);
            Assert.Equal("No asistió", noShowR2.Interview.StatusDisplayName);
            Assert.Null(noShowR2.Interview.CompletedAtUtc);

            // Transición inválida: entrevista cancelada / no asistió no puede marcarse como realizada
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                interviewService.RecordInterviewResultAsync(noShowR2.Interview.Id, new RecordInterviewResultRequestDto
                {
                    ResultOutcome = InterviewOutcomes.Favorable,
                    FeedbackNotes = "Intento no autorizado sobre entrevista cerrada."
                }));

            // Programar Ronda #3 en Postulación A para reposición
            var slotR3Cr = slotR1Cr.AddDays(4);
            var scheduledR3 = await interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
            {
                JobApplicationId = appA.Id,
                InterviewType = "Entrevista Técnica Reprogramada en Ronda 3",
                ScheduledAt = slotR3Cr,
                InterviewerTeamMemberId = interviewerAndres.TeamMemberId,
                Modality = InterviewModalities.Virtual,
                IsSyntheticData = true
            });
            Assert.Equal(3, scheduledR3.Interview.RoundNumber);

            // 8. Independencia entre postulaciones: programar y cancelar entrevista en Postulación B (otra vacante)
            var slotVacBCr = slotR1Cr.AddDays(5);
            var scheduledVacB = await interviewService.ScheduleInterviewAsync(new ScheduleInterviewRequestDto
            {
                JobApplicationId = appB.Id,
                InterviewType = "Entrevista Exploratoria Vacante B",
                ScheduledAt = slotVacBCr,
                InterviewerTeamMemberId = interviewerAndres.TeamMemberId,
                Modality = InterviewModalities.Virtual,
                IsSyntheticData = true
            });
            Assert.Equal(1, scheduledVacB.Interview.RoundNumber);
            Assert.NotEmpty(scheduledVacB.OtherVacancyInterviewsForCandidate);

            var cancelledVacB = await interviewService.CancelInterviewAsync(
                scheduledVacB.Interview.Id,
                new CancelInterviewRequestDto
                {
                    CancellationType = InterviewOutcomes.CanceladaCandidato,
                    CancellationReason = "El candidato priorizó continuar únicamente en la Vacante A."
                });
            Assert.Equal(InterviewStatuses.Cancelada, cancelledVacB.Interview.Status);
            Assert.False(cancelledVacB.Interview.IsNoShow);

            // 8b. Simular registro histórico sintético preexistente con inconsistencia temporal conocida (patrón INT-0003: programada 3 dic, realizada 30 nov)
            var legacyAnomalousEntity = new Interview
            {
                JobApplicationId = appB.Id,
                RoundNumber = 2,
                InterviewType = "Entrevista Histórica Sintética con Anomalía Temporal",
                ScheduledAtUtc = new DateTime(2026, 12, 3, 20, 15, 0, DateTimeKind.Utc),
                CompletedAtUtc = new DateTime(2026, 11, 30, 22, 30, 0, DateTimeKind.Utc),
                CreatedAtUtc = new DateTime(2026, 12, 1, 3, 48, 42, DateTimeKind.Utc),
                InterviewerName = interviewerAndres.FullName,
                ModalityOrLocation = "Virtual · Registro histórico de prueba",
                Status = InterviewStatuses.Completada,
                ResultOutcome = InterviewOutcomes.Favorable,
                FeedbackNotes = "Registro histórico sintético preservado para trazabilidad.",
                IsSyntheticData = true
            };
            db.Interviews.Add(legacyAnomalousEntity);
            await db.SaveChangesAsync();

            // 9. Persistencia real al recargar con nuevo DbContext + Filtros + Anomalía BPM + Auditoría + Integración + Metabase
            await using (var freshDb = new ApplicationDbContext(options))
            {
                var freshAudit = new AuditService(freshDb, actorResolver);
                var freshInterviewSvc = new InterviewManagementService(freshDb, freshAudit);
                var freshVacancySvc = new VacancyManagementService(freshDb, freshAudit);
                var freshCandidateSvc = new CandidateAndApplicationService(freshDb, freshAudit, actorResolver);

                var allPersisted = await freshInterviewSvc.GetInterviewsAsync(page: 1, pageSize: 50);
                Assert.Equal(5, allPersisted.TotalCount); // 3 rondas en Vacante A + 2 en Vacante B (incluye histórico anómalo visible)
                Assert.Equal(2, allPersisted.CompletedCount); // R1 válida + histórico conservado sin ocultar
                Assert.Equal(1, allPersisted.BpmValidCompletedCount); // Solo R1 cuenta como secuencia BPM válida
                Assert.Equal(1, allPersisted.TemporalAnomalyCount); // Histórico inconsistente identificado explícitamente
                Assert.Equal(1, allPersisted.NoShowCount);
                Assert.Equal(1, allPersisted.CancelledCount);

                var anomalousReloaded = await freshInterviewSvc.GetInterviewDetailAsync(legacyAnomalousEntity.Id);
                Assert.True(anomalousReloaded.Interview.HasTemporalAnomaly);
                Assert.True(anomalousReloaded.Interview.IsExcludedFromBpmMetrics);
                Assert.True(anomalousReloaded.Interview.BpmObserved.HasTemporalSequenceAnomaly);
                Assert.True(anomalousReloaded.Interview.BpmObserved.IsExcludedFromBpmSequenceMetrics);
                Assert.Equal("COMPLETED_BEFORE_SCHEDULED_SLOT", anomalousReloaded.Interview.BpmObserved.TemporalAnomalyCode);
                Assert.Null(anomalousReloaded.Interview.BpmObserved.ObservedMinutesFilterToRegistration);
                Assert.Null(anomalousReloaded.Interview.BpmObserved.ObservedMinutesRegistrationToExecution);
                Assert.Null(anomalousReloaded.Interview.BpmObserved.ObservedMinutesFilterToExecution);
                Assert.Null(anomalousReloaded.Interview.BpmObserved.ObservedMinutesRegistrationToScheduledSlot);
                Assert.Null(anomalousReloaded.Interview.BpmObserved.ObservedMinutesScheduledToExecution);

                // Filtro por estado NoAsistio y por modalidad Presencial
                var onlyNoShow = await freshInterviewSvc.GetInterviewsAsync(status: InterviewStatuses.FilterNoAsistio);
                Assert.Single(onlyNoShow.Items);
                Assert.Equal(noShowR2.Interview.Id, onlyNoShow.Items[0].Id);

                var onlyPresencial = await freshInterviewSvc.GetInterviewsAsync(modality: InterviewModalities.Presencial);
                Assert.Contains(onlyPresencial.Items, i => i.Id == completedR1.Interview.Id);

                // Verificar auditoría en audit_logs
                var r1Reloaded = await freshInterviewSvc.GetInterviewDetailAsync(completedR1.Interview.Id);
                Assert.Contains(r1Reloaded.AuditTrail, a => a.Action == "InterviewScheduled");
                Assert.Contains(r1Reloaded.AuditTrail, a => a.Action == "InterviewRescheduled");
                Assert.Contains(r1Reloaded.AuditTrail, a => a.Action == "InterviewResultRecorded");

                var r2Reloaded = await freshInterviewSvc.GetInterviewDetailAsync(noShowR2.Interview.Id);
                Assert.Contains(r2Reloaded.AuditTrail, a => a.Action == "InterviewNoShowRecorded");

                var bReloaded = await freshInterviewSvc.GetInterviewDetailAsync(cancelledVacB.Interview.Id);
                Assert.Contains(bReloaded.AuditTrail, a => a.Action == "InterviewCancelled");

                // Integración con Vacantes: expediente de Vacante A refleja las 3 rondas sin alterar estado de vacante
                var vacADetail = await freshVacancySvc.GetVacancyDetailAsync(vacancyA.Vacancy.Id);
                Assert.Equal(JobPositionStatuses.Activa, vacADetail.Vacancy.Status);
                Assert.Single(vacADetail.Applications);
                Assert.Equal(3, vacADetail.Applications[0].InterviewsCount);
                Assert.Equal(3, vacADetail.Applications[0].Interviews.Count);

                // Integración con Candidatos: expediente del candidato separa las entrevistas por cada vacante
                var candDetail = await freshCandidateSvc.GetCandidateDetailAsync(candidate.Candidate.Id);
                Assert.Equal(2, candDetail.Applications.Count);
                var candAppA = candDetail.Applications.First(a => a.JobPositionId == vacancyA.Vacancy.Id);
                var candAppB = candDetail.Applications.First(a => a.JobPositionId == vacancyB.Vacancy.Id);
                Assert.Equal(3, candAppA.Interviews.Count);
                Assert.Equal(2, candAppB.Interviews.Count);
                Assert.Contains(candAppB.Interviews, iv => iv.Id == legacyAnomalousEntity.Id && iv.HasTemporalAnomaly);

                // Compatibilidad intacta con BTI29 y Metabase (8 vacantes VAC-DEMO-* y 15 postulaciones originales)
                var bti29VacCount = await freshDb.JobPositions.CountAsync(jp => jp.JobCode.StartsWith("VAC-DEMO-"));
                var bti29AppCount = await freshDb.JobApplications
                    .Include(a => a.JobPosition)
                    .CountAsync(a => a.JobPosition!.JobCode.StartsWith("VAC-DEMO-"));
                Assert.Equal(8, bti29VacCount);
                Assert.Equal(15, bti29AppCount);

                if (usingPostgres)
                {
                    await using var conn = freshDb.Database.GetDbConnection();
                    await conn.OpenAsync();
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        SELECT
                            jp.""JobCode"",
                            COUNT(DISTINCT ja.""Id"") AS ""Candidatos"",
                            COUNT(i.""Id"") AS ""Entrevistas""
                        FROM job_positions jp
                        LEFT JOIN job_applications ja ON ja.""JobPositionId"" = jp.""Id""
                        LEFT JOIN selection_stages ss ON ss.""Id"" = ja.""CurrentSelectionStageId""
                        LEFT JOIN interviews i ON i.""JobApplicationId"" = ja.""Id""
                        WHERE jp.""JobCode"" LIKE 'VAC-DEMO-%'
                        GROUP BY jp.""Id"", jp.""JobCode""
                        ORDER BY jp.""Id"";";

                    var btiRows = new List<(string Code, long Apps, long Interviews)>();
                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        btiRows.Add((reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)));
                    }

                    Assert.Equal(8, btiRows.Count);
                    Assert.Equal(15, btiRows.Sum(r => r.Apps));
                    Assert.Equal(0, btiRows.Sum(r => r.Interviews));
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
    public void DomainWorkflowRules_InterviewTransitions_EnforceValidStates_AndProtectCancelledOrCompletedInterviews()
    {
        var interview = new Interview
        {
            JobApplicationId = 1,
            RoundNumber = 1,
            InterviewType = "Entrevista Técnica",
            ScheduledAtUtc = DateTime.UtcNow.AddDays(1),
            InterviewerName = "Carolina Méndez Rojas",
            Status = InterviewStatuses.Programada
        };

        var newSlotUtc = DateTime.UtcNow.AddDays(2);
        DomainWorkflowRules.RescheduleInterview(interview, newSlotUtc, "Reagendada por solicitud del candidato.");
        Assert.Equal(InterviewStatuses.Reprogramada, interview.Status);
        Assert.Equal(newSlotUtc, interview.ScheduledAtUtc);

        DomainWorkflowRules.MarkInterviewNoShow(interview, "El candidato no se conectó a la sesión virtual.");
        Assert.Equal(InterviewStatuses.Cancelada, interview.Status);
        Assert.Equal(InterviewOutcomes.AusenciaCandidato, interview.ResultOutcome);
        Assert.Null(interview.CompletedAtUtc);
        Assert.True(InterviewStatuses.IsTerminal(interview.Status));

        // Prohibido completar o reprogramar una entrevista cancelada / No asistió
        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CompleteInterviewWithManualResult(
                interview,
                InterviewOutcomes.Favorable,
                "Intento inválido sobre entrevista cancelada.",
                DateTime.UtcNow));

        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.RescheduleInterview(
                interview,
                DateTime.UtcNow.AddDays(3),
                "Intento inválido sobre entrevista cancelada."));
    }

    [Fact]
    public void DomainWorkflowRules_CompleteInterviewWithManualResult_Enforces15MinTolerance_RejectsPrematureFutureAndBpmInconsistentDates()
    {
        var refNowUtc = new DateTime(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc); // 1 dic 2026, 12:00 p. m. CR

        // Caso 1: Rechazo cuando está agendada para el 3 de diciembre y se intenta completar el 30 de noviembre (caso INT-0003)
        var futureScheduledInterview = new Interview
        {
            Id = 10,
            JobApplicationId = 16,
            RoundNumber = 1,
            InterviewType = "Entrevista Liderazgo Exportador",
            CreatedAtUtc = new DateTime(2026, 12, 1, 3, 48, 42, DateTimeKind.Utc),
            ScheduledAtUtc = new DateTime(2026, 12, 3, 20, 15, 0, DateTimeKind.Utc), // 3 dic 14:15 CR
            InterviewerName = "Andrés Quirós Castro",
            Status = InterviewStatuses.Reprogramada
        };

        var prematureEx = Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CompleteInterviewWithManualResult(
                futureScheduledInterview,
                InterviewOutcomes.Favorable,
                "Evaluación registrada antes de la fecha agendada.",
                new DateTime(2026, 11, 30, 22, 30, 0, DateTimeKind.Utc), // 30 nov 16:30 CR
                referenceNowUtc: refNowUtc));
        Assert.Contains("reprogramación formal y auditada", prematureEx.Message);

        // Caso 2: Rechazo a los 16 minutos antes del horario programado (excede tolerancia de 15 min)
        var slotAt1200Utc = refNowUtc; // 18:00 UTC
        var interview16MinEarly = new Interview
        {
            Id = 11,
            JobApplicationId = 16,
            RoundNumber = 1,
            CreatedAtUtc = refNowUtc.AddHours(-2),
            ScheduledAtUtc = slotAt1200Utc,
            InterviewerName = "Carolina Méndez Rojas",
            Status = InterviewStatuses.Programada
        };

        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CompleteInterviewWithManualResult(
                interview16MinEarly,
                InterviewOutcomes.Favorable,
                "Intento 16 minutos antes del horario agendado.",
                slotAt1200Utc.AddMinutes(-16),
                referenceNowUtc: refNowUtc));

        // Caso 3: Aceptación exacta en el borde de tolerancia operativa de 15 minutos antes
        DomainWorkflowRules.CompleteInterviewWithManualResult(
            interview16MinEarly,
            InterviewOutcomes.Favorable,
            "Inicio puntual 15 minutos antes con candidato conectado.",
            slotAt1200Utc.AddMinutes(-15),
            referenceNowUtc: refNowUtc);
        Assert.Equal(InterviewStatuses.Completada, interview16MinEarly.Status);
        Assert.Equal(slotAt1200Utc.AddMinutes(-15), interview16MinEarly.CompletedAtUtc);

        // Caso 4: Rechazo de fecha efectiva futura
        var futureAttemptInterview = new Interview
        {
            Id = 12,
            JobApplicationId = 16,
            RoundNumber = 1,
            CreatedAtUtc = refNowUtc.AddHours(-2),
            ScheduledAtUtc = refNowUtc.AddHours(-1),
            InterviewerName = "Carolina Méndez Rojas",
            Status = InterviewStatuses.Programada
        };

        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CompleteInterviewWithManualResult(
                futureAttemptInterview,
                InterviewOutcomes.Favorable,
                "Intento con fecha efectiva futura.",
                refNowUtc.AddMinutes(10),
                referenceNowUtc: refNowUtc));

        // Caso 5: Rechazo de inconsistencia BPM (CompletedAt anterior al registro de la entrevista en sistema)
        var bpmInconsistentInterview = new Interview
        {
            Id = 13,
            JobApplicationId = 16,
            RoundNumber = 1,
            CreatedAtUtc = refNowUtc.AddMinutes(-10), // Creada hace 10 min
            ScheduledAtUtc = refNowUtc.AddMinutes(-30), // Agendada retroactivamente hace 30 min
            InterviewerName = "Carolina Méndez Rojas",
            Status = InterviewStatuses.Programada,
            IsSyntheticData = true
        };

        var bpmEx = Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CompleteInterviewWithManualResult(
                bpmInconsistentInterview,
                InterviewOutcomes.Favorable,
                "Intento de completar con hora anterior al registro en sistema.",
                refNowUtc.AddMinutes(-25),
                referenceNowUtc: refNowUtc));
        Assert.Contains("Inconsistencia temporal BPM", bpmEx.Message);
    }

    [Fact]
    public void DomainWorkflowRules_EvaluateInterviewTemporalCoherence_IdentifiesInt0003Anomaly_AndPreservesBti29BaselineSeed()
    {
        // Réplica exacta de INT-0003 en PostgreSQL (programada 3 dic 14:15 CR, realizada 30 nov 16:30 CR)
        var int0003 = new Interview
        {
            Id = 3,
            JobApplicationId = 16,
            RoundNumber = 1,
            ScheduledAtUtc = new DateTime(2026, 12, 3, 20, 15, 0, DateTimeKind.Utc),
            CompletedAtUtc = new DateTime(2026, 11, 30, 22, 30, 0, DateTimeKind.Utc),
            CreatedAtUtc = new DateTime(2026, 12, 1, 3, 48, 42, DateTimeKind.Utc),
            Status = InterviewStatuses.Completada,
            ResultOutcome = InterviewOutcomes.Favorable,
            IsSyntheticData = true
        };

        var analysisInt0003 = DomainWorkflowRules.EvaluateInterviewTemporalCoherence(int0003, isBaselineSeed: false);
        Assert.True(analysisInt0003.HasTemporalAnomaly);
        Assert.True(analysisInt0003.IsExcludedFromBpmMetrics);
        Assert.Equal("COMPLETED_BEFORE_SCHEDULED_SLOT", analysisInt0003.AnomalyCode);
        Assert.Contains("30 nov 2026", analysisInt0003.AnomalySummary);
        Assert.Contains("3 dic 2026", analysisInt0003.AnomalySummary);

        // Semilla base INT-0001 (BTI29: realizada 1h después de su cita agendada, sembrada posteriormente) NO se marca anómala
        var int0001Seed = new Interview
        {
            Id = 1,
            JobApplicationId = 1,
            RoundNumber = 1,
            ScheduledAtUtc = new DateTime(2026, 11, 24, 5, 33, 28, DateTimeKind.Utc),
            CompletedAtUtc = new DateTime(2026, 11, 24, 6, 33, 28, DateTimeKind.Utc),
            CreatedAtUtc = new DateTime(2026, 11, 28, 5, 33, 28, DateTimeKind.Utc),
            Status = InterviewStatuses.Completada,
            ResultOutcome = InterviewOutcomes.Favorable,
            IsSyntheticData = true
        };

        var analysisSeed = DomainWorkflowRules.EvaluateInterviewTemporalCoherence(int0001Seed, isBaselineSeed: true);
        Assert.False(analysisSeed.HasTemporalAnomaly);
        Assert.False(analysisSeed.IsExcludedFromBpmMetrics);
    }

    [Fact]
    public void CostaRicaTimeHelper_ConvertCostaRicaInputToUtc_MapsUtcMinusSixCorrectly()
    {
        var crInput = new DateTime(2026, 4, 20, 10, 30, 0, DateTimeKind.Unspecified);
        var utc = CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(crInput);

        Assert.Equal(DateTimeKind.Utc, utc.Kind);
        Assert.Equal(new DateTime(2026, 4, 20, 16, 30, 0, DateTimeKind.Utc), utc);
        Assert.Equal("2026-04-20T10:30:00-06:00", CostaRicaTimeHelper.FormatCostaRicaIso(utc));
    }
}
