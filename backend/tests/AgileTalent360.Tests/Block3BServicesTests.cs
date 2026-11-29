using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Contracts;
using AgileTalent360.WebApi.DTOs.Opportunities;
using AgileTalent360.WebApi.DTOs.Services;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block3BServicesTests
{
    [Fact]
    public async Task ServiceManagementService_ControlledActivation_ReuseWithoutDuplicates_StateTransitions_CrossModuleVisibility_AndAudit()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block3b_test");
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
            httpCtx.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("QA Académico Bloque 3B");

            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var actorResolver = new HttpActorContextResolver(accessor);
            var auditService = new AuditService(db, actorResolver);
            var seeder = new DemoDataSeeder(db, auditService);
            await seeder.SeedControlledDemoScenarioAsync();

            var clientService = new ClientManagementService(db, auditService);
            var oppService = new OpportunityManagementService(db, auditService, actorResolver);
            var contractService = new ContractManagementService(db, auditService, actorResolver);
            var serviceMgmt = new ServiceManagementService(db, auditService, actorResolver);

            var vacanciesCountBefore = await db.JobPositions.CountAsync();

            // Preparar oportunidad y contrato en estado PendienteAceptacion (SIN aceptar todavía)
            var catalogs = await oppService.GetFormCatalogsAsync();
            var bioMedClient = catalogs.ActiveClients.First(c => c.ClientCode == "CLI-DEMO-003");
            var recSelItem = catalogs.ServiceCatalogItems.First(s => s.Code == "REC-SEL");
            var responsibleMember = catalogs.TeamMembers.First(t => t.MemberCode == "RESP-DEMO-001");

            var oppCreated = await oppService.CreateOpportunityAsync(new CreateOpportunityRequestDto
            {
                ClientId = bioMedClient.Id,
                ServiceCatalogItemId = recSelItem.Id,
                ResponsibleTeamMemberId = responsibleMember.Id,
                Title = "Reclutamiento Especialista Regulatorio Dispositivos Médicos (Demo 3B)",
                Stage = OpportunityStages.Negociacion,
                EstimatedAmount = 2100000m,
                Currency = CurrencyCodes.CRC,
                ExpectedCloseDate = DateTime.UtcNow.AddDays(15),
                Notes = "Escenario controlado de prueba automatizada Bloque 3B.",
                IsSyntheticData = true
            });

            var unacceptedContract = await contractService.CreateContractAsync(new CreateContractRequestDto
            {
                OpportunityId = oppCreated.Opportunity.Id,
                ClientId = bioMedClient.Id,
                ServiceCatalogItemId = recSelItem.Id,
                Title = "Contrato Comercial Reclutamiento Especialista Regulatorio",
                FeeType = "TarifaFija",
                AgreedAmount = 2100000m,
                Currency = CurrencyCodes.CRC,
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(60),
                InitialStatus = ContractStatuses.PendienteAceptacion,
                TermsSummary = "Garantía de 60 días naturales.",
                IsSyntheticData = true
            });

            // 1. PROHIBIDO activar o registrar servicio desde un contrato SIN aceptar
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
                {
                    ContractId = unacceptedContract.Contract.Id,
                    ResponsibleTeamMemberId = responsibleMember.Id,
                    Description = "Intento de activación sobre contrato sin aceptar",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(45),
                    InitialStatus = ServiceStatuses.Activo,
                    IsSyntheticData = true
                }));

            // Formalizar la aceptación del contrato por parte del cliente
            var acceptedContract = await contractService.AcceptContractAsync(
                unacceptedContract.Contract.Id,
                new AcceptContractRequestDto
                {
                    AcceptedByClientContact = "Contacto Principal BioMed (Simulado)",
                    AcceptanceCondition = "Orden de compra simulada OC-BIOMED-3B",
                    AdvanceOpportunityToSigned = true
                });

            Assert.True(acceptedContract.Contract.IsAccepted);
            Assert.Equal(ContractStatuses.Aceptado, acceptedContract.Contract.Status);

            // Validar rechazo de fechas incoherentes (EndDate < StartDate)
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
                {
                    ContractId = acceptedContract.Contract.Id,
                    ResponsibleTeamMemberId = responsibleMember.Id,
                    Description = "Orden con fechas inválidas",
                    StartDate = DateTime.UtcNow.Date.AddDays(20),
                    EndDate = DateTime.UtcNow.Date.AddDays(5),
                    InitialStatus = ServiceStatuses.Activo,
                    IsSyntheticData = true
                }));

            // 2. Registrar primero en preparación (PendienteActivacion) y comprobar reutilización al activar sin duplicar
            var preparedSvc = await serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
            {
                ContractId = acceptedContract.Contract.Id,
                ResponsibleTeamMemberId = responsibleMember.Id,
                Description = "Prestación de Reclutamiento Especialista Regulatorio BioMed",
                OperationalNotes = "Kickoff inicial agendado con Gerencia de Calidad.",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(45),
                InitialStatus = ServiceStatuses.PendienteActivacion,
                IsSyntheticData = true
            });

            Assert.Equal(ServiceStatuses.PendienteActivacion, preparedSvc.Service.Status);

            // Reutilizar el registro existente al activar desde el mismo contrato (sin crear segunda fila)
            var activatedSvc = await serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
            {
                ContractId = acceptedContract.Contract.Id,
                ResponsibleTeamMemberId = responsibleMember.Id,
                Description = "Prestación de Reclutamiento Especialista Regulatorio BioMed",
                OperationalNotes = "Orden operativa activada tras reunión de levantamiento de perfil.",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddDays(45),
                InitialStatus = ServiceStatuses.Activo,
                IsSyntheticData = true
            });

            Assert.Equal(preparedSvc.Service.Id, activatedSvc.Service.Id);
            Assert.Equal(preparedSvc.Service.ServiceCode, activatedSvc.Service.ServiceCode);
            Assert.Equal(ServiceStatuses.Activo, activatedSvc.Service.Status);

            // 3. Impedir activaciones u órdenes duplicadas sobre un contrato con servicio ya activo
            await Assert.ThrowsAsync<DomainConflictException>(() =>
                serviceMgmt.RegisterOrActivateServiceAsync(new ActivateOrRegisterServiceRequestDto
                {
                    ContractId = acceptedContract.Contract.Id,
                    ResponsibleTeamMemberId = responsibleMember.Id,
                    Description = "Intento de orden duplicada",
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.Date.AddDays(30),
                    InitialStatus = ServiceStatuses.Activo,
                    IsSyntheticData = true
                }));

            // Verificar que NO se generaron vacantes automáticamente
            var vacanciesCountAfter = await db.JobPositions.CountAsync();
            Assert.Equal(vacanciesCountBefore, vacanciesCountAfter);
            Assert.Equal(0, activatedSvc.Service.LinkedVacanciesCount);

            // 4. Comprobar relaciones e integración con Contrato, Oportunidad y Cliente
            Assert.Equal(bioMedClient.Id, activatedSvc.Service.ClientId);
            Assert.Equal(oppCreated.Opportunity.Id, activatedSvc.Service.OpportunityId);
            Assert.Equal(acceptedContract.Contract.Id, activatedSvc.Service.ContractId);
            Assert.Equal(recSelItem.Id, activatedSvc.Service.ServiceCatalogItemId);
            Assert.Equal(responsibleMember.FullName, activatedSvc.Service.ResponsibleName);

            var contractDetailAfter = await contractService.GetContractDetailAsync(acceptedContract.Contract.Id);
            Assert.Equal(activatedSvc.Service.Id, contractDetailAfter.Contract.OperationalServiceId);
            Assert.Equal(activatedSvc.Service.ServiceCode, contractDetailAfter.Contract.OperationalServiceCode);
            Assert.Equal(ServiceStatuses.Activo, contractDetailAfter.Contract.OperationalServiceStatus);

            var oppDetailAfter = await oppService.GetOpportunityDetailAsync(oppCreated.Opportunity.Id);
            Assert.NotNull(oppDetailAfter.ServiceSummary);
            Assert.Equal(activatedSvc.Service.ServiceCode, oppDetailAfter.ServiceSummary!.ServiceCode);

            var clientDetailAfter = await clientService.GetClientDetailAsync(bioMedClient.Id);
            Assert.Contains(
                clientDetailAfter.CommercialHistory.Services,
                s => s.ServiceCode == activatedSvc.Service.ServiceCode && s.ContractNumber == acceptedContract.Contract.ContractNumber);

            // 5. Verificar reglas de transición de estados (Activo -> EnEjecucion -> Suspendido -> EnEjecucion -> Finalizado)
            // No se puede volver atrás a PendienteActivacion
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
                {
                    TargetStatus = ServiceStatuses.PendienteActivacion
                }));

            var inExec = await serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.EnEjecucion,
                Notes = "Búsqueda activa y filtro curricular en marcha."
            });
            Assert.Equal(ServiceStatuses.EnEjecucion, inExec.Service.Status);

            // Suspender sin justificación debe rechazarse
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
                {
                    TargetStatus = ServiceStatuses.Suspendido,
                    Notes = ""
                }));

            var suspended = await serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.Suspendido,
                Notes = "Pausa temporal solicitada por cliente por ajuste de perfil."
            });
            Assert.Equal(ServiceStatuses.Suspendido, suspended.Service.Status);

            var resumed = await serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.EnEjecucion,
                Notes = "Reanudación confirmada con cliente."
            });
            Assert.Equal(ServiceStatuses.EnEjecucion, resumed.Service.Status);

            var finished = await serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
            {
                TargetStatus = ServiceStatuses.Finalizado,
                Notes = "Servicio concluido satisfactoriamente conforme al contrato."
            });
            Assert.Equal(ServiceStatuses.Finalizado, finished.Service.Status);

            // Una vez Finalizado, no admite nuevas transiciones ni ediciones
            await Assert.ThrowsAsync<DomainValidationException>(() =>
                serviceMgmt.TransitionServiceStatusAsync(activatedSvc.Service.Id, new TransitionServiceStatusRequestDto
                {
                    TargetStatus = ServiceStatuses.Activo,
                    Notes = "Intento inválido de reapertura"
                }));

            // 6. Verificar filtros del listado y registros de auditoría en audit_logs
            var filteredByContract = await serviceMgmt.GetServicesAsync(contractId: acceptedContract.Contract.Id);
            Assert.Single(filteredByContract.Items);

            var filteredByStatus = await serviceMgmt.GetServicesAsync(status: ServiceStatuses.Finalizado);
            Assert.Contains(filteredByStatus.Items, i => i.Id == activatedSvc.Service.Id);

            Assert.True(finished.AuditTrail.Count >= 5);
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
