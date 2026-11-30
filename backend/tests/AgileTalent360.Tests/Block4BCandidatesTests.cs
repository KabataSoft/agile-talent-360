using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Candidates;
using AgileTalent360.WebApi.DTOs.Vacancies;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block4BCandidatesTests
{
    [Fact]
    public async Task CandidateAndApplicationService_CreateEditSearchCandidates_MultiVacancyApplications_PreventDuplicates_ValidAndInvalidStageTransitions_ManualProfileEvaluation_VacancyCounters_History_Audit_Persistence_AndMetabaseCompatibility()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block4b_test");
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
            httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 4B");

            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var actorResolver = new HttpActorContextResolver(accessor);
            var auditService = new AuditService(db, actorResolver);
            var seeder = new DemoDataSeeder(db, auditService);
            await seeder.SeedControlledDemoScenarioAsync();

            var vacancyService = new VacancyManagementService(db, auditService);
            var candidateService = new CandidateAndApplicationService(db, auditService, actorResolver);

            // 1. Verificar línea base intacta de BTI29: 8 candidatos CAN-DEMO-*, 8 vacantes VAC-DEMO-*, 15 postulaciones
            var baseCandidates = await candidateService.GetCandidatesAsync(page: 1, pageSize: 20);
            Assert.Equal(8, baseCandidates.TotalCount);
            Assert.Equal(8, baseCandidates.BaselineBti29Count);
            Assert.Equal(15, baseCandidates.TotalApplicationsCount);

            var vacCatalogs = await vacancyService.GetFormCatalogsAsync();
            var costaSurClient = vacCatalogs.Clients.First(c => c.ClientCode == "CLI-DEMO-001");
            var costaSurService = vacCatalogs.Services.First(s => s.ServiceCode == "SRV-DEMO-2026-001");
            var recruiterCarolina = vacCatalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-003");
            var recruiterAndres = vacCatalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-004");

            // Abrir dos vacantes nuevas de prueba sobre el servicio activo para no alterar las 15 postulaciones base de VAC-DEMO-001..008
            var newVacancyA = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = costaSurClient.Id,
                ServiceId = costaSurService.Id,
                ResponsibleTeamMemberId = recruiterCarolina.TeamMemberId,
                Title = "Gerencia de Hospitalidad Sostenible (Prueba 4B)",
                Description = "Liderar estándares de servicio y sostenibilidad hotelera en Guanacaste.",
                Requirements = "Licenciatura en Administración Hotelera, Inglés C1, Opera PMS y liderazgo de equipos.",
                Location = "Liberia, Guanacaste",
                PlazasCount = 1,
                SalaryMin = 1500000m,
                SalaryMax = 1950000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Alta,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = DateTime.UtcNow.Date,
                TargetFillDate = DateTime.UtcNow.Date.AddDays(21),
                IsSyntheticData = true
            });

            var newVacancyB = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = costaSurClient.Id,
                ServiceId = costaSurService.Id,
                ResponsibleTeamMemberId = recruiterAndres.TeamMemberId,
                Title = "Jefatura de Compras y Abastecimiento Hotelero (Prueba 4B)",
                Description = "Gestión de proveedores nacionales e importaciones de insumos de hospitalidad.",
                Requirements = "Administración de Negocios o Comercio Internacional, negociación con proveedores e Inglés B2+.",
                Location = "Santa Cruz, Guanacaste",
                PlazasCount = 1,
                SalaryMin = 1350000m,
                SalaryMax = 1700000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Media,
                InitialStatus = JobPositionStatuses.Activa,
                OpenedAt = DateTime.UtcNow.Date,
                TargetFillDate = DateTime.UtcNow.Date.AddDays(25),
                IsSyntheticData = true
            });

            // 2. Crear y editar candidato + búsqueda por nombre, código y competencias
            var createdCandidate = await candidateService.CreateCandidateAsync(new CreateCandidateRequestDto
            {
                FullName = "Mariana Esquivel Quirós (Simulado)",
                Email = "mariana.esquivel.demo4b@candidatos-sinteticos.example",
                Phone = "+506 8700-4422",
                Location = "Heredia, Costa Rica",
                Headline = "Especialista Senior en Operaciones Hoteleras y Compras",
                Skills = "Administración Hotelera, Inglés C1, Opera PMS, Negociación Internacional",
                ExperienceSummary = "7 años liderando operaciones de hospitalidad y abastecimiento en resorts 5 estrellas.",
                EducationSummary = "Licenciatura en Administración Hotelera y Certificación en Sostenibilidad Turística.",
                ExpectedSalary = 1650000m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true,
                IsSyntheticData = true
            });

            Assert.Equal("CAN-2026-009", createdCandidate.Candidate.CandidateCode);
            Assert.False(createdCandidate.Candidate.IsBaselineBti29);
            Assert.Equal("Licenciatura en Administración Hotelera y Certificación en Sostenibilidad Turística.", createdCandidate.Candidate.EducationSummary);
            Assert.DoesNotContain("[Formacion:", createdCandidate.Candidate.ExperienceSummary ?? string.Empty);

            // Rechazar correo duplicado
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                candidateService.CreateCandidateAsync(new CreateCandidateRequestDto
                {
                    FullName = "Duplicado Prueba",
                    Email = "MARIANA.ESQUIVEL.DEMO4B@candidatos-sinteticos.example",
                    Skills = "Inglés B2",
                    IsSyntheticData = true
                }));

            // Editar perfil del candidato y verificar consulta por competencia
            var updatedCandidate = await candidateService.UpdateCandidateAsync(createdCandidate.Candidate.Id, new UpdateCandidateRequestDto
            {
                FullName = "Mariana Esquivel Quirós (Simulado)",
                Email = "mariana.esquivel.demo4b@candidatos-sinteticos.example",
                Phone = "+506 8700-4499",
                Location = "Liberia, Guanacaste",
                Headline = "Gerente de Hospitalidad, Sostenibilidad y Abastecimiento",
                Skills = "Administración Hotelera, Inglés C1, Opera PMS, Sostenibilidad GSTC, Compras",
                ExperienceSummary = createdCandidate.Candidate.ExperienceSummary,
                EducationSummary = createdCandidate.Candidate.EducationSummary,
                ExpectedSalary = 1700000m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true
            });
            Assert.Equal("Liberia, Guanacaste", updatedCandidate.Candidate.Location);

            var searchBySkill = await candidateService.GetCandidatesAsync(search: "Sostenibilidad GSTC");
            Assert.Single(searchBySkill.Items);
            Assert.Equal("CAN-2026-009", searchBySkill.Items[0].CandidateCode);

            // 3. Crear postulación en Vacante A e impedir postulación duplicada en la misma vacante
            var appVacA = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                JobPositionId = newVacancyA.Vacancy.Id,
                CandidateId = createdCandidate.Candidate.Id,
                ResponsibleTeamMemberId = recruiterCarolina.TeamMemberId,
                Observations = "Postulación inicial recibida para revisión frente a estándares de hospitalidad.",
                IsSyntheticData = true
            });

            Assert.Equal(JobApplicationStatuses.Postulado, appVacA.Status);
            Assert.Equal(15, appVacA.StageProgressPercentage);
            Assert.Single(appVacA.StageHistories);

            // Impedir duplicar (JobPositionId, CandidateId)
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
                {
                    JobPositionId = newVacancyA.Vacancy.Id,
                    CandidateId = createdCandidate.Candidate.Id,
                    IsSyntheticData = true
                }));

            // Impedir postular a una vacante Cerrada (VAC-DEMO-2026-006 está Cerrada)
            var closedDemoVac = (await vacancyService.GetVacanciesAsync(search: "VAC-DEMO-2026-006")).Items.First();
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
                {
                    JobPositionId = closedDemoVac.Id,
                    CandidateId = createdCandidate.Candidate.Id,
                    IsSyntheticData = true
                }));

            // 4. Permitir al mismo candidato postularse en una segunda vacante independiente (Vacante B)
            var appVacB = await candidateService.CreateApplicationAsync(new CreateApplicationRequestDto
            {
                JobPositionId = newVacancyB.Vacancy.Id,
                CandidateId = createdCandidate.Candidate.Id,
                ResponsibleTeamMemberId = recruiterAndres.TeamMemberId,
                Observations = "Candidata considerada simultáneamente para Jefatura de Compras.",
                IsSyntheticData = true
            });
            Assert.NotEqual(appVacA.Id, appVacB.Id);

            // 5. Evaluación manual verificable frente a requisitos (sin porcentajes automáticos inventados)
            // Rechazar dictamen distinto de PendienteRevision si no se aportan criterios explícitos
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.EvaluateApplicationProfileAsync(appVacA.Id, new EvaluateApplicationProfileRequestDto
                {
                    AlignmentDecision = ProfileAlignmentDecisions.CumpleRequisitos
                }));

            var evaluatedAppA = await candidateService.EvaluateApplicationProfileAsync(appVacA.Id, new EvaluateApplicationProfileRequestDto
            {
                AlignmentDecision = ProfileAlignmentDecisions.CumpleRequisitos,
                ReviewedByTeamMemberId = recruiterCarolina.TeamMemberId,
                ExperienceNotes = "Cuenta con 7 años en operación de resorts 5 estrellas, superando el mínimo requerido.",
                SkillsEvaluation = "Dominio verificado de Inglés C1, Opera PMS y certificación GSTC.",
                Observations = "Perfil altamente alineado para avanzar a entrevistas técnicas con cliente."
            });
            Assert.Equal(ProfileAlignmentDecisions.CumpleRequisitos, evaluatedAppA.AlignmentDecision);
            Assert.Equal("Cumple con los requisitos", evaluatedAppA.AlignmentDecisionDisplayName);
            Assert.Equal("Dominio verificado de Inglés C1, Opera PMS y certificación GSTC.", evaluatedAppA.SkillsEvaluation);
            Assert.Equal(recruiterCarolina.FullName, evaluatedAppA.ReviewedByName);

            // 6. Transiciones de etapa válidas e inválidas, sin alterar el estado general de la vacante
            // Inválida: salto directo de Postulado a Contratado
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.TransitionApplicationStageAsync(appVacA.Id, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = JobApplicationStatuses.Contratado,
                    Notes = "Salto directo no autorizado."
                }));

            // Inválida: etapa inexistente
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.TransitionApplicationStageAsync(appVacA.Id, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = "EtapaInexistente"
                }));

            // Válidas en Vacante A: Postulado (15%) -> FiltroCurricular (30%) -> EnEntrevistas (50%) -> TernaFinal (80%)
            await candidateService.TransitionApplicationStageAsync(appVacA.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.FiltroCurricular,
                ResponsibleTeamMemberId = recruiterCarolina.TeamMemberId,
                Notes = "Supera filtro curricular manual."
            });

            var inInterviewsA = await candidateService.TransitionApplicationStageAsync(appVacA.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.EnEntrevistas,
                ResponsibleTeamMemberId = recruiterCarolina.TeamMemberId,
                Notes = "Pasa a fase de entrevistas."
            });
            Assert.Equal(50, inInterviewsA.StageProgressPercentage);

            // Inválida: retroceder de EnEntrevistas a Postulado
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.TransitionApplicationStageAsync(appVacA.Id, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = JobApplicationStatuses.Postulado
                }));

            var inShortlistA = await candidateService.TransitionApplicationStageAsync(appVacA.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.TernaFinal,
                ResponsibleTeamMemberId = recruiterCarolina.TeamMemberId,
                Notes = "Seleccionada para terna finalista ante Hotel Costa Sur."
            });
            Assert.Equal(80, inShortlistA.StageProgressPercentage);
            Assert.Equal(4, inShortlistA.StageHistories.Count); // Postulado + Filtro + Entrevistas + TernaFinal
            // Verificar no atribución engañosa a login individual
            Assert.All(inShortlistA.StageHistories, h => Assert.Contains("Sin Login Individual", h.ChangedByActor));

            // En paralelo, la postulación independiente en Vacante B sigue en Postulado (15%); probamos descarte sin motivo (rechazado) y con motivo (válido)
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.TransitionApplicationStageAsync(appVacB.Id, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = JobApplicationStatuses.Descartado,
                    DiscardReason = "  "
                }));

            var discardedB = await candidateService.TransitionApplicationStageAsync(appVacB.Id, new TransitionApplicationStageRequestDto
            {
                TargetStageCode = JobApplicationStatuses.Descartado,
                ResponsibleTeamMemberId = recruiterAndres.TeamMemberId,
                DiscardReason = "La candidata priorizó continuar únicamente en la vacante gerencial de hospitalidad."
            });
            Assert.Equal(JobApplicationStatuses.Descartado, discardedB.Status);
            Assert.True(discardedB.IsTerminalStage);

            // Inválida: intentar mover una postulación ya Descartada
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                candidateService.TransitionApplicationStageAsync(appVacB.Id, new TransitionApplicationStageRequestDto
                {
                    TargetStageCode = JobApplicationStatuses.FiltroCurricular
                }));

            // 7. Verificar actualización de contadores en Vacantes y estado general intacto de la vacante
            var vacADetail = await vacancyService.GetVacancyDetailAsync(newVacancyA.Vacancy.Id);
            Assert.Equal(JobPositionStatuses.Activa, vacADetail.Vacancy.Status); // No se confunde etapa de postulación con estado de vacante
            Assert.Equal(1, vacADetail.Vacancy.ApplicationsCount);
            Assert.Equal(1, vacADetail.Vacancy.ActiveApplicationsCount);
            Assert.Equal(80, vacADetail.Vacancy.ProgressPercentage);
            Assert.Single(vacADetail.Applications);
            Assert.Equal(ProfileAlignmentDecisions.CumpleRequisitos, vacADetail.Applications[0].AlignmentDecision);

            // 8. Persistencia real con nuevo DbContext, auditoría completa y compatibilidad SQL con Metabase (BTI29)
            await using (var freshDb = new ApplicationDbContext(options))
            {
                var freshAudit = new AuditService(freshDb, actorResolver);
                var freshCandService = new CandidateAndApplicationService(freshDb, freshAudit, actorResolver);

                var persistedCandidate = await freshCandService.GetCandidateDetailAsync(createdCandidate.Candidate.Id);
                Assert.Equal(2, persistedCandidate.Candidate.TotalApplicationsCount);
                Assert.Equal(1, persistedCandidate.Candidate.ActiveApplicationsCount);
                Assert.Equal(80, persistedCandidate.Candidate.HighestProgressPercentage);

                Assert.Contains(persistedCandidate.AuditTrail, l => l.Action == "CandidateCreated");
                Assert.Contains(persistedCandidate.AuditTrail, l => l.Action == "CandidateUpdated");
                Assert.Contains(persistedCandidate.AuditTrail, l => l.Action == "ApplicationCreated");
                Assert.Contains(persistedCandidate.AuditTrail, l => l.Action == "ApplicationProfileEvaluated");
                Assert.Contains(persistedCandidate.AuditTrail, l => l.Action == "ApplicationStageTransitioned");

                // Verificar que las 8 vacantes originales de BTI29 sigan sumando exactamente sus 15 postulaciones originales
                var originalBti29Apps = await freshDb.JobApplications
                    .Include(a => a.JobPosition)
                    .Where(a => a.JobPosition!.JobCode.StartsWith("VAC-DEMO-"))
                    .CountAsync();
                Assert.Equal(15, originalBti29Apps);

                if (usingPostgres)
                {
                    await using var conn = freshDb.Database.GetDbConnection();
                    await conn.OpenAsync();
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        SELECT
                            jp.""JobCode"",
                            COUNT(ja.""Id"") AS ""Candidatos"",
                            CASE
                                WHEN jp.""Status"" = 'Cerrada' THEN 100
                                WHEN jp.""Status"" = 'Cancelada' THEN 0
                                ELSE COALESCE(MAX(ss.""ProgressPercentage"") FILTER (WHERE ss.""StageCode"" <> 'Descartado'), 0)
                            END AS ""AvancePct""
                        FROM job_positions jp
                        INNER JOIN clients c ON c.""Id"" = jp.""ClientId""
                        LEFT JOIN job_applications ja ON ja.""JobPositionId"" = jp.""Id""
                        LEFT JOIN selection_stages ss ON ss.""Id"" = ja.""CurrentSelectionStageId""
                        GROUP BY jp.""Id"", jp.""JobCode"", jp.""Status""
                        ORDER BY jp.""Id"";";

                    var summary = new List<(string Code, long Apps, int Pct)>();
                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        summary.Add((reader.GetString(0), reader.GetInt64(1), reader.GetInt32(2)));
                    }

                    Assert.Equal(10, summary.Count); // 8 base + 2 nuevas vacantes de prueba
                    Assert.Equal(15, summary.Where(x => x.Code.StartsWith("VAC-DEMO-")).Sum(x => x.Apps));
                    Assert.Contains(summary, x => x.Code == newVacancyA.Vacancy.JobCode && x.Apps == 1 && x.Pct == 80);
                    Assert.Contains(summary, x => x.Code == newVacancyB.Vacancy.JobCode && x.Apps == 1 && x.Pct == 0);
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
