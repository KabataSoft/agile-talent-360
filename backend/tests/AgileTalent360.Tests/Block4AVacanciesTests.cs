using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Clients;
using AgileTalent360.WebApi.DTOs.Contracts;
using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.DTOs.Services;
using AgileTalent360.WebApi.DTOs.Vacancies;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block4AVacanciesTests
{
    [Fact]
    public async Task VacancyManagementService_Creation_ClientAndServiceValidations_RecruiterWorkload_DatesAndPriorities_TransitionsAndReopen_Persistence_Audit_PreservesApplications_AndMetabaseSqlCompatibility()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block4a_test");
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
            httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 4A");

            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var actorResolver = new HttpActorContextResolver(accessor);
            var auditService = new AuditService(db, actorResolver);
            var seeder = new DemoDataSeeder(db, auditService);
            await seeder.SeedControlledDemoScenarioAsync();

            var clientService = new ClientManagementService(db, auditService);
            var oppService = new OpportunityManagementService(db, auditService, actorResolver);
            var contractService = new ContractManagementService(db, auditService, actorResolver);
            var serviceMgmt = new ServiceManagementService(db, auditService, actorResolver);
            var vacancyService = new VacancyManagementService(db, auditService);

            // Verificar línea base inicial de Directivas (BTI29): 8 vacantes y 15 postulaciones
            var initialListing = await vacancyService.GetVacanciesAsync(page: 1, pageSize: 20);
            Assert.Equal(8, initialListing.TotalCount);
            Assert.Equal(8, initialListing.BaselineBti29Count);
            Assert.Equal(15, initialListing.TotalApplicationsCount);

            var baselineVacancyWithoutService = initialListing.Items.First(v => v.JobCode == "VAC-DEMO-2026-003");
            Assert.Null(baselineVacancyWithoutService.ServiceId);
            Assert.True(baselineVacancyWithoutService.IsBaselineBti29);
            Assert.Equal("En evaluación", VacancyManagementService.GetStatusDisplayName(JobPositionStatuses.EnEvaluacion));

            var catalogs = await vacancyService.GetFormCatalogsAsync();
            var costaSurClient = catalogs.Clients.First(c => c.ClientCode == "CLI-DEMO-001");
            var bioMedClient = catalogs.Clients.First(c => c.ClientCode == "CLI-DEMO-003");
            var costaSurActiveService = catalogs.Services.First(s => s.ServiceCode == "SRV-DEMO-2026-001");
            var recruiterLaura = catalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-001");
            var recruiterCarlos = catalogs.Recruiters.First(r => r.MemberCode == "RESP-DEMO-002");

            var lauraInitialAssigned = recruiterLaura.TotalAssignedCount;

            // Preparar un cliente inactivo para validar rechazo
            var inactiveClientCreated = await clientService.CreateClientAsync(new CreateClientRequestDto
            {
                Name = "Empresa Inactiva Prueba 4A S.A.",
                TaxId = "3-101-994411",
                Industry = "Comercio",
                Email = "contacto@inactiva4a.cr",
                Phone = "+506 2200-4411",
                Address = "San José, Costa Rica",
                IsSyntheticData = true
            });
            await clientService.UpdateClientStatusAsync(inactiveClientCreated.Id, false);

            // Preparar un contrato aceptado + servicio en PendienteActivacion para BioMed (para probar rechazo por estado del servicio)
            var oppCatalogs = await oppService.GetFormCatalogsAsync();
            var recSelCatalog = oppCatalogs.ServiceCatalogItems.First(s => s.Code == "REC-SEL");

            var bioMedOpp = await oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
            {
                ClientId = bioMedClient.Id,
                ServiceCatalogItemId = recSelCatalog.Id,
                ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                Title = "Búsqueda Ingeniero Calidad Dispositivos (4A)",
                Stage = OpportunityStages.Negociacion,
                EstimatedAmount = 1950000m,
                Currency = CurrencyCodes.CRC,
                ExpectedCloseDate = DateTime.UtcNow.AddDays(12),
                IsSyntheticData = true
            });

            var bioMedDraftContract = await contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = bioMedOpp.Opportunity.Id,
                ClientId = bioMedClient.Id,
                ServiceCatalogItemId = recSelCatalog.Id,
                Title = "Contrato Reclutamiento BioMed 4A",
                FeeType = "TarifaFija",
                AgreedAmount = 1950000m,
                Currency = CurrencyCodes.CRC,
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(45),
                InitialStatus = ContractStatuses.PendienteAceptacion,
                TermsSummary = "Garantía operativa de 60 días.",
                IsSyntheticData = true
            });

            var bioMedContract = await contractService.AcceptContractAsync(
                bioMedDraftContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "Dra. Elena Solano (Simulado)",
                    AcceptanceCondition = "Orden de compra simulada OC-BIOMED-4A",
                    AdvanceOpportunityToSigned = true
                });

            var bioMedPendingService = await serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
            {
                ContractId = bioMedContract.Contract.Id,
                ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                InitialStatus = ServiceStatuses.PendienteActivacion,
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(45),
                Description = "Orden en preparación aún no activada.",
                IsSyntheticData = true
            });

            // 1. Rechazo de cliente inexistente
            await Assert.ThrowsAsync<DomainNotFoundException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = 999999,
                    ServiceId = costaSurActiveService.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Puesto Cliente Inexistente",
                    Description = "Descripción suficientemente extensa para pasar formato básico.",
                    Requirements = "Requisitos técnicos detallados para validación.",
                    PlazasCount = 1,
                    Priority = JobPositionPriorities.Alta,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(20),
                    IsSyntheticData = true
                }));

            // 2. Rechazo de cliente inactivo
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = inactiveClientCreated.Id,
                    ServiceId = costaSurActiveService.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Puesto Cliente Inactivo",
                    Description = "Descripción suficientemente extensa para pasar formato básico.",
                    Requirements = "Requisitos técnicos detallados para validación.",
                    PlazasCount = 1,
                    Priority = JobPositionPriorities.Media,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(20),
                    IsSyntheticData = true
                }));

            // 3. Rechazo de servicio perteneciente a otro cliente (BioMed intentando usar servicio de Hotel Costa Sur)
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = bioMedClient.Id,
                    ServiceId = costaSurActiveService.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Especialista Regulatorio Cruzado",
                    Description = "Intento inválido de asociar servicio de otra empresa.",
                    Requirements = "Licenciatura en Farmacia o Ingeniería Biomédica.",
                    PlazasCount = 1,
                    Priority = JobPositionPriorities.Alta,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(20),
                    IsSyntheticData = true
                }));

            // 4. Rechazo de servicio no habilitado para nuevas vacantes (PendienteActivacion, y luego Suspendido)
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = bioMedClient.Id,
                    ServiceId = bioMedPendingService.Service.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Especialista Calidad Servicio En Preparación",
                    Description = "No debe permitir abrir vacante sobre orden PendienteActivacion.",
                    Requirements = "Experiencia mínima de 3 años en ISO 13485.",
                    PlazasCount = 1,
                    Priority = JobPositionPriorities.Alta,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(20),
                    IsSyntheticData = true
                }));

            // Activar servicio de BioMed, suspenderlo y verificar que tampoco permite vacantes en Suspendido
            await serviceMgmt.TransitionServiceStatusAsync(bioMedPendingService.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.Activo
            });
            await serviceMgmt.TransitionServiceStatusAsync(bioMedPendingService.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.Suspendido,
                Notes = "Pausa presupuestaria temporal solicitada por cliente."
            });

            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = bioMedClient.Id,
                    ServiceId = bioMedPendingService.Service.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Especialista Calidad Servicio Suspendido",
                    Description = "No debe permitir abrir vacante sobre orden Suspendido.",
                    Requirements = "Experiencia mínima de 3 años en ISO 13485.",
                    PlazasCount = 1,
                    Priority = JobPositionPriorities.Alta,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(20),
                    IsSyntheticData = true
                }));

            // Reanudar servicio de BioMed a EnEjecucion (habilitado para recibir vacantes)
            await serviceMgmt.TransitionServiceStatusAsync(bioMedPendingService.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.EnEjecucion
            });

            // 5. Validación de fechas y prioridades inválidas
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = bioMedClient.Id,
                    ServiceId = bioMedPendingService.Service.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Vacante Fecha Inválida",
                    Description = "Descripción válida del puesto de reclutamiento.",
                    Requirements = "Requisitos técnicos válidos para la posición.",
                    PlazasCount = 1,
                    Priority = JobPositionPriorities.Alta,
                    OpenedAt = DateTime.UtcNow.Date,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(-3),
                    IsSyntheticData = true
                }));

            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
                {
                    ClientId = bioMedClient.Id,
                    ServiceId = bioMedPendingService.Service.Id,
                    ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                    Title = "Vacante Prioridad Inválida",
                    Description = "Descripción válida del puesto de reclutamiento.",
                    Requirements = "Requisitos técnicos válidos para la posición.",
                    PlazasCount = 1,
                    Priority = "UrgentisimaInvalida",
                    OpenedAt = DateTime.UtcNow.Date,
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(15),
                    IsSyntheticData = true
                }));

            // 6. Creación válida de vacante vinculada al servicio activo/en ejecución + responsable
            var contractsBefore = await db.Contracts.CountAsync();
            var servicesBefore = await db.Services.CountAsync();

            var createdVacancy = await vacancyService.CreateVacancyAsync(new CreateVacancyRequestDto
            {
                ClientId = bioMedClient.Id,
                ServiceId = bioMedPendingService.Service.Id,
                ResponsibleTeamMemberId = recruiterLaura.TeamMemberId,
                Title = "Jefatura de Aseguramiento Regulatorio",
                Description = "Liderar registros sanitarios y cumplimiento FDA/CE en planta de Coyol.",
                Requirements = "Licenciatura en Ingeniería Biomédica o Farmacia, inglés C1 y 5 años en dispositivos médicos.",
                OperationalNotes = "Priorizar candidatos con disponibilidad de traslado a Alajuela.",
                Location = "El Coyol, Alajuela, Costa Rica",
                PlazasCount = 2,
                SalaryMin = 1850000m,
                SalaryMax = 2350000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Critica,
                InitialStatus = JobPositionStatuses.Borrador,
                OpenedAt = DateTime.UtcNow.Date.AddDays(-4),
                TargetFillDate = DateTime.UtcNow.Date.AddDays(5),
                IsSyntheticData = true
            });

            // Confirmar que NO generó contratos ni servicios automáticamente
            Assert.Equal(contractsBefore, await db.Contracts.CountAsync());
            Assert.Equal(servicesBefore, await db.Services.CountAsync());

            Assert.Equal("VAC-2026-009", createdVacancy.Vacancy.JobCode);
            Assert.Equal(bioMedClient.Id, createdVacancy.Vacancy.ClientId);
            Assert.Equal(bioMedPendingService.Service.Id, createdVacancy.Vacancy.ServiceId);
            Assert.Equal(recruiterLaura.TeamMemberId, createdVacancy.Vacancy.ResponsibleTeamMemberId);
            Assert.Equal("Crítica", createdVacancy.Vacancy.PriorityDisplayName);
            Assert.Equal("Borrador", createdVacancy.Vacancy.StatusDisplayName);
            Assert.Equal("Priorizar candidatos con disponibilidad de traslado a Alajuela.", createdVacancy.Vacancy.OperationalNotes);
            Assert.DoesNotContain("[Obs:", createdVacancy.Vacancy.Requirements);
            Assert.True(createdVacancy.Vacancy.ElapsedDays >= 3);

            // Verificar incremento de carga operativa de Laura y reasignación posterior a Carlos
            var catalogsAfterCreate = await vacancyService.GetFormCatalogsAsync();
            var lauraAfterCreate = catalogsAfterCreate.Recruiters.First(r => r.TeamMemberId == recruiterLaura.TeamMemberId);
            Assert.Equal(lauraInitialAssigned + 1, lauraAfterCreate.TotalAssignedCount);

            var updatedVacancy = await vacancyService.UpdateVacancyAsync(createdVacancy.Vacancy.Id, new UpdateVacancyRequestDto
            {
                ServiceId = bioMedPendingService.Service.Id,
                ResponsibleTeamMemberId = recruiterCarlos.TeamMemberId,
                Title = "Jefatura Regional de Aseguramiento Regulatorio",
                Description = createdVacancy.Vacancy.Description,
                Requirements = createdVacancy.Vacancy.Requirements,
                OperationalNotes = "Perfil ajustado tras sesión de alineamiento técnico con gerencia.",
                Location = createdVacancy.Vacancy.Location,
                PlazasCount = 2,
                SalaryMin = 1900000m,
                SalaryMax = 2400000m,
                Currency = CurrencyCodes.CRC,
                Priority = JobPositionPriorities.Alta,
                OpenedAt = DateTime.UtcNow.Date.AddDays(-4),
                TargetFillDate = DateTime.UtcNow.Date.AddDays(5)
            });
            Assert.Equal(recruiterCarlos.TeamMemberId, updatedVacancy.Vacancy.ResponsibleTeamMemberId);
            Assert.Equal(recruiterCarlos.FullName, updatedVacancy.Vacancy.ResponsibleName);

            // 7. Transiciones válidas e inválidas + bloqueo de edición en Cerrada + Reapertura formal
            // Inválida: Borrador -> Cerrada directamente no permitida
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.TransitionVacancyStatusAsync(createdVacancy.Vacancy.Id, new TransitionVacancyStatusRequestDto
                {
                    TargetStatus = JobPositionStatuses.Cerrada,
                    Notes = "Intento inválido desde Borrador."
                }));

            // Válida: Borrador -> Activa -> EnEvaluacion
            var activeTransition = await vacancyService.TransitionVacancyStatusAsync(createdVacancy.Vacancy.Id, new TransitionVacancyStatusRequestDto
            {
                TargetStatus = JobPositionStatuses.Activa
            });
            Assert.Equal(JobPositionStatuses.Activa, activeTransition.Vacancy.Status);
            Assert.True(activeTransition.Vacancy.IsDueSoon);

            var evalTransition = await vacancyService.TransitionVacancyStatusAsync(createdVacancy.Vacancy.Id, new TransitionVacancyStatusRequestDto
            {
                TargetStatus = JobPositionStatuses.EnEvaluacion
            });
            Assert.Equal(JobPositionStatuses.EnEvaluacion, evalTransition.Vacancy.Status);
            Assert.Equal("En evaluación", evalTransition.Vacancy.StatusDisplayName);

            // Inválida: Cerrar sin nota justificativa
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                vacancyService.TransitionVacancyStatusAsync(createdVacancy.Vacancy.Id, new TransitionVacancyStatusRequestDto
                {
                    TargetStatus = JobPositionStatuses.Cerrada,
                    Notes = "  "
                }));

            // Válida: EnEvaluacion -> Cerrada con justificación
            var closedTransition = await vacancyService.TransitionVacancyStatusAsync(createdVacancy.Vacancy.Id, new TransitionVacancyStatusRequestDto
            {
                TargetStatus = JobPositionStatuses.Cerrada,
                Notes = "Plazas cubiertas satisfactoriamente tras aceptación de oferta."
            });
            Assert.Equal(JobPositionStatuses.Cerrada, closedTransition.Vacancy.Status);
            Assert.NotNull(closedTransition.Vacancy.ClosedAtUtc);
            Assert.False(closedTransition.Vacancy.IsEditable);
            Assert.True(closedTransition.Vacancy.CanReopen);

            // Prohibido editar arbitrariamente una vacante Cerrada sin reapertura formal
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                vacancyService.UpdateVacancyAsync(createdVacancy.Vacancy.Id, new UpdateVacancyRequestDto
                {
                    ServiceId = bioMedPendingService.Service.Id,
                    ResponsibleTeamMemberId = recruiterCarlos.TeamMemberId,
                    Title = "Intento Edición Bloqueada",
                    Description = closedTransition.Vacancy.Description,
                    Requirements = closedTransition.Vacancy.Requirements,
                    PlazasCount = 2,
                    Currency = CurrencyCodes.CRC,
                    Priority = JobPositionPriorities.Alta,
                    OpenedAt = DateTime.UtcNow.Date.AddDays(-4),
                    TargetFillDate = DateTime.UtcNow.Date.AddDays(5)
                }));

            // Reapertura formal con justificación obligatoria
            var reopened = await vacancyService.ReopenVacancyAsync(createdVacancy.Vacancy.Id, new ReopenVacancyRequestDto
            {
                ReopeningReason = "Ampliación solicitada por gerencia general para cubrir segunda plaza."
            });
            Assert.Equal(JobPositionStatuses.Activa, reopened.Vacancy.Status);
            Assert.Null(reopened.Vacancy.ClosedAtUtc);
            Assert.True(reopened.Vacancy.IsEditable);

            // 8. Auditoría completa en audit_logs
            Assert.Contains(reopened.AuditTrail, a => a.Action == "VacancyCreated");
            Assert.Contains(reopened.AuditTrail, a => a.Action == "VacancyUpdated");
            Assert.Contains(reopened.AuditTrail, a => a.Action == "VacancyStatusTransitioned");
            Assert.Contains(reopened.AuditTrail, a => a.Action == "VacancyReopened");

            // 9. Persistencia real al recargar con nuevo DbContext y conservación de las 8 vacantes + 15 postulaciones iniciales
            await using (var freshDb = new ApplicationDbContext(options))
            {
                var freshAudit = new AuditService(freshDb, actorResolver);
                var freshVacancyService = new VacancyManagementService(freshDb, freshAudit);

                var persistedDetail = await freshVacancyService.GetVacancyDetailAsync(createdVacancy.Vacancy.Id);
                Assert.Equal("VAC-2026-009", persistedDetail.Vacancy.JobCode);
                Assert.Equal(JobPositionStatuses.Activa, persistedDetail.Vacancy.Status);
                Assert.Equal(recruiterCarlos.TeamMemberId, persistedDetail.Vacancy.ResponsibleTeamMemberId);

                var freshList = await freshVacancyService.GetVacanciesAsync(page: 1, pageSize: 25);
                Assert.Equal(9, freshList.TotalCount);
                Assert.Equal(8, freshList.BaselineBti29Count);
                Assert.Equal(15, freshList.TotalApplicationsCount);

                // Verificar que una vacante inicial conserve intactas sus postulaciones asociadas
                var demoVac1 = freshList.Items.First(v => v.JobCode == "VAC-DEMO-2026-001");
                var demoVac1Detail = await freshVacancyService.GetVacancyDetailAsync(demoVac1.Id);
                Assert.NotEmpty(demoVac1Detail.Applications);
                Assert.Null(freshList.Items.First(v => v.JobCode == "VAC-DEMO-2026-003").ServiceId);

                // 10. Compatibilidad directa con la consulta SQL de Metabase (BTI29 Taller 4) en PostgreSQL
                if (usingPostgres)
                {
                    await using var conn = freshDb.Database.GetDbConnection();
                    await conn.OpenAsync();
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        SELECT
                            jp.""JobCode"",
                            c.""Name"" AS ""Cliente"",
                            jp.""Title"" AS ""Puesto"",
                            jp.""Status"" AS ""Estado"",
                            jp.""Priority"" AS ""Prioridad"",
                            COALESCE(tm.""FullName"", jp.""ResponsibleName"") AS ""Responsable"",
                            (jp.""OpenedAtUtc"" AT TIME ZONE 'America/Costa_Rica')::date AS ""FechaApertura"",
                            COUNT(ja.""Id"") AS ""TotalPostulaciones""
                        FROM job_positions jp
                        INNER JOIN clients c ON c.""Id"" = jp.""ClientId""
                        LEFT JOIN team_members tm ON tm.""Id"" = jp.""ResponsibleTeamMemberId""
                        LEFT JOIN job_applications ja ON ja.""JobPositionId"" = jp.""Id""
                        LEFT JOIN selection_stages ss ON ss.""Id"" = ja.""CurrentSelectionStageId""
                        GROUP BY jp.""Id"", jp.""JobCode"", c.""Name"", jp.""Title"", jp.""Status"", jp.""Priority"", tm.""FullName"", jp.""ResponsibleName"", jp.""OpenedAtUtc""
                        ORDER BY jp.""Id"";";

                    var rows = new List<(string Code, long Apps)>();
                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        rows.Add((reader.GetString(0), reader.GetInt64(7)));
                    }

                    Assert.Equal(9, rows.Count);
                    Assert.Contains(rows, r => r.Code == "VAC-2026-009" && r.Apps == 0);
                    Assert.Equal(15, rows.Where(r => r.Code.StartsWith("VAC-DEMO-")).Sum(r => r.Apps));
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
